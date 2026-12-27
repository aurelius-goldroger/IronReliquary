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

        [SerializeField] private float mouseSensitivity = 0.18f;
        [SerializeField] private float baseFov = 66f;
        [SerializeField] private float boostFov = 77f;
        [SerializeField] private float dashFov = 84f;

        private MechUnitController _target;
        private float _currentFov = 66f;
        private float _shakeAmplitude;
        private Vector3 _smoothedPivotPos;
        private bool _hasInitializedPos;

        public void AttachCamera(Camera cam)
        {
            ControlledCamera = cam;
            ControlledCamera.nearClipPlane = 0.4f;
            ControlledCamera.farClipPlane = 950f;
            ControlledCamera.fieldOfView = baseFov;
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
            }
        }

        public void AddLookDelta(Vector2 delta)
        {
            Yaw += delta.x * mouseSensitivity;
            Pitch = Mathf.Clamp(Pitch - delta.y * mouseSensitivity, -42f, 58f);
        }

        public void AddImpulse(float strength)
        {
            _shakeAmplitude = Mathf.Min(2.4f, _shakeAmplitude + strength);
        }

        private void LateUpdate()
        {
            if (ControlledCamera == null || _target == null || _target.Chassis == null)
                return;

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
