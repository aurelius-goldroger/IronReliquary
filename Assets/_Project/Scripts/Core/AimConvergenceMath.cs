using System;

namespace IronReliquary.Core
{
    /// <summary>
    /// Third-person reticle convergence math (prevents cross-eyed barrels on nearby cover)
    /// and first-order projectile lead calculation for AI bots.
    /// </summary>
    public static class AimConvergenceMath
    {
        public static Vec3 ComputeConvergedAimPoint(
            Vec3 cameraOrigin,
            Vec3 cameraForward,
            Vec3 torsoOrigin,
            bool rayHit,
            Vec3 rayHitPoint,
            float maxRange,
            float minConvergenceDistance)
        {
            Vec3 forward = cameraForward.Normalized;
            if (forward.SqrMagnitude < 1e-6f)
                forward = Vec3.Forward;

            Vec3 candidate = rayHit ? rayHitPoint : cameraOrigin + (forward * maxRange);

            float forwardDistFromTorso = Vec3.Dot(candidate - torsoOrigin, forward);
            if (forwardDistFromTorso < minConvergenceDistance)
            {
                float torsoAlongCam = Math.Max(0f, Vec3.Dot(torsoOrigin - cameraOrigin, forward));
                return cameraOrigin + (forward * (torsoAlongCam + minConvergenceDistance));
            }

            return candidate;
        }

        public static Vec3 ComputeProjectileLeadPoint(
            Vec3 shooterPosition,
            Vec3 targetPosition,
            Vec3 targetVelocity,
            float projectileSpeed,
            float maxLeadSeconds = 1.75f)
        {
            if (projectileSpeed <= 1f)
                return targetPosition;

            float dist = Vec3.Distance(shooterPosition, targetPosition);
            float flightTime = Math.Min(maxLeadSeconds, dist / projectileSpeed);
            return targetPosition + (targetVelocity * flightTime);
        }
    }
}
