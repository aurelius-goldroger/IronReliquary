using System;

namespace IronReliquary.Core
{
    /// <summary>
    /// Simulates Furnace Core reactor heat with Redline Overdrive (75-99% -> +20% weapon damage),
    /// active manual venting, Coolant Purge immunity, and 2.5s overheat weapon lock.
    /// </summary>
    public sealed class ReactorHeatState
    {
        public ReactorHeatConfig Config { get; }
        public float CurrentHeat { get; private set; }
        public bool IsOverheated { get; private set; }
        public float OverheatTimerRemaining { get; private set; }
        public bool IsManualVenting { get; private set; }
        public float HeatImmunityRemaining { get; private set; }
        public float CoolingDelayRemaining { get; private set; }

        public float NormalizedHeat => Config.MaxHeat > 0f ? CurrentHeat / Config.MaxHeat : 0f;
        public bool IsInRedline => !IsOverheated && NormalizedHeat >= Config.RedlineThresholdRatio;
        public bool IsHeatImmune => HeatImmunityRemaining > 0f;
        public bool CanFireWeapon => !IsOverheated && !IsManualVenting;
        public float CurrentDamageMultiplier => IsInRedline ? Config.RedlineDamageMultiplier : 1.0f;

        public ReactorHeatState(ReactorHeatConfig config)
        {
            Config = config ?? throw new ArgumentNullException(nameof(config));
            Reset();
        }

        public void Reset()
        {
            CurrentHeat = 0f;
            IsOverheated = false;
            OverheatTimerRemaining = 0f;
            IsManualVenting = false;
            HeatImmunityRemaining = 0f;
            CoolingDelayRemaining = 0f;
        }

        /// <summary>
        /// Adds weapon/ability heat. Returns true on the exact call that triggers Thermal Blowout (100% heat).
        /// </summary>
        public bool AddHeat(float amount)
        {
            if (amount <= 0f || IsHeatImmune)
                return false;

            IsManualVenting = false;
            CoolingDelayRemaining = 0.35f;
            CurrentHeat = Math.Min(Config.MaxHeat, CurrentHeat + amount);

            if (CurrentHeat >= Config.MaxHeat && !IsOverheated)
            {
                IsOverheated = true;
                OverheatTimerRemaining = Config.OverheatLockDuration;
                return true;
            }

            return false;
        }

        public void SetManualVenting(bool wantsVent)
        {
            if (IsOverheated || CurrentHeat <= 0.1f)
            {
                IsManualVenting = false;
                return;
            }

            IsManualVenting = wantsVent;
        }

        public void TriggerCoolantPurge(float dumpFraction, float immunityDuration)
        {
            float clampedFraction = Math.Max(0f, Math.Min(1f, dumpFraction));
            CurrentHeat = Math.Max(0f, CurrentHeat - (Config.MaxHeat * clampedFraction));
            IsOverheated = false;
            OverheatTimerRemaining = 0f;
            IsManualVenting = false;
            HeatImmunityRemaining = Math.Max(HeatImmunityRemaining, immunityDuration);
        }

        public void Tick(float dt)
        {
            if (dt <= 0f)
                return;

            if (HeatImmunityRemaining > 0f)
            {
                HeatImmunityRemaining = Math.Max(0f, HeatImmunityRemaining - dt);
            }

            if (IsOverheated)
            {
                OverheatTimerRemaining -= dt;
                float lockoutCoolRate = (Config.MaxHeat * 0.65f) / Math.Max(0.1f, Config.OverheatLockDuration);
                CurrentHeat = Math.Max(0f, CurrentHeat - (lockoutCoolRate * dt));

                if (OverheatTimerRemaining <= 0f)
                {
                    IsOverheated = false;
                    OverheatTimerRemaining = 0f;
                }
                return;
            }

            if (IsManualVenting)
            {
                CurrentHeat = Math.Max(0f, CurrentHeat - (Config.ManualVentCoolPerSecond * dt));
                if (CurrentHeat <= 0.01f)
                {
                    CurrentHeat = 0f;
                    IsManualVenting = false;
                }
                return;
            }

            if (CoolingDelayRemaining > 0f)
            {
                CoolingDelayRemaining = Math.Max(0f, CoolingDelayRemaining - dt);
                return;
            }

            if (CurrentHeat > 0f)
            {
                CurrentHeat = Math.Max(0f, CurrentHeat - (Config.PassiveCoolPerSecond * dt));
            }
        }
    }
}
