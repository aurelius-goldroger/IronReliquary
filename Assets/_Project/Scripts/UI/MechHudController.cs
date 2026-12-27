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
    /// Complete responsive 7v7 mech combat HUD, floating 3D-projected unit status markers,
    /// chassis selection screen (Jackal / Paladin / Cathedral), pause overlay, and victory screen.
    /// Built purely with UnityEngine.UI + LegacyRuntime.ttf so it renders cleanly on first Play
    /// without requiring manual TextMeshPro asset imports.
    /// </summary>
    public sealed class MechHudController : MonoBehaviour
    {
        private MatchManager7v7 _match;
        private Font _font;
        private Sprite _whiteSprite;
        private Canvas _canvas;

        // Top Bar (7v7 Scores, Beacons, Timer)
        private Text _blueScoreText;
        private Text _redScoreText;
        private Text _timerText;
        private Text _aliveText;
        private readonly Image[] _beaconBadges = new Image[3];
        private readonly Text[] _beaconLabels = new Text[3];

        // Center Reticle & Warnings
        private RectTransform _hitMarkerRoot;
        private Image _hitMarkerImage;
        private Text _hitPopupText;
        private Image _chargeFill;
        private Text _statusWarningText;
        private float _hitMarkerTimer;

        // Bottom Mech Telemetry
        private Text _chassisHeaderText;
        private Image _shieldFill;
        private Text _shieldValueText;
        private Image _hullFill;
        private Text _hullValueText;
        private Image _heatFill;
        private Text _heatValueText;
        private Image _fuelFill;
        private Text _fuelValueText;
        private Text _hardpointsText;
        private Text _controlsHintText;

        // Top-Right Killfeed & Tab Scoreboard
        private Text _killFeedText;
        private GameObject _scoreboardPanel;
        private Text _scoreboardText;

        // Floating Unit Markers (13 other mechs)
        private sealed class UnitMarker
        {
            public RectTransform Root;
            public Text Label;
            public Image ShieldBar;
            public Image HullBar;
        }
        private readonly List<UnitMarker> _markers = new List<UnitMarker>();

        // Modal Overlays (Deploy / Pause / Match Over)
        private GameObject _modalOverlay;
        private Text _modalTitleText;
        private Text _modalSubtitleText;
        private Text _chassisInfoText;
        private Text _primaryActionButtonText;
        private readonly Image[] _chassisButtonBgs = new Image[3];

        private readonly StringBuilder _sb = new StringBuilder(512);

        public void Initialize(MatchManager7v7 match)
        {
            _match = match;
            _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (_font == null)
                _font = Resources.GetBuiltinResource<Font>("Arial.ttf");
            Texture2D tex = Texture2D.whiteTexture;
            _whiteSprite = Sprite.Create(tex, new Rect(0f, 0f, tex.width, tex.height), new Vector2(0.5f, 0.5f));

            EnsureEventSystem();
            BuildCanvasHierarchy();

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
            if (_match == null || _match.MatchState == null)
                return;

            HandleMenuHotkeys();
            UpdateTopMatchBar();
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
            _hitMarkerTimer = fb.WasKill ? 0.45f : 0.22f;
            if (_hitMarkerImage != null)
            {
                if (fb.WasKill) _hitMarkerImage.color = new Color(1f, 0.25f, 0.20f, 1f);
                else if (fb.WasRearCrit) _hitMarkerImage.color = new Color(1f, 0.85f, 0.18f, 1f);
                else if (fb.WasShieldHit) _hitMarkerImage.color = new Color(0.28f, 0.86f, 1f, 1f);
                else _hitMarkerImage.color = Color.white;
            }

            if (_hitPopupText != null)
            {
                if (fb.WasKill) _hitPopupText.text = $"COLOSSO DESTRUÍDO! ({fb.DamageAmount:F0})";
                else if (fb.WasRearCrit) _hitPopupText.text = $"CRÍTICO NO REATOR! +{fb.DamageAmount:F0}";
                else _hitPopupText.text = $"+{fb.DamageAmount:F0}";
            }
        }

        private void UpdateHitMarkerFade()
        {
            if (_hitMarkerRoot == null) return;
            if (_hitMarkerTimer > 0f)
            {
                _hitMarkerTimer -= Time.deltaTime;
                _hitMarkerRoot.gameObject.SetActive(true);
            }
            else
            {
                _hitMarkerRoot.gameObject.SetActive(false);
            }
        }

        private void UpdateTopMatchBar()
        {
            MatchState7v7 ms = _match.MatchState;
            _blueScoreText.text = $"AZUL {ms.BlueScore:F0} / {ms.ScoreToWin:F0}  ({ms.BlueKills} ABATES)";
            _redScoreText.text = $"VERMELHO {ms.RedScore:F0} / {ms.ScoreToWin:F0}  ({ms.RedKills} ABATES)";

            float rem = ms.RemainingTimeSeconds;
            int mins = Mathf.FloorToInt(rem / 60f);
            int secs = Mathf.FloorToInt(rem % 60f);
            _timerText.text = $"{mins:00}:{secs:00}";
            _aliveText.text = $"ATIVOS 7v7:  AZUL {ms.CountAlive(TeamId.Blue)}/7  |  VERMELHO {ms.CountAlive(TeamId.Red)}/7";

            for (int i = 0; i < 3 && i < ms.Beacons.Count; i++)
            {
                ReactorBeaconState b = ms.Beacons[i];
                Color c = b.Owner == BeaconOwner.Blue
                    ? new Color(0.18f, 0.56f, 0.95f, 0.9f)
                    : (b.Owner == BeaconOwner.Red ? new Color(0.92f, 0.24f, 0.20f, 0.9f) : new Color(0.45f, 0.45f, 0.48f, 0.85f));
                _beaconBadges[i].color = c;
                _beaconLabels[i].text = $"{b.Label[0]} {(int)(Mathf.Abs(b.CaptureProgress) * 100f)}%";
            }
        }

        private void UpdatePlayerTelemetry()
        {
            MechUnitController p = _match.PlayerUnit;
            if (p == null || p.Chassis == null)
                return;

            _chassisHeaderText.text = $"{p.Chassis.Callsign}  ({p.Chassis.ClassTitle} • {p.Chassis.HeightMeters:F0}m)";

            // Aegis Shield
            float shieldNorm = p.ShieldState.NormalizedShield;
            _shieldFill.fillAmount = shieldNorm;
            _shieldFill.color = p.ShieldState.IsCollapsed
                ? new Color(0.95f, 0.22f, 0.22f)
                : (p.IsBulwarkActive ? new Color(1.0f, 0.86f, 0.28f) : new Color(0.22f, 0.80f, 1.0f));
            _shieldValueText.text = p.ShieldState.IsCollapsed
                ? $"ESCUDO COLAPSADO ({p.ShieldState.CollapseTimerRemaining:F1}s)"
                : $"ESCUDO AEGIS  {p.ShieldState.CurrentShield:F0}/{p.Chassis.Shield.MaxShield:F0}  [{p.ShieldState.ActiveCells}/{p.Chassis.Shield.CellCount} CÉLULAS]";

            // Hull Armor
            float hullNorm = p.CurrentHullHp / p.Chassis.MaxHullHp;
            _hullFill.fillAmount = hullNorm;
            _hullFill.color = hullNorm < 0.30f ? new Color(0.95f, 0.25f, 0.18f) : new Color(0.30f, 0.86f, 0.45f);
            _hullValueText.text = $"CASCO  {p.CurrentHullHp:F0} / {p.Chassis.MaxHullHp:F0}";

            // Reactor Heat
            float heatNorm = p.HeatState.NormalizedHeat;
            _heatFill.fillAmount = heatNorm;
            if (p.HeatState.IsOverheated)
                _heatFill.color = new Color(1.0f, 0.15f, 0.10f);
            else if (p.HeatState.IsInRedline)
                _heatFill.color = new Color(1.0f, 0.48f, 0.08f);
            else if (p.HeatState.IsHeatImmune)
                _heatFill.color = new Color(0.45f, 0.95f, 1.0f);
            else
                _heatFill.color = new Color(0.95f, 0.75f, 0.22f);

            string heatTag = p.HeatState.IsOverheated
                ? $"SUPERAQUECIDO ({p.HeatState.OverheatTimerRemaining:F1}s)"
                : (p.HeatState.IsInRedline ? "ZONA VERMELHA (+20% DANO!)" : (p.HeatState.IsManualVenting ? "VENTILANDO..." : "NORMAL"));
            _heatValueText.text = $"REATOR  {heatNorm * 100f:F0}%  •  {heatTag}";

            // Thruster Fuel
            float fuelNorm = p.ThrusterState.NormalizedFuel;
            _fuelFill.fillAmount = fuelNorm;
            string dashTag = p.ThrusterState.CanDash
                ? "DASH PRONTO"
                : $"DASH {p.ThrusterState.DashCooldownRemaining:F1}s";
            _fuelValueText.text = $"PROPULSOR  {fuelNorm * 100f:F0}%  •  {dashTag}";

            // Right arm charge ring
            if (_chargeFill != null)
            {
                float ch = p.RightArmChargeNormalized;
                _chargeFill.gameObject.SetActive(ch > 0.02f);
                _chargeFill.fillAmount = ch;
            }

            // Center warning banner
            if (!p.IsAlive)
            {
                float resp = _match.MatchState.Participants[0].RespawnTimer;
                _statusWarningText.text = $"COLOSSO DESTRUÍDO — RETORNO EM {resp:F1}s  (TECLAS 1/2/3 TROCAM MÁQUINA: {_match.SelectedPlayerArchetype.ToString().ToUpper()})";
                _statusWarningText.color = new Color(1f, 0.45f, 0.25f);
            }
            else if (p.HeatState.IsOverheated)
            {
                _statusWarningText.text = "ALERTA TÉRMICO: ARMAS TRAVADAS — USE DASH PARA COBERTURA!";
                _statusWarningText.color = new Color(1f, 0.25f, 0.18f);
            }
            else if (p.ShieldState.IsCollapsed)
            {
                _statusWarningText.text = "ESCUDO AEGIS COLAPSADO — CASCO EXPOSTO!";
                _statusWarningText.color = new Color(0.35f, 0.85f, 1f);
            }
            else if (p.HeatState.IsInRedline)
            {
                _statusWarningText.text = "ZONA VERMELHA ATIVA (+20% DANO) • SEGURE [R] PARA VENTILAR";
                _statusWarningText.color = new Color(1f, 0.65f, 0.15f);
            }
            else
            {
                _statusWarningText.text = string.Empty;
            }

            // Hardpoints & Signature Ability line
            string qStatus = p.CarapaceCooldownRemaining <= 0.05f ? "PRONTO" : $"{p.CarapaceCooldownRemaining:F1}s";
            string eStatus = p.AbilityActiveRemaining > 0.05f
                ? $"ATIVO {p.AbilityActiveRemaining:F1}s"
                : (p.AbilityCooldownRemaining <= 0.05f ? "PRONTO" : $"{p.AbilityCooldownRemaining:F1}s");

            _hardpointsText.text =
                $"[LMB] {p.Chassis.LeftArm.DisplayName}   |   " +
                $"[RMB] {p.Chassis.RightArm.DisplayName}   |   " +
                $"[Q] {p.Chassis.Carapace.DisplayName}: {qStatus}   |   " +
                $"[E] {p.Chassis.Ability.DisplayName}: {eStatus}";
        }

        private void UpdateKillFeedAndScoreboard()
        {
            IReadOnlyList<KillFeedEntry> feed = _match.MatchState.KillFeed;
            _sb.Clear();
            int start = Mathf.Max(0, feed.Count - 5);
            for (int i = start; i < feed.Count; i++)
            {
                KillFeedEntry e = feed[i];
                _sb.Append(e.KillerName).Append("  [").Append(e.WeaponName).Append("]  ").AppendLine(e.VictimName);
            }
            _killFeedText.text = _sb.ToString();

            bool showBoard = _match.PlayerInput != null && _match.PlayerInput.IsScoreboardHeld() && !_match.IsPausedOrMenu;
            _scoreboardPanel.SetActive(showBoard);
            if (showBoard)
            {
                _sb.Clear();
                _sb.AppendLine("=== ESQUADRÃO AZUL (7) =========================");
                for (int i = 0; i < 7; i++) AppendParticipantLine(_match.MatchState.Participants[i]);
                _sb.AppendLine();
                _sb.AppendLine("=== ESQUADRÃO VERMELHO (7) =====================");
                for (int i = 7; i < 14; i++) AppendParticipantLine(_match.MatchState.Participants[i]);
                _scoreboardText.text = _sb.ToString();
            }
        }

        private void AppendParticipantLine(MatchParticipant p)
        {
            string status = p.IsAlive ? "ATIVO" : $"RESP {p.RespawnTimer:F0}s";
            _sb.AppendFormat("{0,-15} | {1,-10} | K:{2,2}  D:{3,2} | {4}\n",
                p.Callsign, p.Archetype.ToString().ToUpper(), p.Kills, p.Deaths, status);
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
                m.Label.color = u.Team == TeamId.Blue ? new Color(0.55f, 0.85f, 1f) : new Color(1f, 0.55f, 0.45f);
                m.ShieldBar.fillAmount = u.ShieldState.NormalizedShield;
                m.HullBar.fillAmount = u.CurrentHullHp / u.Chassis.MaxHullHp;
                m.HullBar.color = u.Team == TeamId.Blue ? new Color(0.25f, 0.72f, 1f) : new Color(0.95f, 0.28f, 0.22f);
            }
        }

        private void RefreshModalState()
        {
            if (_modalOverlay == null || _match == null || _match.MatchState == null)
                return;

            bool show = _match.IsPausedOrMenu;
            _modalOverlay.SetActive(show);
            if (!show) return;

            if (_match.MatchState.IsMatchOver)
            {
                string winLabel = _match.MatchState.Winner == BeaconOwner.Blue
                    ? "VITÓRIA DO ESQUADRÃO AZUL!"
                    : (_match.MatchState.Winner == BeaconOwner.Red ? "DERROTA — VITÓRIA VERMELHA" : "EMPATE TÉCNICO");
                _modalTitleText.text = winLabel;
                _modalSubtitleText.text = $"Placar Final: AZUL {_match.MatchState.BlueScore:F0} ({_match.MatchState.BlueKills} abates)  ×  VERMELHO {_match.MatchState.RedScore:F0} ({_match.MatchState.RedKills} abates)";
                _primaryActionButtonText.text = "JOGAR NOVAMENTE [ENTER]";
            }
            else if (_match.IsPaused)
            {
                _modalTitleText.text = "PAUSADO — IRON RELIQUARY (7v7)";
                _modalSubtitleText.text = "Troque de Colosso para o próximo retorno ou clique em Continuar.";
                _primaryActionButtonText.text = "CONTINUAR COMBATE [ENTER]";
            }
            else
            {
                _modalTitleText.text = "IRON RELIQUARY — ARENA 7v7 (SINGLEPLAYER VS IA)";
                _modalSubtitleText.text = "Escolha seu Colosso para liderar o Esquadrão Azul (Você + 6 IAs vs 7 IAs)";
                _primaryActionButtonText.text = "ENTRAR EM COMBATE [ENTER]";
            }

            MechChassisDefinition sel = MechCatalog.Get(_match.SelectedPlayerArchetype);
            _chassisInfoText.text =
                $"{sel.Callsign} — {sel.ClassTitle} ({sel.HeightMeters:F0}m)\n" +
                $"{sel.RoleSummary}\n" +
                $"Casco: {sel.MaxHullHp:F0}  |  Escudo Aegis: {sel.Shield.MaxShield:F0} ({sel.Shield.CellCount} células)  |  Velocidade: {sel.Thruster.WalkSpeed:F0}/{sel.Thruster.BoostSpeed:F0} m/s\n" +
                $"LMB: {sel.LeftArm.DisplayName}  •  RMB: {sel.RightArm.DisplayName}  •  Q: {sel.Carapace.DisplayName}  •  E: {sel.Ability.DisplayName}";

            for (int i = 0; i < 3; i++)
            {
                bool selected = (int)_match.SelectedPlayerArchetype == i;
                _chassisButtonBgs[i].color = selected
                    ? new Color(0.22f, 0.54f, 0.88f, 0.95f)
                    : new Color(0.18f, 0.20f, 0.24f, 0.92f);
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

            // 1. Top Match Bar
            RectTransform topBar = CreatePanel(root, "TopMatchBar", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -42f), new Vector2(1060f, 72f), new Color(0.06f, 0.08f, 0.11f, 0.78f));
            _blueScoreText = CreateText(topBar, "BlueScore", "AZUL 0 / 450", 20, TextAnchor.MiddleLeft, new Color(0.40f, 0.78f, 1f), new Vector2(-330f, 14f), new Vector2(360f, 30f));
            _redScoreText = CreateText(topBar, "RedScore", "VERMELHO 0 / 450", 20, TextAnchor.MiddleRight, new Color(1f, 0.42f, 0.36f), new Vector2(330f, 14f), new Vector2(360f, 30f));
            _timerText = CreateText(topBar, "Timer", "06:00", 24, TextAnchor.MiddleCenter, Color.white, new Vector2(0f, 16f), new Vector2(140f, 32f));
            _aliveText = CreateText(topBar, "AliveCount", "ATIVOS 7v7: 7/7 | 7/7", 14, TextAnchor.MiddleCenter, new Color(0.84f, 0.86f, 0.90f), new Vector2(0f, -18f), new Vector2(460f, 22f));

            // 3 Beacon Badges (A, B, C)
            float[] bx = { -110f, 0f, 110f };
            for (int i = 0; i < 3; i++)
            {
                RectTransform badge = CreatePanel(root, $"BeaconBadge_{i}", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(bx[i], -98f), new Vector2(96f, 28f), new Color(0.4f, 0.4f, 0.4f, 0.85f));
                _beaconBadges[i] = badge.GetComponent<Image>();
                _beaconLabels[i] = CreateText(badge, "Lbl", "A 0%", 15, TextAnchor.MiddleCenter, Color.white, Vector2.zero, new Vector2(92f, 24f));
            }

            // 2. Center Reticle + Charge Bar + Hitmarker + Warnings
            RectTransform reticle = CreatePanel(root, "ReticleCenter", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(6f, 6f), new Color(1f, 1f, 1f, 0.92f));
            CreatePanel(reticle, "TickL", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-18f, 0f), new Vector2(14f, 2f), new Color(1f, 1f, 1f, 0.85f));
            CreatePanel(reticle, "TickR", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(18f, 0f), new Vector2(14f, 2f), new Color(1f, 1f, 1f, 0.85f));
            CreatePanel(reticle, "TickU", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 18f), new Vector2(2f, 14f), new Color(1f, 1f, 1f, 0.85f));
            CreatePanel(reticle, "TickD", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -18f), new Vector2(2f, 14f), new Color(1f, 1f, 1f, 0.85f));

            RectTransform chargeBg = CreatePanel(root, "ChargeBar", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -38f), new Vector2(92f, 6f), new Color(0f, 0f, 0f, 0.55f));
            _chargeFill = CreateFillBar(chargeBg, new Color(1f, 0.58f, 0.14f));
            _chargeFill.gameObject.SetActive(false);

            _hitMarkerRoot = CreatePanel(root, "HitMarker", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 0f), new Vector2(36f, 36f), new Color(1f, 1f, 1f, 0.0f));
            RectTransform hmSquare = CreatePanel(_hitMarkerRoot, "HitRing", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(24f, 24f), Color.white);
            hmSquare.localRotation = Quaternion.Euler(0f, 0f, 45f);
            _hitMarkerImage = hmSquare.GetComponent<Image>();
            _hitPopupText = CreateText(_hitMarkerRoot, "HitPopup", "", 17, TextAnchor.MiddleCenter, new Color(1f, 0.90f, 0.35f), new Vector2(0f, 40f), new Vector2(340f, 28f));
            _hitMarkerRoot.gameObject.SetActive(false);

            _statusWarningText = CreateText(root, "StatusWarning", "", 20, TextAnchor.MiddleCenter, new Color(1f, 0.6f, 0.15f), new Vector2(0f, -120f), new Vector2(880f, 32f));

            // 3. Bottom Cockpit Telemetry Panel
            RectTransform botPanel = CreatePanel(root, "BottomTelemetry", new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 92f), new Vector2(1140f, 166f), new Color(0.06f, 0.08f, 0.11f, 0.80f));
            _chassisHeaderText = CreateText(botPanel, "ChassisHeader", "PALADIN", 18, TextAnchor.MiddleLeft, new Color(0.95f, 0.84f, 0.42f), new Vector2(-280f, 62f), new Vector2(540f, 26f));

            // Left Column: Shield & Hull
            _shieldFill = CreateLabeledMeter(botPanel, new Vector2(-280f, 26f), new Vector2(520f, 22f), new Color(0.22f, 0.80f, 1f), out _shieldValueText);
            _hullFill = CreateLabeledMeter(botPanel, new Vector2(-280f, -6f), new Vector2(520f, 22f), new Color(0.30f, 0.86f, 0.45f), out _hullValueText);

            // Right Column: Reactor Heat (with 75% Redline tick!) & Thruster Fuel
            _heatFill = CreateLabeledMeter(botPanel, new Vector2(280f, 26f), new Vector2(520f, 22f), new Color(1f, 0.65f, 0.12f), out _heatValueText);
            // Redline marker at 75%
            CreatePanel(_heatFill.transform.parent as RectTransform, "RedlineTick", new Vector2(0.75f, 0.5f), new Vector2(0.75f, 0.5f), Vector2.zero, new Vector2(3f, 26f), new Color(1f, 0.15f, 0.10f, 0.95f));
            _fuelFill = CreateLabeledMeter(botPanel, new Vector2(280f, -6f), new Vector2(520f, 22f), new Color(0.38f, 0.72f, 1f), out _fuelValueText);

            _hardpointsText = CreateText(botPanel, "Hardpoints", "", 15, TextAnchor.MiddleCenter, Color.white, new Vector2(0f, -40f), new Vector2(1100f, 26f));
            _controlsHintText = CreateText(botPanel, "ControlsHint", "WASD Mover | SHIFT+A/D ou 2x A/D Dash | SHIFT+W Boost | SPACE Jump-Jet | R Ventilar | TAB Placar 7v7 | ESC Pausa", 13, TextAnchor.MiddleCenter, new Color(0.70f, 0.74f, 0.80f), new Vector2(0f, -64f), new Vector2(1100f, 22f));

            // 4. Top-Right Killfeed
            RectTransform feedPanel = CreatePanel(root, "KillFeedPanel", new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-230f, -120f), new Vector2(430f, 150f), new Color(0.05f, 0.06f, 0.08f, 0.52f));
            _killFeedText = CreateText(feedPanel, "KillFeedText", "", 14, TextAnchor.UpperRight, new Color(0.92f, 0.94f, 0.96f), Vector2.zero, new Vector2(410f, 136f));

            // 5. Tab 7v7 Scoreboard Overlay
            RectTransform sbPanel = CreatePanel(root, "Scoreboard7v7", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(760f, 520f), new Color(0.05f, 0.07f, 0.10f, 0.92f));
            _scoreboardPanel = sbPanel.gameObject;
            _scoreboardText = CreateText(sbPanel, "ScoreboardText", "", 16, TextAnchor.UpperLeft, Color.white, Vector2.zero, new Vector2(710f, 470f));
            _scoreboardPanel.SetActive(false);

            // 6. Modal Overlay (Chassis Selector / Pause / Match Over)
            RectTransform modal = CreatePanel(root, "ModalOverlay", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(960f, 540f), new Color(0.06f, 0.08f, 0.11f, 0.94f));
            _modalOverlay = modal.gameObject;
            _modalTitleText = CreateText(modal, "ModalTitle", "IRON RELIQUARY", 30, TextAnchor.MiddleCenter, new Color(0.96f, 0.84f, 0.42f), new Vector2(0f, 210f), new Vector2(900f, 44f));
            _modalSubtitleText = CreateText(modal, "ModalSub", "", 18, TextAnchor.MiddleCenter, new Color(0.86f, 0.90f, 0.94f), new Vector2(0f, 162f), new Vector2(900f, 32f));

            string[] btnLabels = { "[1] JACKAL\nLeve • 15m", "[2] PALADIN\nMédio • 22m", "[3] CATHEDRAL\nPesado • 30m" };
            float[] btnX = { -270f, 0f, 270f };
            for (int i = 0; i < 3; i++)
            {
                MechArchetypeId arch = (MechArchetypeId)i;
                RectTransform btnRect = CreateButton(modal, $"SelectBtn_{i}", btnLabels[i], new Vector2(btnX[i], 68f), new Vector2(245f, 92f), new Color(0.18f, 0.20f, 0.24f, 0.92f), () => _match.SelectPlayerChassis(arch), out _);
                _chassisButtonBgs[i] = btnRect.GetComponent<Image>();
            }

            _chassisInfoText = CreateText(modal, "ChassisInfo", "", 16, TextAnchor.MiddleCenter, Color.white, new Vector2(0f, -64f), new Vector2(880f, 130f));

            CreateButton(modal, "DeployBtn", "ENTRAR EM COMBATE [ENTER]", new Vector2(0f, -195f), new Vector2(360f, 64f), new Color(0.18f, 0.60f, 0.34f, 0.96f), OnPrimaryModalButtonClicked, out _primaryActionButtonText);
        }

        private UnitMarker CreateUnitMarker()
        {
            RectTransform markerRoot = CreatePanel(_canvas.transform as RectTransform, "UnitMarker", new Vector2(0f, 0f), new Vector2(0f, 0f), Vector2.zero, new Vector2(130f, 34f), new Color(0f, 0f, 0f, 0.45f));
            markerRoot.SetAsFirstSibling(); // Render behind HUD panels

            Text label = CreateText(markerRoot, "Name", "", 12, TextAnchor.UpperCenter, Color.white, new Vector2(0f, 7f), new Vector2(128f, 16f));

            RectTransform shieldBg = CreatePanel(markerRoot, "ShieldBg", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -4f), new Vector2(116f, 5f), new Color(0.1f, 0.1f, 0.12f, 0.8f));
            Image shieldBar = CreateFillBar(shieldBg, new Color(0.25f, 0.85f, 1f));

            RectTransform hullBg = CreatePanel(markerRoot, "HullBg", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -11f), new Vector2(116f, 6f), new Color(0.1f, 0.1f, 0.12f, 0.8f));
            Image hullBar = CreateFillBar(hullBg, new Color(0.95f, 0.25f, 0.20f));

            markerRoot.gameObject.SetActive(false);
            return new UnitMarker
            {
                Root = markerRoot,
                Label = label,
                ShieldBar = shieldBar,
                HullBar = hullBar
            };
        }

        private Image CreateLabeledMeter(RectTransform parent, Vector2 pos, Vector2 size, Color fillCol, out Text valueText)
        {
            RectTransform bg = CreatePanel(parent, "MeterBg", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), pos, size, new Color(0.12f, 0.14f, 0.18f, 0.92f));
            Image fill = CreateFillBar(bg, fillCol);
            valueText = CreateText(bg, "MeterText", "", 13, TextAnchor.MiddleCenter, Color.white, Vector2.zero, size);
            return fill;
        }

        private Image CreateFillBar(RectTransform bg, Color color)
        {
            GameObject go = new GameObject("Fill");
            go.transform.SetParent(bg, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(2f, 2f);
            rt.offsetMax = new Vector2(-2f, -2f);

            Image img = go.AddComponent<Image>();
            img.sprite = _whiteSprite;
            img.color = color;
            img.type = Image.Type.Filled;
            img.fillMethod = Image.FillMethod.Horizontal;
            img.fillOrigin = (int)Image.OriginHorizontal.Left;
            img.fillAmount = 1f;
            return img;
        }

        private static RectTransform CreatePanel(RectTransform parent, string name, Vector2 anchorMin, Vector2 anchorMax, Vector2 pos, Vector2 size, Color color)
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
            return rt;
        }

        private Text CreateText(RectTransform parent, string name, string content, int fontSize, TextAnchor alignment, Color color, Vector2 pos, Vector2 size)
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
            t.alignment = alignment;
            t.color = color;
            t.raycastTarget = false;
            return t;
        }

        private RectTransform CreateButton(RectTransform parent, string name, string label, Vector2 pos, Vector2 size, Color bgColor, UnityEngine.Events.UnityAction onClick, out Text labelText)
        {
            RectTransform rect = CreatePanel(parent, name, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), pos, size, bgColor);
            Button btn = rect.gameObject.AddComponent<Button>();
            btn.targetGraphic = rect.GetComponent<Image>();
            btn.onClick.AddListener(onClick);
            labelText = CreateText(rect, "Label", label, 18, TextAnchor.MiddleCenter, Color.white, Vector2.zero, size - new Vector2(12f, 8f));
            return rect;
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
