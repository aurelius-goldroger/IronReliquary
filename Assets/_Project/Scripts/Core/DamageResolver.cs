using System;

namespace IronReliquary.Core
{
    public readonly struct DamageReport
    {
        public float ShieldDamage { get; }
        public float HullDamage { get; }
        public bool WasRearCrit { get; }
        public bool WasFrontalBulwarkMitigated { get; }
        public bool WasShieldCellBroken { get; }
        public bool WasShieldCollapsed { get; }
        public bool WasFatal { get; }
        public float RemainingHull { get; }

        public DamageReport(
            float shieldDamage,
            float hullDamage,
            bool wasRearCrit,
            bool wasFrontalBulwarkMitigated,
            bool wasShieldCellBroken,
            bool wasShieldCollapsed,
            bool wasFatal,
            float remainingHull)
        {
            ShieldDamage = shieldDamage;
            HullDamage = hullDamage;
            WasRearCrit = wasRearCrit;
            WasFrontalBulwarkMitigated = wasFrontalBulwarkMitigated;
            WasShieldCellBroken = wasShieldCellBroken;
            WasShieldCollapsed = wasShieldCollapsed;
            WasFatal = wasFatal;
            RemainingHull = remainingHull;
        }
    }

    /// <summary>
    /// Deterministic damage resolution combining Redline overdrive, directional rear-reactor crits,
    /// Cathedral's frontal Aegis Bulwark mitigation, layered Aegis Shields, and hull armor multipliers.
    /// </summary>
    public static class DamageResolver
    {
        public const float BulwarkFrontalMultiplier = 0.65f; // 35% frontal damage resistance
        public const float BulwarkRearExtraBonus = 0.25f;    // +25% extra rear flank vulnerability while anchored

        public static DamageReport ResolveHit(
            WeaponDefinition weapon,
            float attackerRedlineMultiplier,
            Vec3 hitFromDirectionNormalized,
            Vec3 victimForwardNormalized,
            float victimRearCritMultiplier,
            bool victimBulwarkActive,
            AegisShieldState victimShield,
            ref float victimHullHp)
        {
            if (weapon == null)
                throw new ArgumentNullException(nameof(weapon));
            if (victimShield == null)
                throw new ArgumentNullException(nameof(victimShield));

            if (victimHullHp <= 0f)
            {
                return new DamageReport(0f, 0f, false, false, false, false, false, 0f);
            }

            // hitFromDirection points from victim toward attacker.
            // dot < -0.45 means the attacker is behind the victim's back reactor.
            Vec3 flatHitFrom = new Vec3(hitFromDirectionNormalized.X, 0f, hitFromDirectionNormalized.Z).Normalized;
            Vec3 flatForward = new Vec3(victimForwardNormalized.X, 0f, victimForwardNormalized.Z).Normalized;
            float facingDot = Vec3.Dot(flatHitFrom, flatForward);

            bool isRearHit = facingDot < -0.45f;
            bool isFrontalBulwark = victimBulwarkActive && facingDot > 0.25f;

            float baseDamage = weapon.Damage * Math.Max(1f, attackerRedlineMultiplier);
            if (isFrontalBulwark)
            {
                baseDamage *= BulwarkFrontalMultiplier;
            }
            else if (isRearHit)
            {
                float rearMult = Math.Max(1f, victimRearCritMultiplier) + (victimBulwarkActive ? BulwarkRearExtraBonus : 0f);
                baseDamage *= rearMult;
            }

            ShieldDamageOutcome shieldOutcome = victimShield.ApplyIncomingDamage(
                baseDamage,
                weapon.ShieldMultiplier,
                weapon.ShieldBypassRatio);

            float hullDamage = shieldOutcome.HullOverflowRaw * Math.Max(0.1f, weapon.ArmorMultiplier);
            victimHullHp = Math.Max(0f, victimHullHp - hullDamage);
            bool fatal = victimHullHp <= 0.001f;
            if (fatal)
                victimHullHp = 0f;

            return new DamageReport(
                shieldDamage: shieldOutcome.ShieldAbsorbed,
                hullDamage: hullDamage,
                wasRearCrit: isRearHit,
                wasFrontalBulwarkMitigated: isFrontalBulwark,
                wasShieldCellBroken: shieldOutcome.CellBroken,
                wasShieldCollapsed: shieldOutcome.CollapsedNow,
                wasFatal: fatal,
                remainingHull: victimHullHp);
        }
    }
}
