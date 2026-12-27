using IronReliquary.Core;
using UnityEngine;

namespace IronReliquary.Gameplay
{
    /// <summary>
    /// Monumental 3rd-person over-the-shoulder camera rig scaled automatically to chassis height (15-30m),
    /// with wall SphereCast anti-clipping, dynamic FOV boost/dash punch, spring screen shake impulses,
    /// and exact AimConvergenceMath reticle raycasting.
    /// </summary>
    public sealed class MechCameraRig : MonoBehaviour
    {
        public Camera ControlledCamera { get; private set; }
        public float Yaw { get; private set; }
        public float Pitch { get; private set; } = 8f;
        public Vector3 ConvergedAimPoint { get; private set; }
        public bool IsShowcaseMode => _isShowcaseMode;

        [SerializeField] private float mouseSensitivity = 0.18f;
        [SerializeField] private float baseFov = 66f;
        [SerializeField] private float boostFov = 77f;
        [SerializeField] private float dashFov = 84f;
        [SerializeField] private float showcaseFov = 52f;

        private MechUnitController _target;
        private float _currentFov = 66f;
        private float _shakeAmplitude;
        private Vector3 _smoothedPivotPos;
        private bool _hasInitializedPos;

        // Pre-match 3D Hangar Showcase camera state
        private bool _isShowcaseMode;
        private float _showcasePhase = 0.25f;
        private float _showcaseSmoothedHeight;
        private bool _showcaseInitialized;

        public void AttachCamera(Camera cam)
        {
            ControlledCamera = cam;
            ControlledCamera.nearClipPlane = 0.4f;
            ControlledCamera.farClipPlane = 950f;
            ControlledCamera.fieldOfView = _isShowcaseMode ? showcaseFov : baseFov;
        }

        public void SetMenuShowcaseMode(bool enabled)
        {
            if (_isShowcaseMode == enabled)
            {
                if (_isShowcaseMode && ControlledCamera != null)
                    ControlledCamera.fieldOfView = showcaseFov;
                return;
            }

            _isShowcaseMode = enabled;
            _shakeAmplitude = 0f;

            if (_isShowcaseMode)
            {
                _showcaseInitialized = false;
                _currentFov = showcaseFov;
                if (ControlledCamera != null)
                    ControlledCamera.fieldOfView = showcaseFov;
            }
            else
            {
                // Snap cleanly back to combat over-the-shoulder framing facing the enemy front
                _hasInitializedPos = false;
                Pitch = 8f;
                if (_target != null)
                {
                    Yaw = _target.TorsoForward.sqrMagnitude > 0.01f
                        ? Quaternion.LookRotation(_target.TorsoForward).eulerAngles.y
                        : 0f;
                }
                _currentFov = baseFov;
                if (ControlledCamera != null)
                    ControlledCamera.fieldOfView = baseFov;
            }
        }

        public void SetTarget(MechUnitController mech)
        {
            if (_target != null)
                _target.OnCameraImpulseRequested -= AddImpulse;

            _target = mech;
            _hasInitializedPos = false;

            if (_target != null)
            {
                _target.OnCameraImpulseRequested += AddImpulse;
                Yaw = _target.TorsoForward.sqrMagnitude > 0.01f
                    ? Quaternion.LookRotation(_target.TorsoForward).eulerAngles.y
                    : 0f;

                if (!_showcaseInitialized && _target.Chassis != null)
                {
                    _showcaseSmoothedHeight = _target.Chassis.HeightMeters;
                    _showcaseInitialized = true;
                }
            }
        }

        public void AddLookDelta(Vector2 delta)
        {
            if (_isShowcaseMode)
                return;

            Yaw += delta.x * mouseSensitivity;
            Pitch = Mathf.Clamp(Pitch - delta.y * mouseSensitivity, -42f, 58f);
        }

        public void AddImpulse(float strength)
        {
            if (_isShowcaseMode)
                return;

            _shakeAmplitude = Mathf.Min(2.4f, _shakeAmplitude + strength);
        }

        private void LateUpdate()
        {
            if (ControlledCamera == null || _target == null || _target.Chassis == null)
                return;

            if (_isShowcaseMode)
            {
                UpdateShowcaseCamera(Mathf.Min(Time.unscaledDeltaTime, 0.05f));
                return;
            }

            float dt = Time.deltaTime;
            float h = _target.Chassis.HeightMeters;

            Vector3 desiredPivot = _target.Rig != null && _target.Rig.CameraAnchor != null
                ? _target.Rig.CameraAnchor.position
                : _target.transform.position + Vector3.up * (h * 0.78f);

            if (!_hasInitializedPos)
            {
                _smoothedPivotPos = desiredPivot;
                _hasInitializedPos = true;
            }
            else
            {
                _smoothedPivotPos = Vector3.Lerp(_smoothedPivotPos, desiredPivot, 1f - Mathf.Exp(-18f * dt));
            }

            Quaternion lookRot = Quaternion.Euler(Pitch, Yaw, 0f);
            float shoulderRight = h * 0.30f;
            float shoulderUp = h * 0.12f;
            float cameraBackDist = h * 1.18f + (_target.LastTickDashing ? h * 0.16f : 0f);

            Vector3 idealOffset = lookRot * new Vector3(shoulderRight, shoulderUp, -cameraBackDist);
            Vector3 idealCamPos = _smoothedPivotPos + idealOffset;

            // Prevent camera clipping through arena pillars/walls
            Vector3 toCam = idealCamPos - _smoothedPivotPos;
            float maxDist = toCam.magnitude;
            Vector3 finalCamPos = idealCamPos;
            if (maxDist > 0.5f && Physics.SphereCast(_smoothedPivotPos, 0.65f, toCam / maxDist, out RaycastHit camHit, maxDist, ~0, QueryTriggerInteraction.Ignore))
            {
                MechUnitController hitMech = camHit.collider.GetComponentInParent<MechUnitController>();
                if (hitMech == null || hitMech != _target)
                {
                    finalCamPos = _smoothedPivotPos + (toCam / maxDist) * Mathf.Max(2.2f, camHit.distance - 0.4f);
                }
            }

            // Damped screen shake impulse (footsteps, cannon recoil, shield collapse)
            _shakeAmplitude = Mathf.Lerp(_shakeAmplitude, 0f, dt * 8.5f);
            Vector3 shakeOffset = Vector3.zero;
            if (_shakeAmplitude > 0.01f)
            {
                float t = Time.time * 42f;
                shakeOffset = new Vector3(
                    (Mathf.PerlinNoise(t, 1.3f) - 0.5f) * 2f,
                    (Mathf.PerlinNoise(3.7f, t) - 0.5f) * 2f,
                    0f) * (_shakeAmplitude * 0.55f);
            }

            ControlledCamera.transform.position = finalCamPos + lookRot * shakeOffset;
            ControlledCamera.transform.rotation = lookRot;

            // Dynamic Hawken speed FOV punch
            float targetFov = _target.LastTickDashing ? dashFov : (_target.LastTickBoosting ? boostFov : baseFov);
            _currentFov = Mathf.Lerp(_currentFov, targetFov, dt * 9f);
            ControlledCamera.fieldOfView = _currentFov;

            // Exact center-reticle convergence raycast
            UpdateConvergedAimPoint();
        }

        private void UpdateShowcaseCamera(float dt)
        {
            float targetHeight = _target.Chassis.HeightMeters;
            if (!_showcaseInitialized)
            {
                _showcaseSmoothedHeight = targetHeight;
                _showcaseInitialized = true;
            }
            else
            {
                _showcaseSmoothedHeight = Mathf.Lerp(_showcaseSmoothedHeight, targetHeight, 1f - Mathf.Exp(-7.5f * dt));
            }

            float h = _showcaseSmoothedHeight;
            _showcasePhase += dt * 0.24f;

            // Monumental sweeping front hero arc (-54 deg to +82 deg) to admire silhouette & weapons
            // without ever colliding behind the South foundry perimeter wall.
            float heroYawDeg = 14f + Mathf.Sin(_showcasePhase) * 68f;

            Vector3 forwardDir = _target.TorsoForward;
            forwardDir.y = 0f;
            if (forwardDir.sqrMagnitude < 0.001f)
                forwardDir = Vector3.forward;
            forwardDir.Normalize();

            Vector3 radialDir = Quaternion.AngleAxis(heroYawDeg, Vector3.up) * forwardDir;
            Vector3 mechBase = _target.transform.position;
            Vector3 mechCenter = mechBase + Vector3.up * (h * 0.52f);

            float orbitDist = h * 1.54f;
            float lowHeroHeight = h * 0.34f + Mathf.Sin(_showcasePhase * 1.7f) * (h * 0.025f);
            Vector3 idealCamPos = mechBase + radialDir * orbitDist + Vector3.up * lowHeroHeight;

            // Arena geometry safety anti-clipping
            Vector3 toCam = idealCamPos - mechCenter;
            float maxDist = toCam.magnitude;
            Vector3 finalCamPos = idealCamPos;
            if (maxDist > 0.5f && Physics.SphereCast(mechCenter, 0.8f, toCam / maxDist, out RaycastHit camHit, maxDist, ~0, QueryTriggerInteraction.Ignore))
            {
                MechUnitController hitMech = camHit.collider.GetComponentInParent<MechUnitController>();
                if (hitMech == null || hitMech != _target)
                {
                    finalCamPos = mechCenter + (toCam / maxDist) * Mathf.Max(h * 0.95f, camHit.distance - 0.8f);
                }
            }

            // Shift look-at point slightly to the camera's left so the Colossus stands heroically
            // right of screen center, completely unobstructed by the left-docked Command Panel.
            Vector3 toMech = (mechCenter - finalCamPos).normalized;
            Vector3 camRight = Vector3.Cross(Vector3.up, toMech).normalized;
            Vector3 lookTarget = mechCenter - camRight * (h * 0.34f);

            ControlledCamera.transform.position = finalCamPos;
            ControlledCamera.transform.rotation = Quaternion.LookRotation(lookTarget - finalCamPos, Vector3.up);
            ControlledCamera.fieldOfView = showcaseFov;
        }

        private void UpdateConvergedAimPoint()
        {
            Vector3 camPos = ControlledCamera.transform.position;
            Vector3 camFwd = ControlledCamera.transform.forward;
            Vector3 torsoPos = _target.Rig != null && _target.Rig.TorsoPivot != null
                ? _target.Rig.TorsoPivot.position
                : _target.CenterMassPosition;

            bool rayHit = false;
            Vector3 hitPoint = camPos + camFwd * 320f;

            RaycastHit[] hits = Physics.RaycastAll(camPos, camFwd, 320f, ~0, QueryTriggerInteraction.Ignore);
            float nearest = float.MaxValue;
            for (int i = 0; i < hits.Length; i++)
            {
                MechUnitController hitMech = hits[i].collider.GetComponentInParent<MechUnitController>();
                if (hitMech == _target)
                    continue;

                if (hits[i].distance < nearest)
                {
                    nearest = hits[i].distance;
                    hitPoint = hits[i].point;
                    rayHit = true;
                }
            }

            float minConv = _target.Chassis.HeightMeters * 0.75f;
            Vec3 conv = AimConvergenceMath.ComputeConvergedAimPoint(
                new Vec3(camPos.x, camPos.y, camPos.z),
                new Vec3(camFwd.x, camFwd.y, camFwd.z),
                new Vec3(torsoPos.x, torsoPos.y, torsoPos.z),
                rayHit,
                new Vec3(hitPoint.x, hitPoint.y, hitPoint.z),
                maxRange: 320f,
                minConvergenceDistance: minConv);

            ConvergedAimPoint = new Vector3(conv.X, conv.Y, conv.Z);
        }
    }
}
