using System;
using System.Collections.Generic;
using IronReliquary.Core;
using UnityEngine;

namespace IronReliquary.Gameplay
{
    public readonly struct PlayerHitFeedback
    {
        public readonly bool WasShieldHit;
        public readonly bool WasRearCrit;
        public readonly bool WasKill;
        public readonly float DamageAmount;

        public PlayerHitFeedback(bool wasShieldHit, bool wasRearCrit, bool wasKill, float damageAmount)
        {
            WasShieldHit = wasShieldHit;
            WasRearCrit = wasRearCrit;
            WasKill = wasKill;
            DamageAmount = damageAmount;
        }
    }

    /// <summary>
    /// Orchestrates the 7v7 Singleplayer vs AI Iron Skirmish match:
    /// spawns 14 geometric colossi (Player + 6 AI allies vs 7 AI enemies), updates the 3 Reactor Beacons,
    /// manages respawns, chassis switching, cursor lock, and broadcasts events to HUD/UI.
    /// </summary>
    public sealed class MatchManager7v7 : MonoBehaviour
    {
        [Header("Optional Inspector Config (auto-defaults if null)")]
        public IronReliquaryConfigAsset ConfigAsset;

        public MatchState7v7 MatchState { get; private set; }
        public ArenaLayoutData ArenaLayout { get; private set; }
        public MechUnitController PlayerUnit { get; private set; }
        public PlayerInputDriver PlayerInput { get; private set; }
        public MechCameraRig CameraRig { get; private set; }
        public IReadOnlyList<MechUnitController> AllUnits => _units;

        public bool IsInPreMatchSelection { get; private set; } = true;
        public bool IsPaused { get; private set; }
        public bool IsPausedOrMenu => IsInPreMatchSelection || IsPaused || (MatchState != null && MatchState.IsMatchOver);
        public MechArchetypeId SelectedPlayerArchetype { get; private set; } = MechArchetypeId.Paladin;

        public event Action<PlayerHitFeedback> OnPlayerHitFeedback;
        public event Action OnMatchStateChanged;

        private readonly List<MechUnitController> _units = new List<MechUnitController>(MatchState7v7.TotalParticipants);
        private readonly List<int> _respawnBuffer = new List<int>(MatchState7v7.TotalParticipants);
        private float _beaconTickAccumulator;

        public void BootstrapAndStart()
        {
            if (ProceduralAudioBank.Instance == null)
            {
                GameObject audioGo = new GameObject("ProceduralAudioBank");
                audioGo.AddComponent<ProceduralAudioBank>();
            }

            if (CombatEffectsPool.Instance == null)
            {
                GameObject poolGo = new GameObject("CombatEffectsPool");
                poolGo.AddComponent<CombatEffectsPool>();
            }

            // Build Foundry Basilica 7v7 geometric arena
            GameObject arenaRoot = new GameObject("Arena_FoundryBasilica");
            ArenaLayout = ArenaBuilder.BuildFoundryBasilica(arenaRoot.transform);

            // Setup Camera Rig
            Camera mainCam = Camera.main;
            if (mainCam == null)
            {
                GameObject camGo = new GameObject("Main Camera");
                camGo.tag = "MainCamera";
                mainCam = camGo.AddComponent<Camera>();
                camGo.AddComponent<AudioListener>();
            }

            // Configure Grimdark Basilica Lighting, Sky & Atmosphere (with safe fallback)
            ArenaBuilder.ApplyGrimdarkAtmosphere();
            EnsureFallbackLighting();

            if (RenderSettings.skybox != null)
            {
                mainCam.clearFlags = CameraClearFlags.Skybox;
            }
            else
            {
                mainCam.clearFlags = CameraClearFlags.SolidColor;
                mainCam.backgroundColor = RenderSettings.fog
                    ? RenderSettings.fogColor
                    : new Color(0.11f, 0.13f, 0.16f);
            }

            GameObject rigGo = new GameObject("MechCameraRig");
            CameraRig = rigGo.AddComponent<MechCameraRig>();
            CameraRig.AttachCamera(mainCam);

            // Initialize MatchState7v7 (14 total colossi!)
            float duration = ConfigAsset != null ? ConfigAsset.MatchDurationSeconds : MatchState7v7.DefaultMatchDurationSeconds;
            float scoreToWin = ConfigAsset != null ? ConfigAsset.ScoreToWin : MatchState7v7.DefaultScoreToWin;
            int killsToWin = ConfigAsset != null ? ConfigAsset.KillsToWin : MatchState7v7.DefaultKillsToWin;
            float respawnDelay = ConfigAsset != null ? ConfigAsset.RespawnDelaySeconds : MatchState7v7.DefaultRespawnDelaySeconds;
            SelectedPlayerArchetype = ConfigAsset != null ? ConfigAsset.DefaultPlayerChassis : MechArchetypeId.Paladin;

            MatchState = new MatchState7v7(SelectedPlayerArchetype, duration, scoreToWin, killsToWin, respawnDelay);

            SpawnAllFourteenUnits();

            IsInPreMatchSelection = true;
            IsPaused = false;
            if (CameraRig != null)
            {
                CameraRig.SetMenuShowcaseMode(true);
            }
            ApplyCursorState();
            OnMatchStateChanged?.Invoke();
        }

        public void SelectPlayerChassis(MechArchetypeId archetype)
        {
            SelectedPlayerArchetype = archetype;
            if (MatchState != null && MatchState.Participants.Count > 0)
            {
                MatchState.Participants[0].Archetype = archetype;
            }

            if (IsInPreMatchSelection && PlayerUnit != null)
            {
                PlayerUnit.SpawnAt(GetSpawnPosition(0, TeamId.Blue), GetSpawnRotation(TeamId.Blue), archetype);
                if (CameraRig != null)
                {
                    CameraRig.SetTarget(PlayerUnit);
                    CameraRig.SetMenuShowcaseMode(true);
                }
            }
            OnMatchStateChanged?.Invoke();
        }

        public void DeployPlayerFromSelection()
        {
            IsInPreMatchSelection = false;
            IsPaused = false;
            if (PlayerUnit != null)
            {
                PlayerUnit.SpawnAt(GetSpawnPosition(0, TeamId.Blue), GetSpawnRotation(TeamId.Blue), SelectedPlayerArchetype);
                if (CameraRig != null)
                {
                    CameraRig.SetTarget(PlayerUnit);
                }
            }
            if (CameraRig != null)
            {
                CameraRig.SetMenuShowcaseMode(false);
            }
            ApplyCursorState();
            OnMatchStateChanged?.Invoke();
        }

        public void TogglePause()
        {
            if (IsInPreMatchSelection || (MatchState != null && MatchState.IsMatchOver))
                return;

            IsPaused = !IsPaused;
            ApplyCursorState();
            OnMatchStateChanged?.Invoke();
        }

        public void ResumeMatch()
        {
            IsPaused = false;
            ApplyCursorState();
            OnMatchStateChanged?.Invoke();
        }

        public void RestartMatch()
        {
            MatchState.Reset(SelectedPlayerArchetype);
            for (int i = 0; i < _units.Count; i++)
            {
                MatchParticipant p = MatchState.Participants[i];
                _units[i].SpawnAt(GetSpawnPosition(i, p.Team), GetSpawnRotation(p.Team), p.Archetype);
            }
            if (CameraRig != null)
            {
                CameraRig.SetTarget(PlayerUnit);
                CameraRig.SetMenuShowcaseMode(false);
            }
            IsInPreMatchSelection = false;
            IsPaused = false;
            ApplyCursorState();
            OnMatchStateChanged?.Invoke();
        }

        public bool IsNearFriendlyBeacon(TeamId team, Vector3 worldPos)
        {
            if (MatchState == null || ArenaLayout == null) return false;
            BeaconOwner friendly = team == TeamId.Blue ? BeaconOwner.Blue : BeaconOwner.Red;
            for (int i = 0; i < ArenaLayout.Beacons.Count; i++)
            {
                if (MatchState.Beacons[i].Owner != friendly)
                    continue;

                Vector3 diff = ArenaLayout.Beacons[i].Position - worldPos;
                diff.y = 0f;
                if (diff.sqrMagnitude <= ArenaLayout.Beacons[i].CaptureRadius * ArenaLayout.Beacons[i].CaptureRadius)
                    return true;
            }
            return false;
        }

        public MechUnitController FindClosestEnemyNearPoint(TeamId shooterTeam, Vector3 point, float maxRadius)
        {
            MechUnitController closest = null;
            float bestSqr = maxRadius * maxRadius;
            for (int i = 0; i < _units.Count; i++)
            {
                MechUnitController u = _units[i];
                if (u == null || !u.IsAlive || u.Team == shooterTeam)
                    continue;

                float sqr = (u.CenterMassPosition - point).sqrMagnitude;
                if (sqr < bestSqr)
                {
                    bestSqr = sqr;
                    closest = u;
                }
            }
            return closest;
        }

        private void Update()
        {
            if (MatchState == null || IsPausedOrMenu)
                return;

            float dt = Time.deltaTime;
            _beaconTickAccumulator += dt;
            if (_beaconTickAccumulator >= 0.1f)
            {
                UpdateBeacons(_beaconTickAccumulator);
                _beaconTickAccumulator = 0f;
            }

            _respawnBuffer.Clear();
            MatchState.Tick(dt, _respawnBuffer);

            for (int i = 0; i < _respawnBuffer.Count; i++)
            {
                int slot = _respawnBuffer[i];
                MatchParticipant p = MatchState.Participants[slot];
                MechArchetypeId arch = p.IsPlayer ? SelectedPlayerArchetype : p.Archetype;
                _units[slot].SpawnAt(GetSpawnPosition(slot, p.Team), GetSpawnRotation(p.Team), arch);
                if (p.IsPlayer)
                    CameraRig.SetTarget(PlayerUnit);
            }

            if (MatchState.IsMatchOver)
            {
                ApplyCursorState();
                OnMatchStateChanged?.Invoke();
            }
        }

        private void UpdateBeacons(float dt)
        {
            for (int b = 0; b < ArenaLayout.Beacons.Count; b++)
            {
                ArenaBeaconVisual visual = ArenaLayout.Beacons[b];
                float radSqr = visual.CaptureRadius * visual.CaptureRadius;
                int blueCount = 0;
                int redCount = 0;

                for (int i = 0; i < _units.Count; i++)
                {
                    MechUnitController u = _units[i];
                    if (u == null || !u.IsAlive)
                        continue;

                    Vector3 diff = u.transform.position - visual.Position;
                    diff.y = 0f;
                    if (diff.sqrMagnitude <= radSqr)
                    {
                        if (u.Team == TeamId.Blue) blueCount++;
                        else redCount++;
                    }
                }

                ReactorBeaconState state = MatchState.Beacons[b];
                state.TickCapture(blueCount, redCount, dt);
                visual.SetOwnerVisual(state.Owner, state.CaptureProgress);
            }
        }

        private void SpawnAllFourteenUnits()
        {
            GameObject rosterRoot = new GameObject("MechRoster_7v7");
            _units.Clear();

            for (int i = 0; i < MatchState.Participants.Count; i++)
            {
                MatchParticipant p = MatchState.Participants[i];
                GameObject mechGo = new GameObject($"Mech_{p.Team}_{p.SlotIndex:00}_{p.Callsign}");
                mechGo.transform.SetParent(rosterRoot.transform, false);

                MechUnitController unit = mechGo.AddComponent<MechUnitController>();
                unit.Initialize(p.SlotIndex, p.Team, p.IsPlayer, p.Callsign, p.Archetype, this);
                unit.OnDamaged += HandleUnitDamaged;
                unit.OnDestroyed += HandleUnitDestroyed;

                if (p.IsPlayer)
                {
                    PlayerUnit = unit;
                    PlayerInput = mechGo.AddComponent<PlayerInputDriver>();
                    PlayerInput.Initialize(CameraRig, this);
                    unit.SetInputSource(PlayerInput);
                }
                else
                {
                    BotAIDriver bot = mechGo.AddComponent<BotAIDriver>();
                    bot.Initialize(unit, this, p.SlotIndex);
                    unit.SetInputSource(bot);
                }

                unit.SpawnAt(GetSpawnPosition(i, p.Team), GetSpawnRotation(p.Team), p.Archetype);
                _units.Add(unit);
            }

            CameraRig.SetTarget(PlayerUnit);
        }

        private void HandleUnitDamaged(MechUnitController victim, MechUnitController attacker, DamageReport report, string weaponName)
        {
            if (attacker != null && attacker.IsPlayer)
            {
                OnPlayerHitFeedback?.Invoke(new PlayerHitFeedback(
                    wasShieldHit: report.ShieldDamage > 0f && report.HullDamage <= 0.1f,
                    wasRearCrit: report.WasRearCrit,
                    wasKill: report.WasFatal,
                    damageAmount: report.ShieldDamage + report.HullDamage));
            }
        }

        private void HandleUnitDestroyed(MechUnitController victim, MechUnitController attacker, string weaponName)
        {
            int killerSlot = attacker != null ? attacker.SlotIndex : -1;
            MatchState.RecordDestruction(killerSlot, victim.SlotIndex, weaponName);
            OnMatchStateChanged?.Invoke();
        }

        private Vector3 GetSpawnPosition(int slotIndex, TeamId team)
        {
            List<Vector3> pads = team == TeamId.Blue ? ArenaLayout.BlueSpawns : ArenaLayout.RedSpawns;
            int localIdx = slotIndex % pads.Count;
            return pads[localIdx] + Vector3.up * 0.6f;
        }

        private static Quaternion GetSpawnRotation(TeamId team)
        {
            return team == TeamId.Blue ? Quaternion.identity : Quaternion.Euler(0f, 180f, 0f);
        }

        private void ApplyCursorState()
        {
            bool unlocked = IsPausedOrMenu;
            Cursor.lockState = unlocked ? CursorLockMode.None : CursorLockMode.Locked;
            Cursor.visible = unlocked;
        }

        private static void EnsureFallbackLighting()
        {
            Light existingLight = FindFirstObjectByType<Light>();
            if (existingLight == null)
            {
                GameObject sunGo = new GameObject("FoundrySun_DirectionalLight");
                Light sun = sunGo.AddComponent<Light>();
                sun.type = LightType.Directional;
                sun.intensity = 1.65f;
                sun.color = new Color(1.0f, 0.86f, 0.68f);
                sun.shadows = LightShadows.Soft;
                sunGo.transform.rotation = Quaternion.Euler(42f, -34f, 0f);
            }
        }
    }
}
