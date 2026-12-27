using System.Collections.Generic;
using IronReliquary.Core;
using NUnit.Framework;

namespace IronReliquary.Tests.EditMode
{
    public sealed class CoreSimulationTests
    {
        [Test]
        public void MatchState7v7_InitializesFourteenParticipants()
        {
            MatchState7v7 match = new MatchState7v7(MechArchetypeId.Paladin);
            Assert.AreEqual(14, match.Participants.Count);
            Assert.AreEqual(7, match.CountAlive(TeamId.Blue));
            Assert.AreEqual(7, match.CountAlive(TeamId.Red));
        }

        [Test]
        public void AegisShield_CollapsesAndRecovers()
        {
            AegisShieldState shield = new AegisShieldState(MechCatalog.Paladin.Shield);
            ShieldDamageOutcome outcome = shield.ApplyIncomingDamage(600f, 1f, 0f);
            Assert.IsTrue(outcome.CollapsedNow);
            Assert.AreEqual(100f, outcome.HullOverflowRaw, 0.01f);
            shield.Tick(6f);
            Assert.IsFalse(shield.IsCollapsed);
            Assert.Greater(shield.CurrentShield, 0f);
        }

        [Test]
        public void ReactorHeat_RedlineAndOverheatWorkDeterministically()
        {
            ReactorHeatState heat = new ReactorHeatState(MechCatalog.Jackal.Reactor);
            heat.AddHeat(80f);
            Assert.IsTrue(heat.IsInRedline);
            Assert.AreEqual(1.20f, heat.CurrentDamageMultiplier, 0.001f);
            Assert.IsTrue(heat.AddHeat(25f));
            Assert.IsTrue(heat.IsOverheated);
            Assert.IsFalse(heat.CanFireWeapon);
        }

        [Test]
        public void MatchState7v7_RespawnsEliminatedUnits()
        {
            MatchState7v7 match = new MatchState7v7(MechArchetypeId.Cathedral);
            match.RecordDestruction(0, 8, "Lança Vulcânica");
            List<int> ready = new List<int>();
            match.Tick(5.5f, ready);
            Assert.Contains(8, ready);
        }
    }
}
