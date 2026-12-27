using System;
using IronReliquary.Core;
using UnityEngine;

namespace IronReliquary.Gameplay
{
    /// <summary>
    /// Drives decoupled lower-body leg kinematics, torso yaw slewing, arm pitch tracking,
    /// recoil springs, rotary barrel spin, rear reactor turbine spin, chainsword tremor,
    /// landing compression impulses, thruster jet flames, dorsal reactor glow, and shimmering
    /// hexagonal Aegis shield visual feedback.
    /// </summary>
    public sealed class MechProceduralRig : MonoBehaviour
    {
        private static readonly int BaseMapId = Shader.PropertyToID("_BaseMap");
        private static readonly int MainTexId = Shader.PropertyToID("_MainTex");
        private static readonly int EmissionMapId = Shader.PropertyToID("_EmissionMap");

        private MechVisualRigRefs _refs;
        private MechChassisDefinition _chassis;
        private TeamId _team;

        private float _stridePhase;
        private float _lastSinSign = 1f;
        private float _leftRecoil;
        private float _rightRecoil;
        private float _leftSpinSpeed;
        private float _chainsawRev;
        private Vector3 _leftBarrelRestLocal;
        private Vector3 _rightBarrelRestLocal;
        private Vector3 _chainsawRestLocal;
        private float _pelvisRestY;
        private float _torsoRestY;
        private float _shieldHitFlash;
        private Vector2 _shieldUvOffset;

        private bool _wasGrounded = true;
        private float _airborneDuration;
        private float _landingCompression;

        public event Action OnFootstepPlanted;

        public Transform TorsoPivot => _refs?.TorsoPivot;
        public Transform LeftMuzzle => _refs?.LeftMuzzle;
        public Transform RightMuzzle => _refs?.RightMuzzle;
        public Transform[] CarapaceMuzzles => _refs?.CarapaceMuzzles;
        public Transform CameraAnchor => _refs?.CameraAnchor;
        public Transform WorldBarAnchor => _refs?.WorldBarAnchor;

        public void Initialize(MechVisualRigRefs refs, MechChassisDefinition chassis, TeamId team)
        {
            _refs = refs;
            _chassis = chassis;
            _team = team;
            _pelvisRestY = _refs.PelvisPivot != null ? _refs.PelvisPivot.localPosition.y : 0f;
            _torsoRestY = _refs.TorsoPivot != null ? _refs.TorsoPivot.localPosition.y : 0f;
            _leftBarrelRestLocal = _refs.LeftBarrelVisual != null ? _refs.LeftBarrelVisual.localPosition : Vector3.zero;
            _rightBarrelRestLocal = _refs.RightBarrelVisual != null ? _refs.RightBarrelVisual.localPosition : Vector3.zero;
            _chainsawRestLocal = _refs.ChainsawPivot != null ? _refs.ChainsawPivot.localPosition : Vector3.zero;
            _leftSpinSpeed = 0f;
            _chainsawRev = 0f;
            _landingCompression = 0f;
            _airborneDuration = 0f;
            _wasGrounded = true;
        }

        public void KickWeaponRecoil(HardpointSlot slot, float impulse)
        {
            if (slot == HardpointSlot.LeftArm)
            {
                _leftRecoil = Mathf.Min(2.0f, _leftRecoil + impulse * 0.55f);
                _leftSpinSpeed = Mathf.Clamp(_leftSpinSpeed + 520f + impulse * 360f, 540f, 1380f);
            }
            else if (slot == HardpointSlot.RightArm)
            {
                _rightRecoil = Mathf.Min(2.4f, _rightRecoil + impulse * 0.75f);
                _chainsawRev = Mathf.Clamp01(_chainsawRev + 0.75f);
            }
        }

        public void PulseShieldHit(float intensity = 1.0f)
        {
            _shieldHitFlash = Mathf.Clamp01(Mathf.Max(_shieldHitFlash, intensity));
        }

        public void UpdateRig(
            float dt,
            Vector3 planarVelocity,
            bool isGrounded,
            bool isDashing,
            bool isBoosting,
            bool isHovering,
            Vector3 worldAimPoint,
            float normalizedHeat,
            bool isRedline,
            bool isOverheated,
            float normalizedShield,
            bool isShieldCollapsed,
            bool isBulwarkActive)
        {
            if (_refs == null || _chassis == null)
                return;

            // Track airborne -> grounded landing compression impulse
            if (!isGrounded)
            {
                _airborneDuration += dt;
            }
            else
            {
                if (!_wasGrounded && _airborneDuration > 0.14f)
                {
                    float impact = Mathf.Clamp(_airborneDuration * 1.35f, 0.32f, 1.0f);
                    _landingCompression = Mathf.Max(_landingCompression, impact);
                    if (_airborneDuration > 0.28f)
                        OnFootstepPlanted?.Invoke();
                }
                _airborneDuration = 0f;
            }
            _wasGrounded = isGrounded;
            _landingCompression = Mathf.Lerp(_landingCompression, 0f, dt * 8.5f);
            if (_landingCompression < 0.002f)
                _landingCompression = 0f;

            // 1. Torso Yaw Slew (Heavy Titan feel while camera stays instant)
            Vector3 toAim = worldAimPoint - _refs.TorsoPivot.position;
            Vector3 flatAim = new Vector3(toAim.x, 0f, toAim.z);
            if (flatAim.sqrMagnitude > 0.01f)
            {
                Quaternion targetTorsoRot = Quaternion.LookRotation(flatAim.normalized, Vector3.up);
                _refs.TorsoPivot.rotation = Quaternion.RotateTowards(
                    _refs.TorsoPivot.rotation,
                    targetTorsoRot,
                    _chassis.TorsoTurnSpeedDegPerSec * dt);
            }

            // 2. Lower-Body Leg Orientation (aligns to movement vector or realigns if torso twists past 52 deg)
            float planarSpeed = planarVelocity.magnitude;
            if (planarSpeed > 1.2f)
            {
                Quaternion moveRot = Quaternion.LookRotation(planarVelocity.normalized, Vector3.up);
                float legTurnSpeed = isDashing ? 540f : 220f;
                _refs.LowerBodyPivot.rotation = Quaternion.RotateTowards(_refs.LowerBodyPivot.rotation, moveRot, legTurnSpeed * dt);
            }
            else
            {
                float torsoDelta = Quaternion.Angle(_refs.LowerBodyPivot.rotation, _refs.TorsoPivot.rotation);
                if (torsoDelta > 52f)
                {
                    _refs.LowerBodyPivot.rotation = Quaternion.RotateTowards(_refs.LowerBodyPivot.rotation, _refs.TorsoPivot.rotation, 160f * dt);
                }
            }

            // 3. Arm Pitch Tracking toward converged aim point
            AimArmPivot(_refs.LeftArmPivot, worldAimPoint, dt);
            AimArmPivot(_refs.RightArmPivot, worldAimPoint, dt);

            // 4. Procedural Bipedal Leg Stride + Landing Compression (Upright & Reverse-Joint Digitigrade)
            float landingDip = _landingCompression * (_chassis.HeightMeters * 0.052f);
            float landingKneeFlex = _landingCompression * (_chassis.ReverseJointLegs ? -18f : 20f);
            float landingHipFlex = _landingCompression * (_chassis.ReverseJointLegs ? 14f : -14f);
            float targetPelvisOffset = 0f;

            if (isGrounded && planarSpeed > 0.6f && !isDashing)
            {
                float strideFreq = Mathf.Clamp(planarSpeed / (_chassis.HeightMeters * 0.28f), 1.4f, 5.2f);
                _stridePhase += dt * strideFreq * Mathf.PI;

                float sinVal = Mathf.Sin(_stridePhase);
                if (Mathf.Sign(sinVal) != Mathf.Sign(_lastSinSign) && Mathf.Abs(sinVal) > 0.05f)
                {
                    _lastSinSign = Mathf.Sign(sinVal);
                    OnFootstepPlanted?.Invoke();
                }

                float swingAmp = _chassis.ReverseJointLegs ? 28f : 24f;
                float kneeAmp = _chassis.ReverseJointLegs ? -20f : 24f;
                float speedBlend = Mathf.Clamp01(planarSpeed / Mathf.Max(4f, _chassis.Thruster.WalkSpeed));

                float lHip = sinVal * swingAmp * speedBlend + landingHipFlex;
                float rHip = -sinVal * swingAmp * speedBlend + landingHipFlex;
                float lKnee = Mathf.Max(0f, -Mathf.Cos(_stridePhase)) * kneeAmp * speedBlend + landingKneeFlex;
                float rKnee = Mathf.Max(0f, Mathf.Cos(_stridePhase)) * kneeAmp * speedBlend + landingKneeFlex;

                _refs.LeftHip.localRotation = Quaternion.Slerp(_refs.LeftHip.localRotation, Quaternion.Euler(lHip, 0f, 0f), dt * 14f);
                _refs.RightHip.localRotation = Quaternion.Slerp(_refs.RightHip.localRotation, Quaternion.Euler(rHip, 0f, 0f), dt * 14f);
                _refs.LeftKnee.localRotation = Quaternion.Slerp(_refs.LeftKnee.localRotation, Quaternion.Euler(lKnee, 0f, 0f), dt * 14f);
                _refs.RightKnee.localRotation = Quaternion.Slerp(_refs.RightKnee.localRotation, Quaternion.Euler(rKnee, 0f, 0f), dt * 14f);

                // Heavy pelvis stomp bob + landing compression
                float bob = Mathf.Abs(Mathf.Cos(_stridePhase)) * (_chassis.HeightMeters * 0.022f) * speedBlend;
                targetPelvisOffset = bob + landingDip;
                _refs.PelvisPivot.localPosition = new Vector3(0f, _pelvisRestY - targetPelvisOffset, 0f);
            }
            else if (!isGrounded || isHovering || isDashing)
            {
                // Tuck legs dynamically during aerial jump-jet hover or lateral thruster dash
                float tuckHip = _chassis.ReverseJointLegs ? -18f : 22f;
                float tuckKnee = _chassis.ReverseJointLegs ? 28f : -34f;
                _refs.LeftHip.localRotation = Quaternion.Slerp(_refs.LeftHip.localRotation, Quaternion.Euler(tuckHip, 0f, 0f), dt * 10f);
                _refs.RightHip.localRotation = Quaternion.Slerp(_refs.RightHip.localRotation, Quaternion.Euler(tuckHip * 0.7f, 0f, 0f), dt * 10f);
                _refs.LeftKnee.localRotation = Quaternion.Slerp(_refs.LeftKnee.localRotation, Quaternion.Euler(tuckKnee, 0f, 0f), dt * 10f);
                _refs.RightKnee.localRotation = Quaternion.Slerp(_refs.RightKnee.localRotation, Quaternion.Euler(tuckKnee, 0f, 0f), dt * 10f);
                _refs.PelvisPivot.localPosition = Vector3.Lerp(_refs.PelvisPivot.localPosition, new Vector3(0f, _pelvisRestY, 0f), dt * 10f);
                targetPelvisOffset = _pelvisRestY - _refs.PelvisPivot.localPosition.y;
            }
            else
            {
                // Grounded idle or Bulwark braced stance + landing absorption
                float braceAngle = isBulwarkActive ? 14f : 0f;
                _refs.LeftHip.localRotation = Quaternion.Slerp(_refs.LeftHip.localRotation, Quaternion.Euler(-braceAngle + landingHipFlex, 0f, 0f), dt * 9f);
                _refs.RightHip.localRotation = Quaternion.Slerp(_refs.RightHip.localRotation, Quaternion.Euler(braceAngle + landingHipFlex, 0f, 0f), dt * 9f);
                _refs.LeftKnee.localRotation = Quaternion.Slerp(_refs.LeftKnee.localRotation, Quaternion.Euler(braceAngle * 0.8f + landingKneeFlex, 0f, 0f), dt * 9f);
                _refs.RightKnee.localRotation = Quaternion.Slerp(_refs.RightKnee.localRotation, Quaternion.Euler(-braceAngle * 0.8f + landingKneeFlex, 0f, 0f), dt * 9f);

                float squat = (isBulwarkActive ? _chassis.HeightMeters * 0.04f : 0f) + landingDip;
                _refs.PelvisPivot.localPosition = Vector3.Lerp(_refs.PelvisPivot.localPosition, new Vector3(0f, _pelvisRestY - squat, 0f), dt * 11f);
                targetPelvisOffset = _pelvisRestY - _refs.PelvisPivot.localPosition.y;
            }

            // Keep upper torso subtly coupled to pelvis vertical bob / landing compression so waist turntable never gaps
            Vector3 torsoLocal = _refs.TorsoPivot.localPosition;
            float targetTorsoY = _torsoRestY - targetPelvisOffset * 0.88f;
            _refs.TorsoPivot.localPosition = new Vector3(torsoLocal.x, Mathf.Lerp(torsoLocal.y, targetTorsoY, dt * 18f), torsoLocal.z);

            // 5. Barrel Recoil Recovery & Secondary Mechanical Animations
            _leftRecoil = Mathf.Lerp(_leftRecoil, 0f, dt * 14f);
            _rightRecoil = Mathf.Lerp(_rightRecoil, 0f, dt * 10f);
            if (_refs.LeftBarrelVisual != null)
            {
                _refs.LeftBarrelVisual.localPosition = _leftBarrelRestLocal - new Vector3(0f, 0f, _leftRecoil * (_chassis.HeightMeters * 0.045f));
            }
            if (_refs.RightBarrelVisual != null)
            {
                _refs.RightBarrelVisual.localPosition = _rightBarrelRestLocal - new Vector3(0f, 0f, _rightRecoil * (_chassis.HeightMeters * 0.06f));
            }

            // 5b. Spinning Rotary Autocannon Barrel / Ammo Spindle (decays smoothly after firing)
            if (_refs.SpinningBarrelPivot != null && _leftSpinSpeed > 0.5f)
            {
                _refs.SpinningBarrelPivot.Rotate(0f, 0f, _leftSpinSpeed * dt, Space.Self);
                _leftSpinSpeed = Mathf.Lerp(_leftSpinSpeed, 0f, dt * 3.6f);
                if (_leftSpinSpeed < 2.5f)
                    _leftSpinSpeed = 0f;
            }

            // 5c. Rear Reactor Plasma Turbine Spin (accelerates with Reactor Heat & Redline!)
            if (_refs.RearTurbinePivot != null)
            {
                float turbineDegPerSec = isOverheated
                    ? 760f
                    : (isRedline ? 540f : Mathf.Lerp(95f, 350f, Mathf.Clamp01(normalizedHeat)));
                _refs.RearTurbinePivot.Rotate(0f, 0f, turbineDegPerSec * dt, Space.Self);
            }

            // 5d. Paladin Chain-Cleaver mechanical idle & fire vibration
            if (_refs.ChainsawPivot != null)
            {
                _chainsawRev = Mathf.Lerp(_chainsawRev, 0f, dt * 5.0f);
                float vibAmp = (_chassis.HeightMeters * 0.0012f) + _chainsawRev * (_chassis.HeightMeters * 0.0055f);
                float vibY = Mathf.Sin(Time.time * 68f) * vibAmp;
                float vibX = Mathf.Cos(Time.time * 53f) * vibAmp * 0.6f;
                _refs.ChainsawPivot.localPosition = _chainsawRestLocal + new Vector3(vibX, vibY, 0f);
            }

            // 6. Thruster Plume Flames (Hawken visual speed punch!)
            bool thrustersFiring = isDashing || isBoosting || isHovering;
            if (_refs.ThrusterFlames != null)
            {
                float flameScaleZ = isDashing ? 2.4f : (isBoosting || isHovering ? 1.55f : 0.2f);
                for (int i = 0; i < _refs.ThrusterFlames.Length; i++)
                {
                    Transform flame = _refs.ThrusterFlames[i];
                    if (flame == null) continue;
                    flame.gameObject.SetActive(thrustersFiring);
                    if (thrustersFiring)
                    {
                        float flicker = 0.85f + Mathf.PingPong(Time.time * 32f + i * 0.7f, 0.35f);
                        Vector3 s = flame.localScale;
                        flame.localScale = new Vector3(s.x, s.y, _chassis.HeightMeters * 0.14f * flameScaleZ * flicker);
                    }
                }
            }

            // 7. Dorsal Reactor Heat Glow (Diegetic Redline / Overheat feedback!)
            if (_refs.ReactorVentMat != null)
            {
                Color ventCol = isOverheated
                    ? new Color(1.0f, 0.92f, 0.65f)
                    : Color.Lerp(new Color(0.28f, 0.10f, 0.05f), new Color(1.0f, 0.36f, 0.04f), normalizedHeat);
                float ventIntensity = isOverheated ? 4.5f : (isRedline ? 3.2f : Mathf.Lerp(0.4f, 2.0f, normalizedHeat));
                MaterialFactory.SetMaterialColorAndEmission(_refs.ReactorVentMat, ventCol, ventCol * ventIntensity);
            }

            // 8. Shimmering Hexagonal Aegis Shield Bubble Visual + Gentle UV Scroll
            _shieldHitFlash = Mathf.Max(0f, _shieldHitFlash - dt * 3.5f);
            if (_refs.ShieldShellRenderer != null && _refs.ShieldShellMat != null)
            {
                bool showShield = !isShieldCollapsed && normalizedShield > 0.01f;
                _refs.ShieldShellRenderer.enabled = showShield;
                if (showShield)
                {
                    Color teamShield = _team == TeamId.Blue
                        ? new Color(0.22f, 0.78f, 1.0f)
                        : new Color(1.0f, 0.42f, 0.20f);
                    if (isBulwarkActive)
                        teamShield = Color.Lerp(teamShield, new Color(1.0f, 0.92f, 0.45f), 0.55f);

                    float baseAlpha = isBulwarkActive ? 0.24f : Mathf.Lerp(0.06f, 0.15f, normalizedShield);
                    float alpha = Mathf.Clamp(baseAlpha + _shieldHitFlash * 0.36f, 0.05f, 0.55f);
                    Color finalCol = new Color(teamShield.r, teamShield.g, teamShield.b, alpha);
                    float emit = (isBulwarkActive ? 2.2f : 1.35f) + _shieldHitFlash * 3.0f;
                    MaterialFactory.SetMaterialColorAndEmission(_refs.ShieldShellMat, finalCol, teamShield * emit);

                    // Gently scroll hexagonal lattice UVs so the Aegis energy shell shimmers alive
                    float scrollBoost = 1.0f + _shieldHitFlash * 2.5f + (isBulwarkActive ? 0.8f : 0f);
                    _shieldUvOffset.x = (_shieldUvOffset.x + dt * 0.055f * scrollBoost) % 1f;
                    _shieldUvOffset.y = (_shieldUvOffset.y + dt * 0.095f * scrollBoost) % 1f;

                    if (_refs.ShieldShellMat.HasProperty(BaseMapId))
                        _refs.ShieldShellMat.SetTextureOffset(BaseMapId, _shieldUvOffset);
                    if (_refs.ShieldShellMat.HasProperty(MainTexId))
                        _refs.ShieldShellMat.SetTextureOffset(MainTexId, _shieldUvOffset);
                    if (_refs.ShieldShellMat.HasProperty(EmissionMapId))
                        _refs.ShieldShellMat.SetTextureOffset(EmissionMapId, _shieldUvOffset);
                }
            }
        }

        private void AimArmPivot(Transform armPivot, Vector3 worldAimPoint, float dt)
        {
            if (armPivot == null || _refs.TorsoPivot == null)
                return;

            Vector3 localDir = _refs.TorsoPivot.InverseTransformDirection((worldAimPoint - armPivot.position).normalized);
            float pitch = -Mathf.Atan2(localDir.y, Mathf.Max(0.01f, Mathf.Sqrt(localDir.x * localDir.x + localDir.z * localDir.z))) * Mathf.Rad2Deg;
            pitch = Mathf.Clamp(pitch, -42f, 38f);
            float localYaw = Mathf.Clamp(Mathf.Atan2(localDir.x, Mathf.Max(0.01f, localDir.z)) * Mathf.Rad2Deg, -14f, 14f);

            Quaternion targetLocal = Quaternion.Euler(pitch, localYaw, 0f);
            armPivot.localRotation = Quaternion.Slerp(armPivot.localRotation, targetLocal, dt * 16f);
        }
    }
}
