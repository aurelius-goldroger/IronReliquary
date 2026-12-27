using System;
using System.Collections.Generic;
using IronReliquary.Core;

namespace IronReliquary.Core.Tests
{
    internal static class Program
    {
        private static int _passed;
        private static int _failed;

        private static int Main()
        {
            Console.WriteLine("=== IronReliquary.Core Test Suite ===");

            RunTest("MechCatalog_HasThreeDistinctBalancedArchetypes", MechCatalog_HasThreeDistinctBalancedArchetypes);
            RunTest("AegisShield_BreaksCells_Collapses_AndRegenerates", AegisShield_BreaksCells_Collapses_AndRegenerates);
            RunTest("AegisShield_ThermalBypass_HitsHullThroughShield", AegisShield_ThermalBypass_HitsHullThroughShield);
            RunTest("ReactorHeat_RedlineBoostsDamage_AndOverheatLocksWeapons", ReactorHeat_RedlineBoostsDamage_AndOverheatLocksWeapons);
            RunTest("ReactorHeat_CoolantPurge_ClearsHeatAndGrantsImmunity", ReactorHeat_CoolantPurge_ClearsHeatAndGrantsImmunity);
            RunTest("ThrusterFuel_DashCooldown_AndAfterburnerHalvesCooldown", ThrusterFuel_DashCooldown_AndAfterburnerHalvesCooldown);
            RunTest("DamageResolver_RearFlankCrit_AndBulwarkFrontalMitigation", DamageResolver_RearFlankCrit_AndBulwarkFrontalMitigation);
            RunTest("AimConvergence_ClampsNearCover_AndLeadsMovingTargets", AimConvergence_ClampsNearCover_AndLeadsMovingTargets);
            RunTest("MatchState7v7_HasFourteenUnits_Beacons_Respawns_AndWin", MatchState7v7_HasFourteenUnits_Beacons_Respawns_AndWin);

            Console.WriteLine($"=== Results: {_passed} passed, {_failed} failed ===");
            return _failed == 0 ? 0 : 1;
        }

        private static void RunTest(string name, Action test)
        {
            try
            {
                test();
                _passed++;
                Console.WriteLine($"[PASS] {name}");
            }
            catch (Exception ex)
            {
                _failed++;
                Console.WriteLine($"[FAIL] {name}: {ex.Message}");
            }
        }

        private static void AssertTrue(bool condition, string message)
        {
            if (!condition)
                throw new Exception(message);
        }

        private static void AssertNear(float actual, float expected, float tolerance, string message)
        {
            if (Math.Abs(actual - expected) > tolerance)
                throw new Exception($"{message} (expected {expected:F3}, got {actual:F3})");
        }

        private static void MechCatalog_HasThreeDistinctBalancedArchetypes()
        {
            AssertTrue(MechCatalog.All.Count == 3, "Expected 3 MVP archetypes.");
            AssertTrue(MechCatalog.Jackal.HeightMeters < MechCatalog.Paladin.HeightMeters, "Jackal must be shorter than Paladin.");
            AssertTrue(MechCatalog.Paladin.HeightMeters < MechCatalog.Cathedral.HeightMeters, "Paladin must be shorter than Cathedral.");
            AssertTrue(MechCatalog.Jackal.Thruster.WalkSpeed > MechCatalog.Paladin.Thruster.WalkSpeed, "Jackal must be faster than Paladin.");
            AssertTrue(MechCatalog.Cathedral.MaxHullHp > MechCatalog.Paladin.MaxHullHp, "Cathedral must have more hull than Paladin.");
            AssertTrue(MechCatalog.Jackal.ReverseJointLegs, "Jackal must use reverse-joint legs.");
        }

        private static void AegisShield_BreaksCells_Collapses_AndRegenerates()
        {
            AegisShieldState shield = new AegisShieldState(MechCatalog.Paladin.Shield); // 500 HP, 3 cells
            AssertTrue(shield.ActiveCells == 3, "Paladin should start with 3 Aegis cells.");

            ShieldDamageOutcome hit1 = shield.ApplyIncomingDamage(200f, 1.0f, 0f);
            AssertTrue(hit1.CellBroken, "200 damage should break first cell on 500/3 shield.");
            AssertTrue(!hit1.CollapsedNow, "Shield should not collapse yet.");
            AssertTrue(shield.ActiveCells == 2, "Expected 2 remaining cells.");

            ShieldDamageOutcome hit2 = shield.ApplyIncomingDamage(350f, 1.0f, 0f);
            AssertTrue(hit2.CollapsedNow, "350 damage should collapse remaining 300 shield.");
            AssertNear(hit2.HullOverflowRaw, 50f, 0.01f, "50 overflow damage should spill to hull.");
            AssertTrue(shield.IsCollapsed, "Shield should be in collapsed state.");

            // Tick past collapse delay (5.5s)
            shield.Tick(6.0f);
            AssertTrue(!shield.IsCollapsed, "Shield should recover after collapse delay.");
            AssertTrue(shield.CurrentShield > 0f, "Shield should restore partial cell upon recovery.");
        }

        private static void AegisShield_ThermalBypass_HitsHullThroughShield()
        {
            AegisShieldState shield = new AegisShieldState(MechCatalog.Cathedral.Shield);
            ShieldDamageOutcome hit = shield.ApplyIncomingDamage(100f, 1.0f, 0.50f);
            AssertNear(hit.ShieldAbsorbed, 50f, 0.01f, "Half damage absorbed by shield.");
            AssertNear(hit.HullOverflowRaw, 50f, 0.01f, "Half damage bypasses straight to hull.");
            AssertTrue(!shield.IsCollapsed, "Cathedral shield should still hold.");
        }

        private static void ReactorHeat_RedlineBoostsDamage_AndOverheatLocksWeapons()
        {
            ReactorHeatState heat = new ReactorHeatState(MechCatalog.Jackal.Reactor); // max 100
            AssertNear(heat.CurrentDamageMultiplier, 1.0f, 0.001f, "Cold reactor has 1.0x damage.");

            bool overheated = heat.AddHeat(80f);
            AssertTrue(!overheated, "80% should not overheat.");
            AssertTrue(heat.IsInRedline, "80% should enter Redline.");
            AssertNear(heat.CurrentDamageMultiplier, 1.20f, 0.001f, "Redline should grant +20% damage.");

            bool blown = heat.AddHeat(25f);
            AssertTrue(blown, "Hitting 100% must trigger Thermal Blowout.");
            AssertTrue(heat.IsOverheated && !heat.CanFireWeapon, "Overheat must lock weapons.");

            heat.Tick(2.6f);
            AssertTrue(!heat.IsOverheated && heat.CanFireWeapon, "Weapons must unlock after 2.5s.");
        }

        private static void ReactorHeat_CoolantPurge_ClearsHeatAndGrantsImmunity()
        {
            ReactorHeatState heat = new ReactorHeatState(MechCatalog.Paladin.Reactor); // max 120
            heat.AddHeat(110f);
            heat.TriggerCoolantPurge(0.50f, 3.0f);

            AssertNear(heat.CurrentHeat, 50f, 0.01f, "Coolant purge dumps 50% max heat (60).");
            AssertTrue(heat.IsHeatImmune, "Coolant purge grants heat immunity.");

            heat.AddHeat(40f);
            AssertNear(heat.CurrentHeat, 50f, 0.01f, "Heat should not rise during immunity.");
        }

        private static void ThrusterFuel_DashCooldown_AndAfterburnerHalvesCooldown()
        {
            ThrusterFuelState thrusters = new ThrusterFuelState(MechCatalog.Jackal.Thruster);
            AssertTrue(thrusters.TryStartDash(1f, 0f), "Initial dash must succeed.");
            AssertNear(thrusters.DashCooldownRemaining, 1.0f, 0.01f, "Jackal base dash CD is 1.0s.");

            thrusters.Tick(1.1f, false, false, true, false);
            thrusters.TriggerAfterburnerSurge(0.60f, 4.0f);
            AssertTrue(thrusters.TryStartDash(-1f, 0f), "Dash during Afterburner must succeed.");
            AssertNear(thrusters.DashCooldownRemaining, 0.5f, 0.01f, "Afterburner must halve dash CD.");
        }

        private static void DamageResolver_RearFlankCrit_AndBulwarkFrontalMitigation()
        {
            AegisShieldState shieldFront = new AegisShieldState(MechCatalog.Cathedral.Shield);
            float hullFront = MechCatalog.Cathedral.MaxHullHp;
            DamageReport frontalBulwark = DamageResolver.ResolveHit(
                MechCatalog.Paladin.LeftArm,
                1.0f,
                hitFromDirectionNormalized: new Vec3(0f, 0f, 1f),
                victimForwardNormalized: new Vec3(0f, 0f, 1f),
                victimRearCritMultiplier: MechCatalog.Cathedral.RearCritMultiplier,
                victimBulwarkActive: true,
                victimShield: shieldFront,
                victimHullHp: ref hullFront);
            AssertTrue(frontalBulwark.WasFrontalBulwarkMitigated, "Frontal hit during Bulwark must be mitigated.");
            AssertTrue(!frontalBulwark.WasRearCrit, "Frontal hit cannot be rear crit.");

            AegisShieldState shieldRear = new AegisShieldState(MechCatalog.Cathedral.Shield);
            float hullRear = MechCatalog.Cathedral.MaxHullHp;
            DamageReport rearBulwark = DamageResolver.ResolveHit(
                MechCatalog.Paladin.LeftArm,
                1.0f,
                hitFromDirectionNormalized: new Vec3(0f, 0f, -1f),
                victimForwardNormalized: new Vec3(0f, 0f, 1f),
                victimRearCritMultiplier: MechCatalog.Cathedral.RearCritMultiplier,
                victimBulwarkActive: true,
                victimShield: shieldRear,
                victimHullHp: ref hullRear);
            AssertTrue(rearBulwark.WasRearCrit, "Rear hit must count as rear flank crit.");
            AssertTrue(rearBulwark.ShieldDamage > frontalBulwark.ShieldDamage * 2.0f,
                "Rear crit during Bulwark must deal substantially more damage than mitigated frontal hit.");
        }

        private static void AimConvergence_ClampsNearCover_AndLeadsMovingTargets()
        {
            Vec3 aim = AimConvergenceMath.ComputeConvergedAimPoint(
                cameraOrigin: new Vec3(0f, 15f, -10f),
                cameraForward: new Vec3(0f, 0f, 1f),
                torsoOrigin: new Vec3(0f, 14f, 0f),
                rayHit: true,
                rayHitPoint: new Vec3(0f, 14f, 2f), // very close wall!
                maxRange: 250f,
                minConvergenceDistance: 12f);
            AssertNear(aim.Z, 12f, 0.01f, "Aim convergence must clamp at minimum forward distance from torso.");

            Vec3 lead = AimConvergenceMath.ComputeProjectileLeadPoint(
                shooterPosition: new Vec3(0f, 0f, 0f),
                targetPosition: new Vec3(0f, 0f, 100f),
                targetVelocity: new Vec3(20f, 0f, 0f),
                projectileSpeed: 200f);
            AssertNear(lead.X, 10f, 0.01f, "Lead point should anticipate 0.5s flight * 20 m/s = 10m.");
        }

        private static void MatchState7v7_HasFourteenUnits_Beacons_Respawns_AndWin()
        {
            MatchState7v7 match = new MatchState7v7(MechArchetypeId.Jackal);
            AssertTrue(match.Participants.Count == 14, "7v7 match must have 14 total participants.");
            AssertTrue(match.CountAlive(TeamId.Blue) == 7, "Blue team starts with 7 alive.");
            AssertTrue(match.CountAlive(TeamId.Red) == 7, "Red team starts with 7 alive.");
            AssertTrue(match.Participants[0].IsPlayer && match.Participants[0].Archetype == MechArchetypeId.Jackal,
                "Slot 0 must be Player with selected archetype.");

            // Capture Bravo beacon for Blue
            match.Beacons[1].TickCapture(blueCount: 2, redCount: 0, dt: 3.0f);
            AssertTrue(match.Beacons[1].Owner == BeaconOwner.Blue, "Bravo beacon should flip to Blue.");

            // Record a kill and verify respawn timer
            match.RecordDestruction(killerSlot: 0, victimSlot: 7, weaponName: "Plasma Solar");
            AssertTrue(match.BlueKills == 1 && match.BlueScore >= 10f, "Blue should gain 1 kill and 10 points.");
            AssertTrue(match.CountAlive(TeamId.Red) == 6, "Red should have 6 alive immediately after kill.");

            List<int> respawned = new List<int>();
            match.Tick(5.2f, respawned);
            AssertTrue(respawned.Contains(7), "Slot 7 should respawn after 5s.");
            AssertTrue(match.CountAlive(TeamId.Red) == 7, "Red should be back to 7 alive.");
            AssertTrue(match.BlueScore > 20f, "Blue should earn passive beacon score during tick.");
        }
    }
}
