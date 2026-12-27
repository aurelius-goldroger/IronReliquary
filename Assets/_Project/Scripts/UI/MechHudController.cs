using System.Collections.Generic;
using System.Text;
using IronReliquary.Core;
using IronReliquary.Gameplay;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
#if IRON_HAS_INPUT_SYSTEM && ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
#endif

namespace IronReliquary.UI
{
    /// <summary>
    /// Grimdark Gothic 7v7 HUD, Left-Docked 3D Hangar Command Screen, Tactical Minimap/Radar,
    /// Segmented Aegis Shield Cells, Hardpoint Cooldown Cards, Floating 3D Unit Markers,
    /// Killfeed, Tab Roster, and Ornate Pause/Victory Modals.
    /// Built purely with UnityEngine.UI + GothicUiSkin procedural sprites (zero TMP dependency).
    /// </summary>
    public sealed class MechHudController : MonoBehaviour
    {
        // Grimdark Gothic Visual Theme Palette
        private static readonly Color ObsidianBg = new Color(0.06f, 0.07f, 0.09f, 0.88f);
        private static readonly Color PanelTint = new Color(1.0f, 1.0f, 1.0f, 0.96f);
        private static readonly Color PanelSubtleTint = new Color(0.92f, 0.92f, 0.94f, 0.86f);
        private static readonly Color BrassGold = new Color(0.84f, 0.69f, 0.34f, 1.0f);
        private static readonly Color BrassMuted = new Color(0.66f, 0.56f, 0.34f, 0.92f);
        private static readonly Color Parchment = new Color(0.93f, 0.90f, 0.82f, 1.0f);
        private static readonly Color ImperialBlue = new Color(0.22f, 0.68f, 0.98f, 1.0f);
        private static readonly Color CrimsonRed = new Color(0.92f, 0.24f, 0.20f, 1.0f);
        private static readonly Color EmberOrange = new Color(1.0f, 0.46f, 0.10f, 1.0f);
        private static readonly Color HullEmerald = new Color(0.28f, 0.84f, 0.46f, 1.0f);
        private static readonly Color CardIdleTint = new Color(0.16f, 0.18f, 0.22f, 0.95f);
        private static readonly Color CardSelectedTint = new Color(0.18f, 0.42f, 0.68f, 0.98f);
        private static readonly Color CtaCrimsonTint = new Color(0.70f, 0.16f, 0.14f, 0.98f);
        private static readonly Color CtaEmeraldTint = new Color(0.16f, 0.50f, 0.28f, 0.98f);
        private static readonly Color OutlineDark = new Color(0.02f, 0.02f, 0.03f, 0.96f);

        private const int MaxShieldCells = 4;
        private const float ShieldRowWidth = 524f;
        private const float ShieldCellGap = 6f;
        private const float RadarInnerRadius = 72f;
        private const float RadarWorldRange = 185f;

        private MatchManager7v7 _match;
        private Font _font;
        private Canvas _canvas;
        private bool _isBuilt;

        // Root Layer Containers
        private GameObject _combatHudRoot;
        private GameObject _preMatchRoot;
        private GameObject _centerModalRoot;

        // Top Gothic Score Crest
        private Text _blueScoreText;
        private Text _blueKillsText;
        private Image _blueScoreFill;
        private Text _redScoreText;
        private Text _redKillsText;
        private Image _redScoreFill;
        private Text _timerText;
        private Text _aliveText;
        private readonly Image[] _beaconDiamonds = new Image[3];
        private readonly Image[] _beaconBadgeBgs = new Image[3];
        private readonly Text[] _beaconLabels = new Text[3];

        // Top-Left Tactical 7v7 Radar / Minimap
        private RectTransform _radarPlayerArrow;
        private readonly RectTransform[] _radarBeaconDots = new RectTransform[3];
        private readonly Image[] _radarBeaconImages = new Image[3];
        private readonly List<RectTransform> _radarUnitDots = new List<RectTransform>(MatchState7v7.TotalParticipants);
        private readonly List<Image> _radarUnitImages = new List<Image>(MatchState7v7.TotalParticipants);

        // Center Crosshair, Charge Bar, Hitmarker & Alerts
        private Image _reticleImage;
        private RectTransform _hitMarkerRoot;
        private Image _hitMarkerImage;
        private Text _hitPopupText;
        private Image _chargeFill;
        private GameObject _chargeBarContainer;
        private GameObject _warningBannerObj;
        private Text _statusWarningText;
        private float _hitMarkerTimer;
        private float _hitMarkerDuration = 0.22f;

        // Bottom Cockpit Telemetry Dock
        private Text _chassisHeaderText;
        private Text _reactorStatusBadgeText;
        private readonly RectTransform[] _shieldCellFrames = new RectTransform[MaxShieldCells];
        private readonly Image[] _shieldCellFills = new Image[MaxShieldCells];
        private int _configuredShieldCellCount = -1;
        private Text _shieldValueText;
        private Image _hullFill;
        private Text _hullValueText;
        private Image _heatFill;
        private Text _heatValueText;
        private Image _fuelFill;
        private Text _fuelValueText;
        private Image _dashBadgeBg;
        private Text _dashBadgeText;

        // 4 Styled Hardpoint Cooldown Cards
        private sealed class HardpointCardUi
        {
            public Image Background;
            public Text KeyText;
            public Text NameText;
            public Text StatusText;
            public Image CooldownFill;
        }
        private readonly HardpointCardUi[] _hardpointCards = new HardpointCardUi[4];

        // Top-Right Killfeed & Tab 7v7 Roster
        private Text _killFeedText;
        private GameObject _scoreboardPanel;
        private Text _scoreboardBlueText;
        private Text _scoreboardRedText;

        // Floating 3D Unit Markers (13 other mechs)
        private sealed class UnitMarker
        {
            public RectTransform Root;
            public Text Label;
            public Image ShieldBar;
            public Image HullBar;
        }
        private readonly List<UnitMarker> _markers = new List<UnitMarker>();

        // Pre-Match Left-Docked Hangar Command Screen
        private readonly Image[] _preMatchCardBgs = new Image[3];
        private readonly Image[] _preMatchCardGems = new Image[3];
        private readonly Text[] _preMatchCardTitles = new Text[3];
        private Text _dossierTitleText;
        private Text _dossierRoleText;
        private Image _statHullFill;
        private Text _statHullVal;
        private Image _statShieldFill;
        private Text _statShieldVal;
        private Image _statMobilityFill;
        private Text _statMobilityVal;
        private Image _statFirepowerFill;
        private Text _statFirepowerVal;
        private readonly Text[] _dossierLoadoutLines = new Text[4];
        private Text _showcaseNameplateTitle;
        private Text _showcaseNameplateSub;

        // Centered Pause / Match Over Crest Modal
        private Text _centerModalTitle;
        private Text _centerModalSubtitle;
        private Text _centerModalSummary;
        private GameObject _pauseChassisRow;
        private readonly Image[] _pauseChassisBgs = new Image[3];
        private Image _centerPrimaryBtnBg;
        private Text _centerPrimaryBtnText;
        private GameObject _centerRestartBtnObj;

        private readonly StringBuilder _sb = new StringBuilder(1024);

        public void Initialize(MatchManager7v7 match)
        {
            _match = match;
            _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (_font == null)
                _font = Resources.GetBuiltinResource<Font>("Arial.ttf");

            EnsureEventSystem();
            BuildCanvasHierarchy();
            _isBuilt = true;

            _match.OnPlayerHitFeedback += HandlePlayerHitFeedback;
            _match.OnMatchStateChanged += RefreshModalState;

            RefreshModalState();
        }

        private void OnDestroy()
        {
            if (_match != null)
            {
                _match.OnPlayerHitFeedback -= HandlePlayerHitFeedback;
                _match.OnMatchStateChanged -= RefreshModalState;
            }
        }

        private void Update()
        {
            if (!_isBuilt || _match == null || _match.MatchState == null)
                return;

            HandleMenuHotkeys();

            if (_match.IsInPreMatchSelection)
                return;

            UpdateTopMatchBar();
            UpdateTacticalRadar();
            UpdatePlayerTelemetry();
            UpdateKillFeedAndScoreboard();
            UpdateFloatingUnitMarkers();
            UpdateHitMarkerFade();
        }

        private void HandleMenuHotkeys()
        {
            if (!_match.IsPausedOrMenu)
                return;

            bool deployPressed = false;
#if IRON_HAS_INPUT_SYSTEM && ENABLE_INPUT_SYSTEM
            Keyboard kb = Keyboard.current;
            if (kb != null && (kb.enterKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame))
                deployPressed = true;
#else
            if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.Space))
                deployPressed = true;
#endif

            if (deployPressed)
                OnPrimaryModalButtonClicked();
        }

        private void HandlePlayerHitFeedback(PlayerHitFeedback fb)
        {
            _hitMarkerDuration = fb.WasKill ? 0.48f : (fb.WasRearCrit ? 0.32f : 0.22f);
            _hitMarkerTimer = _hitMarkerDuration;

            if (_hitMarkerImage != null)
            {
                if (fb.WasKill) _hitMarkerImage.color = CrimsonRed;
                else if (fb.WasRearCrit) _hitMarkerImage.color = BrassGold;
                else if (fb.WasShieldHit) _hitMarkerImage.color = ImperialBlue;
                else _hitMarkerImage.color = Parchment;
            }

            if (_hitPopupText != null)
            {
                if (fb.WasKill)
                {
                    _hitPopupText.text = $"❖ COLOSSO DESTRUÍDO! ({fb.DamageAmount:F0}) ❖";
                    _hitPopupText.color = CrimsonRed;
                }
                else if (fb.WasRearCrit)
                {
                    _hitPopupText.text = $"CRÍTICO NO REATOR! +{fb.DamageAmount:F0}";
                    _hitPopupText.color = BrassGold;
                }
                else
                {
                    _hitPopupText.text = $"+{fb.DamageAmount:F0}";
                    _hitPopupText.color = fb.WasShieldHit ? ImperialBlue : Parchment;
                }
            }
        }

        private void UpdateHitMarkerFade()
        {
            if (_hitMarkerRoot == null) return;
            if (_hitMarkerTimer > 0f)
            {
                _hitMarkerTimer -= Time.deltaTime;
                _hitMarkerRoot.gameObject.SetActive(true);
                float norm = Mathf.Clamp01(_hitMarkerTimer / Mathf.Max(0.01f, _hitMarkerDuration));
                float scale = 1.0f + (1f - norm) * 0.25f;
                if (_hitMarkerImage != null)
                    _hitMarkerImage.rectTransform.localScale = new Vector3(scale, scale, 1f);
            }
            else
            {
                _hitMarkerRoot.gameObject.SetActive(false);
            }
        }

        private void UpdateTopMatchBar()
        {
            MatchState7v7 ms = _match.MatchState;
            float maxScore = Mathf.Max(1f, ms.ScoreToWin);

            _blueScoreText.text = $"AZUL  {ms.BlueScore:F0} / {ms.ScoreToWin:F0}";
            _blueKillsText.text = $"{ms.BlueKills} ABATES";
            _blueScoreFill.fillAmount = Mathf.Clamp01(ms.BlueScore / maxScore);

            _redScoreText.text = $"{ms.RedScore:F0} / {ms.ScoreToWin:F0}  VERMELHO";
            _redKillsText.text = $"{ms.RedKills} ABATES";
            _redScoreFill.fillAmount = Mathf.Clamp01(ms.RedScore / maxScore);

            float rem = ms.RemainingTimeSeconds;
            int mins = Mathf.FloorToInt(rem / 60f);
            int secs = Mathf.FloorToInt(rem % 60f);
            _timerText.text = $"{mins:00}:{secs:00}";
            _timerText.color = rem <= 30f ? CrimsonRed : Parchment;

            _aliveText.text = $"7v7  •  {ms.CountAlive(TeamId.Blue)}/7  ×  {ms.CountAlive(TeamId.Red)}/7";

            float pulse = 0.84f + 0.16f * Mathf.Sin(Time.time * 6f);
            for (int i = 0; i < 3 && i < ms.Beacons.Count; i++)
            {
                ReactorBeaconState b = ms.Beacons[i];
                Color diamondCol;
                Color bgTint;
                if (b.Owner == BeaconOwner.Blue)
                {
                    diamondCol = ImperialBlue;
                    bgTint = new Color(0.09f, 0.20f, 0.34f, 0.92f);
                }
                else if (b.Owner == BeaconOwner.Red)
                {
                    diamondCol = CrimsonRed;
                    bgTint = new Color(0.32f, 0.09f, 0.09f, 0.92f);
                }
                else
                {
                    bool capturing = Mathf.Abs(b.CaptureProgress) > 0.04f;
                    Color baseNeutral = b.CaptureProgress > 0.04f
                        ? Color.Lerp(BrassMuted, ImperialBlue, b.CaptureProgress)
                        : (b.CaptureProgress < -0.04f ? Color.Lerp(BrassMuted, CrimsonRed, -b.CaptureProgress) : BrassMuted);
                    diamondCol = capturing ? baseNeutral * pulse : baseNeutral;
                    diamondCol.a = 1f;
                    bgTint = new Color(0.09f, 0.10f, 0.13f, 0.90f);
                }

                _beaconDiamonds[i].color = diamondCol;
                _beaconBadgeBgs[i].color = bgTint;
                int pct = Mathf.RoundToInt(Mathf.Abs(b.CaptureProgress) * 100f);
                _beaconLabels[i].text = $"{b.Label} {pct}%";
            }
        }

        private void UpdateTacticalRadar()
        {
            MechUnitController player = _match.PlayerUnit;
            if (player == null)
                return;

            Vector3 playerPos = player.transform.position;
            float camYaw = _match.CameraRig != null ? _match.CameraRig.Yaw : 0f;

            // Rotate central gold arrow to player's live camera yaw
            if (_radarPlayerArrow != null)
                _radarPlayerArrow.localRotation = Quaternion.Euler(0f, 0f, -camYaw);

            // Plot 3 Reactor Beacon diamonds (color-coded by owner)
            if (_match.ArenaLayout != null && _match.MatchState != null)
            {
                int bCount = Mathf.Min(3, Mathf.Min(_match.ArenaLayout.Beacons.Count, _match.MatchState.Beacons.Count));
                for (int i = 0; i < bCount; i++)
                {
                    Vector3 delta = _match.ArenaLayout.Beacons[i].Position - playerPos;
                    _radarBeaconDots[i].anchoredPosition = WorldDeltaToRadarPos(delta);

                    BeaconOwner owner = _match.MatchState.Beacons[i].Owner;
                    _radarBeaconImages[i].color = owner == BeaconOwner.Blue
                        ? ImperialBlue
                        : (owner == BeaconOwner.Red ? CrimsonRed : BrassGold);
                }
            }

            // Plot all 13 other mechs (6 Blue allies, 7 Red enemies)
            IReadOnlyList<MechUnitController> units = _match.AllUnits;
            int dotIdx = 0;
            for (int i = 0; i < units.Count && dotIdx < _radarUnitDots.Count; i++)
            {
                MechUnitController u = units[i];
                if (u == null || u.IsPlayer)
                    continue;

                RectTransform dot = _radarUnitDots[dotIdx];
                Image img = _radarUnitImages[dotIdx];
                dotIdx++;

                if (!u.IsAlive)
                {
                    dot.gameObject.SetActive(false);
                    continue;
                }

                dot.gameObject.SetActive(true);
                dot.anchoredPosition = WorldDeltaToRadarPos(u.transform.position - playerPos);
                img.color = u.Team == TeamId.Blue ? ImperialBlue : CrimsonRed;

                float blipSize = u.Chassis != null && u.Chassis.HeightMeters >= 28f
                    ? 11f
                    : (u.Chassis != null && u.Chassis.HeightMeters <= 16f ? 7.5f : 9f);
                dot.sizeDelta = new Vector2(blipSize, blipSize);
            }

            for (int i = dotIdx; i < _radarUnitDots.Count; i++)
                _radarUnitDots[i].gameObject.SetActive(false);
        }

        private static Vector2 WorldDeltaToRadarPos(Vector3 delta)
        {
            Vector2 normalized = new Vector2(delta.x, delta.z) / RadarWorldRange;
            if (normalized.sqrMagnitude > 1f)
                normalized.Normalize();
            return normalized * RadarInnerRadius;
        }

        private void UpdatePlayerTelemetry()
        {
            MechUnitController p = _match.PlayerUnit;
            if (p == null || p.Chassis == null)
                return;

            _chassisHeaderText.text = $"❖  {p.Chassis.Callsign}  •  {p.Chassis.ClassTitle.ToUpper()}  •  {p.Chassis.HeightMeters:F0}m";

            // Discrete Segmented Aegis Shield Cells (2 / 3 / 4)
            int cellCount = Mathf.Clamp(p.Chassis.Shield.CellCount, 1, MaxShieldCells);
            EnsureShieldCellLayout(cellCount);

            float cellCap = Mathf.Max(1f, p.Chassis.Shield.CellCapacity);
            float curShield = p.ShieldState.CurrentShield;
            Color cellColor;
            if (p.ShieldState.IsCollapsed)
            {
                float flash = 0.55f + 0.45f * Mathf.Sin(Time.time * 10f);
                cellColor = new Color(CrimsonRed.r, CrimsonRed.g * flash, CrimsonRed.b * flash, 0.95f);
            }
            else if (p.IsBulwarkActive)
            {
                cellColor = BrassGold;
            }
            else
            {
                cellColor = ImperialBlue;
            }

            for (int i = 0; i < cellCount; i++)
            {
                float cellFill = p.ShieldState.IsCollapsed
                    ? 0.12f
                    : Mathf.Clamp01((curShield - (i * cellCap)) / cellCap);
                _shieldCellFills[i].fillAmount = cellFill;
                _shieldCellFills[i].color = cellColor;
            }

            _shieldValueText.text = p.ShieldState.IsCollapsed
                ? $"ESCUDO COLAPSADO ({p.ShieldState.CollapseTimerRemaining:F1}s)"
                : $"ESCUDO AEGIS  {curShield:F0}/{p.Chassis.Shield.MaxShield:F0}   [{p.ShieldState.ActiveCells}/{cellCount} CÉLULAS]";

            // Hull Armor
            float hullNorm = Mathf.Clamp01(p.CurrentHullHp / Mathf.Max(1f, p.Chassis.MaxHullHp));
            _hullFill.fillAmount = hullNorm;
            _hullFill.color = hullNorm < 0.30f ? CrimsonRed : (hullNorm < 0.55f ? EmberOrange : HullEmerald);
            _hullValueText.text = $"CASCO  {p.CurrentHullHp:F0} / {p.Chassis.MaxHullHp:F0}";

            // Furnace Reactor Heat
            float heatNorm = p.HeatState.NormalizedHeat;
            _heatFill.fillAmount = heatNorm;
            if (p.HeatState.IsOverheated)
                _heatFill.color = CrimsonRed;
            else if (p.HeatState.IsInRedline)
                _heatFill.color = EmberOrange;
            else if (p.HeatState.IsHeatImmune)
                _heatFill.color = ImperialBlue;
            else
                _heatFill.color = Color.Lerp(BrassGold, EmberOrange, Mathf.Clamp01(heatNorm * 1.2f));

            string heatTag = p.HeatState.IsOverheated
                ? $"SUPERAQUECIDO ({p.HeatState.OverheatTimerRemaining:F1}s)"
                : (p.HeatState.IsInRedline ? "ZONA VERMELHA (+20% DANO)" : (p.HeatState.IsManualVenting ? "VENTILANDO..." : "NOMINAL"));
            _heatValueText.text = $"FORNALHA  {heatNorm * 100f:F0}%  •  {heatTag}";

            // Right header tactical status pill
            if (p.IsBulwarkActive)
            {
                _reactorStatusBadgeText.text = $"❖ BALUARTE AEGIS ({p.AbilityActiveRemaining:F1}s)";
                _reactorStatusBadgeText.color = BrassGold;
            }
            else if (p.HeatState.IsOverheated)
            {
                _reactorStatusBadgeText.text = "❖ BLOQUEIO TÉRMICO";
                _reactorStatusBadgeText.color = CrimsonRed;
            }
            else if (p.HeatState.IsInRedline)
            {
                _reactorStatusBadgeText.text = "❖ ZONA VERMELHA +20%";
                _reactorStatusBadgeText.color = EmberOrange;
            }
            else if (p.ShieldState.IsCollapsed)
            {
                _reactorStatusBadgeText.text = "❖ ESCUDO ROMPIDO";
                _reactorStatusBadgeText.color = ImperialBlue;
            }
            else
            {
                _reactorStatusBadgeText.text = "❖ SISTEMAS NOMINAIS";
                _reactorStatusBadgeText.color = BrassMuted;
            }

            // Crosshair dynamic tint feedback
            if (_reticleImage != null)
            {
                if (p.HeatState.IsOverheated) _reticleImage.color = CrimsonRed;
                else if (p.HeatState.IsInRedline) _reticleImage.color = Color.Lerp(Parchment, EmberOrange, 0.55f);
                else _reticleImage.color = Parchment;
            }

            // Thruster Fuel & Dash Ready Badge
            float fuelNorm = p.ThrusterState.NormalizedFuel;
            _fuelFill.fillAmount = fuelNorm;
            _fuelFill.color = p.LastTickBoosting || p.LastTickDashing
                ? Color.Lerp(ImperialBlue, Parchment, 0.35f)
                : new Color(0.28f, 0.64f, 0.92f, 1f);
            _fuelValueText.text = $"PROPULSOR  {fuelNorm * 100f:F0}%";

            if (p.ThrusterState.CanDash)
            {
                _dashBadgeBg.color = new Color(0.16f, 0.44f, 0.64f, 0.96f);
                _dashBadgeText.text = "DASH PRONTO";
                _dashBadgeText.color = Parchment;
            }
            else
            {
                _dashBadgeBg.color = CardIdleTint;
                _dashBadgeText.text = $"DASH {p.ThrusterState.DashCooldownRemaining:F1}s";
                _dashBadgeText.color = BrassMuted;
            }

            // Right arm charge bar below reticle
            if (_chargeBarContainer != null && _chargeFill != null)
            {
                float ch = p.RightArmChargeNormalized;
                _chargeBarContainer.SetActive(ch > 0.02f);
                _chargeFill.fillAmount = ch;
                _chargeFill.color = Color.Lerp(BrassGold, EmberOrange, ch);
            }

            // High-Contrast Center Alerts
            string alertMsg = string.Empty;
            Color alertColor = EmberOrange;
            if (!p.IsAlive)
            {
                float resp = _match.MatchState.Participants[0].RespawnTimer;
                alertMsg = $"COLOSSO DESTRUÍDO — RETORNO EM {resp:F1}s  ([1/2/3] PRÓXIMO: {_match.SelectedPlayerArchetype.ToString().ToUpper()})";
                alertColor = CrimsonRed;
            }
            else if (p.HeatState.IsOverheated)
            {
                alertMsg = "ALERTA DE FORNALHA: ARMAS TRAVADAS — USE DASH PARA COBERTURA!";
                alertColor = CrimsonRed;
            }
            else if (p.ShieldState.IsCollapsed)
            {
                alertMsg = "ESCUDO AEGIS COLAPSADO — CASCO EXPOSTO!";
                alertColor = ImperialBlue;
            }
            else if (p.HeatState.IsInRedline)
            {
                alertMsg = "ZONA VERMELHA ATIVA (+20% DANO)  •  SEGURE [R] PARA VENTILAR";
                alertColor = EmberOrange;
            }

            bool hasAlert = !string.IsNullOrEmpty(alertMsg);
            if (_warningBannerObj != null)
                _warningBannerObj.SetActive(hasAlert);
            if (hasAlert)
            {
                _statusWarningText.text = alertMsg;
                _statusWarningText.color = alertColor;
            }

            // 4 Styled Hardpoint Cooldown Cards
            UpdateHardpointCards(p);
        }

        private void UpdateHardpointCards(MechUnitController p)
        {
            bool locked = p.HeatState.IsOverheated;

            // [LMB] Left Arm
            float leftTotal = Mathf.Max(0.05f, p.Chassis.LeftArm.FireInterval);
            float leftReady = locked ? 0f : 1f - Mathf.Clamp01(p.LeftArmCooldownRemaining / leftTotal);
            ApplyHardpointCard(0, p.Chassis.LeftArm.DisplayName,
                locked ? "TRAVADO" : "PRONTO",
                leftReady,
                locked ? CrimsonRed : BrassGold,
                locked ? new Color(0.28f, 0.10f, 0.10f, 0.94f) : CardIdleTint);

            // [RMB] Right Arm
            float rightTotal = Mathf.Max(0.1f, p.Chassis.RightArm.Cooldown > 0.01f ? p.Chassis.RightArm.Cooldown : p.Chassis.RightArm.FireInterval);
            float rightCharge = p.RightArmChargeNormalized;
            if (locked)
            {
                ApplyHardpointCard(1, p.Chassis.RightArm.DisplayName, "TRAVADO", 0f, CrimsonRed, new Color(0.28f, 0.10f, 0.10f, 0.94f));
            }
            else if (rightCharge > 0.02f)
            {
                ApplyHardpointCard(1, p.Chassis.RightArm.DisplayName, $"CARGA {rightCharge * 100f:F0}%", rightCharge, EmberOrange, new Color(0.34f, 0.18f, 0.08f, 0.96f));
            }
            else if (p.RightArmCooldownRemaining > 0.05f)
            {
                float norm = 1f - Mathf.Clamp01(p.RightArmCooldownRemaining / rightTotal);
                ApplyHardpointCard(1, p.Chassis.RightArm.DisplayName, $"{p.RightArmCooldownRemaining:F1}s", norm, BrassMuted, CardIdleTint);
            }
            else
            {
                ApplyHardpointCard(1, p.Chassis.RightArm.DisplayName, "PRONTO", 1f, BrassGold, CardIdleTint);
            }

            // [Q] Carapace Salvo
            float qTotal = Mathf.Max(0.1f, p.Chassis.Carapace.Cooldown);
            if (locked)
            {
                ApplyHardpointCard(2, p.Chassis.Carapace.DisplayName, "TRAVADO", 0f, CrimsonRed, new Color(0.28f, 0.10f, 0.10f, 0.94f));
            }
            else if (p.CarapaceCooldownRemaining > 0.05f)
            {
                float norm = 1f - Mathf.Clamp01(p.CarapaceCooldownRemaining / qTotal);
                ApplyHardpointCard(2, p.Chassis.Carapace.DisplayName, $"{p.CarapaceCooldownRemaining:F1}s", norm, BrassMuted, CardIdleTint);
            }
            else
            {
                ApplyHardpointCard(2, p.Chassis.Carapace.DisplayName, "PRONTO", 1f, ImperialBlue, new Color(0.14f, 0.24f, 0.34f, 0.95f));
            }

            // [E] Signature Ability
            float eTotal = Mathf.Max(0.1f, p.Chassis.Ability.Cooldown);
            float eDur = Mathf.Max(0.1f, p.Chassis.Ability.Duration);
            if (p.AbilityActiveRemaining > 0.05f)
            {
                float activeNorm = Mathf.Clamp01(p.AbilityActiveRemaining / eDur);
                ApplyHardpointCard(3, p.Chassis.Ability.DisplayName, $"ATIVO {p.AbilityActiveRemaining:F1}s", activeNorm, EmberOrange, new Color(0.38f, 0.26f, 0.10f, 0.98f));
            }
            else if (p.AbilityCooldownRemaining > 0.05f)
            {
                float norm = 1f - Mathf.Clamp01(p.AbilityCooldownRemaining / eTotal);
                ApplyHardpointCard(3, p.Chassis.Ability.DisplayName, $"{p.AbilityCooldownRemaining:F1}s", norm, BrassMuted, CardIdleTint);
            }
            else
            {
                ApplyHardpointCard(3, p.Chassis.Ability.DisplayName, "PRONTO", 1f, BrassGold, new Color(0.24f, 0.21f, 0.12f, 0.96f));
            }
        }

        private void ApplyHardpointCard(int index, string weaponName, string statusLabel, float fillAmount, Color accentColor, Color bgTint)
        {
            HardpointCardUi card = _hardpointCards[index];
            card.NameText.text = weaponName;
            card.StatusText.text = statusLabel;
            card.StatusText.color = accentColor;
            card.CooldownFill.fillAmount = Mathf.Clamp01(fillAmount);
            card.CooldownFill.color = accentColor;
            card.Background.color = bgTint;
        }

        private void EnsureShieldCellLayout(int cellCount)
        {
            if (_configuredShieldCellCount == cellCount)
                return;

            _configuredShieldCellCount = cellCount;
            float totalGaps = ShieldCellGap * (cellCount - 1);
            float cellWidth = (ShieldRowWidth - totalGaps) / cellCount;
            float startX = -ShieldRowWidth * 0.5f + cellWidth * 0.5f;

            for (int i = 0; i < MaxShieldCells; i++)
            {
                bool active = i < cellCount;
                _shieldCellFrames[i].gameObject.SetActive(active);
                if (active)
                {
                    _shieldCellFrames[i].anchoredPosition = new Vector2(startX + i * (cellWidth + ShieldCellGap), 0f);
                    _shieldCellFrames[i].sizeDelta = new Vector2(cellWidth, 24f);
                }
            }
        }

        private void UpdateKillFeedAndScoreboard()
        {
            IReadOnlyList<KillFeedEntry> feed = _match.MatchState.KillFeed;
            _sb.Clear();
            int start = Mathf.Max(0, feed.Count - 5);
            for (int i = start; i < feed.Count; i++)
            {
                KillFeedEntry e = feed[i];
                string killerHex = e.KillerTeam == TeamId.Blue ? "#4AB8FF" : "#F24C44";
                string victimHex = e.VictimTeam == TeamId.Blue ? "#4AB8FF" : "#F24C44";
                _sb.Append("<color=").Append(killerHex).Append("><b>").Append(e.KillerName).Append("</b></color>")
                   .Append("  <color=#D6B057>[").Append(e.WeaponName).Append("]</color>  ")
                   .Append("<color=").Append(victimHex).Append('>').Append(e.VictimName).AppendLine("</color>");
            }
            _killFeedText.text = _sb.ToString();

            bool showBoard = _match.PlayerInput != null && _match.PlayerInput.IsScoreboardHeld() && !_match.IsPausedOrMenu;
            _scoreboardPanel.SetActive(showBoard);
            if (showBoard)
            {
                _sb.Clear();
                for (int i = 0; i < 7; i++)
                    AppendParticipantLine(_match.MatchState.Participants[i]);
                _scoreboardBlueText.text = _sb.ToString();

                _sb.Clear();
                for (int i = 7; i < 14; i++)
                    AppendParticipantLine(_match.MatchState.Participants[i]);
                _scoreboardRedText.text = _sb.ToString();
            }
        }

        private void AppendParticipantLine(MatchParticipant p)
        {
            string status = p.IsAlive ? "<color=#5CE07A>ATIVO</color>" : $"<color=#FF7840>RESP {p.RespawnTimer:F0}s</color>";
            string nameTag = p.IsPlayer ? $"<color=#F0C860><b>▶ {p.Callsign}</b></color>" : p.Callsign;
            _sb.Append(nameTag)
               .Append("  <color=#A89F8B>[")
               .Append(p.Archetype.ToString().ToUpper())
               .Append("]</color>\n    K: <b>")
               .Append(p.Kills)
               .Append("</b>   D: ")
               .Append(p.Deaths)
               .Append("   •   ")
               .Append(status)
               .AppendLine("\n");
        }

        private void UpdateFloatingUnitMarkers()
        {
            Camera cam = _match.CameraRig != null ? _match.CameraRig.ControlledCamera : Camera.main;
            if (cam == null) return;

            IReadOnlyList<MechUnitController> units = _match.AllUnits;
            while (_markers.Count < units.Count)
                _markers.Add(CreateUnitMarker());

            for (int i = 0; i < units.Count; i++)
            {
                MechUnitController u = units[i];
                UnitMarker m = _markers[i];

                if (u == null || !u.IsAlive || u.IsPlayer || _match.IsPausedOrMenu)
                {
                    m.Root.gameObject.SetActive(false);
                    continue;
                }

                Vector3 worldPos = u.Rig != null && u.Rig.WorldBarAnchor != null
                    ? u.Rig.WorldBarAnchor.position
                    : u.transform.position + Vector3.up * (u.Chassis.HeightMeters * 1.15f);

                Vector3 screenPos = cam.WorldToScreenPoint(worldPos);
                bool inFront = screenPos.z > 2f && screenPos.z < 240f &&
                               screenPos.x > -40f && screenPos.x < Screen.width + 40f &&
                               screenPos.y > -40f && screenPos.y < Screen.height + 40f;

                if (!inFront)
                {
                    m.Root.gameObject.SetActive(false);
                    continue;
                }

                m.Root.gameObject.SetActive(true);
                m.Root.position = new Vector3(screenPos.x, screenPos.y, 0f);
                m.Label.text = $"{u.Callsign} [{u.Chassis.Callsign}]";
                m.Label.color = u.Team == TeamId.Blue ? new Color(0.55f, 0.86f, 1f) : new Color(1f, 0.56f, 0.48f);
                m.ShieldBar.fillAmount = u.ShieldState.NormalizedShield;
                m.HullBar.fillAmount = Mathf.Clamp01(u.CurrentHullHp / Mathf.Max(1f, u.Chassis.MaxHullHp));
                m.HullBar.color = u.Team == TeamId.Blue ? ImperialBlue : CrimsonRed;
            }
        }

        private void RefreshModalState()
        {
            if (!_isBuilt || _match == null || _match.MatchState == null)
                return;

            bool isPreMatch = _match.IsInPreMatchSelection;
            bool isMatchOver = _match.MatchState.IsMatchOver;
            bool isPaused = !isPreMatch && !isMatchOver && _match.IsPaused;

            // Engage 3D Hangar Showcase Camera ONLY during Pre-Match selection
            if (_match.CameraRig != null)
                _match.CameraRig.SetMenuShowcaseMode(isPreMatch);

            // Cleanly hide in-game combat HUD during Pre-Match showcase
            if (_combatHudRoot != null)
                _combatHudRoot.SetActive(!isPreMatch);

            if (_preMatchRoot != null)
                _preMatchRoot.SetActive(isPreMatch);

            if (_centerModalRoot != null)
                _centerModalRoot.SetActive(isPaused || isMatchOver);

            if (isPreMatch)
            {
                RefreshPreMatchHangarPanel();
            }
            else if (isMatchOver || isPaused)
            {
                RefreshCenterModal(isMatchOver);
            }
        }

        private void RefreshPreMatchHangarPanel()
        {
            MechChassisDefinition sel = MechCatalog.Get(_match.SelectedPlayerArchetype);

            for (int i = 0; i < 3; i++)
            {
                bool selected = (int)_match.SelectedPlayerArchetype == i;
                _preMatchCardBgs[i].color = selected ? CardSelectedTint : CardIdleTint;
                _preMatchCardGems[i].color = selected ? BrassGold : new Color(0.32f, 0.30f, 0.26f, 0.85f);
                _preMatchCardTitles[i].color = selected ? BrassGold : Parchment;
            }

            _dossierTitleText.text = $"❖  {sel.Callsign} — {sel.ClassTitle.ToUpper()} ({sel.HeightMeters:F0}m)";
            _dossierRoleText.text = sel.RoleSummary;

            // Live Stat Comparison Bars
            float hullNorm = Mathf.Clamp01(sel.MaxHullHp / 1600f);
            _statHullFill.fillAmount = hullNorm;
            _statHullVal.text = $"{sel.MaxHullHp:F0} HP";

            float shieldNorm = Mathf.Clamp01(sel.Shield.MaxShield / 850f);
            _statShieldFill.fillAmount = shieldNorm;
            _statShieldVal.text = $"{sel.Shield.MaxShield:F0}  ({sel.Shield.CellCount} CÉL)";

            float mobilityNorm = Mathf.Clamp01(sel.Thruster.BoostSpeed / 33f);
            _statMobilityFill.fillAmount = mobilityNorm;
            _statMobilityVal.text = $"{sel.Thruster.WalkSpeed:F0} / {sel.Thruster.BoostSpeed:F0} m/s";

            float firepowerNorm = ComputeFirepowerNormalized(sel);
            _statFirepowerFill.fillAmount = firepowerNorm;
            _statFirepowerVal.text = $"{firepowerNorm * 100f:F0}%";

            _dossierLoadoutLines[0].text = $"<color=#D6B057><b>[LMB]</b></color>  {sel.LeftArm.DisplayName}  <color=#999282>({sel.LeftArm.Damage:F0} dmg)</color>";
            _dossierLoadoutLines[1].text = $"<color=#D6B057><b>[RMB]</b></color>  {sel.RightArm.DisplayName}  <color=#999282>({sel.RightArm.Damage:F0} dmg)</color>";
            _dossierLoadoutLines[2].text = $"<color=#D6B057><b>[Q]</b></color>    {sel.Carapace.DisplayName}  <color=#999282>({sel.Carapace.BurstCount}×{sel.Carapace.Damage:F0})</color>";
            _dossierLoadoutLines[3].text = $"<color=#D6B057><b>[E]</b></color>    {sel.Ability.DisplayName}  <color=#999282>({sel.Ability.Duration:F0}s)</color>";

            if (_showcaseNameplateTitle != null)
                _showcaseNameplateTitle.text = $"❖  {sel.Callsign}  •  {sel.HeightMeters:F0}m  ❖";
            if (_showcaseNameplateSub != null)
                _showcaseNameplateSub.text = $"{sel.ClassTitle.ToUpper()}   •   UNIDADE DO COMANDANTE";
        }

        private static float ComputeFirepowerNormalized(MechChassisDefinition def)
        {
            float leftDps = def.LeftArm.Damage / Mathf.Max(0.05f, def.LeftArm.FireInterval);
            float rightBurst = def.RightArm.Damage / Mathf.Max(0.5f, def.RightArm.FireInterval);
            float salvoBurst = (def.Carapace.Damage * def.Carapace.BurstCount) / Mathf.Max(1f, def.Carapace.Cooldown);
            float score = leftDps * 0.55f + rightBurst * 1.15f + salvoBurst * 1.6f;
            return Mathf.Clamp01(score / 345f);
        }

        private void RefreshCenterModal(bool isMatchOver)
        {
            MatchState7v7 ms = _match.MatchState;
            MatchParticipant playerStats = ms.Participants.Count > 0 ? ms.Participants[0] : null;

            if (isMatchOver)
            {
                if (ms.Winner == BeaconOwner.Blue)
                {
                    _centerModalTitle.text = "❖  VITÓRIA DO ESQUADRÃO AZUL  ❖";
                    _centerModalTitle.color = ImperialBlue;
                }
                else if (ms.Winner == BeaconOwner.Red)
                {
                    _centerModalTitle.text = "❖  DERROTA — VITÓRIA VERMELHA  ❖";
                    _centerModalTitle.color = CrimsonRed;
                }
                else
                {
                    _centerModalTitle.text = "❖  EMPATE TÉCNICO  ❖";
                    _centerModalTitle.color = BrassGold;
                }

                _centerModalSubtitle.text = "ENCERRAMENTO DO PROTOCOLO 7v7 • FORJA BASÍLICA";

                string playerKd = playerStats != null
                    ? $"COMANDANTE:  {playerStats.Kills} ABATES  •  {playerStats.Deaths} PERDAS  ({playerStats.Archetype.ToString().ToUpper()})"
                    : string.Empty;

                _centerModalSummary.text =
                    $"<color=#4AB8FF><b>ESQUADRÃO AZUL:  {ms.BlueScore:F0} PTS  ({ms.BlueKills} ABATES)</b></color>\n" +
                    $"<color=#F24C44><b>ESQUADRÃO VERMELHO:  {ms.RedScore:F0} PTS  ({ms.RedKills} ABATES)</b></color>\n\n" +
                    $"<color=#D6B057>{playerKd}</color>";

                _pauseChassisRow.SetActive(false);
                _centerPrimaryBtnBg.color = CtaEmeraldTint;
                _centerPrimaryBtnText.text = "JOGAR NOVAMENTE [ENTER]";
                _centerRestartBtnObj.SetActive(false);
            }
            else
            {
                _centerModalTitle.text = "❖  COMBATE PAUSADO  ❖";
                _centerModalTitle.color = BrassGold;
                _centerModalSubtitle.text = "IRON RELIQUARY 7v7  •  FORJA BASÍLICA";

                MechChassisDefinition sel = MechCatalog.Get(_match.SelectedPlayerArchetype);
                _centerModalSummary.text =
                    $"PLACAR ATUAL:  <color=#4AB8FF><b>AZUL {ms.BlueScore:F0}</b></color>  ×  <color=#F24C44><b>VERMELHO {ms.RedScore:F0}</b></color>\n" +
                    $"PRÓXIMO COLOSSO SELECIONADO:  <color=#D6B057><b>{sel.Callsign} ({sel.HeightMeters:F0}m)</b></color>\n" +
                    "Troque abaixo ou com as teclas [1] [2] [3] para o próximo retorno.";

                _pauseChassisRow.SetActive(true);
                for (int i = 0; i < 3; i++)
                {
                    bool selected = (int)_match.SelectedPlayerArchetype == i;
                    _pauseChassisBgs[i].color = selected ? CardSelectedTint : CardIdleTint;
                }

                _centerPrimaryBtnBg.color = CtaEmeraldTint;
                _centerPrimaryBtnText.text = "CONTINUAR COMBATE [ENTER]";
                _centerRestartBtnObj.SetActive(true);
            }
        }

        private void OnPrimaryModalButtonClicked()
        {
            if (_match.MatchState.IsMatchOver)
                _match.RestartMatch();
            else if (_match.IsPaused)
                _match.ResumeMatch();
            else
                _match.DeployPlayerFromSelection();
        }

        private void BuildCanvasHierarchy()
        {
            GameObject canvasGo = new GameObject("HUD_Canvas");
            canvasGo.transform.SetParent(transform, false);
            _canvas = canvasGo.AddComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _canvas.sortingOrder = 50;

            CanvasScaler scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            canvasGo.AddComponent<GraphicRaycaster>();

            RectTransform root = canvasGo.GetComponent<RectTransform>();

            BuildCombatHud(root);
            BuildPreMatchHangarPanel(root);
            BuildCenterPauseVictoryModal(root);
        }

        private void BuildCombatHud(RectTransform canvasRoot)
        {
            RectTransform combatRoot = CreateStretchContainer(canvasRoot, "CombatHudRoot");
            _combatHudRoot = combatRoot.gameObject;

            BuildTopScoreCrest(combatRoot);
            BuildTacticalMinimap(combatRoot);
            BuildCrosshairAndAlerts(combatRoot);
            BuildBottomCockpitDock(combatRoot);
            BuildKillFeed(combatRoot);
            BuildTabScoreboard(combatRoot);
        }

        private void BuildTopScoreCrest(RectTransform parent)
        {
            RectTransform crest = CreateGothicPanel(parent, "TopScoreCrest",
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -46f), new Vector2(840f, 78f), PanelTint);

            // Blue side (Left)
            _blueScoreText = CreateText(crest, "BlueScore", "AZUL  0 / 450", 17, TextAnchor.MiddleLeft, ImperialBlue, new Vector2(-248f, 17f), new Vector2(280f, 24f), true, true);
            _blueKillsText = CreateText(crest, "BlueKills", "0 ABATES", 12, TextAnchor.MiddleRight, Parchment, new Vector2(-150f, 17f), new Vector2(110f, 20f), false, true);
            _blueScoreFill = CreateMeterBar(crest, "BlueScoreBar", new Vector2(-244f, -10f), new Vector2(286f, 14f), ImperialBlue, Image.OriginHorizontal.Left);

            // Red side (Right)
            _redScoreText = CreateText(crest, "RedScore", "0 / 450  VERMELHO", 17, TextAnchor.MiddleRight, CrimsonRed, new Vector2(248f, 17f), new Vector2(280f, 24f), true, true);
            _redKillsText = CreateText(crest, "RedKills", "0 ABATES", 12, TextAnchor.MiddleLeft, Parchment, new Vector2(150f, 17f), new Vector2(110f, 20f), false, true);
            _redScoreFill = CreateMeterBar(crest, "RedScoreBar", new Vector2(244f, -10f), new Vector2(286f, 14f), CrimsonRed, Image.OriginHorizontal.Right);

            // Center Timer & Alive Count
            RectTransform timerBox = CreateSlicedImage(crest, "TimerCrest", GothicUiSkin.GetMeterFrameSprite(),
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 12f), new Vector2(130f, 36f), Color.white);
            _timerText = CreateText(timerBox, "Timer", "06:00", 23, TextAnchor.MiddleCenter, Parchment, Vector2.zero, new Vector2(124f, 32f), true, true);
            _aliveText = CreateText(crest, "AliveCount", "7v7  •  7/7  ×  7/7", 12, TextAnchor.MiddleCenter, BrassGold, new Vector2(0f, -19f), new Vector2(180f, 20f), true, true);

            // 3 Glowing Diamond Reactor Beacon Badges (ALPHA, BRAVO, CHARLIE)
            float[] bx = { -134f, 0f, 134f };
            string[] defaultNames = { "ALPHA 0%", "BRAVO 0%", "CHARLIE 0%" };
            for (int i = 0; i < 3; i++)
            {
                RectTransform badge = CreateSlicedImage(parent, $"BeaconBadge_{i}", GothicUiSkin.GetGothicButtonSprite(),
                    new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(bx[i], -108f), new Vector2(124f, 32f), ObsidianBg);
                _beaconBadgeBgs[i] = badge.GetComponent<Image>();

                Image diamond = CreateSimpleSprite(badge, "Diamond", GothicUiSkin.GetDiamondSprite(), new Vector2(-42f, 0f), new Vector2(20f, 20f), BrassMuted);
                _beaconDiamonds[i] = diamond;

                _beaconLabels[i] = CreateText(badge, "Lbl", defaultNames[i], 12, TextAnchor.MiddleLeft, Parchment, new Vector2(12f, 0f), new Vector2(88f, 24f), true, true);
            }
        }

        private void BuildTacticalMinimap(RectTransform parent)
        {
            // Outer gothic tactical housing anchored top-left
            RectTransform housing = CreateGothicPanel(parent, "TacticalRadarHousing",
                new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(118f, -124f), new Vector2(202f, 222f), PanelTint);

            // 176x176 Circular Radar Scope
            RectTransform scopeRect = CreateSimpleSprite(housing, "RadarScope", GothicUiSkin.GetRadarBackdropSprite(),
                new Vector2(0f, 10f), new Vector2(176f, 176f), Color.white).rectTransform;

            // North compass indicator
            CreateText(scopeRect, "NorthMark", "N", 11, TextAnchor.MiddleCenter, BrassGold, new Vector2(0f, 77f), new Vector2(20f, 16f), true, true);

            // 3 Beacon Diamonds on radar
            string[] shortLabels = { "A", "B", "C" };
            for (int i = 0; i < 3; i++)
            {
                Image bImg = CreateSimpleSprite(scopeRect, $"RadarBeacon_{i}", GothicUiSkin.GetDiamondSprite(), Vector2.zero, new Vector2(15f, 15f), BrassGold);
                _radarBeaconDots[i] = bImg.rectTransform;
                _radarBeaconImages[i] = bImg;
                CreateText(bImg.rectTransform, "Tag", shortLabels[i], 9, TextAnchor.MiddleCenter, OutlineDark, Vector2.zero, new Vector2(14f, 14f), true, false);
            }

            // 13 Other Unit Blips (6 Blue Allies + 7 Red Enemies)
            _radarUnitDots.Clear();
            _radarUnitImages.Clear();
            for (int i = 0; i < MatchState7v7.TotalParticipants - 1; i++)
            {
                Image dot = CreateSimpleSprite(scopeRect, $"RadarUnit_{i}", GothicUiSkin.GetCircleSprite(), Vector2.zero, new Vector2(9f, 9f), ImperialBlue);
                dot.gameObject.SetActive(false);
                _radarUnitDots.Add(dot.rectTransform);
                _radarUnitImages.Add(dot);
            }

            // Central Gold Player Directional Arrow (rotated to camera yaw)
            Image playerArrow = CreateSimpleSprite(scopeRect, "PlayerArrow", GothicUiSkin.GetArrowSprite(), Vector2.zero, new Vector2(18f, 18f), BrassGold);
            _radarPlayerArrow = playerArrow.rectTransform;

            // Bottom Radar Caption
            CreateText(housing, "RadarCaption", "❖ RADAR TÁTICO 7v7 ❖", 11, TextAnchor.MiddleCenter, BrassGold, new Vector2(0f, -92f), new Vector2(186f, 18f), true, true);
        }

        private void BuildCrosshairAndAlerts(RectTransform parent)
        {
            // Precision Gothic Reticle
            _reticleImage = CreateSimpleSprite(parent, "GothicReticle", GothicUiSkin.GetReticleSprite(), Vector2.zero, new Vector2(58f, 58f), Parchment);

            // Right-arm charge bar below crosshair
            RectTransform chargeFrame = CreateSlicedImage(parent, "ChargeBarFrame", GothicUiSkin.GetMeterFrameSprite(),
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -44f), new Vector2(104f, 10f), Color.white);
            _chargeBarContainer = chargeFrame.gameObject;
            _chargeFill = CreateFillImage(chargeFrame, EmberOrange, Image.OriginHorizontal.Left, 2f);
            _chargeBarContainer.SetActive(false);

            // Crisp Diamond Hitmarker Flash + Popup
            RectTransform hmRoot = CreateEmptyRect(parent, "HitMarkerRoot", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(64f, 64f));
            _hitMarkerRoot = hmRoot;
            _hitMarkerImage = CreateSimpleSprite(hmRoot, "HitDiamond", GothicUiSkin.GetDiamondSprite(), Vector2.zero, new Vector2(26f, 26f), Parchment);
            _hitPopupText = CreateText(hmRoot, "HitPopup", "", 17, TextAnchor.MiddleCenter, BrassGold, new Vector2(0f, 44f), new Vector2(420f, 28f), true, true);
            _hitMarkerRoot.gameObject.SetActive(false);

            // Center Status Alert Banner (Overheat / Shield Collapse / Redline / Respawn)
            RectTransform warnRibbon = CreateSlicedImage(parent, "WarningBanner", GothicUiSkin.GetGothicButtonSprite(),
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -118f), new Vector2(780f, 38f), ObsidianBg);
            _warningBannerObj = warnRibbon.gameObject;
            _statusWarningText = CreateText(warnRibbon, "StatusWarning", "", 17, TextAnchor.MiddleCenter, EmberOrange, Vector2.zero, new Vector2(750f, 30f), true, true);
            _warningBannerObj.SetActive(false);
        }

        private void BuildBottomCockpitDock(RectTransform parent)
        {
            RectTransform dock = CreateGothicPanel(parent, "BottomTelemetryDock",
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 104f), new Vector2(1180f, 192f), PanelTint);

            // Header Strip
            _chassisHeaderText = CreateText(dock, "ChassisHeader", "❖  PALADIN  •  CLASSE GUARDIÃO  •  22m", 16, TextAnchor.MiddleLeft, BrassGold, new Vector2(-280f, 72f), new Vector2(560f, 24f), true, true);
            _reactorStatusBadgeText = CreateText(dock, "StatusBadge", "❖ SISTEMAS NOMINAIS", 13, TextAnchor.MiddleRight, BrassMuted, new Vector2(360f, 72f), new Vector2(380f, 22f), true, true);

            // Left Column: Discrete Segmented Aegis Shield Cells + Hull Armor Bar
            RectTransform shieldRow = CreateEmptyRect(dock, "AegisShieldCellsRow", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-290f, 38f), new Vector2(ShieldRowWidth, 24f));
            for (int i = 0; i < MaxShieldCells; i++)
            {
                RectTransform cellFrame = CreateSlicedImage(shieldRow, $"ShieldCell_{i}", GothicUiSkin.GetMeterFrameSprite(),
                    new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(120f, 24f), Color.white);
                _shieldCellFrames[i] = cellFrame;
                _shieldCellFills[i] = CreateFillImage(cellFrame, ImperialBlue, Image.OriginHorizontal.Left, 3f);
            }
            _shieldValueText = CreateText(shieldRow, "ShieldText", "ESCUDO AEGIS", 12, TextAnchor.MiddleCenter, Parchment, Vector2.zero, new Vector2(ShieldRowWidth, 22f), true, true);
            _shieldValueText.transform.SetAsLastSibling();

            _hullFill = CreateLabeledMeter(dock, "HullMeter", new Vector2(-290f, 6f), new Vector2(ShieldRowWidth, 24f), HullEmerald, out _hullValueText);

            // Right Column: Furnace Reactor Heat (with 75% Redline Notch!) + Thruster Fuel & Dash Ready Badge
            _heatFill = CreateLabeledMeter(dock, "HeatMeter", new Vector2(290f, 38f), new Vector2(ShieldRowWidth, 24f), EmberOrange, out _heatValueText);
            RectTransform heatParent = _heatFill.transform.parent as RectTransform;
            RectTransform redlineTick = CreateSolidRect(heatParent, "RedlineNotch", new Vector2(0.75f, 0.5f), new Vector2(0.75f, 0.5f), Vector2.zero, new Vector2(3f, 28f), CrimsonRed);
            CreateSimpleSprite(redlineTick, "RedlinePip", GothicUiSkin.GetDiamondSprite(), new Vector2(0f, 13f), new Vector2(9f, 9f), BrassGold);
            _heatValueText.transform.SetAsLastSibling();

            _fuelFill = CreateLabeledMeter(dock, "FuelMeter", new Vector2(220f, 6f), new Vector2(384f, 24f), ImperialBlue, out _fuelValueText);
            RectTransform dashBadge = CreateSlicedImage(dock, "DashBadge", GothicUiSkin.GetGothicButtonSprite(),
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(486f, 6f), new Vector2(132f, 24f), CardIdleTint);
            _dashBadgeBg = dashBadge.GetComponent<Image>();
            _dashBadgeText = CreateText(dashBadge, "DashText", "DASH PRONTO", 11, TextAnchor.MiddleCenter, Parchment, Vector2.zero, new Vector2(124f, 20f), true, true);

            // 4 Styled Hardpoint Cooldown Cards ([LMB], [RMB], [Q], [E])
            string[] keys = { "LMB", "RMB", "Q", "E" };
            float cardW = 270f;
            float cardGap = 14f;
            float startX = -((cardW * 4f + cardGap * 3f) * 0.5f) + cardW * 0.5f;

            for (int i = 0; i < 4; i++)
            {
                RectTransform cardRect = CreateSlicedImage(dock, $"HardpointCard_{keys[i]}", GothicUiSkin.GetGothicButtonSprite(),
                    new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                    new Vector2(startX + i * (cardW + cardGap), -38f), new Vector2(cardW, 50f), CardIdleTint);

                RectTransform keyBox = CreateSlicedImage(cardRect, "KeyCap", GothicUiSkin.GetMeterFrameSprite(),
                    new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-105f, 3f), new Vector2(44f, 28f), Color.white);
                Text keyTxt = CreateText(keyBox, "KeyTxt", keys[i], 11, TextAnchor.MiddleCenter, BrassGold, Vector2.zero, new Vector2(40f, 22f), true, true);

                Text nameTxt = CreateText(cardRect, "WeaponName", "ARMA", 12, TextAnchor.MiddleLeft, Parchment, new Vector2(24f, 11f), new Vector2(204f, 18f), true, true);
                Text statusTxt = CreateText(cardRect, "Status", "PRONTO", 11, TextAnchor.MiddleLeft, BrassGold, new Vector2(24f, -4f), new Vector2(204f, 16f), true, true);

                RectTransform cdTrack = CreateSolidRect(cardRect, "CdTrack", new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 8f), new Vector2(cardW - 22f, 5f), new Color(0.03f, 0.04f, 0.05f, 0.92f));
                Image cdFill = CreateFillImage(cdTrack, BrassGold, Image.OriginHorizontal.Left, 0f);

                _hardpointCards[i] = new HardpointCardUi
                {
                    Background = cardRect.GetComponent<Image>(),
                    KeyText = keyTxt,
                    NameText = nameTxt,
                    StatusText = statusTxt,
                    CooldownFill = cdFill
                };
            }

            // Controls Hint Footer
            CreateText(dock, "ControlsHint",
                "WASD Mover   •   SHIFT+W Boost   •   SHIFT+A/D ou 2x A/D Dash   •   SPACE Jump-Jet   •   R Ventilar   •   TAB Placar 7v7   •   ESC Pausa",
                12, TextAnchor.MiddleCenter, BrassMuted, new Vector2(0f, -78f), new Vector2(1120f, 20f), false, true);
        }

        private void BuildKillFeed(RectTransform parent)
        {
            RectTransform feedPanel = CreateGothicPanel(parent, "KillFeedPanel",
                new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(-224f, -110f), new Vector2(420f, 152f), PanelSubtleTint);

            CreateText(feedPanel, "FeedTitle", "❖ REGISTRO DE ABATES", 11, TextAnchor.MiddleRight, BrassGold, new Vector2(-12f, 56f), new Vector2(380f, 18f), true, true);
            _killFeedText = CreateText(feedPanel, "KillFeedText", "", 13, TextAnchor.UpperRight, Parchment, new Vector2(-12f, -12f), new Vector2(388f, 114f), false, true);
            _killFeedText.supportRichText = true;
        }

        private void BuildTabScoreboard(RectTransform parent)
        {
            RectTransform sbPanel = CreateGothicPanel(parent, "Scoreboard7v7",
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(860f, 540f), PanelTint);
            _scoreboardPanel = sbPanel.gameObject;

            CreateText(sbPanel, "SbTitle", "❖  RELATÓRIO TÁTICO 7v7  •  FORJA BASÍLICA  ❖", 22, TextAnchor.MiddleCenter, BrassGold, new Vector2(0f, 232f), new Vector2(800f, 34f), true, true);
            CreateSolidRect(sbPanel, "SbRule", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 206f), new Vector2(780f, 2f), BrassGold);

            // Blue Column
            CreateText(sbPanel, "BlueColHdr", "ESQUADRÃO AZUL (7)", 16, TextAnchor.MiddleLeft, ImperialBlue, new Vector2(-200f, 180f), new Vector2(360f, 26f), true, true);
            _scoreboardBlueText = CreateText(sbPanel, "BlueColTxt", "", 14, TextAnchor.UpperLeft, Parchment, new Vector2(-200f, -34f), new Vector2(360f, 390f), false, true);
            _scoreboardBlueText.supportRichText = true;

            // Center vertical divider
            CreateSolidRect(sbPanel, "SbMidDiv", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -20f), new Vector2(2f, 410f), new Color(0.84f, 0.69f, 0.34f, 0.4f));

            // Red Column
            CreateText(sbPanel, "RedColHdr", "ESQUADRÃO VERMELHO (7)", 16, TextAnchor.MiddleLeft, CrimsonRed, new Vector2(204f, 180f), new Vector2(360f, 26f), true, true);
            _scoreboardRedText = CreateText(sbPanel, "RedColTxt", "", 14, TextAnchor.UpperLeft, Parchment, new Vector2(204f, -34f), new Vector2(360f, 390f), false, true);
            _scoreboardRedText.supportRichText = true;

            _scoreboardPanel.SetActive(false);
        }

        private void BuildPreMatchHangarPanel(RectTransform canvasRoot)
        {
            RectTransform preRoot = CreateStretchContainer(canvasRoot, "PreMatchHangarRoot");
            _preMatchRoot = preRoot.gameObject;

            // Left-Docked Grimdark Command Panel (width 540px, leaves right 70% wide open for live 3D Colossus showcase!)
            RectTransform cmdPanel = CreateGothicPanel(preRoot, "GrimdarkCommandPanel",
                new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                new Vector2(296f, 0f), new Vector2(540f, 1020f), PanelTint);

            // Header Crest
            CreateSimpleSprite(cmdPanel, "CrestGemL", GothicUiSkin.GetDiamondSprite(), new Vector2(-196f, 456f), new Vector2(18f, 18f), BrassGold);
            CreateSimpleSprite(cmdPanel, "CrestGemR", GothicUiSkin.GetDiamondSprite(), new Vector2(196f, 456f), new Vector2(18f, 18f), BrassGold);
            CreateText(cmdPanel, "MainTitle", "IRON RELIQUARY", 34, TextAnchor.MiddleCenter, BrassGold, new Vector2(0f, 456f), new Vector2(370f, 44f), true, true);
            CreateText(cmdPanel, "Subtitle", "PROTOCOLO DE COMBATE 7v7 • FORJA BASÍLICA", 13, TextAnchor.MiddleCenter, Parchment, new Vector2(0f, 420f), new Vector2(490f, 22f), true, true);

            // Brass Rule + Center Diamond
            CreateSolidRect(cmdPanel, "TopRule", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 396f), new Vector2(476f, 2f), BrassGold);
            CreateSimpleSprite(cmdPanel, "TopRuleGem", GothicUiSkin.GetDiamondSprite(), new Vector2(0f, 396f), new Vector2(12f, 12f), BrassGold);

            CreateText(cmdPanel, "RosterLabel", "SELECIONAR COLOSSO DE COMBATE", 12, TextAnchor.MiddleLeft, BrassMuted, new Vector2(-10f, 370f), new Vector2(470f, 20f), true, true);

            // 3 Ornate Gothic Chassis Cards
            string[] cardTitles =
            {
                "[1] JACKAL • SABUJO 15m",
                "[2] PALADIN • GUARDIÃO 22m",
                "[3] CATHEDRAL • BASTIÃO 30m"
            };
            string[] cardSubs =
            {
                "Leve Flanqueador  •  Pernas Reversas  •  Pós-Combustão",
                "Médio Assalto  •  Lança Térmica  •  Expurgo de Reator",
                "Pesado Cerco  •  Lança Vulcânica  •  Baluarte Aegis"
            };
            string[] heightTags = { "15m", "22m", "30m" };
            float[] cardY = { 308f, 206f, 104f };

            for (int i = 0; i < 3; i++)
            {
                MechArchetypeId arch = (MechArchetypeId)i;
                RectTransform cardRect = CreateGothicButton(cmdPanel, $"ChassisCard_{i}", new Vector2(0f, cardY[i]), new Vector2(486f, 88f), CardIdleTint, () => _match.SelectPlayerChassis(arch));
                _preMatchCardBgs[i] = cardRect.GetComponent<Image>();

                _preMatchCardGems[i] = CreateSimpleSprite(cardRect, "SelectGem", GothicUiSkin.GetDiamondSprite(), new Vector2(-216f, 0f), new Vector2(20f, 20f), BrassMuted);
                _preMatchCardTitles[i] = CreateText(cardRect, "Title", cardTitles[i], 18, TextAnchor.MiddleLeft, Parchment, new Vector2(-10f, 14f), new Vector2(360f, 26f), true, true);
                CreateText(cardRect, "Sub", cardSubs[i], 12, TextAnchor.MiddleLeft, new Color(0.84f, 0.82f, 0.76f, 0.92f), new Vector2(-10f, -15f), new Vector2(360f, 22f), false, true);

                RectTransform hPill = CreateSlicedImage(cardRect, "HeightPill", GothicUiSkin.GetMeterFrameSprite(),
                    new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(198f, 0f), new Vector2(56f, 30f), Color.white);
                CreateText(hPill, "HeightTxt", heightTags[i], 14, TextAnchor.MiddleCenter, BrassGold, Vector2.zero, new Vector2(50f, 24f), true, true);
            }

            // Inlaid Dossier Panel: Live Stat Comparison Bars + Loadout Breakdown
            RectTransform dossier = CreateGothicPanel(cmdPanel, "ColossusDossier",
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, -126f), new Vector2(486f, 344f), PanelSubtleTint);

            _dossierTitleText = CreateText(dossier, "DossierTitle", "❖ PALADIN", 15, TextAnchor.MiddleLeft, BrassGold, new Vector2(0f, 144f), new Vector2(444f, 24f), true, true);
            _dossierRoleText = CreateText(dossier, "DossierRole", "", 12, TextAnchor.UpperLeft, Parchment, new Vector2(0f, 112f), new Vector2(444f, 34f), false, true);

            // 4 Visual Stat Comparison Bars
            _statHullFill = CreateStatComparisonRow(dossier, "CASCO", 74f, HullEmerald, out _statHullVal);
            _statShieldFill = CreateStatComparisonRow(dossier, "ESCUDO AEGIS", 38f, ImperialBlue, out _statShieldVal);
            _statMobilityFill = CreateStatComparisonRow(dossier, "MOBILIDADE", 2f, BrassGold, out _statMobilityVal);
            _statFirepowerFill = CreateStatComparisonRow(dossier, "PODER DE FOGO", -34f, EmberOrange, out _statFirepowerVal);

            CreateSolidRect(dossier, "LoadoutDivider", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -58f), new Vector2(442f, 1f), BrassMuted);

            // 4 Weapon & Ability Breakdown Lines
            float[] lineY = { -78f, -102f, -126f, -150f };
            for (int i = 0; i < 4; i++)
            {
                _dossierLoadoutLines[i] = CreateText(dossier, $"Loadout_{i}", "", 13, TextAnchor.MiddleLeft, Parchment, new Vector2(0f, lineY[i]), new Vector2(444f, 22f), false, true);
                _dossierLoadoutLines[i].supportRichText = true;
            }

            // Squad Composition Strip
            CreateText(cmdPanel, "SquadLine", "ESQUADRÃO AZUL: VOCÊ + 6 IAs   ❖   VERMELHO: 7 IAs", 12, TextAnchor.MiddleCenter, BrassMuted, new Vector2(0f, -330f), new Vector2(480f, 22f), true, true);

            // Prominent Brass-Bordered CTA Deploy Button
            RectTransform ctaFrame = CreateGothicPanel(cmdPanel, "DeployCtaFrame",
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, -398f), new Vector2(492f, 84f), PanelTint);
            RectTransform ctaBtn = CreateGothicButton(ctaFrame, "DeployBtn", Vector2.zero, new Vector2(472f, 66f), CtaCrimsonTint, OnPrimaryModalButtonClicked);
            CreateText(ctaBtn, "DeployLbl", "DESDOBRAR PARA COMBATE [ENTER]", 19, TextAnchor.MiddleCenter, Parchment, Vector2.zero, new Vector2(456f, 54f), true, true);

            // Footer Hotkeys
            CreateText(cmdPanel, "MenuHotkeys", "[1] [2] [3] Selecionar Colosso   •   [ENTER] Desdobrar   •   [ESC] Pausa", 12, TextAnchor.MiddleCenter, BrassMuted, new Vector2(0f, -468f), new Vector2(486f, 20f), false, true);

            // Subtle Bottom-Right 3D Hangar Showcase Nameplate (keeps right 70% completely unobstructed)
            RectTransform nameplate = CreateGothicPanel(preRoot, "ShowcaseNameplate",
                new Vector2(1f, 0f), new Vector2(1f, 0f),
                new Vector2(-216f, 56f), new Vector2(380f, 68f), PanelSubtleTint);
            _showcaseNameplateTitle = CreateText(nameplate, "NpTitle", "❖  PALADIN  •  22m  ❖", 18, TextAnchor.MiddleCenter, BrassGold, new Vector2(0f, 11f), new Vector2(356f, 26f), true, true);
            _showcaseNameplateSub = CreateText(nameplate, "NpSub", "CLASSE GUARDIÃO • UNIDADE DO COMANDANTE", 11, TextAnchor.MiddleCenter, Parchment, new Vector2(0f, -13f), new Vector2(356f, 20f), false, true);
        }

        private Image CreateStatComparisonRow(RectTransform parent, string label, float y, Color fillCol, out Text valText)
        {
            CreateText(parent, $"Lbl_{label}", label, 11, TextAnchor.MiddleLeft, BrassMuted, new Vector2(-132f, y + 10f), new Vector2(180f, 16f), true, true);
            valText = CreateText(parent, $"Val_{label}", "", 11, TextAnchor.MiddleRight, Parchment, new Vector2(118f, y + 10f), new Vector2(204f, 16f), true, true);
            return CreateMeterBar(parent, $"Bar_{label}", new Vector2(0f, y - 5f), new Vector2(442f, 13f), fillCol, Image.OriginHorizontal.Left);
        }

        private void BuildCenterPauseVictoryModal(RectTransform canvasRoot)
        {
            RectTransform modalRoot = CreateStretchContainer(canvasRoot, "CenterModalRoot");
            _centerModalRoot = modalRoot.gameObject;

            // Subtle dark scrim only for Pause / Match Over
            Image scrim = modalRoot.gameObject.AddComponent<Image>();
            scrim.color = new Color(0.02f, 0.025f, 0.035f, 0.66f);

            RectTransform crestPanel = CreateGothicPanel(modalRoot, "GothicCrestModal",
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(800f, 520f), PanelTint);

            CreateSimpleSprite(crestPanel, "TopGem", GothicUiSkin.GetDiamondSprite(), new Vector2(0f, 224f), new Vector2(22f, 22f), BrassGold);
            _centerModalTitle = CreateText(crestPanel, "ModalTitle", "❖ COMBATE PAUSADO ❖", 30, TextAnchor.MiddleCenter, BrassGold, new Vector2(0f, 180f), new Vector2(740f, 42f), true, true);
            _centerModalSubtitle = CreateText(crestPanel, "ModalSub", "", 14, TextAnchor.MiddleCenter, Parchment, new Vector2(0f, 142f), new Vector2(740f, 24f), true, true);
            CreateSolidRect(crestPanel, "ModalRule", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 120f), new Vector2(680f, 2f), BrassGold);

            // Recessed Stats Summary Box
            RectTransform summaryBox = CreateGothicPanel(crestPanel, "SummaryBox",
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, 34f), new Vector2(690f, 134f), PanelSubtleTint);
            _centerModalSummary = CreateText(summaryBox, "SummaryText", "", 16, TextAnchor.MiddleCenter, Parchment, Vector2.zero, new Vector2(650f, 114f), false, true);
            _centerModalSummary.supportRichText = true;

            // Compact Pause Chassis Switcher Row
            RectTransform chassisRow = CreateEmptyRect(crestPanel, "PauseChassisRow", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -78f), new Vector2(690f, 64f));
            _pauseChassisRow = chassisRow.gameObject;
            string[] pauseLabels = { "[1] JACKAL • 15m", "[2] PALADIN • 22m", "[3] CATHEDRAL • 30m" };
            float[] px = { -232f, 0f, 232f };
            for (int i = 0; i < 3; i++)
            {
                MechArchetypeId arch = (MechArchetypeId)i;
                RectTransform pBtn = CreateGothicButton(chassisRow, $"PauseArch_{i}", new Vector2(px[i], 0f), new Vector2(214f, 54f), CardIdleTint, () => _match.SelectPlayerChassis(arch));
                _pauseChassisBgs[i] = pBtn.GetComponent<Image>();
                CreateText(pBtn, "Lbl", pauseLabels[i], 14, TextAnchor.MiddleCenter, Parchment, Vector2.zero, new Vector2(202f, 44f), true, true);
            }

            // Primary Action CTA
            RectTransform primaryBtn = CreateGothicButton(crestPanel, "CenterPrimaryBtn", new Vector2(0f, -166f), new Vector2(410f, 62f), CtaEmeraldTint, OnPrimaryModalButtonClicked);
            _centerPrimaryBtnBg = primaryBtn.GetComponent<Image>();
            _centerPrimaryBtnText = CreateText(primaryBtn, "Lbl", "CONTINUAR COMBATE [ENTER]", 18, TextAnchor.MiddleCenter, Parchment, Vector2.zero, new Vector2(390f, 50f), true, true);

            // Secondary Restart Button (shown while paused)
            RectTransform restartBtn = CreateGothicButton(crestPanel, "CenterRestartBtn", new Vector2(0f, -222f), new Vector2(250f, 38f), CtaCrimsonTint, () => _match.RestartMatch());
            _centerRestartBtnObj = restartBtn.gameObject;
            CreateText(restartBtn, "Lbl", "REINICIAR PARTIDA", 13, TextAnchor.MiddleCenter, Parchment, Vector2.zero, new Vector2(236f, 30f), true, true);

            _centerModalRoot.SetActive(false);
        }

        private UnitMarker CreateUnitMarker()
        {
            RectTransform markerRoot = CreateSlicedImage(_canvas.transform as RectTransform, "UnitMarker", GothicUiSkin.GetMeterFrameSprite(),
                new Vector2(0f, 0f), new Vector2(0f, 0f), Vector2.zero, new Vector2(138f, 38f), new Color(1f, 1f, 1f, 0.85f));
            markerRoot.SetAsFirstSibling();

            Text label = CreateText(markerRoot, "Name", "", 11, TextAnchor.UpperCenter, Parchment, new Vector2(0f, 8f), new Vector2(134f, 16f), true, true);

            RectTransform shieldBg = CreateSolidRect(markerRoot, "ShieldBg", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -4f), new Vector2(122f, 5f), new Color(0.06f, 0.08f, 0.11f, 0.90f));
            Image shieldBar = CreateFillImage(shieldBg, ImperialBlue, Image.OriginHorizontal.Left, 0f);

            RectTransform hullBg = CreateSolidRect(markerRoot, "HullBg", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -11f), new Vector2(122f, 6f), new Color(0.06f, 0.08f, 0.11f, 0.90f));
            Image hullBar = CreateFillImage(hullBg, CrimsonRed, Image.OriginHorizontal.Left, 0f);

            markerRoot.gameObject.SetActive(false);
            return new UnitMarker
            {
                Root = markerRoot,
                Label = label,
                ShieldBar = shieldBar,
                HullBar = hullBar
            };
        }

        private Image CreateLabeledMeter(RectTransform parent, string name, Vector2 pos, Vector2 size, Color fillCol, out Text valueText)
        {
            RectTransform frame = CreateSlicedImage(parent, name, GothicUiSkin.GetMeterFrameSprite(),
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), pos, size, Color.white);
            Image fill = CreateFillImage(frame, fillCol, Image.OriginHorizontal.Left, 3f);
            valueText = CreateText(frame, "MeterText", "", 12, TextAnchor.MiddleCenter, Parchment, Vector2.zero, size, true, true);
            return fill;
        }

        private static Image CreateMeterBar(RectTransform parent, string name, Vector2 pos, Vector2 size, Color fillCol, Image.OriginHorizontal origin)
        {
            RectTransform frame = CreateSlicedImage(parent, name, GothicUiSkin.GetMeterFrameSprite(),
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), pos, size, Color.white);
            return CreateFillImage(frame, fillCol, origin, 2f);
        }

        private static Image CreateFillImage(RectTransform parentFrame, Color color, Image.OriginHorizontal origin, float padding)
        {
            GameObject go = new GameObject("Fill");
            go.transform.SetParent(parentFrame, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(padding, padding);
            rt.offsetMax = new Vector2(-padding, -padding);

            Image img = go.AddComponent<Image>();
            img.sprite = GothicUiSkin.GetMeterFillSprite();
            img.color = color;
            img.type = Image.Type.Filled;
            img.fillMethod = Image.FillMethod.Horizontal;
            img.fillOrigin = (int)origin;
            img.fillAmount = 1f;
            img.raycastTarget = false;
            return img;
        }

        private static RectTransform CreateGothicPanel(RectTransform parent, string name, Vector2 anchorMin, Vector2 anchorMax, Vector2 pos, Vector2 size, Color tint)
        {
            return CreateSlicedImage(parent, name, GothicUiSkin.GetGothicPanelSprite(), anchorMin, anchorMax, pos, size, tint);
        }

        private static RectTransform CreateSlicedImage(RectTransform parent, string name, Sprite sprite, Vector2 anchorMin, Vector2 anchorMax, Vector2 pos, Vector2 size, Color color)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;

            Image img = go.AddComponent<Image>();
            img.sprite = sprite;
            img.type = Image.Type.Sliced;
            img.color = color;
            img.raycastTarget = false;
            return rt;
        }

        private static Image CreateSimpleSprite(RectTransform parent, string name, Sprite sprite, Vector2 pos, Vector2 size, Color color)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;

            Image img = go.AddComponent<Image>();
            img.sprite = sprite;
            img.color = color;
            img.raycastTarget = false;
            return img;
        }

        private static RectTransform CreateSolidRect(RectTransform parent, string name, Vector2 anchorMin, Vector2 anchorMax, Vector2 pos, Vector2 size, Color color)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;

            Image img = go.AddComponent<Image>();
            img.color = color;
            img.raycastTarget = false;
            return rt;
        }

        private static RectTransform CreateEmptyRect(RectTransform parent, string name, Vector2 anchorMin, Vector2 anchorMax, Vector2 pos, Vector2 size)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            return rt;
        }

        private static RectTransform CreateStretchContainer(RectTransform parent, string name)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            return rt;
        }

        private static RectTransform CreateGothicButton(RectTransform parent, string name, Vector2 pos, Vector2 size, Color tint, UnityEngine.Events.UnityAction onClick)
        {
            RectTransform rect = CreateSlicedImage(parent, name, GothicUiSkin.GetGothicButtonSprite(),
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), pos, size, tint);
            Image img = rect.GetComponent<Image>();
            img.raycastTarget = true;

            Button btn = rect.gameObject.AddComponent<Button>();
            btn.targetGraphic = img;
            ColorBlock cb = btn.colors;
            cb.normalColor = new Color(0.90f, 0.90f, 0.90f, 1f);
            cb.highlightedColor = Color.white;
            cb.pressedColor = new Color(0.74f, 0.72f, 0.68f, 1f);
            cb.selectedColor = new Color(0.96f, 0.94f, 0.88f, 1f);
            cb.fadeDuration = 0.08f;
            btn.colors = cb;
            btn.onClick.AddListener(onClick);
            return rect;
        }

        private Text CreateText(RectTransform parent, string name, string content, int fontSize, TextAnchor alignment, Color color, Vector2 pos, Vector2 size, bool bold, bool withOutline)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;

            Text t = go.AddComponent<Text>();
            t.font = _font;
            t.text = content;
            t.fontSize = fontSize;
            t.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
            t.alignment = alignment;
            t.color = color;
            t.raycastTarget = false;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;

            if (withOutline)
            {
                Outline outline = go.AddComponent<Outline>();
                outline.effectColor = OutlineDark;
                outline.effectDistance = new Vector2(1.2f, -1.2f);
            }

            return t;
        }

        private static void EnsureEventSystem()
        {
            if (FindFirstObjectByType<EventSystem>() != null)
                return;

            GameObject esGo = new GameObject("EventSystem");
            esGo.AddComponent<EventSystem>();
#if IRON_HAS_INPUT_SYSTEM && ENABLE_INPUT_SYSTEM
            esGo.AddComponent<InputSystemUIInputModule>();
#else
            esGo.AddComponent<StandaloneInputModule>();
#endif
        }
    }
}
