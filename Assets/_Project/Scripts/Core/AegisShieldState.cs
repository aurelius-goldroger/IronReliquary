using System;

namespace IronReliquary.Core
{
    public readonly struct ShieldDamageOutcome
    {
        public float ShieldAbsorbed { get; }
        public float HullOverflowRaw { get; }
        public bool CellBroken { get; }
        public bool CollapsedNow { get; }

        public ShieldDamageOutcome(float shieldAbsorbed, float hullOverflowRaw, bool cellBroken, bool collapsedNow)
        {
            ShieldAbsorbed = shieldAbsorbed;
            HullOverflowRaw = hullOverflowRaw;
            CellBroken = cellBroken;
            CollapsedNow = collapsedNow;
        }
    }

    /// <summary>
    /// Simulates Titan-inspired layered Aegis Shields with discrete cells,
    /// shield bypass support for close-range thermal/melee weapons, and collapse windows.
    /// </summary>
    public sealed class AegisShieldState
    {
        public AegisShieldConfig Config { get; }
        public float CurrentShield { get; private set; }
        public bool IsCollapsed { get; private set; }
        public float TimeSinceLastHit { get; private set; }
        public float CollapseTimerRemaining { get; private set; }

        public float NormalizedShield => Config.MaxShield > 0f ? CurrentShield / Config.MaxShield : 0f;

        public int ActiveCells
        {
            get
            {
                if (CurrentShield <= 0.001f || Config.CellCount <= 0)
                    return 0;
                return Math.Min(Config.CellCount, (int)Math.Ceiling(CurrentShield / Config.CellCapacity));
            }
        }

        public AegisShieldState(AegisShieldConfig config)
        {
            Config = config ?? throw new ArgumentNullException(nameof(config));
            Reset();
        }

        public void Reset()
        {
            CurrentShield = Config.MaxShield;
            IsCollapsed = false;
            TimeSinceLastHit = Config.RegenDelaySeconds;
            CollapseTimerRemaining = 0f;
        }

        public void GrantRegenKick(float fractionOfMax)
        {
            if (fractionOfMax <= 0f)
                return;

            CurrentShield = Math.Min(Config.MaxShield, CurrentShield + (Config.MaxShield * fractionOfMax));
            if (CurrentShield > 0f)
            {
                IsCollapsed = false;
                CollapseTimerRemaining = 0f;
            }
        }

        public ShieldDamageOutcome ApplyIncomingDamage(float rawDamage, float shieldMultiplier, float bypassRatio)
        {
            if (rawDamage <= 0f)
                return new ShieldDamageOutcome(0f, 0f, false, false);

            TimeSinceLastHit = 0f;

            float clampedBypass = Math.Max(0f, Math.Min(1f, bypassRatio));
            float directBypassRaw = rawDamage * clampedBypass;
            float shieldPortionRaw = rawDamage - directBypassRaw;

            if (CurrentShield <= 0.001f || IsCollapsed)
            {
                return new ShieldDamageOutcome(0f, rawDamage, false, false);
            }

            int cellsBefore = ActiveCells;
            float effectiveShieldMult = Math.Max(0.05f, shieldMultiplier);
            float effectiveShieldDamage = shieldPortionRaw * effectiveShieldMult;

            float absorbedEffective;
            float overflowRaw = directBypassRaw;
            bool collapsedNow = false;

            if (effectiveShieldDamage >= CurrentShield)
            {
                absorbedEffective = CurrentShield;
                float leftoverEffective = effectiveShieldDamage - CurrentShield;
                overflowRaw += leftoverEffective / effectiveShieldMult;
                CurrentShield = 0f;
                IsCollapsed = true;
                CollapseTimerRemaining = Config.CollapseDelaySeconds;
                collapsedNow = true;
            }
            else
            {
                absorbedEffective = effectiveShieldDamage;
                CurrentShield -= effectiveShieldDamage;
            }

            int cellsAfter = ActiveCells;
            bool cellBroken = cellsAfter < cellsBefore;

            return new ShieldDamageOutcome(absorbedEffective, overflowRaw, cellBroken, collapsedNow);
        }

        public void Tick(float dt, bool rapidRegenBoost = false)
        {
            if (dt <= 0f)
                return;

            TimeSinceLastHit += dt;

            if (IsCollapsed)
            {
                CollapseTimerRemaining -= dt * (rapidRegenBoost ? 1.5f : 1f);
                if (CollapseTimerRemaining <= 0f)
                {
                    IsCollapsed = false;
                    CollapseTimerRemaining = 0f;
                    CurrentShield = Math.Min(Config.MaxShield, Config.CellCapacity * 0.5f);
                }
                return;
            }

            float requiredDelay = rapidRegenBoost ? Config.RegenDelaySeconds * 0.4f : Config.RegenDelaySeconds;
            if (TimeSinceLastHit >= requiredDelay && CurrentShield < Config.MaxShield)
            {
                float rate = Config.RegenPerSecond * (rapidRegenBoost ? 1.8f : 1f);
                CurrentShield = Math.Min(Config.MaxShield, CurrentShield + (rate * dt));
            }
        }
    }
}
