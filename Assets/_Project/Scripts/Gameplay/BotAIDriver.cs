using System.Collections.Generic;
using IronReliquary.Core;
using UnityEngine;

namespace IronReliquary.Gameplay
{
    /// <summary>
    /// Staggered, tactical 7v7 Bot AI driver feeding the exact same MechCommandFrame
    /// as the player: contests Reactor Beacons, flanks across 3 lanes, avoids pillars and allies,
    /// dashes reactively when Aegis Shields crack, vents high heat, and fires all 3 hardpoints.
    /// </summary>
    public sealed class BotAIDriver : MonoBehaviour, IMechInputSource
    {
        private MechUnitController _self;
        private MatchManager7v7 _matchManager;

        private MechUnitController _currentTarget;
        private int _assignedBeaconIndex;
        private float _decisionTimer;
        private float _strafeDirection = 1f;
        private float _strafeSwitchTimer;
        private float _reactiveDashTimer;
        private bool _wantsVentUntilCool;
        private int _lastShieldCells;

        public void Initialize(MechUnitController self, MatchManager7v7 matchManager, int slotIndex)
        {
            _self = self;
            _matchManager = matchManager;
            // Spread bots across all 3 Beacons (Alpha / Bravo / Charlie)
            _assignedBeaconIndex = slotIndex % 3;
            _decisionTimer = (slotIndex % 7) * 0.04f; // Stagger perception ticks across 13 bots
            _strafeDirection = (slotIndex % 2 == 0) ? 1f : -1f;
            _strafeSwitchTimer = UnityEngine.Random.Range(1.5f, 3.5f);
            _lastShieldCells = self.ShieldState != null ? self.ShieldState.ActiveCells : 3;
        }

        public MechCommandFrame SampleCommand(float dt)
        {
            MechCommandFrame cmd = new MechCommandFrame();
            if (_self == null || _matchManager == null || _self.Chassis == null)
                return cmd;

            _decisionTimer -= dt;
            _strafeSwitchTimer -= dt;
            _reactiveDashTimer = Mathf.Max(0f, _reactiveDashTimer - dt);

            if (_strafeSwitchTimer <= 0f)
            {
                _strafeDirection = -_strafeDirection;
                _strafeSwitchTimer = UnityEngine.Random.Range(1.6f, 3.4f);
            }

            // Detect Aegis Shield cell break -> trigger reactive Hawken side-dash!
            int currentCells = _self.ShieldState.ActiveCells;
            bool triggerReactiveDash = false;
            if (currentCells < _lastShieldCells && _reactiveDashTimer <= 0f)
            {
                triggerReactiveDash = true;
                _reactiveDashTimer = 2.2f;
            }
            _lastShieldCells = currentCells;

            // Heat management: vent when getting dangerously hot
            if (_self.HeatState.NormalizedHeat > 0.84f && !_self.HeatState.IsOverheated)
                _wantsVentUntilCool = true;
            else if (_self.HeatState.NormalizedHeat < 0.35f)
                _wantsVentUntilCool = false;

            if (_decisionTimer <= 0f)
            {
                _decisionTimer = 0.25f;
                RefreshTacticalTargetAndObjective();
            }

            Vector3 myPos = _self.transform.position;
            Vector3 objectivePos = GetAssignedBeaconPosition();

            bool hasTarget = _currentTarget != null && _currentTarget.IsAlive;
            float distToTarget = hasTarget ? Vector3.Distance(myPos, _currentTarget.transform.position) : float.MaxValue;
            bool hasLos = hasTarget && HasLineOfSight(_self.CenterMassPosition, _currentTarget.CenterMassPosition, _currentTarget);

            // Compute desired world movement vector
            Vector3 desiredWorldMove = Vector3.zero;
            bool wantsBoost = false;
            bool wantsHover = false;

            if (hasTarget && distToTarget < 185f)
            {
                Vector3 toEnemy = _currentTarget.transform.position - myPos;
                toEnemy.y = 0f;
                Vector3 enemyDir = toEnemy.sqrMagnitude > 0.01f ? toEnemy.normalized : transform.forward;
                Vector3 sideDir = Vector3.Cross(Vector3.up, enemyDir) * _strafeDirection;

                float prefRange = _self.Chassis.PreferredCombatRange;
                if (_self.ShieldState.IsCollapsed || _wantsVentUntilCool)
                {
                    // Fall back & strafe laterally while cooling/recharging
                    desiredWorldMove = (-enemyDir * 0.75f) + (sideDir * 0.85f);
                }
                else if (distToTarget > prefRange * 1.18f)
                {
                    desiredWorldMove = (enemyDir * 0.85f) + (sideDir * 0.45f);
                    wantsBoost = distToTarget > prefRange * 1.55f && _self.ThrusterState.NormalizedFuel > 0.45f;
                }
                else if (distToTarget < prefRange * 0.58f)
                {
                    desiredWorldMove = (-enemyDir * 0.65f) + (sideDir * 0.85f);
                }
                else
                {
                    // Classic Hawken orbital strafing at ideal range
                    desiredWorldMove = sideDir;
                }
            }
            else
            {
                Vector3 toObj = objectivePos - myPos;
                toObj.y = 0f;
                if (toObj.magnitude > 16f)
                {
                    desiredWorldMove = toObj.normalized;
                    wantsBoost = toObj.magnitude > 55f && _self.ThrusterState.NormalizedFuel > 0.4f;
                }
                else
                {
                    // Patrol gently inside beacon capture ring
                    desiredWorldMove = Quaternion.Euler(0f, Time.time * 24f + _self.SlotIndex * 50f, 0f) * Vector3.forward * 0.55f;
                }
            }

            // Add obstacle whisker avoidance + ally spacing so 7 colossi never clump!
            Vector3 avoidance = ComputeObstacleAndAllyAvoidance(desiredWorldMove, out bool obstacleAhead);
            desiredWorldMove = (desiredWorldMove + avoidance);
            if (desiredWorldMove.sqrMagnitude > 1f)
                desiredWorldMove.Normalize();

            if (obstacleAhead && _self.ThrusterState.NormalizedFuel > 0.55f && _self.Chassis.ArchetypeId != MechArchetypeId.Cathedral)
            {
                wantsHover = true;
            }

            // Compute Aim Point (lead moving enemies using AimConvergenceMath + slight fair inaccuracy)
            Vector3 aimPoint;
            if (hasTarget)
            {
                Vec3 lead = AimConvergenceMath.ComputeProjectileLeadPoint(
                    new Vec3(_self.CenterMassPosition.x, _self.CenterMassPosition.y, _self.CenterMassPosition.z),
                    new Vec3(_currentTarget.CenterMassPosition.x, _currentTarget.CenterMassPosition.y, _currentTarget.CenterMassPosition.z),
                    new Vec3(_currentTarget.CurrentVelocity.x, _currentTarget.CurrentVelocity.y, _currentTarget.CurrentVelocity.z),
                    _self.Chassis.LeftArm.ProjectileSpeed,
                    maxLeadSeconds: 1.1f);

                // Subtle sinusoidal aim wobble so bots feel engaging, never aimbot-instant
                float jitterScale = _self.Chassis.ArchetypeId == MechArchetypeId.Jackal ? 2.2f : 1.8f;
                Vector3 wobble = new Vector3(
                    Mathf.Sin(Time.time * 2.7f + _self.SlotIndex) * jitterScale,
                    Mathf.Cos(Time.time * 2.1f + _self.SlotIndex * 1.7f) * (jitterScale * 0.6f),
                    Mathf.Sin(Time.time * 1.9f + _self.SlotIndex * 0.9f) * jitterScale);
                aimPoint = new Vector3(lead.X, lead.Y, lead.Z) + wobble;
            }
            else
            {
                aimPoint = myPos + (desiredWorldMove.sqrMagnitude > 0.01f ? desiredWorldMove.normalized : _self.TorsoForward) * 100f + Vector3.up * (_self.Chassis.HeightMeters * 0.55f);
            }

            // Reference yaw aligned to aim point so MoveInput x/y matches MechUnitController's Yaw convention
            Vector3 lookFlat = aimPoint - myPos;
            lookFlat.y = 0f;
            float refYaw = lookFlat.sqrMagnitude > 0.01f ? Quaternion.LookRotation(lookFlat.normalized).eulerAngles.y : 0f;
            Vector3 localMove = Quaternion.Inverse(Quaternion.Euler(0f, refYaw, 0f)) * desiredWorldMove;

            cmd.DesiredCameraYaw = refYaw;
            cmd.MoveInput = new Vector2(localMove.x, localMove.z);
            cmd.WorldAimPoint = aimPoint;
            cmd.WantsBoost = wantsBoost;
            cmd.WantsHover = wantsHover;
            cmd.WantsDash = triggerReactiveDash;
            cmd.DashDirection = new Vector2(_strafeDirection, 0.15f);
            cmd.WantsManualVent = _wantsVentUntilCool && !hasLos;

            // Fire weapons when target is in range & line of sight
            if (hasTarget && hasLos && !_wantsVentUntilCool)
            {
                cmd.FireLeftArm = distToTarget <= _self.Chassis.LeftArm.Range;
                cmd.FireRightArm = distToTarget <= _self.Chassis.RightArm.Range &&
                                   (_currentTarget.ShieldState.IsCollapsed || _self.Chassis.RightArm.ShieldBypassRatio > 0.2f || distToTarget < 160f);
                cmd.FireCarapace = distToTarget <= _self.Chassis.Carapace.Range && distToTarget > 24f;

                // Class-smart signature ability usage
                if (_self.AbilityCooldownRemaining <= 0f)
                {
                    switch (_self.Chassis.Ability.Type)
                    {
                        case SignatureAbilityType.AfterburnerSurge:
                            cmd.TriggerAbility = _self.ThrusterState.NormalizedFuel < 0.45f || distToTarget < 75f;
                            break;
                        case SignatureAbilityType.CoolantPurge:
                            cmd.TriggerAbility = _self.HeatState.NormalizedHeat > 0.72f;
                            break;
                        case SignatureAbilityType.AegisBulwark:
                            cmd.TriggerAbility = _self.ShieldState.NormalizedShield < 0.65f && distToTarget < 155f;
                            break;
                    }
                }
            }

            return cmd;
        }

        private void RefreshTacticalTargetAndObjective()
        {
            IReadOnlyList<MechUnitController> units = _matchManager.AllUnits;
            MechUnitController best = null;
            float bestScore = float.MinValue;
            Vector3 myPos = _self.transform.position;

            for (int i = 0; i < units.Count; i++)
            {
                MechUnitController u = units[i];
                if (u == null || !u.IsAlive || u.Team == _self.Team)
                    continue;

                float dist = Vector3.Distance(myPos, u.transform.position);
                if (dist > 235f)
                    continue;

                float score = 260f - dist;
                if (u.ShieldState.IsCollapsed) score += 45f; // Focus exposed hulls!
                if (u == _currentTarget) score += 25f;       // Target stickiness

                if (score > bestScore)
                {
                    bestScore = score;
                    best = u;
                }
            }

            _currentTarget = best;

            // Re-evaluate beacon objective if our assigned beacon is already secured
            IReadOnlyList<ReactorBeaconState> beacons = _matchManager.MatchState.Beacons;
            BeaconOwner myOwner = _self.Team == TeamId.Blue ? BeaconOwner.Blue : BeaconOwner.Red;
            if (beacons[_assignedBeaconIndex].Owner == myOwner)
            {
                for (int i = 0; i < beacons.Count; i++)
                {
                    if (beacons[i].Owner != myOwner)
                    {
                        _assignedBeaconIndex = i;
                        break;
                    }
                }
            }
        }

        private Vector3 GetAssignedBeaconPosition()
        {
            List<ArenaBeaconVisual> beacons = _matchManager.ArenaLayout.Beacons;
            if (beacons.Count == 0) return Vector3.zero;
            int idx = Mathf.Clamp(_assignedBeaconIndex, 0, beacons.Count - 1);
            return beacons[idx].Position;
        }

        private Vector3 ComputeObstacleAndAllyAvoidance(Vector3 forwardMove, out bool lowObstacleAhead)
        {
            lowObstacleAhead = false;
            Vector3 steer = Vector3.zero;
            Vector3 probeOrigin = _self.transform.position + Vector3.up * (_self.Chassis.HeightMeters * 0.28f);
            Vector3 probeDir = forwardMove.sqrMagnitude > 0.01f ? forwardMove.normalized : _self.TorsoForward;
            float probeDist = _self.Chassis.ColliderRadius * 3.8f + 5f;

            if (Physics.Raycast(probeOrigin, probeDir, out RaycastHit centerHit, probeDist, ~0, QueryTriggerInteraction.Ignore))
            {
                if (centerHit.collider.GetComponentInParent<MechUnitController>() == null)
                {
                    lowObstacleAhead = centerHit.collider.bounds.max.y < 11f;
                    Vector3 right = Vector3.Cross(Vector3.up, probeDir);
                    bool rightBlocked = Physics.Raycast(probeOrigin, (probeDir + right * 0.75f).normalized, probeDist, ~0, QueryTriggerInteraction.Ignore);
                    steer += (rightBlocked ? -right : right) * 1.45f;
                }
            }

            // Ally/Enemy separation so 14 colossi spread cleanly across the arena
            IReadOnlyList<MechUnitController> units = _matchManager.AllUnits;
            float desiredSpace = _self.Chassis.ColliderRadius * 4.2f;
            for (int i = 0; i < units.Count; i++)
            {
                MechUnitController other = units[i];
                if (other == null || !other.IsAlive || other == _self)
                    continue;

                Vector3 away = _self.transform.position - other.transform.position;
                away.y = 0f;
                float dist = away.magnitude;
                if (dist > 0.01f && dist < desiredSpace)
                {
                    steer += (away / dist) * ((desiredSpace - dist) / desiredSpace) * 1.35f;
                }
            }

            return steer;
        }

        private bool HasLineOfSight(Vector3 origin, Vector3 targetPoint, MechUnitController targetUnit)
        {
            Vector3 diff = targetPoint - origin;
            float dist = diff.magnitude;
            if (dist < 1f) return true;

            if (Physics.Raycast(origin, diff / dist, out RaycastHit hit, dist, ~0, QueryTriggerInteraction.Ignore))
            {
                MechUnitController hitMech = hit.collider.GetComponentInParent<MechUnitController>();
                return hitMech == targetUnit;
            }
            return true;
        }
    }
}
