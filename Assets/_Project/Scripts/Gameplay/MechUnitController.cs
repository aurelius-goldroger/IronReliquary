using System;
using IronReliquary.Core;
using UnityEngine;

namespace IronReliquary.Gameplay
{
    /// <summary>
    /// Complete combat & locomotion controller shared identically by the Player and all 13 AI Bots.
    /// Wraps Unity CharacterController with pure-C# IronReliquary.Core states (Aegis Shield,
    /// Reactor Heat, Thruster Fuel, DamageResolver) and drives procedural animation & audio.
    /// </summary>
    public sealed class MechUnitController : MonoBehaviour
    {
        public int SlotIndex { get; private set; }
        public TeamId Team { get; private set; }
        public bool IsPlayer { get; private set; }
        public string Callsign { get; private set; }
        public MechChassisDefinition Chassis { get; private set; }

        public AegisShieldState ShieldState { get; private set; }
        public ReactorHeatState HeatState { get; private set; }
        public ThrusterFuelState ThrusterState { get; private set; }
        public MechProceduralRig Rig { get; private set; }

        public float CurrentHullHp { get; private set; }
        public bool IsAlive { get; private set; } = true;
        public Vector3 CurrentVelocity => _planarVelocity + Vector3.up * _verticalVelocity;
        public Vector3 CenterMassPosition => transform.position + Vector3.up * (Chassis != null ? Chassis.HeightMeters * 0.58f : 10f);
        public Vector3 TorsoForward => Rig != null && Rig.TorsoPivot != null ? Rig.TorsoPivot.forward : transform.forward;
        public bool IsBulwarkActive => _abilityActiveRemaining > 0f && Chassis.Ability.Type == SignatureAbilityType.AegisBulwark;

        public float LeftArmCooldownRemaining => _leftCooldown;
        public float RightArmCooldownRemaining => _rightCooldown;
        public float RightArmChargeNormalized => Chassis != null && Chassis.RightArm.ChargeTime > 0.01f
            ? Mathf.Clamp01(_rightChargeTimer / Chassis.RightArm.ChargeTime)
            : 0f;
        public float CarapaceCooldownRemaining => _carapaceCooldown;
        public float AbilityCooldownRemaining => _abilityCooldown;
        public float AbilityActiveRemaining => _abilityActiveRemaining;
        public bool LastTickDashing => _lastThrusterResult.IsDashing;
        public bool LastTickBoosting => _lastThrusterResult.IsBoosting;
        public bool LastTickHovering => _lastThrusterResult.IsHovering;

        public event Action<MechUnitController, MechUnitController, DamageReport, string> OnDamaged;
        public event Action<MechUnitController, MechUnitController, string> OnDestroyed;
        public event Action<float> OnCameraImpulseRequested;

        private CharacterController _controller;
        private IMechInputSource _inputSource;
        private MatchManager7v7 _matchManager;
        private GameObject _visualContainer;

        private Vector3 _planarVelocity;
        private float _verticalVelocity;
        private Vector3 _externalKnockback;
        private bool _isGrounded;
        private ThrusterTickResult _lastThrusterResult;

        private float _leftCooldown;
        private float _rightCooldown;
        private float _rightChargeTimer;
        private float _carapaceCooldown;
        private int _carapacePendingMissiles;
        private float _carapaceBurstTimer;
        private Vector3 _carapaceTargetPoint;
        private MechUnitController _carapaceTargetUnit;
        private float _abilityCooldown;
        private float _abilityActiveRemaining;
        private float _ventAudioTimer;

        private const float GravityAccel = -34f; // Slightly heavy/colossal gravity curve for 15-30m scale
        private static readonly Collider[] SteamOverlapBuffer = new Collider[16];

        public void Initialize(
            int slotIndex,
            TeamId team,
            bool isPlayer,
            string callsign,
            MechArchetypeId archetype,
            MatchManager7v7 matchManager)
        {
            SlotIndex = slotIndex;
            Team = team;
            IsPlayer = isPlayer;
            Callsign = callsign;
            _matchManager = matchManager;

            _controller = gameObject.AddComponent<CharacterController>();
            _controller.slopeLimit = 46f;
            _controller.stepOffset = 1.6f;
            _controller.minMoveDistance = 0.001f;

            Rig = gameObject.AddComponent<MechProceduralRig>();
            Rig.OnFootstepPlanted += HandleFootstepPlanted;

            ApplyChassis(archetype);
        }

        public void SetInputSource(IMechInputSource source)
        {
            _inputSource = source;
        }

        public void ApplyChassis(MechArchetypeId archetype)
        {
            Chassis = MechCatalog.Get(archetype);
            ShieldState = new AegisShieldState(Chassis.Shield);
            HeatState = new ReactorHeatState(Chassis.Reactor);
            ThrusterState = new ThrusterFuelState(Chassis.Thruster);
            CurrentHullHp = Chassis.MaxHullHp;

            _controller.radius = Chassis.ColliderRadius;
            _controller.height = Chassis.HeightMeters;
            _controller.center = new Vector3(0f, Chassis.HeightMeters * 0.5f, 0f);

            if (_visualContainer != null)
                Destroy(_visualContainer);

            _visualContainer = new GameObject($"Visual_{Chassis.Callsign}");
            _visualContainer.transform.SetParent(transform, false);

            MechVisualRigRefs rigRefs = GeometricMechVisualBuilder.Build(_visualContainer.transform, Chassis, Team);
            Rig.Initialize(rigRefs, Chassis, Team);
        }

        public void SpawnAt(Vector3 position, Quaternion rotation, MechArchetypeId? newArchetype = null)
        {
            if (newArchetype.HasValue && (Chassis == null || Chassis.ArchetypeId != newArchetype.Value))
            {
                ApplyChassis(newArchetype.Value);
            }

            _controller.enabled = false;
            transform.position = position;
            transform.rotation = Quaternion.identity;
            if (Rig != null && Rig.TorsoPivot != null)
            {
                Rig.TorsoPivot.rotation = rotation;
            }
            _controller.enabled = true;

            CurrentHullHp = Chassis.MaxHullHp;
            ShieldState.Reset();
            HeatState.Reset();
            ThrusterState.Reset();

            _planarVelocity = Vector3.zero;
            _verticalVelocity = 0f;
            _externalKnockback = Vector3.zero;
            _leftCooldown = 0f;
            _rightCooldown = 0f;
            _rightChargeTimer = 0f;
            _carapaceCooldown = 0f;
            _carapacePendingMissiles = 0;
            _abilityCooldown = 0f;
            _abilityActiveRemaining = 0f;
            IsAlive = true;

            if (_visualContainer != null)
                _visualContainer.SetActive(true);
        }

        public void SetHiddenDead()
        {
            IsAlive = false;
            _controller.enabled = false;
            if (_visualContainer != null)
                _visualContainer.SetActive(false);
        }

        private void Update()
        {
            if (!IsAlive || Chassis == null || _matchManager == null || _matchManager.IsPausedOrMenu)
                return;

            float dt = Time.deltaTime;
            if (dt <= 0f)
                return;

            MechCommandFrame cmd = _inputSource != null
                ? _inputSource.SampleCommand(dt)
                : default;

            TickCooldownsAndStates(dt, cmd);
            TickMovement(dt, cmd);
            TickWeaponsAndAbilities(dt, cmd);

            Rig.UpdateRig(
                dt: dt,
                planarVelocity: _planarVelocity,
                isGrounded: _isGrounded,
                isDashing: _lastThrusterResult.IsDashing,
                isBoosting: _lastThrusterResult.IsBoosting,
                isHovering: _lastThrusterResult.IsHovering,
                worldAimPoint: cmd.WorldAimPoint,
                normalizedHeat: HeatState.NormalizedHeat,
                isRedline: HeatState.IsInRedline,
                isOverheated: HeatState.IsOverheated,
                normalizedShield: ShieldState.NormalizedShield,
                isShieldCollapsed: ShieldState.IsCollapsed,
                isBulwarkActive: IsBulwarkActive);
        }

        private void TickCooldownsAndStates(float dt, MechCommandFrame cmd)
        {
            _leftCooldown = Mathf.Max(0f, _leftCooldown - dt);
            _rightCooldown = Mathf.Max(0f, _rightCooldown - dt);
            _carapaceCooldown = Mathf.Max(0f, _carapaceCooldown - dt);
            _abilityCooldown = Mathf.Max(0f, _abilityCooldown - dt);
            _abilityActiveRemaining = Mathf.Max(0f, _abilityActiveRemaining - dt);

            HeatState.SetManualVenting(cmd.WantsManualVent);
            HeatState.Tick(dt);

            if (HeatState.IsManualVenting)
            {
                _ventAudioTimer -= dt;
                if (_ventAudioTimer <= 0f)
                {
                    _ventAudioTimer = 0.45f;
                    ProceduralAudioBank.Instance?.PlayAtPosition(MechSfxId.SteamVent, transform.position, IsPlayer ? 0.5f : 0.2f);
                }
            }

            bool standingOnFriendlyBeacon = _matchManager.IsNearFriendlyBeacon(Team, transform.position);
            ShieldState.Tick(dt, rapidRegenBoost: IsBulwarkActive || standingOnFriendlyBeacon);
        }

        private void TickMovement(float dt, MechCommandFrame cmd)
        {
            // Reliable ground probe combining CharacterController.isGrounded with short SphereCast
            Vector3 probeOrigin = transform.position + Vector3.up * (_controller.radius + 0.25f);
            bool sphereGround = Physics.SphereCast(probeOrigin, _controller.radius * 0.85f, Vector3.down, out _, 0.65f, ~0, QueryTriggerInteraction.Ignore);
            _isGrounded = _controller.isGrounded || (sphereGround && _verticalVelocity <= 0.5f);

            // Handle Lateral / Directional Dash request
            if (cmd.WantsDash && !IsBulwarkActive)
            {
                Vector2 dir = cmd.DashDirection.sqrMagnitude > 0.01f ? cmd.DashDirection : (cmd.MoveInput.sqrMagnitude > 0.01f ? cmd.MoveInput : Vector2.up);
                if (ThrusterState.TryStartDash(dir.x, dir.y))
                {
                    ProceduralAudioBank.Instance?.PlayAtPosition(MechSfxId.DashBurst, transform.position, IsPlayer ? 0.72f : 0.28f);
                    if (IsPlayer) OnCameraImpulseRequested?.Invoke(0.75f);
                }
            }

            bool wantsBoost = cmd.WantsBoost && cmd.MoveInput.y > 0.1f;
            _lastThrusterResult = ThrusterState.Tick(dt, wantsBoost, cmd.WantsHover, _isGrounded, IsBulwarkActive);

            Quaternion yawRot = Quaternion.Euler(0f, cmd.DesiredCameraYaw, 0f);
            Vector3 forward = yawRot * Vector3.forward;
            Vector3 right = yawRot * Vector3.right;

            Vector3 targetPlanar;
            if (_lastThrusterResult.IsDashing)
            {
                Vector3 dashWorldDir = (right * _lastThrusterResult.DashDirX + forward * _lastThrusterResult.DashDirZ).normalized;
                targetPlanar = dashWorldDir * Chassis.Thruster.DashImpulseSpeed;
                _planarVelocity = Vector3.Lerp(_planarVelocity, targetPlanar, dt * 26f);
            }
            else
            {
                Vector2 clampedMove = Vector2.ClampMagnitude(cmd.MoveInput, 1f);
                float baseSpeed = _lastThrusterResult.IsBoosting ? Chassis.Thruster.BoostSpeed : Chassis.Thruster.WalkSpeed;
                if (IsBulwarkActive) baseSpeed *= 0.60f;
                if (HeatState.IsManualVenting) baseSpeed *= 0.72f;

                Vector3 moveDir = (forward * clampedMove.y) + (right * (clampedMove.x * Chassis.Thruster.StrafeMultiplier));
                if (moveDir.magnitude > 1f) moveDir.Normalize();

                targetPlanar = moveDir * baseSpeed;
                float accel = _isGrounded ? 14f : 5.5f;
                _planarVelocity = Vector3.Lerp(_planarVelocity, targetPlanar, dt * accel);
            }

            // Vertical Jump-Jet / Gravity
            if (_lastThrusterResult.IsHovering)
            {
                _verticalVelocity = Mathf.Min(
                    Chassis.Thruster.MaxHoverVerticalSpeed,
                    _verticalVelocity + (Chassis.Thruster.JumpJetAcceleration * dt));
            }
            else if (_isGrounded && _verticalVelocity < 0f)
            {
                _verticalVelocity = -3.0f; // Stick firmly on ramps/slopes
            }
            else
            {
                _verticalVelocity += GravityAccel * dt;
            }

            // Exponentially damp knockback
            _externalKnockback = Vector3.Lerp(_externalKnockback, Vector3.zero, dt * 6f);

            Vector3 totalMove = (_planarVelocity + _externalKnockback + Vector3.up * _verticalVelocity) * dt;
            _controller.Move(totalMove);

            // Clamp safely inside arena walls
            float bound = _matchManager.ArenaLayout.HalfExtent - Chassis.ColliderRadius - 6f;
            Vector3 p = transform.position;
            if (Mathf.Abs(p.x) > bound || Mathf.Abs(p.z) > bound || p.y < -10f)
            {
                p.x = Mathf.Clamp(p.x, -bound, bound);
                p.z = Mathf.Clamp(p.z, -bound, bound);
                if (p.y < -5f) p.y = 1f;
                _controller.enabled = false;
                transform.position = p;
                _controller.enabled = true;
            }
        }

        private void TickWeaponsAndAbilities(float dt, MechCommandFrame cmd)
        {
            // Signature Ability (E)
            if (cmd.TriggerAbility && _abilityCooldown <= 0f)
            {
                TriggerSignatureAbility();
            }

            // Continue pending Carapace missile salvo even if Q released
            if (_carapacePendingMissiles > 0)
            {
                _carapaceBurstTimer -= dt;
                if (_carapaceBurstTimer <= 0f)
                {
                    FireSingleCarapaceMissile();
                    _carapacePendingMissiles--;
                    _carapaceBurstTimer = Chassis.Carapace.FireInterval;
                }
            }

            if (!HeatState.CanFireWeapon)
            {
                _rightChargeTimer = 0f;
                return;
            }

            float fireRateMult = IsBulwarkActive ? 1.25f : 1.0f;

            // Left Arm (LMB — Rapid sustained fire)
            if (cmd.FireLeftArm && _leftCooldown <= 0f)
            {
                FireWeapon(Chassis.LeftArm, Rig.LeftMuzzle, cmd.WorldAimPoint);
                _leftCooldown = Chassis.LeftArm.FireInterval / fireRateMult;
            }

            // Right Arm (RMB — Heavy / Charged plasma, thermal lance, or Volcano beam)
            if (cmd.FireRightArm && _rightCooldown <= 0f)
            {
                if (Chassis.RightArm.ChargeTime > 0.01f)
                {
                    _rightChargeTimer += dt;
                    if (_rightChargeTimer >= Chassis.RightArm.ChargeTime)
                    {
                        FireWeapon(Chassis.RightArm, Rig.RightMuzzle, cmd.WorldAimPoint);
                        _rightChargeTimer = 0f;
                        _rightCooldown = Chassis.RightArm.FireInterval / fireRateMult;
                    }
                }
                else
                {
                    FireWeapon(Chassis.RightArm, Rig.RightMuzzle, cmd.WorldAimPoint);
                    _rightCooldown = Chassis.RightArm.FireInterval / fireRateMult;
                }
            }
            else
            {
                _rightChargeTimer = Mathf.Max(0f, _rightChargeTimer - dt * 2.5f);
            }

            // Carapace / Shoulder Salvo (Q)
            if (cmd.FireCarapace && _carapaceCooldown <= 0f && _carapacePendingMissiles == 0)
            {
                _carapaceCooldown = Chassis.Carapace.Cooldown;
                _carapacePendingMissiles = Chassis.Carapace.BurstCount;
                _carapaceBurstTimer = 0f;
                _carapaceTargetPoint = cmd.WorldAimPoint;
                _carapaceTargetUnit = _matchManager.FindClosestEnemyNearPoint(Team, cmd.WorldAimPoint, 28f);

                bool overheated = HeatState.AddHeat(Chassis.Carapace.HeatPerShot);
                if (overheated) HandleThermalBlowout();
            }
        }

        private void FireWeapon(WeaponDefinition weapon, Transform muzzle, Vector3 aimPoint)
        {
            if (muzzle == null) return;

            float redlineMult = HeatState.CurrentDamageMultiplier;
            Vector3 origin = muzzle.position;
            Vector3 toTarget = (aimPoint - origin).normalized;

            // Slight random spread for arcade feel
            if (weapon.SpreadDegrees > 0.01f)
            {
                Quaternion spreadRot = Quaternion.Euler(
                    UnityEngine.Random.Range(-weapon.SpreadDegrees, weapon.SpreadDegrees),
                    UnityEngine.Random.Range(-weapon.SpreadDegrees, weapon.SpreadDegrees),
                    0f);
                toTarget = (spreadRot * toTarget).normalized;
            }

            Rig.KickWeaponRecoil(weapon.Slot, weapon.RecoilImpulse);
            if (IsPlayer)
                OnCameraImpulseRequested?.Invoke(weapon.RecoilImpulse * 0.45f);

            if (weapon.FireMode == WeaponFireMode.ChargedBeam || weapon.FireMode == WeaponFireMode.ThermalShortRange)
            {
                FireInstantBeamWeapon(weapon, redlineMult, origin, toTarget);
            }
            else
            {
                Color projColor = weapon.FireMode == WeaponFireMode.ChargedPlasma
                    ? new Color(1.0f, 0.56f, 0.14f)
                    : (Team == TeamId.Blue ? new Color(0.45f, 0.88f, 1.0f) : new Color(1.0f, 0.45f, 0.25f));
                float scale = weapon.FireMode == WeaponFireMode.ChargedPlasma ? 1.35f : (Chassis.HeightMeters * 0.025f);

                CombatEffectsPool.Instance?.SpawnProjectile(
                    owner: this,
                    weapon: weapon,
                    redlineMultiplier: redlineMult,
                    origin: origin,
                    direction: toTarget,
                    targetPoint: aimPoint,
                    homingTarget: null,
                    color: projColor,
                    scale: scale,
                    isMissile: false);

                MechSfxId sfx = weapon.FireMode == WeaponFireMode.ChargedPlasma ? MechSfxId.PlasmaShot : MechSfxId.Autocannon;
                float pitch = weapon.FireMode == WeaponFireMode.RapidKinetic
                    ? Mathf.Lerp(1.18f, 0.78f, (Chassis.HeightMeters - 15f) / 15f)
                    : 1.0f;
                ProceduralAudioBank.Instance?.PlayAtPosition(sfx, origin, IsPlayer ? 0.60f : 0.24f, pitch);
            }

            bool overheated = HeatState.AddHeat(weapon.HeatPerShot);
            if (overheated)
                HandleThermalBlowout();
        }

        private void FireInstantBeamWeapon(WeaponDefinition weapon, float redlineMult, Vector3 origin, Vector3 direction)
        {
            Vector3 endPoint = origin + direction * weapon.Range;
            MechUnitController directTarget = null;

            if (Physics.Raycast(origin, direction, out RaycastHit hit, weapon.Range, ~0, QueryTriggerInteraction.Ignore))
            {
                MechUnitController candidate = hit.collider.GetComponentInParent<MechUnitController>();
                if (candidate == null || candidate != this)
                {
                    endPoint = hit.point;
                    directTarget = candidate;
                }
            }

            bool isVolcano = weapon.FireMode == WeaponFireMode.ChargedBeam;
            Color beamColor = isVolcano
                ? new Color(1.0f, 0.26f, 0.08f, 0.92f)
                : new Color(1.0f, 0.65f, 0.15f, 0.90f);
            float beamWidth = isVolcano ? 1.55f : 1.05f;
            CombatEffectsPool.Instance?.SpawnBeam(origin, endPoint, beamWidth, isVolcano ? 0.28f : 0.18f, beamColor);
            CombatEffectsPool.Instance?.SpawnShockwave(endPoint, weapon.SplashRadius * 1.35f, 0.30f, new Color(beamColor.r, beamColor.g, beamColor.b, 0.55f));

            ProceduralAudioBank.Instance?.PlayAtPosition(
                isVolcano ? MechSfxId.VolcanoBeam : MechSfxId.ThermalLance,
                origin,
                IsPlayer ? 0.78f : 0.34f);

            if (directTarget != null && directTarget.IsAlive && directTarget.Team != Team)
            {
                directTarget.ReceiveHit(this, weapon, redlineMult, endPoint);
            }
            else if (weapon.SplashRadius > 1f)
            {
                int count = Physics.OverlapSphereNonAlloc(endPoint, weapon.SplashRadius, SteamOverlapBuffer, ~0, QueryTriggerInteraction.Ignore);
                for (int i = 0; i < count; i++)
                {
                    MechUnitController mech = SteamOverlapBuffer[i].GetComponentInParent<MechUnitController>();
                    if (mech != null && mech.IsAlive && mech != this && mech.Team != Team)
                    {
                        mech.ReceiveHit(this, weapon, redlineMult * 0.75f, endPoint);
                    }
                }
            }
        }

        private void FireSingleCarapaceMissile()
        {
            Transform[] muzzles = Rig.CarapaceMuzzles;
            if (muzzles == null || muzzles.Length == 0)
                return;

            Transform muzzle = muzzles[_carapacePendingMissiles % muzzles.Length];
            Vector3 toTarget = (_carapaceTargetPoint - muzzle.position).normalized;
            Quaternion spread = Quaternion.Euler(
                UnityEngine.Random.Range(-Chassis.Carapace.SpreadDegrees, Chassis.Carapace.SpreadDegrees),
                UnityEngine.Random.Range(-Chassis.Carapace.SpreadDegrees, Chassis.Carapace.SpreadDegrees),
                0f);
            Color missileCol = Team == TeamId.Blue ? new Color(0.35f, 0.85f, 1.0f) : new Color(1.0f, 0.45f, 0.12f);

            CombatEffectsPool.Instance?.SpawnProjectile(
                owner: this,
                weapon: Chassis.Carapace,
                redlineMultiplier: HeatState.CurrentDamageMultiplier,
                origin: muzzle.position,
                direction: (spread * toTarget).normalized,
                targetPoint: _carapaceTargetPoint,
                homingTarget: _carapaceTargetUnit,
                color: missileCol,
                scale: 0.95f,
                isMissile: true);

            ProceduralAudioBank.Instance?.PlayAtPosition(MechSfxId.MissileLaunch, muzzle.position, IsPlayer ? 0.38f : 0.16f, UnityEngine.Random.Range(0.92f, 1.12f));
        }

        private void TriggerSignatureAbility()
        {
            _abilityCooldown = Chassis.Ability.Cooldown;
            _abilityActiveRemaining = Chassis.Ability.Duration;

            switch (Chassis.Ability.Type)
            {
                case SignatureAbilityType.AfterburnerSurge:
                    ThrusterState.TriggerAfterburnerSurge(0.60f, Chassis.Ability.Duration);
                    CombatEffectsPool.Instance?.SpawnShockwave(CenterMassPosition, Chassis.HeightMeters * 0.9f, 0.25f, new Color(0.3f, 0.82f, 1f, 0.45f));
                    break;

                case SignatureAbilityType.CoolantPurge:
                    HeatState.TriggerCoolantPurge(0.50f, Chassis.Ability.Duration);
                    ShieldState.GrantRegenKick(0.18f);
                    CombatEffectsPool.Instance?.SpawnShockwave(CenterMassPosition, Chassis.HeightMeters * 1.1f, 0.34f, new Color(0.7f, 0.95f, 1f, 0.48f));
                    break;

                case SignatureAbilityType.AegisBulwark:
                    ShieldState.GrantRegenKick(0.22f);
                    CombatEffectsPool.Instance?.SpawnShockwave(CenterMassPosition, Chassis.HeightMeters * 1.25f, 0.40f, new Color(1.0f, 0.88f, 0.35f, 0.45f));
                    break;
            }

            ProceduralAudioBank.Instance?.PlayAtPosition(MechSfxId.AbilityTrigger, transform.position, IsPlayer ? 0.72f : 0.30f);
            if (IsPlayer) OnCameraImpulseRequested?.Invoke(0.55f);
        }

        private void HandleThermalBlowout()
        {
            ProceduralAudioBank.Instance?.PlayAtPosition(MechSfxId.SteamVent, transform.position, IsPlayer ? 0.85f : 0.35f, 0.85f);
            CombatEffectsPool.Instance?.SpawnShockwave(CenterMassPosition, Chassis.Reactor.OverheatSteamRadius * 2f, 0.45f, new Color(1f, 0.65f, 0.25f, 0.45f));
            if (IsPlayer) OnCameraImpulseRequested?.Invoke(1.1f);
        }

        public void ReceiveHit(MechUnitController attacker, WeaponDefinition weapon, float redlineMultiplier, Vector3 hitPoint)
        {
            if (!IsAlive)
                return;

            Vector3 fromAttacker = attacker != null
                ? (attacker.CenterMassPosition - CenterMassPosition).normalized
                : (hitPoint - CenterMassPosition).normalized;
            Vector3 victimFwd = TorsoForward;

            float hull = CurrentHullHp;
            DamageReport report = DamageResolver.ResolveHit(
                weapon: weapon,
                attackerRedlineMultiplier: redlineMultiplier,
                hitFromDirectionNormalized: new Vec3(fromAttacker.x, fromAttacker.y, fromAttacker.z),
                victimForwardNormalized: new Vec3(victimFwd.x, victimFwd.y, victimFwd.z),
                victimRearCritMultiplier: Chassis.RearCritMultiplier,
                victimBulwarkActive: IsBulwarkActive,
                victimShield: ShieldState,
                victimHullHp: ref hull);
            CurrentHullHp = hull;

            // Subtle knockback impulse scaled inversely by mech height/tonnage
            float massScale = Mathf.Clamp(18f / Chassis.HeightMeters, 0.45f, 1.15f);
            _externalKnockback += (-fromAttacker) * (weapon.RecoilImpulse * 2.2f * massScale);

            if (report.ShieldDamage > 0f)
            {
                Rig.PulseShieldHit(report.WasShieldCellBroken ? 1.0f : 0.65f);
                ProceduralAudioBank.Instance?.PlayAtPosition(MechSfxId.ShieldImpact, hitPoint, IsPlayer ? 0.55f : 0.20f);
            }

            if (report.WasShieldCollapsed)
            {
                CombatEffectsPool.Instance?.SpawnShockwave(CenterMassPosition, Chassis.HeightMeters * 1.4f, 0.42f, new Color(0.28f, 0.82f, 1.0f, 0.65f));
                ProceduralAudioBank.Instance?.PlayAtPosition(MechSfxId.ShieldCollapse, CenterMassPosition, IsPlayer ? 0.90f : 0.40f);
                if (IsPlayer) OnCameraImpulseRequested?.Invoke(1.6f);
            }

            if (IsPlayer && report.HullDamage > 0f)
            {
                OnCameraImpulseRequested?.Invoke(Mathf.Clamp(report.HullDamage * 0.008f, 0.2f, 1.1f));
            }

            if (attacker != null && attacker.IsPlayer)
            {
                ProceduralAudioBank.Instance?.PlayUi(
                    report.WasRearCrit ? MechSfxId.RearCritMarker : MechSfxId.HitMarker,
                    volume: report.WasRearCrit ? 0.62f : 0.42f);
            }

            OnDamaged?.Invoke(this, attacker, report, weapon.DisplayName);

            if (report.WasFatal)
            {
                IsAlive = false;
                CombatEffectsPool.Instance?.SpawnShockwave(CenterMassPosition, Chassis.HeightMeters * 2.2f, 0.65f, new Color(1.0f, 0.45f, 0.12f, 0.72f));
                ProceduralAudioBank.Instance?.PlayAtPosition(MechSfxId.Explosion, CenterMassPosition, IsPlayer ? 0.95f : 0.50f, 0.72f);
                if (IsPlayer) OnCameraImpulseRequested?.Invoke(2.2f);
                SetHiddenDead();
                OnDestroyed?.Invoke(this, attacker, weapon.DisplayName);
            }
        }

        private void HandleFootstepPlanted()
        {
            if (!IsAlive) return;
            float pitch = Mathf.Lerp(1.15f, 0.68f, (Chassis.HeightMeters - 15f) / 15f);
            ProceduralAudioBank.Instance?.PlayAtPosition(MechSfxId.FootstepHeavy, transform.position, IsPlayer ? 0.52f : 0.14f, pitch, 110f);
            if (IsPlayer)
            {
                float stompShake = Mathf.Lerp(0.14f, 0.34f, (Chassis.HeightMeters - 15f) / 15f);
                OnCameraImpulseRequested?.Invoke(stompShake);
            }
        }
    }
}
