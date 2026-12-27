using System;

namespace IronReliquary.Core
{
    public readonly struct ThrusterTickResult
    {
        public bool IsDashing { get; }
        public bool IsBoosting { get; }
        public bool IsHovering { get; }
        public float DashDirX { get; }
        public float DashDirZ { get; }

        public ThrusterTickResult(bool isDashing, bool isBoosting, bool isHovering, float dashDirX, float dashDirZ)
        {
            IsDashing = isDashing;
            IsBoosting = isBoosting;
            IsHovering = isHovering;
            DashDirX = dashDirX;
            DashDirZ = dashDirZ;
        }
    }

    /// <summary>
    /// Simulates Hawken-style thruster fuel, lateral dodge dashes, forward sprint boost,
    /// jump-jet hover, and Jackal's Afterburner Surge ability.
    /// </summary>
    public sealed class ThrusterFuelState
    {
        public ThrusterConfig Config { get; }
        public float CurrentFuel { get; private set; }
        public float DashCooldownRemaining { get; private set; }
        public float DashActiveRemaining { get; private set; }
        public float DashDirX { get; private set; }
        public float DashDirZ { get; private set; }
        public float TimeSinceFuelUsed { get; private set; }
        public float AfterburnerRemaining { get; private set; }

        public float NormalizedFuel => Config.MaxFuel > 0f ? CurrentFuel / Config.MaxFuel : 0f;
        public bool IsDashing => DashActiveRemaining > 0f;
        public bool IsAfterburnerActive => AfterburnerRemaining > 0f;
        public bool CanDash => DashCooldownRemaining <= 0f && !IsDashing && CurrentFuel >= Config.DashFuelCost;

        public ThrusterFuelState(ThrusterConfig config)
        {
            Config = config ?? throw new ArgumentNullException(nameof(config));
            Reset();
        }

        public void Reset()
        {
            CurrentFuel = Config.MaxFuel;
            DashCooldownRemaining = 0f;
            DashActiveRemaining = 0f;
            DashDirX = 0f;
            DashDirZ = 0f;
            TimeSinceFuelUsed = Config.FuelRegenDelay;
            AfterburnerRemaining = 0f;
        }

        public bool TryStartDash(float dirX, float dirZ)
        {
            if (!CanDash)
                return false;

            float len = (float)Math.Sqrt((dirX * dirX) + (dirZ * dirZ));
            if (len < 1e-4f)
            {
                dirX = 0f;
                dirZ = 1f;
            }
            else
            {
                dirX /= len;
                dirZ /= len;
            }

            CurrentFuel = Math.Max(0f, CurrentFuel - Config.DashFuelCost);
            TimeSinceFuelUsed = 0f;
            DashDirX = dirX;
            DashDirZ = dirZ;
            DashActiveRemaining = Config.DashDuration;
            DashCooldownRemaining = IsAfterburnerActive ? Config.DashCooldown * 0.5f : Config.DashCooldown;
            return true;
        }

        public void TriggerAfterburnerSurge(float fuelRestoreRatio, float duration)
        {
            CurrentFuel = Math.Min(Config.MaxFuel, CurrentFuel + (Config.MaxFuel * Math.Max(0f, fuelRestoreRatio)));
            AfterburnerRemaining = Math.Max(AfterburnerRemaining, duration);
            DashCooldownRemaining = Math.Min(DashCooldownRemaining, Config.DashCooldown * 0.25f);
        }

        public ThrusterTickResult Tick(float dt, bool wantsBoost, bool wantsHover, bool isGrounded, bool isBulwarkAnchored)
        {
            if (dt <= 0f)
                return new ThrusterTickResult(IsDashing, false, false, DashDirX, DashDirZ);

            if (AfterburnerRemaining > 0f)
                AfterburnerRemaining = Math.Max(0f, AfterburnerRemaining - dt);

            if (DashCooldownRemaining > 0f)
                DashCooldownRemaining = Math.Max(0f, DashCooldownRemaining - dt);

            bool usedFuel = false;

            if (DashActiveRemaining > 0f)
            {
                DashActiveRemaining = Math.Max(0f, DashActiveRemaining - dt);
                usedFuel = true;
            }

            bool isBoosting = false;
            if (!IsDashing && !isBulwarkAnchored && wantsBoost && CurrentFuel > 1f)
            {
                float cost = Config.BoostFuelPerSecond * (IsAfterburnerActive ? 0.65f : 1f) * dt;
                CurrentFuel = Math.Max(0f, CurrentFuel - cost);
                isBoosting = true;
                usedFuel = true;
            }

            bool isHovering = false;
            if (!isBulwarkAnchored && wantsHover && CurrentFuel > 1f)
            {
                float cost = Config.JumpJetFuelPerSecond * (IsAfterburnerActive ? 0.70f : 1f) * dt;
                CurrentFuel = Math.Max(0f, CurrentFuel - cost);
                isHovering = true;
                usedFuel = true;
            }

            if (usedFuel)
            {
                TimeSinceFuelUsed = 0f;
            }
            else
            {
                TimeSinceFuelUsed += dt;
                float regenDelay = isGrounded ? Config.FuelRegenDelay : Config.FuelRegenDelay * 1.45f;
                if (TimeSinceFuelUsed >= regenDelay && CurrentFuel < Config.MaxFuel)
                {
                    float rate = Config.FuelRegenPerSecond * (isGrounded ? 1f : 0.45f);
                    CurrentFuel = Math.Min(Config.MaxFuel, CurrentFuel + (rate * dt));
                }
            }

            return new ThrusterTickResult(IsDashing, isBoosting, isHovering, DashDirX, DashDirZ);
        }
    }
}
