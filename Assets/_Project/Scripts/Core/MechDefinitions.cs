namespace IronReliquary.Core
{
    public sealed class WeaponDefinition
    {
        public string Id { get; }
        public string DisplayName { get; }
        public HardpointSlot Slot { get; }
        public WeaponFireMode FireMode { get; }
        public float Damage { get; }
        public float ShieldMultiplier { get; }
        public float ArmorMultiplier { get; }
        public float ShieldBypassRatio { get; }
        public float FireInterval { get; }
        public float ChargeTime { get; }
        public float HeatPerShot { get; }
        public float ProjectileSpeed { get; }
        public float SplashRadius { get; }
        public int BurstCount { get; }
        public float Cooldown { get; }
        public float Range { get; }
        public float SpreadDegrees { get; }
        public float RecoilImpulse { get; }

        public WeaponDefinition(
            string id,
            string displayName,
            HardpointSlot slot,
            WeaponFireMode fireMode,
            float damage,
            float shieldMultiplier,
            float armorMultiplier,
            float shieldBypassRatio,
            float fireInterval,
            float chargeTime,
            float heatPerShot,
            float projectileSpeed,
            float splashRadius,
            int burstCount,
            float cooldown,
            float range,
            float spreadDegrees,
            float recoilImpulse)
        {
            Id = id;
            DisplayName = displayName;
            Slot = slot;
            FireMode = fireMode;
            Damage = damage;
            ShieldMultiplier = shieldMultiplier;
            ArmorMultiplier = armorMultiplier;
            ShieldBypassRatio = shieldBypassRatio;
            FireInterval = fireInterval;
            ChargeTime = chargeTime;
            HeatPerShot = heatPerShot;
            ProjectileSpeed = projectileSpeed;
            SplashRadius = splashRadius;
            BurstCount = burstCount;
            Cooldown = cooldown;
            Range = range;
            SpreadDegrees = spreadDegrees;
            RecoilImpulse = recoilImpulse;
        }
    }

    public sealed class AegisShieldConfig
    {
        public float MaxShield { get; }
        public int CellCount { get; }
        public float RegenDelaySeconds { get; }
        public float CollapseDelaySeconds { get; }
        public float RegenPerSecond { get; }

        public float CellCapacity => CellCount > 0 ? MaxShield / CellCount : MaxShield;

        public AegisShieldConfig(
            float maxShield,
            int cellCount,
            float regenDelaySeconds,
            float collapseDelaySeconds,
            float regenPerSecond)
        {
            MaxShield = maxShield;
            CellCount = cellCount;
            RegenDelaySeconds = regenDelaySeconds;
            CollapseDelaySeconds = collapseDelaySeconds;
            RegenPerSecond = regenPerSecond;
        }
    }

    public sealed class ReactorHeatConfig
    {
        public float MaxHeat { get; }
        public float PassiveCoolPerSecond { get; }
        public float ManualVentCoolPerSecond { get; }
        public float RedlineThresholdRatio { get; }
        public float RedlineDamageMultiplier { get; }
        public float OverheatLockDuration { get; }
        public float OverheatSteamDamage { get; }
        public float OverheatSteamRadius { get; }

        public ReactorHeatConfig(
            float maxHeat,
            float passiveCoolPerSecond,
            float manualVentCoolPerSecond,
            float redlineThresholdRatio = 0.75f,
            float redlineDamageMultiplier = 1.20f,
            float overheatLockDuration = 2.5f,
            float overheatSteamDamage = 45f,
            float overheatSteamRadius = 14f)
        {
            MaxHeat = maxHeat;
            PassiveCoolPerSecond = passiveCoolPerSecond;
            ManualVentCoolPerSecond = manualVentCoolPerSecond;
            RedlineThresholdRatio = redlineThresholdRatio;
            RedlineDamageMultiplier = redlineDamageMultiplier;
            OverheatLockDuration = overheatLockDuration;
            OverheatSteamDamage = overheatSteamDamage;
            OverheatSteamRadius = overheatSteamRadius;
        }
    }

    public sealed class ThrusterConfig
    {
        public float MaxFuel { get; }
        public float WalkSpeed { get; }
        public float StrafeMultiplier { get; }
        public float BoostSpeed { get; }
        public float BoostFuelPerSecond { get; }
        public float DashImpulseSpeed { get; }
        public float DashDuration { get; }
        public float DashFuelCost { get; }
        public float DashCooldown { get; }
        public float JumpJetAcceleration { get; }
        public float MaxHoverVerticalSpeed { get; }
        public float JumpJetFuelPerSecond { get; }
        public float FuelRegenDelay { get; }
        public float FuelRegenPerSecond { get; }

        public ThrusterConfig(
            float maxFuel,
            float walkSpeed,
            float strafeMultiplier,
            float boostSpeed,
            float boostFuelPerSecond,
            float dashImpulseSpeed,
            float dashDuration,
            float dashFuelCost,
            float dashCooldown,
            float jumpJetAcceleration,
            float maxHoverVerticalSpeed,
            float jumpJetFuelPerSecond,
            float fuelRegenDelay,
            float fuelRegenPerSecond)
        {
            MaxFuel = maxFuel;
            WalkSpeed = walkSpeed;
            StrafeMultiplier = strafeMultiplier;
            BoostSpeed = boostSpeed;
            BoostFuelPerSecond = boostFuelPerSecond;
            DashImpulseSpeed = dashImpulseSpeed;
            DashDuration = dashDuration;
            DashFuelCost = dashFuelCost;
            DashCooldown = dashCooldown;
            JumpJetAcceleration = jumpJetAcceleration;
            MaxHoverVerticalSpeed = maxHoverVerticalSpeed;
            JumpJetFuelPerSecond = jumpJetFuelPerSecond;
            FuelRegenDelay = fuelRegenDelay;
            FuelRegenPerSecond = fuelRegenPerSecond;
        }
    }

    public sealed class SignatureAbilityConfig
    {
        public SignatureAbilityType Type { get; }
        public string DisplayName { get; }
        public float Cooldown { get; }
        public float Duration { get; }

        public SignatureAbilityConfig(
            SignatureAbilityType type,
            string displayName,
            float cooldown,
            float duration)
        {
            Type = type;
            DisplayName = displayName;
            Cooldown = cooldown;
            Duration = duration;
        }
    }

    public sealed class MechChassisDefinition
    {
        public MechArchetypeId ArchetypeId { get; }
        public string ClassTitle { get; }
        public string Callsign { get; }
        public string RoleSummary { get; }
        public float HeightMeters { get; }
        public float ColliderRadius { get; }
        public float TorsoTurnSpeedDegPerSec { get; }
        public float MaxHullHp { get; }
        public float RearCritMultiplier { get; }
        public float PreferredCombatRange { get; }
        public bool ReverseJointLegs { get; }

        public WeaponDefinition LeftArm { get; }
        public WeaponDefinition RightArm { get; }
        public WeaponDefinition Carapace { get; }
        public AegisShieldConfig Shield { get; }
        public ReactorHeatConfig Reactor { get; }
        public ThrusterConfig Thruster { get; }
        public SignatureAbilityConfig Ability { get; }

        public MechChassisDefinition(
            MechArchetypeId archetypeId,
            string classTitle,
            string callsign,
            string roleSummary,
            float heightMeters,
            float colliderRadius,
            float torsoTurnSpeedDegPerSec,
            float maxHullHp,
            float rearCritMultiplier,
            float preferredCombatRange,
            bool reverseJointLegs,
            WeaponDefinition leftArm,
            WeaponDefinition rightArm,
            WeaponDefinition carapace,
            AegisShieldConfig shield,
            ReactorHeatConfig reactor,
            ThrusterConfig thruster,
            SignatureAbilityConfig ability)
        {
            ArchetypeId = archetypeId;
            ClassTitle = classTitle;
            Callsign = callsign;
            RoleSummary = roleSummary;
            HeightMeters = heightMeters;
            ColliderRadius = colliderRadius;
            TorsoTurnSpeedDegPerSec = torsoTurnSpeedDegPerSec;
            MaxHullHp = maxHullHp;
            RearCritMultiplier = rearCritMultiplier;
            PreferredCombatRange = preferredCombatRange;
            ReverseJointLegs = reverseJointLegs;
            LeftArm = leftArm;
            RightArm = rightArm;
            Carapace = carapace;
            Shield = shield;
            Reactor = reactor;
            Thruster = thruster;
            Ability = ability;
        }
    }
}
