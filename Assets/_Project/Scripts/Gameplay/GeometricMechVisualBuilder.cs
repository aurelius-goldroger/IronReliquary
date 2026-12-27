using IronReliquary.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace IronReliquary.Gameplay
{
    public sealed class MechVisualRigRefs
    {
        public Transform LowerBodyPivot;
        public Transform PelvisPivot;
        public Transform LeftHip;
        public Transform LeftKnee;
        public Transform RightHip;
        public Transform RightKnee;

        public Transform TorsoPivot;
        public Transform LeftArmPivot;
        public Transform RightArmPivot;
        public Transform LeftMuzzle;
        public Transform RightMuzzle;
        public Transform LeftBarrelVisual;
        public Transform RightBarrelVisual;
        public Transform[] CarapaceMuzzles;

        public Transform[] ThrusterFlames;
        public Material ReactorVentMat;
        public Renderer ShieldShellRenderer;
        public Material ShieldShellMat;

        public Transform CameraAnchor;
        public Transform WorldBarAnchor;
        public bool ReverseJoint;

        // Secondary mechanical animation pivots
        public Transform SpinningBarrelPivot;
        public Transform RearTurbinePivot;
        public Transform ChainsawPivot;
    }

    /// <summary>
    /// Assembles articulated grimdark Knight/Titan mech silhouettes using procedural meshes and PBR materials:
    /// Jackal (15m digitigrade hound-knight), Paladin (22m hero vaulted knight-colossus),
    /// and Cathedral (30m twin-spire walking siege fortress).
    /// 100% IP-original gothic iron trim, chevrons, heraldic plates, brass hydraulics, and zero external FBX dependencies.
    /// </summary>
    public static class GeometricMechVisualBuilder
    {
        private struct MechPalette
        {
            public Material Armor;
            public Material ArmorDark;
            public Material Trim;
            public Material Endo;
            public Material DarkIron;
            public Material GunMetal;
            public Material Brass;
            public Material Copper;
            public Material PerforatedSteel;
            public Material Hazard;
            public Material Heraldry;
            public Material Visor;
            public Material Plasma;
            public Material Flame;
            public Material Reactor;
        }

        private struct MechMeshes
        {
            public Mesh DomedCarapace;
            public Mesh CurvedPauldron;
            public Mesh ArmoredHelm;
            public Mesh ChamferedBox;
            public Mesh HydraulicCylinder;
            public Mesh ChainswordBlade;
            public Mesh GunShield;
            public Mesh ArmoredToe;
            public Mesh GothicArch;
            public Mesh SpireButtress;
        }

        public static MechVisualRigRefs Build(Transform root, MechChassisDefinition chassis, TeamId team)
        {
            MechVisualRigRefs refs = new MechVisualRigRefs
            {
                ReverseJoint = chassis.ReverseJointLegs
            };

            MechPalette pal = BuildPalette(chassis.ArchetypeId, team);
            refs.ReactorVentMat = pal.Reactor;
            MechMeshes meshes = FetchMeshes();

            // Proportions scaled cleanly to chassis height (15m / 22m / 30m)
            float h = chassis.HeightMeters;
            float hipHeightRatio = chassis.ArchetypeId == MechArchetypeId.Jackal
                ? 0.48f
                : (chassis.ArchetypeId == MechArchetypeId.Cathedral ? 0.44f : 0.46f);
            float legSpreadRatio = chassis.ArchetypeId == MechArchetypeId.Cathedral ? 0.19f : 0.165f;

            float hipHeight = h * hipHeightRatio;
            float legSpread = h * legSpreadRatio;
            float torsoHeight = hipHeight + h * 0.065f;

            refs.LowerBodyPivot = CreatePivot(root, "LowerBodyPivot", Vector3.zero);
            refs.PelvisPivot = CreatePivot(refs.LowerBodyPivot, "PelvisPivot", new Vector3(0f, hipHeight, 0f));

            // Exposed metallic endoskeleton pelvis, waist turntable & heraldic groin banner
            BuildPelvisAndWaist(refs.PelvisPivot, h, legSpread, chassis.ArchetypeId, pal, meshes);

            // Articulated mechanical legs with brass hydraulic pistons & multi-toed armored feet
            BuildLeg(
                refs.PelvisPivot, "LeftLeg", -legSpread, hipHeight, h,
                chassis.ArchetypeId, chassis.ReverseJointLegs, pal, meshes,
                out refs.LeftHip, out refs.LeftKnee);
            BuildLeg(
                refs.PelvisPivot, "RightLeg", legSpread, hipHeight, h,
                chassis.ArchetypeId, chassis.ReverseJointLegs, pal, meshes,
                out refs.RightHip, out refs.RightKnee);

            // Upper Torso Pivot (decoupled Yaw)
            refs.TorsoPivot = CreatePivot(root, "TorsoPivot", new Vector3(0f, torsoHeight, 0f));

            // Chassis-specific Knight / Titan upper assembly
            switch (chassis.ArchetypeId)
            {
                case MechArchetypeId.Jackal:
                    BuildJackalUpper(refs, h, pal, meshes);
                    break;
                case MechArchetypeId.Cathedral:
                    BuildCathedralUpper(refs, h, pal, meshes);
                    break;
                default:
                    BuildPaladinUpper(refs, h, pal, meshes);
                    break;
            }

            // Hexagonal Aegis Shield translucent sphere enveloping the mech torso
            BuildAegisShieldShell(refs, h, chassis.ArchetypeId, team);

            // Camera & Floating World Health Bar anchors
            refs.CameraAnchor = CreatePivot(root, "CameraAnchor", new Vector3(0f, h * 0.78f, 0f));
            refs.WorldBarAnchor = CreatePivot(root, "WorldBarAnchor", new Vector3(0f, h * 1.18f, 0f));

            return refs;
        }

        private static MechPalette BuildPalette(MechArchetypeId archetype, TeamId team)
        {
            Texture2D armorAlbedo = ProceduralTextureBank.GetArmorAlbedo();
            Texture2D armorNormal = ProceduralTextureBank.GetArmorNormal();
            Texture2D hazardAlbedo = ProceduralTextureBank.GetHazardStripeAlbedo();
            Texture2D perfAlbedo = ProceduralTextureBank.GetPerforatedMetalAlbedo();

            // Distinct Grimdark Faction Palettes:
            // Blue Team (Ordo Ferrum): deep weathered imperial cobalt-teal + antique gold/silver trim + bright steel endo
            // Red Team (Legio Cineris): dark blood-crimson / iron-oxblood + burnished bronze trim + blackened steel endo
            Color armorCol = team == TeamId.Blue
                ? new Color(0.14f, 0.34f, 0.46f)
                : new Color(0.54f, 0.12f, 0.11f);
            Color armorDarkCol = new Color(armorCol.r * 0.65f, armorCol.g * 0.65f, armorCol.b * 0.65f, 1f);
            Color trimCol = team == TeamId.Blue
                ? new Color(0.78f, 0.68f, 0.40f)
                : new Color(0.76f, 0.52f, 0.26f);
            Color endoCol = team == TeamId.Blue
                ? new Color(0.42f, 0.45f, 0.50f)
                : new Color(0.30f, 0.31f, 0.34f);
            Color visorCol = team == TeamId.Blue
                ? new Color(0.18f, 0.90f, 1.0f)
                : new Color(1.0f, 0.30f, 0.10f);
            Color plasmaCol = team == TeamId.Blue
                ? new Color(0.26f, 0.84f, 1.0f)
                : new Color(1.0f, 0.48f, 0.12f);
            Color heraldryCol = team == TeamId.Blue
                ? new Color(0.84f, 0.79f, 0.66f)
                : new Color(0.19f, 0.15f, 0.14f);

            string teamKey = team.ToString();
            string unitKey = $"{archetype}_{teamKey}";

            return new MechPalette
            {
                Armor = MaterialFactory.GetTexturedOpaque(
                    $"{teamKey}_Armor", armorCol, armorAlbedo, armorNormal, 0.48f, 0.46f, new Vector2(2f, 2f), 1.1f),
                ArmorDark = MaterialFactory.GetTexturedOpaque(
                    $"{teamKey}_ArmorDark", armorDarkCol, armorAlbedo, armorNormal, 0.52f, 0.42f, new Vector2(2f, 2f), 1.0f),
                Trim = MaterialFactory.GetTexturedOpaque(
                    $"{teamKey}_Trim", trimCol, armorAlbedo, armorNormal, 0.85f, 0.64f, new Vector2(1.5f, 1.5f), 0.55f),
                Endo = MaterialFactory.GetTexturedOpaque(
                    $"{teamKey}_Endo", endoCol, armorAlbedo, armorNormal, 0.78f, 0.48f, new Vector2(2f, 2f), 0.85f),
                DarkIron = MaterialFactory.GetTexturedOpaque(
                    "Mech_DarkIron", new Color(0.16f, 0.17f, 0.20f), armorAlbedo, armorNormal, 0.72f, 0.36f, new Vector2(2f, 2f), 0.9f),
                GunMetal = MaterialFactory.GetTexturedOpaque(
                    "Mech_GunMetal", new Color(0.24f, 0.26f, 0.30f), armorAlbedo, armorNormal, 0.82f, 0.50f, new Vector2(2f, 2f), 0.75f),
                Brass = MaterialFactory.GetOpaque(
                    "Mech_BurnishedBrass", new Color(0.80f, 0.62f, 0.24f), 0.88f, 0.68f),
                Copper = MaterialFactory.GetTexturedOpaque(
                    "Mech_CopperShroud", new Color(0.68f, 0.36f, 0.20f), perfAlbedo, armorNormal, 0.82f, 0.52f, new Vector2(2.5f, 2.5f), 0.9f),
                PerforatedSteel = MaterialFactory.GetTexturedOpaque(
                    "Mech_PerforatedSteel", new Color(0.32f, 0.34f, 0.38f), perfAlbedo, armorNormal, 0.76f, 0.44f, new Vector2(2f, 2f), 0.85f),
                Hazard = MaterialFactory.GetTexturedOpaque(
                    "Mech_HazardStripe", new Color(0.94f, 0.90f, 0.82f), hazardAlbedo, armorNormal, 0.34f, 0.40f, new Vector2(1.5f, 1.5f), 0.7f),
                Heraldry = MaterialFactory.GetTexturedOpaque(
                    $"{teamKey}_Heraldry", heraldryCol, armorAlbedo, armorNormal, 0.28f, 0.42f, new Vector2(1f, 1f), 0.5f),
                Visor = MaterialFactory.GetEmissive($"{teamKey}_Visor", visorCol, 3.2f),
                Plasma = MaterialFactory.GetEmissive($"{teamKey}_Plasma", plasmaCol, 2.8f),
                Flame = MaterialFactory.GetEmissive("Mech_ThrusterFlame", new Color(0.32f, 0.78f, 1.0f), 3.4f),
                Reactor = MaterialFactory.CreateEmissiveInstance($"{unitKey}_ReactorVent", new Color(0.95f, 0.36f, 0.08f), 1.0f)
            };
        }

        private static MechMeshes FetchMeshes()
        {
            return new MechMeshes
            {
                DomedCarapace = ProceduralMeshLibrary.GetDomedCarapaceMesh(),
                CurvedPauldron = ProceduralMeshLibrary.GetCurvedPauldronMesh(),
                ArmoredHelm = ProceduralMeshLibrary.GetArmoredHelmMesh(),
                ChamferedBox = ProceduralMeshLibrary.GetChamferedBoxMesh(),
                HydraulicCylinder = ProceduralMeshLibrary.GetHydraulicCylinderMesh(),
                ChainswordBlade = ProceduralMeshLibrary.GetChainswordBladeMesh(),
                GunShield = ProceduralMeshLibrary.GetGunShieldMesh(),
                ArmoredToe = ProceduralMeshLibrary.GetArmoredToeMesh(),
                GothicArch = ProceduralMeshLibrary.GetGothicArchMesh(),
                SpireButtress = ProceduralMeshLibrary.GetSpireButtressMesh()
            };
        }

        private static void BuildPelvisAndWaist(
            Transform pelvis, float h, float legSpread, MechArchetypeId archetype, MechPalette pal, MechMeshes m)
        {
            bool isHeavy = archetype == MechArchetypeId.Cathedral;
            float coreW = legSpread * (isHeavy ? 1.85f : 1.65f);
            float coreH = h * (isHeavy ? 0.085f : 0.072f);
            float coreD = h * (isHeavy ? 0.19f : 0.155f);

            // Endoskeleton central chassis & transverse hip axle
            AddMeshPart(pelvis, "PelvisEndoCore", m.ChamferedBox, Vector3.zero, new Vector3(coreW, coreH, coreD), pal.Endo);
            AddMeshPart(pelvis, "HipAxleShaft", m.HydraulicCylinder, Vector3.zero,
                new Vector3(h * 0.065f, legSpread * 2.15f, h * 0.065f), pal.DarkIron, Quaternion.Euler(0f, 0f, 90f));
            AddMeshPart(pelvis, "HipAxleBrassRing", m.HydraulicCylinder, Vector3.zero,
                new Vector3(h * 0.078f, coreW * 0.55f, h * 0.078f), pal.Brass, Quaternion.Euler(0f, 0f, 90f));

            // Exposed metallic waist turntable drum & hydraulic torso stabilizers
            float waistY = h * 0.055f;
            float waistDiam = h * (isHeavy ? 0.21f : 0.155f);
            AddMeshPart(pelvis, "WaistTurntableDrum", m.HydraulicCylinder, new Vector3(0f, waistY, 0f),
                new Vector3(waistDiam, h * 0.095f, waistDiam), pal.Endo);
            AddMeshPart(pelvis, "WaistGearCollar", m.HydraulicCylinder, new Vector3(0f, waistY - h * 0.015f, 0f),
                new Vector3(waistDiam * 1.12f, h * 0.024f, waistDiam * 1.12f), pal.Brass);

            // Twin angled brass waist pistons flanking the turntable
            for (int side = -1; side <= 1; side += 2)
            {
                string tag = side < 0 ? "L" : "R";
                float x = side * waistDiam * 0.58f;
                AddMeshPart(pelvis, $"WaistPiston_{tag}", m.HydraulicCylinder,
                    new Vector3(x, waistY, h * 0.025f),
                    new Vector3(h * 0.024f, h * 0.095f, h * 0.024f),
                    pal.Brass, Quaternion.Euler(0f, 0f, side * 14f));
                AddMeshPart(pelvis, $"WaistPistonSleeve_{tag}", m.HydraulicCylinder,
                    new Vector3(x * 1.05f, waistY - h * 0.02f, h * 0.025f),
                    new Vector3(h * 0.034f, h * 0.048f, h * 0.034f),
                    pal.DarkIron, Quaternion.Euler(0f, 0f, side * 14f));
            }

            // Armored front codpiece & gleaming trim
            AddMeshPart(pelvis, "CodpieceArmor", m.ChamferedBox,
                new Vector3(0f, -h * 0.012f, coreD * 0.54f),
                new Vector3(legSpread * 0.85f, h * 0.095f, h * 0.055f),
                pal.Armor, Quaternion.Euler(8f, 0f, 0f));
            AddMeshPart(pelvis, "CodpieceTrim", m.ChamferedBox,
                new Vector3(0f, h * 0.028f, coreD * 0.57f),
                new Vector3(legSpread * 0.90f, h * 0.022f, h * 0.058f),
                pal.Trim, Quaternion.Euler(8f, 0f, 0f));

            // Heraldic groin banner / tabbard hanging between thighs
            float bannerLen = h * (archetype == MechArchetypeId.Jackal ? 0.09f : 0.145f);
            float bannerW = legSpread * (isHeavy ? 0.68f : 0.56f);
            AddMeshPart(pelvis, "GroinBannerPlate", m.ChamferedBox,
                new Vector3(0f, -h * 0.06f - bannerLen * 0.45f, coreD * 0.48f),
                new Vector3(bannerW, bannerLen, h * 0.016f),
                pal.Heraldry, Quaternion.Euler(4f, 0f, 0f));
            AddMeshPart(pelvis, "GroinBannerStripe", m.ChamferedBox,
                new Vector3(0f, -h * 0.06f - bannerLen * 0.45f, coreD * 0.51f),
                new Vector3(bannerW * 0.36f, bannerLen * 0.88f, h * 0.012f),
                pal.Armor, Quaternion.Euler(4f, 0f, 0f));
            AddMeshPart(pelvis, "GroinBannerBottomTrim", m.ChamferedBox,
                new Vector3(0f, -h * 0.06f - bannerLen * 0.92f, coreD * 0.49f),
                new Vector3(bannerW * 1.06f, h * 0.018f, h * 0.022f),
                pal.Trim, Quaternion.Euler(4f, 0f, 0f));

            // Rear pelvis counter-armor
            AddMeshPart(pelvis, "PelvisRearPlate", m.ChamferedBox,
                new Vector3(0f, 0f, -coreD * 0.54f),
                new Vector3(coreW * 0.85f, coreH * 1.05f, h * 0.04f),
                pal.ArmorDark);
        }

        private static void BuildLeg(
            Transform pelvis,
            string label,
            float xOffset,
            float hipHeight,
            float totalHeight,
            MechArchetypeId archetype,
            bool reverseJoint,
            MechPalette pal,
            MechMeshes m,
            out Transform hipPivot,
            out Transform kneePivot)
        {
            hipPivot = CreatePivot(pelvis, $"{label}_Hip", new Vector3(xOffset, 0f, 0f));
            float sideSign = xOffset < 0f ? -1f : 1f;
            float legThick = totalHeight * (archetype == MechArchetypeId.Cathedral ? 0.105f : 0.085f);

            if (reverseJoint)
            {
                // JACKAL: Predatory digitigrade reverse-joint mechanical legs with brass pistons & 3 armored claws
                float upperLen = hipHeight * 0.50f;
                float lowerLen = hipHeight * 0.52f;

                // Hip drum actuator + outer brass cap
                AddMeshPart(hipPivot, "HipDrum", m.HydraulicCylinder, Vector3.zero,
                    new Vector3(legThick * 1.15f, legThick * 1.05f, legThick * 1.15f), pal.Endo, Quaternion.Euler(0f, 0f, 90f));
                AddMeshPart(hipPivot, "HipCapBrass", m.HydraulicCylinder, new Vector3(sideSign * legThick * 0.55f, 0f, 0f),
                    new Vector3(legThick * 0.72f, legThick * 0.22f, legThick * 0.72f), pal.Brass, Quaternion.Euler(0f, 0f, 90f));

                // Forward-swept sleek armored thigh
                Quaternion thighRot = Quaternion.Euler(-24f, 0f, 0f);
                Vector3 thighMid = new Vector3(0f, -upperLen * 0.44f, upperLen * 0.20f);
                AddMeshPart(hipPivot, "ThighEndo", m.ChamferedBox, thighMid,
                    new Vector3(legThick * 0.78f, upperLen * 1.02f, legThick * 0.88f), pal.Endo, thighRot);
                AddMeshPart(hipPivot, "ThighArmorShell", m.ChamferedBox, thighMid + new Vector3(0f, upperLen * 0.04f, legThick * 0.24f),
                    new Vector3(legThick * 1.08f, upperLen * 0.88f, legThick * 0.78f), pal.Armor, thighRot);
                AddMeshPart(hipPivot, "ThighTrimRidge", m.ChamferedBox, thighMid + new Vector3(0f, upperLen * 0.06f, legThick * 0.64f),
                    new Vector3(legThick * 0.34f, upperLen * 0.76f, legThick * 0.18f), pal.Trim, thighRot);

                // Rear brass hydraulic thigh piston
                AddMeshPart(hipPivot, "ThighPiston", m.HydraulicCylinder,
                    thighMid + new Vector3(0f, 0f, -legThick * 0.48f),
                    new Vector3(legThick * 0.26f, upperLen * 0.86f, legThick * 0.26f), pal.Brass, Quaternion.Euler(-18f, 0f, 0f));

                // Reverse-joint knee
                float kneeY = -upperLen * 0.88f;
                kneePivot = CreatePivot(hipPivot, $"{label}_Knee", new Vector3(0f, kneeY, upperLen * 0.40f));
                AddMeshPart(kneePivot, "KneeDrum", m.HydraulicCylinder, Vector3.zero,
                    new Vector3(legThick * 1.08f, legThick * 1.15f, legThick * 1.08f), pal.Endo, Quaternion.Euler(0f, 0f, 90f));
                AddMeshPart(kneePivot, "KneeGuard", m.GunShield, new Vector3(0f, legThick * 0.08f, legThick * 0.56f),
                    new Vector3(legThick * 1.15f, legThick * 1.25f, legThick * 0.85f), pal.Armor);
                AddMeshPart(kneePivot, "KneeRimTrim", m.ChamferedBox, new Vector3(0f, legThick * 0.58f, legThick * 0.58f),
                    new Vector3(legThick * 1.05f, legThick * 0.20f, legThick * 0.28f), pal.Trim);

                // Swept-back mechanical shin + twin brass hydraulic pistons
                Quaternion shinRot = Quaternion.Euler(26f, 0f, 0f);
                float groundLocalY = -(hipHeight + kneeY); // exact ground y = 0 in knee local space
                float shinDrop = -groundLocalY - totalHeight * 0.045f;
                Vector3 shinMid = new Vector3(0f, -shinDrop * 0.50f, -shinDrop * 0.24f);
                AddMeshPart(kneePivot, "ShinEndo", m.ChamferedBox, shinMid,
                    new Vector3(legThick * 0.72f, lowerLen * 1.02f, legThick * 0.76f), pal.Endo, shinRot);
                AddMeshPart(kneePivot, "ShinFrontGreave", m.ChamferedBox, shinMid + new Vector3(0f, 0f, legThick * 0.36f),
                    new Vector3(legThick * 0.92f, lowerLen * 0.76f, legThick * 0.42f), pal.Armor, shinRot);

                for (int p = -1; p <= 1; p += 2)
                {
                    string pTag = p < 0 ? "In" : "Out";
                    float px = p * legThick * 0.54f;
                    AddMeshPart(kneePivot, $"ShinBrassPiston_{pTag}", m.HydraulicCylinder,
                        shinMid + new Vector3(px, 0f, -legThick * 0.14f),
                        new Vector3(legThick * 0.22f, lowerLen * 0.88f, legThick * 0.22f), pal.Brass, shinRot);
                    AddMeshPart(kneePivot, $"ShinPistonSleeve_{pTag}", m.HydraulicCylinder,
                        shinMid + new Vector3(px, lowerLen * 0.16f, -legThick * 0.04f),
                        new Vector3(legThick * 0.32f, lowerLen * 0.42f, legThick * 0.32f), pal.DarkIron, shinRot);
                }

                // Ankle & 3 splayed armored claws resting flush on ground (y = 0)
                Vector3 anklePos = new Vector3(0f, -shinDrop, -shinDrop * 0.44f);
                AddMeshPart(kneePivot, "AnkleHub", m.HydraulicCylinder, anklePos,
                    new Vector3(legThick * 0.95f, legThick * 0.90f, legThick * 0.95f), pal.Endo, Quaternion.Euler(0f, 0f, 90f));

                float clawH = totalHeight * 0.048f;
                Vector3 footOrigin = new Vector3(0f, groundLocalY, anklePos.z);
                AddArmoredToe(kneePivot, "Claw_FL", footOrigin, legThick * 0.58f, clawH, legThick * 1.65f, -24f, pal, m);
                AddArmoredToe(kneePivot, "Claw_FR", footOrigin, legThick * 0.58f, clawH, legThick * 1.65f, 24f, pal, m);
                AddArmoredToe(kneePivot, "Claw_Rear", footOrigin, legThick * 0.54f, clawH * 0.92f, legThick * 1.25f, 180f, pal, m);
            }
            else
            {
                // PALADIN & CATHEDRAL: Heavy upright Knight / Siege Titan legs with brass hydraulic pistons & multi-toed feet
                bool isCathedral = archetype == MechArchetypeId.Cathedral;
                float upperLen = hipHeight * 0.47f;
                float lowerLen = hipHeight * 0.46f;

                // Hip actuator cylinder & outer brass hub
                AddMeshPart(hipPivot, "HipActuator", m.HydraulicCylinder, Vector3.zero,
                    new Vector3(legThick * 1.25f, legThick * 1.25f, legThick * 1.25f), pal.Endo, Quaternion.Euler(0f, 0f, 90f));
                AddMeshPart(hipPivot, "HipBrassFlange", m.HydraulicCylinder, new Vector3(sideSign * legThick * 0.65f, 0f, 0f),
                    new Vector3(legThick * 0.80f, legThick * 0.26f, legThick * 0.80f), pal.Brass, Quaternion.Euler(0f, 0f, 90f));

                // Armored Thigh Column + curved outer thigh guard (draping cleanly outward)
                Vector3 thighCenter = new Vector3(0f, -upperLen * 0.50f, 0f);
                AddMeshPart(hipPivot, "ThighEndo", m.ChamferedBox, thighCenter,
                    new Vector3(legThick * 0.95f, upperLen * 1.02f, legThick * 1.05f), pal.Endo);
                AddMeshPart(hipPivot, "ThighFrontArmor", m.ChamferedBox, thighCenter + new Vector3(0f, 0f, legThick * 0.34f),
                    new Vector3(legThick * 1.28f, upperLen * 0.86f, legThick * 0.72f), pal.Armor);
                Quaternion thighPlateRot = sideSign > 0f ? Quaternion.identity : Quaternion.Euler(0f, 180f, 0f);
                AddMeshPart(hipPivot, "ThighOuterPlate", m.CurvedPauldron,
                    thighCenter + new Vector3(sideSign * legThick * 0.48f, upperLen * 0.04f, 0f),
                    new Vector3(legThick * 0.72f, upperLen * 0.80f, legThick * 1.12f),
                    pal.ArmorDark, thighPlateRot);
                AddMeshPart(hipPivot, "ThighTrimBand", m.ChamferedBox, thighCenter + new Vector3(0f, -upperLen * 0.30f, legThick * 0.70f),
                    new Vector3(legThick * 1.32f, upperLen * 0.14f, legThick * 0.18f), pal.Trim);
                AddMeshPart(hipPivot, "ThighRearPiston", m.HydraulicCylinder, thighCenter + new Vector3(0f, 0f, -legThick * 0.58f),
                    new Vector3(legThick * 0.28f, upperLen * 0.84f, legThick * 0.28f), pal.Brass);

                // Knee Pivot & Heraldic Knee Shield
                kneePivot = CreatePivot(hipPivot, $"{label}_Knee", new Vector3(0f, -upperLen, 0f));
                AddMeshPart(kneePivot, "KneeDrum", m.HydraulicCylinder, Vector3.zero,
                    new Vector3(legThick * 1.18f, legThick * 1.38f, legThick * 1.18f), pal.Endo, Quaternion.Euler(0f, 0f, 90f));
                AddMeshPart(kneePivot, "KneeShieldPlate", m.GunShield, new Vector3(0f, legThick * 0.08f, legThick * 0.74f),
                    new Vector3(legThick * 1.38f, legThick * 1.48f, legThick * 0.92f), pal.Armor);
                AddMeshPart(kneePivot, "KneeShieldTrim", m.ChamferedBox, new Vector3(0f, legThick * 0.68f, legThick * 0.78f),
                    new Vector3(legThick * 1.22f, legThick * 0.22f, legThick * 0.28f), pal.Trim);
                AddMeshPart(kneePivot, "KneeHazardStrip", m.ChamferedBox, new Vector3(0f, -legThick * 0.52f, legThick * 0.74f),
                    new Vector3(legThick * 1.18f, legThick * 0.20f, legThick * 0.22f), pal.Hazard);
                if (isCathedral)
                {
                    AddMeshPart(kneePivot, "KneeGothicArch", m.GothicArch, new Vector3(0f, -legThick * 0.44f, legThick * 0.92f),
                        new Vector3(legThick * 0.95f, legThick * 1.12f, legThick * 0.18f), pal.Trim);
                }

                // Lower Leg: Endoskeleton Shin + Flared Knight Greave + TWIN (or QUAD) BRASS HYDRAULIC PISTONS!
                Vector3 shinCenter = new Vector3(0f, -lowerLen * 0.50f, 0f);
                AddMeshPart(kneePivot, "ShinEndoCore", m.ChamferedBox, shinCenter,
                    new Vector3(legThick * 0.92f, lowerLen * 1.02f, legThick * 0.96f), pal.Endo);

                // Curved flared front knight greave armor with gleaming metallic trim rim
                AddMeshPart(kneePivot, "ShinGreaveArmor", m.ChamferedBox, shinCenter + new Vector3(0f, -lowerLen * 0.04f, legThick * 0.44f),
                    new Vector3(legThick * 1.42f, lowerLen * 0.84f, legThick * 0.68f), pal.Armor, Quaternion.Euler(-5f, 0f, 0f));
                AddMeshPart(kneePivot, "ShinGreaveCrest", m.ChamferedBox, shinCenter + new Vector3(0f, -lowerLen * 0.04f, legThick * 0.80f),
                    new Vector3(legThick * 0.30f, lowerLen * 0.80f, legThick * 0.22f), pal.Trim, Quaternion.Euler(-5f, 0f, 0f));
                AddMeshPart(kneePivot, "ShinAnkleTrimCollar", m.ChamferedBox, new Vector3(0f, -lowerLen * 0.84f, legThick * 0.48f),
                    new Vector3(legThick * 1.50f, lowerLen * 0.14f, legThick * 0.78f), pal.Trim);

                // TWIN BRASS HYDRAULIC SHIN PISTONS (prominent Knight signature detail!)
                for (int p = -1; p <= 1; p += 2)
                {
                    string pTag = p < 0 ? "L" : "R";
                    float px = p * legThick * 0.76f;
                    AddMeshPart(kneePivot, $"ShinBrassPiston_{pTag}", m.HydraulicCylinder,
                        shinCenter + new Vector3(px, 0f, -legThick * 0.10f),
                        new Vector3(legThick * 0.26f, lowerLen * 0.90f, legThick * 0.26f), pal.Brass);
                    AddMeshPart(kneePivot, $"ShinPistonSleeve_{pTag}", m.HydraulicCylinder,
                        shinCenter + new Vector3(px, lowerLen * 0.18f, -legThick * 0.10f),
                        new Vector3(legThick * 0.38f, lowerLen * 0.44f, legThick * 0.38f), pal.DarkIron);
                    AddMeshPart(kneePivot, $"ShinPistonCollar_{pTag}", m.HydraulicCylinder,
                        shinCenter + new Vector3(px, -lowerLen * 0.04f, -legThick * 0.10f),
                        new Vector3(legThick * 0.42f, lowerLen * 0.08f, legThick * 0.42f), pal.Brass);
                }

                // Cathedral gets QUAD brass pistons (second pair along rear flanks!)
                if (isCathedral)
                {
                    for (int p = -1; p <= 1; p += 2)
                    {
                        string pTag = p < 0 ? "RL" : "RR";
                        float px = p * legThick * 0.56f;
                        AddMeshPart(kneePivot, $"ShinRearBrassPiston_{pTag}", m.HydraulicCylinder,
                            shinCenter + new Vector3(px, 0f, -legThick * 0.68f),
                            new Vector3(legThick * 0.24f, lowerLen * 0.88f, legThick * 0.24f), pal.Brass);
                        AddMeshPart(kneePivot, $"ShinRearPistonSleeve_{pTag}", m.HydraulicCylinder,
                            shinCenter + new Vector3(px, lowerLen * 0.18f, -legThick * 0.68f),
                            new Vector3(legThick * 0.34f, lowerLen * 0.42f, legThick * 0.34f), pal.DarkIron);
                    }
                }
                else
                {
                    AddMeshPart(kneePivot, "ShinRearDamper", m.HydraulicCylinder,
                        shinCenter + new Vector3(0f, 0f, -legThick * 0.62f),
                        new Vector3(legThick * 0.34f, lowerLen * 0.84f, legThick * 0.34f), pal.DarkIron);
                }

                // Ankle Plinth & Multi-Toed Armored Walker Feet resting flush at ground (y = 0)
                float groundLocalY = -(hipHeight - upperLen); // exact ground y = 0 in knee local space
                float footH = hipHeight * 0.075f;
                AddMeshPart(kneePivot, "AnklePlinth", m.HydraulicCylinder, new Vector3(0f, groundLocalY + footH * 0.85f, 0f),
                    new Vector3(legThick * 1.48f, footH * 1.40f, legThick * 1.48f), pal.Endo);
                AddMeshPart(kneePivot, "AnkleBrassCollar", m.HydraulicCylinder, new Vector3(0f, groundLocalY + footH * 1.45f, 0f),
                    new Vector3(legThick * 1.56f, footH * 0.34f, legThick * 1.56f), pal.Brass);

                Vector3 footOrigin = new Vector3(0f, groundLocalY, 0f);
                if (isCathedral)
                {
                    // 4 massive splayed siege fortress toes radiating cleanly from ankle
                    float toeW = legThick * 0.82f;
                    float toeL = legThick * 1.85f;
                    AddArmoredToe(kneePivot, "SiegeToe_FL", footOrigin, toeW, footH * 1.15f, toeL, -35f, pal, m);
                    AddArmoredToe(kneePivot, "SiegeToe_FR", footOrigin, toeW, footH * 1.15f, toeL, 35f, pal, m);
                    AddArmoredToe(kneePivot, "SiegeToe_RL", footOrigin, toeW, footH * 1.15f, toeL, -145f, pal, m);
                    AddArmoredToe(kneePivot, "SiegeToe_RR", footOrigin, toeW, footH * 1.15f, toeL, 145f, pal, m);
                }
                else
                {
                    // Paladin: 3 splayed forward knight toes + rear counterweight heel spur
                    float toeW = legThick * 0.72f;
                    float toeL = legThick * 1.78f;
                    AddArmoredToe(kneePivot, "Toe_Center", footOrigin, toeW, footH * 1.05f, toeL * 1.06f, 0f, pal, m);
                    AddArmoredToe(kneePivot, "Toe_Left", footOrigin, toeW * 0.94f, footH, toeL, -42f, pal, m);
                    AddArmoredToe(kneePivot, "Toe_Right", footOrigin, toeW * 0.94f, footH, toeL, 42f, pal, m);
                    AddArmoredToe(kneePivot, "Heel_Rear", footOrigin, toeW * 0.96f, footH * 0.95f, legThick * 1.25f, 180f, pal, m);
                }
            }
        }

        /// <summary>
        /// Places a tapered armored walker toe (mesh spans z = 0..1.0, y = 0..0.4)
        /// radiating outward from footOrigin along yawDeg with its sole resting flush at footOrigin.y.
        /// </summary>
        private static void AddArmoredToe(
            Transform parent, string name, Vector3 footOrigin, float width, float height, float length,
            float yawDeg, MechPalette pal, MechMeshes m)
        {
            Quaternion rot = Quaternion.Euler(0f, yawDeg, 0f);
            Vector3 toeScale = new Vector3(width, height * 2.5f, length); // mesh y spans 0..0.4 -> *2.5 yields height
            AddMeshPart(parent, name, m.ArmoredToe, footOrigin, toeScale, pal.Armor, rot);

            // Dark iron hydraulic sole pad flush along the bottom of the toe
            Vector3 solePos = footOrigin + rot * new Vector3(0f, height * 0.14f, length * 0.48f);
            AddMeshPart(parent, $"{name}_Sole", m.ChamferedBox, solePos,
                new Vector3(width * 0.92f, height * 0.28f, length * 0.86f), pal.DarkIron, rot);
        }

        // =====================================================================
        // 1. JACKAL (15m — Light Scout / Hound Knight)
        // =====================================================================
        private static void BuildJackalUpper(MechVisualRigRefs refs, float h, MechPalette pal, MechMeshes m)
        {
            Transform torso = refs.TorsoPivot;

            // Inner mechanical torso block
            AddMeshPart(torso, "TorsoEndoFrame", m.ChamferedBox,
                new Vector3(0f, h * 0.12f, h * 0.04f), new Vector3(h * 0.28f, h * 0.17f, h * 0.34f), pal.Endo);

            // Forward-leaning domed hound carapace (bottom at y=0, arches up +0.7*scale.y)
            Quaternion houndPitch = Quaternion.Euler(12f, 0f, 0f);
            AddMeshPart(torso, "DomedHoundCarapace", m.DomedCarapace,
                new Vector3(0f, h * 0.145f, h * 0.07f), new Vector3(h * 0.43f, h * 0.24f, h * 0.43f), pal.Armor, houndPitch);
            AddMeshPart(torso, "CarapaceTrimArch", m.ChamferedBox,
                new Vector3(0f, h * 0.305f, h * 0.06f), new Vector3(h * 0.075f, h * 0.032f, h * 0.42f), pal.Trim, houndPitch);
            AddMeshPart(torso, "CarapaceFrontBrowTrim", m.ChamferedBox,
                new Vector3(0f, h * 0.175f, h * 0.315f), new Vector3(h * 0.24f, h * 0.024f, h * 0.06f), pal.Trim, houndPitch);

            // Recessed Hound Knight Faceplate Helm under overhanging brow
            Vector3 helmPos = new Vector3(0f, h * 0.135f, h * 0.31f);
            Vector3 helmScale = new Vector3(h * 0.17f, h * 0.14f, h * 0.21f);
            Quaternion helmRot = Quaternion.Euler(14f, 0f, 0f);
            AddMeshPart(torso, "HoundHelm", m.ArmoredHelm, helmPos, helmScale, pal.ArmorDark, helmRot);
            AddMeshPart(torso, "HoundVisorSlit", m.ChamferedBox,
                helmPos + helmRot * new Vector3(0f, helmScale.y * 0.06f, helmScale.z * 0.38f),
                new Vector3(helmScale.x * 0.68f, helmScale.y * 0.14f, helmScale.z * 0.14f), pal.Visor, helmRot);

            // Compact heraldic chest tilting shield
            AddMeshPart(torso, "ChestHeraldicPlate", m.ChamferedBox,
                new Vector3(-h * 0.11f, h * 0.12f, h * 0.22f), new Vector3(h * 0.09f, h * 0.10f, h * 0.024f),
                pal.Heraldry, Quaternion.Euler(10f, -18f, 0f));
            AddMeshPart(torso, "ChestHeraldicRim", m.ChamferedBox,
                new Vector3(-h * 0.11f, h * 0.12f, h * 0.215f), new Vector3(h * 0.105f, h * 0.115f, h * 0.018f),
                pal.Trim, Quaternion.Euler(10f, -18f, 0f));

            // Sleek curved shoulder pauldrons (draping cleanly outward on both sides)
            for (int side = -1; side <= 1; side += 2)
            {
                string tag = side < 0 ? "L" : "R";
                float x = side * h * 0.255f;
                Quaternion pRot = GetSymmetricPauldronRot(side, -6f);
                AddMeshPart(torso, $"Pauldron_{tag}", m.CurvedPauldron,
                    new Vector3(x, h * 0.165f, h * 0.04f), new Vector3(h * 0.18f, h * 0.17f, h * 0.27f), pal.Armor, pRot);
                AddMeshPart(torso, $"PauldronTrim_{tag}", m.CurvedPauldron,
                    new Vector3(x, h * 0.159f, h * 0.04f), new Vector3(h * 0.173f, h * 0.162f, h * 0.296f), pal.Trim, pRot);
            }

            // Twin angled rear perforated copper exhaust smokestacks + spinning rear turbine core
            BuildRearExhaustAndTurbine(
                torso, refs, h,
                stackSpread: h * 0.14f, stackY: h * 0.24f, stackZ: -h * 0.17f,
                stackRadius: h * 0.048f, stackHeight: h * 0.22f, stackTiltX: -28f,
                turbineY: h * 0.13f, turbineZ: -h * 0.19f, turbineDiam: h * 0.17f,
                pal: pal, m: m);

            // LEFT ARM: 4-Barrel Spinning Rotary Vulcan Autocannon
            refs.LeftArmPivot = CreatePivot(torso, "LeftArmPivot", new Vector3(-h * 0.29f, h * 0.09f, h * 0.06f));
            AddMeshPart(refs.LeftArmPivot, "ShoulderActuator", m.HydraulicCylinder, Vector3.zero,
                new Vector3(h * 0.095f, h * 0.10f, h * 0.095f), pal.Endo, Quaternion.Euler(0f, 0f, 90f));
            AddMeshPart(refs.LeftArmPivot, "ForearmHousing", m.ChamferedBox,
                new Vector3(0f, -h * 0.01f, h * 0.11f), new Vector3(h * 0.11f, h * 0.11f, h * 0.19f), pal.GunMetal);
            AddMeshPart(refs.LeftArmPivot, "AmmoDrumHazard", m.ChamferedBox,
                new Vector3(-h * 0.075f, -h * 0.02f, h * 0.10f), new Vector3(h * 0.055f, h * 0.09f, h * 0.12f), pal.Hazard);

            Transform leftBarrel = CreatePivot(refs.LeftArmPivot, "VulcanBarrelGroup", new Vector3(0f, -h * 0.01f, h * 0.24f));
            Transform spinPivot = CreatePivot(leftBarrel, "VulcanSpinPivot", Vector3.zero);
            float bRad = h * 0.032f;
            float bLen = h * 0.34f;
            for (int i = 0; i < 4; i++)
            {
                float ang = i * Mathf.PI * 0.5f + Mathf.PI * 0.25f;
                Vector3 bPos = new Vector3(Mathf.Cos(ang) * bRad, Mathf.Sin(ang) * bRad, bLen * 0.35f);
                AddMeshPart(spinPivot, $"VulcanBarrel_{i}", m.HydraulicCylinder, bPos,
                    new Vector3(h * 0.024f, bLen, h * 0.024f), pal.GunMetal, Quaternion.Euler(90f, 0f, 0f));
            }
            AddMeshPart(spinPivot, "VulcanClampA", m.HydraulicCylinder, new Vector3(0f, 0f, bLen * 0.16f),
                new Vector3(bRad * 2.75f, h * 0.028f, bRad * 2.75f), pal.Brass, Quaternion.Euler(90f, 0f, 0f));
            AddMeshPart(spinPivot, "VulcanClampB", m.HydraulicCylinder, new Vector3(0f, 0f, bLen * 0.62f),
                new Vector3(bRad * 2.75f, h * 0.028f, bRad * 2.75f), pal.Copper, Quaternion.Euler(90f, 0f, 0f));

            refs.SpinningBarrelPivot = spinPivot;
            refs.LeftBarrelVisual = leftBarrel;
            refs.LeftMuzzle = CreatePivot(leftBarrel, "LeftMuzzle", new Vector3(0f, 0f, bLen * 0.88f));

            // RIGHT ARM: Coiled Sunfire Plasma Cannon with curved Gun-Shield
            refs.RightArmPivot = CreatePivot(torso, "RightArmPivot", new Vector3(h * 0.29f, h * 0.09f, h * 0.06f));
            AddMeshPart(refs.RightArmPivot, "ShoulderActuator", m.HydraulicCylinder, Vector3.zero,
                new Vector3(h * 0.095f, h * 0.10f, h * 0.095f), pal.Endo, Quaternion.Euler(0f, 0f, 90f));
            AddMeshPart(refs.RightArmPivot, "PlasmaGunShield", m.GunShield,
                new Vector3(h * 0.065f, h * 0.02f, h * 0.19f), new Vector3(h * 0.16f, h * 0.17f, h * 0.18f),
                pal.Armor, Quaternion.Euler(0f, 24f, 0f));
            AddMeshPart(refs.RightArmPivot, "PlasmaShieldTrim", m.ChamferedBox,
                new Vector3(h * 0.068f, h * 0.102f, h * 0.205f), new Vector3(h * 0.15f, h * 0.022f, h * 0.036f),
                pal.Trim, Quaternion.Euler(0f, 24f, 0f));

            Transform rightBarrel = CreatePivot(refs.RightArmPivot, "SunfirePlasmaBody", new Vector3(0f, -h * 0.01f, h * 0.22f));
            AddMeshPart(rightBarrel, "PlasmaReceiver", m.ChamferedBox, Vector3.zero,
                new Vector3(h * 0.105f, h * 0.115f, h * 0.28f), pal.GunMetal);
            AddMeshPart(rightBarrel, "CopperHeatJacket", m.HydraulicCylinder, new Vector3(0f, 0f, h * 0.08f),
                new Vector3(h * 0.085f, h * 0.22f, h * 0.085f), pal.Copper, Quaternion.Euler(90f, 0f, 0f));
            for (int c = 0; c < 3; c++)
            {
                AddMeshPart(rightBarrel, $"PlasmaCoil_{c}", m.HydraulicCylinder,
                    new Vector3(0f, h * 0.048f, -h * 0.04f + c * h * 0.075f),
                    new Vector3(h * 0.078f, h * 0.042f, h * 0.078f), pal.Plasma, Quaternion.Euler(90f, 0f, 0f));
            }
            AddMeshPart(rightBarrel, "PlasmaMuzzleCowl", m.ChamferedBox, new Vector3(0f, 0f, h * 0.18f),
                new Vector3(h * 0.09f, h * 0.09f, h * 0.07f), pal.DarkIron);
            refs.RightBarrelVisual = rightBarrel;
            refs.RightMuzzle = CreatePivot(rightBarrel, "RightMuzzle", new Vector3(0f, 0f, h * 0.23f));

            // Dorsal Micro-Swarm 6-Tube Missile Pod
            BuildMissilePod(torso, "MicroSwarmPod", new Vector3(0f, h * 0.345f, -h * 0.02f),
                new Vector3(h * 0.19f, h * 0.085f, h * 0.15f), 3, 2, pal, m);
            refs.CarapaceMuzzles = new[]
            {
                CreatePivot(torso, "CarapaceMuzzle_0", new Vector3(-h * 0.055f, h * 0.36f, h * 0.07f)),
                CreatePivot(torso, "CarapaceMuzzle_1", new Vector3(h * 0.055f, h * 0.36f, h * 0.07f))
            };

            refs.ThrusterFlames = BuildThrusterPair(torso, h * 0.19f, h * 0.10f, -h * 0.22f, h * 0.085f, pal, m);
        }

        // =====================================================================
        // 2. PALADIN (22m — Hero Imperial Knight-Colossus)
        // =====================================================================
        private static void BuildPaladinUpper(MechVisualRigRefs refs, float h, MechPalette pal, MechMeshes m)
        {
            Transform torso = refs.TorsoPivot;

            // Heavy armored knight chest cuirass + endoskeleton core
            AddMeshPart(torso, "ChestEndoBlock", m.ChamferedBox,
                new Vector3(0f, h * 0.14f, 0f), new Vector3(h * 0.32f, h * 0.24f, h * 0.25f), pal.Endo);
            AddMeshPart(torso, "ChestCuirassFront", m.ChamferedBox,
                new Vector3(0f, h * 0.145f, h * 0.105f), new Vector3(h * 0.30f, h * 0.21f, h * 0.11f), pal.Armor);
            AddMeshPart(torso, "ChestTrimRib", m.ChamferedBox,
                new Vector3(0f, h * 0.06f, h * 0.165f), new Vector3(h * 0.31f, h * 0.028f, h * 0.03f), pal.Trim);
            AddMeshPart(torso, "ChestCenterVeneer", m.ChamferedBox,
                new Vector3(0f, h * 0.14f, h * 0.165f), new Vector3(h * 0.09f, h * 0.14f, h * 0.025f), pal.ArmorDark);

            // Iconic Broad Vaulted Domed Carapace (bottom at y=0, arches up +0.7*scale.y -> 0.235h..0.403h)
            AddMeshPart(torso, "DomedKnightCarapace", m.DomedCarapace,
                new Vector3(0f, h * 0.235f, h * 0.01f), new Vector3(h * 0.56f, h * 0.24f, h * 0.37f), pal.Armor);
            AddMeshPart(torso, "CarapaceTrimRimOverlay", m.DomedCarapace,
                new Vector3(0f, h * 0.229f, h * 0.014f), new Vector3(h * 0.582f, h * 0.205f, h * 0.386f), pal.Trim);
            AddMeshPart(torso, "CarapaceRimSpine", m.ChamferedBox,
                new Vector3(0f, h * 0.398f, h * 0.01f), new Vector3(h * 0.065f, h * 0.028f, h * 0.36f), pal.Trim);
            AddMeshPart(torso, "CarapaceTopHatch", m.HydraulicCylinder,
                new Vector3(0f, h * 0.392f, h * 0.095f), new Vector3(h * 0.13f, h * 0.032f, h * 0.13f), pal.ArmorDark);
            AddMeshPart(torso, "CarapaceHatchRim", m.HydraulicCylinder,
                new Vector3(0f, h * 0.402f, h * 0.095f), new Vector3(h * 0.145f, h * 0.014f, h * 0.145f), pal.Trim);

            // Flanking perforated intake louvers on the chest carapace
            for (int side = -1; side <= 1; side += 2)
            {
                string tag = side < 0 ? "L" : "R";
                AddMeshPart(torso, $"CarapaceIntake_{tag}", m.ChamferedBox,
                    new Vector3(side * h * 0.18f, h * 0.225f, h * 0.145f),
                    new Vector3(h * 0.08f, h * 0.055f, h * 0.09f), pal.PerforatedSteel);
            }

            // Recessed Armored Knight Faceplate Helm under overhanging armored brow cowl
            AddMeshPart(torso, "HelmBrowCowl", m.DomedCarapace,
                new Vector3(0f, h * 0.228f, h * 0.175f), new Vector3(h * 0.19f, h * 0.095f, h * 0.155f), pal.Armor);
            AddMeshPart(torso, "HelmBrowTrim", m.ChamferedBox,
                new Vector3(0f, h * 0.242f, h * 0.258f), new Vector3(h * 0.175f, h * 0.020f, h * 0.024f), pal.Trim);

            Vector3 helmPos = new Vector3(0f, h * 0.192f, h * 0.195f);
            Vector3 helmScale = new Vector3(h * 0.14f, h * 0.135f, h * 0.15f);
            AddMeshPart(torso, "KnightFaceplateHelm", m.ArmoredHelm, helmPos, helmScale, pal.Endo);
            AddMeshPart(torso, "HelmOptic_L", m.ChamferedBox,
                helmPos + new Vector3(-helmScale.x * 0.22f, helmScale.y * 0.06f, helmScale.z * 0.39f),
                new Vector3(helmScale.x * 0.26f, helmScale.y * 0.13f, helmScale.z * 0.14f),
                pal.Visor, Quaternion.Euler(0f, -14f, -6f));
            AddMeshPart(torso, "HelmOptic_R", m.ChamferedBox,
                helmPos + new Vector3(helmScale.x * 0.22f, helmScale.y * 0.06f, helmScale.z * 0.39f),
                new Vector3(helmScale.x * 0.26f, helmScale.y * 0.13f, helmScale.z * 0.14f),
                pal.Visor, Quaternion.Euler(0f, 14f, 6f));
            AddMeshPart(torso, "HelmGrille", m.ChamferedBox,
                helmPos + new Vector3(0f, -helmScale.y * 0.22f, helmScale.z * 0.44f),
                new Vector3(helmScale.x * 0.44f, helmScale.y * 0.24f, helmScale.z * 0.12f), pal.DarkIron);

            // Asymmetrical Heraldic Chest Tilting Shield (classic Knight icon!)
            Quaternion tiltRot = Quaternion.Euler(6f, -16f, -6f);
            AddMeshPart(torso, "TiltingShieldFace", m.ChamferedBox,
                new Vector3(-h * 0.155f, h * 0.185f, h * 0.195f), new Vector3(h * 0.095f, h * 0.115f, h * 0.020f), pal.Heraldry, tiltRot);
            AddMeshPart(torso, "TiltingShieldBorder", m.ChamferedBox,
                new Vector3(-h * 0.155f, h * 0.185f, h * 0.188f), new Vector3(h * 0.112f, h * 0.132f, h * 0.018f), pal.Trim, tiltRot);
            AddMeshPart(torso, "TiltingShieldChevron", m.ChamferedBox,
                new Vector3(-h * 0.155f, h * 0.185f, h * 0.207f), new Vector3(h * 0.088f, h * 0.024f, h * 0.010f),
                pal.Armor, Quaternion.Euler(6f, -16f, 28f));

            // Chest Stubber / Auxiliary Sensor Port on opposite side
            AddMeshPart(torso, "ChestAuxMount", m.HydraulicCylinder,
                new Vector3(h * 0.125f, h * 0.165f, h * 0.18f), new Vector3(h * 0.042f, h * 0.09f, h * 0.042f),
                pal.GunMetal, Quaternion.Euler(90f, 0f, 0f));

            // MASSIVE FLARED CURVED SHOULDER PAULDRONS with gleaming metallic rim trim
            for (int side = -1; side <= 1; side += 2)
            {
                string tag = side < 0 ? "L" : "R";
                float x = side * h * 0.305f;
                Quaternion pRot = GetSymmetricPauldronRot(side, -4f);
                AddMeshPart(torso, $"PauldronShell_{tag}", m.CurvedPauldron,
                    new Vector3(x, h * 0.205f, 0f), new Vector3(h * 0.245f, h * 0.235f, h * 0.312f), pal.Armor, pRot);
                AddMeshPart(torso, $"PauldronRimOverlay_{tag}", m.CurvedPauldron,
                    new Vector3(x, h * 0.197f, 0f), new Vector3(h * 0.236f, h * 0.224f, h * 0.340f), pal.Trim, pRot);
                AddMeshPart(torso, $"PauldronHingeBolt_{tag}", m.HydraulicCylinder,
                    new Vector3(x - side * h * 0.055f, h * 0.215f, h * 0.155f), new Vector3(h * 0.042f, h * 0.04f, h * 0.042f),
                    pal.Brass, Quaternion.Euler(90f, 0f, 0f));
            }

            // Twin Rear Perforated Copper Exhaust Smokestacks + Exposed Spinning Rear Plasma Turbine Core
            BuildRearExhaustAndTurbine(
                torso, refs, h,
                stackSpread: h * 0.135f, stackY: h * 0.34f, stackZ: -h * 0.195f,
                stackRadius: h * 0.052f, stackHeight: h * 0.28f, stackTiltX: -10f,
                turbineY: h * 0.175f, turbineZ: -h * 0.205f, turbineDiam: h * 0.19f,
                pal: pal, m: m);

            // LEFT ARM: Rotary / Heavy Assault Autocannon with Curved Gun-Shield
            refs.LeftArmPivot = CreatePivot(torso, "LeftArmPivot", new Vector3(-h * 0.32f, h * 0.145f, h * 0.02f));
            AddMeshPart(refs.LeftArmPivot, "UpperArmEndo", m.HydraulicCylinder,
                Vector3.zero, new Vector3(h * 0.105f, h * 0.11f, h * 0.105f), pal.Endo, Quaternion.Euler(0f, 0f, 90f));
            AddMeshPart(refs.LeftArmPivot, "ElbowBrassPiston", m.HydraulicCylinder,
                new Vector3(-h * 0.055f, -h * 0.02f, h * 0.07f), new Vector3(h * 0.026f, h * 0.13f, h * 0.026f),
                pal.Brass, Quaternion.Euler(82f, 0f, 0f));
            AddMeshPart(refs.LeftArmPivot, "ArmReceiverArmor", m.ChamferedBox,
                new Vector3(0f, -h * 0.02f, h * 0.13f), new Vector3(h * 0.125f, h * 0.13f, h * 0.21f), pal.GunMetal);
            AddMeshPart(refs.LeftArmPivot, "AmmoHopperHazard", m.ChamferedBox,
                new Vector3(-h * 0.085f, -h * 0.01f, h * 0.12f), new Vector3(h * 0.06f, h * 0.095f, h * 0.13f), pal.Hazard);

            // Curved Gun-Shield protecting Left Arm Autocannon
            AddMeshPart(refs.LeftArmPivot, "AutocannonGunShield", m.GunShield,
                new Vector3(-h * 0.045f, h * 0.01f, h * 0.225f), new Vector3(h * 0.18f, h * 0.195f, h * 0.18f),
                pal.Armor, Quaternion.Euler(0f, -18f, 0f));
            AddMeshPart(refs.LeftArmPivot, "AutocannonShieldTrim", m.ChamferedBox,
                new Vector3(-h * 0.052f, h * 0.105f, h * 0.235f), new Vector3(h * 0.17f, h * 0.022f, h * 0.04f),
                pal.Trim, Quaternion.Euler(0f, -18f, 0f));

            Transform leftBarrel = CreatePivot(refs.LeftArmPivot, "AutocannonBarrel", new Vector3(0f, -h * 0.02f, h * 0.25f));
            AddMeshPart(leftBarrel, "PerforatedHeatShroud", m.HydraulicCylinder, new Vector3(0f, 0f, h * 0.05f),
                new Vector3(h * 0.095f, h * 0.15f, h * 0.095f), pal.Copper, Quaternion.Euler(90f, 0f, 0f));

            Transform spinPivot = CreatePivot(leftBarrel, "RotaryBarrelCluster", new Vector3(0f, 0f, h * 0.05f));
            float rotRad = h * 0.028f;
            float barrelLen = h * 0.29f;
            for (int b = 0; b < 3; b++)
            {
                float ang = b * (Mathf.PI * 2f / 3f);
                AddMeshPart(spinPivot, $"AssaultBarrel_{b}", m.HydraulicCylinder,
                    new Vector3(Mathf.Cos(ang) * rotRad, Mathf.Sin(ang) * rotRad, barrelLen * 0.45f),
                    new Vector3(h * 0.028f, barrelLen, h * 0.028f), pal.GunMetal, Quaternion.Euler(90f, 0f, 0f));
            }
            AddMeshPart(spinPivot, "MuzzleCollarBrass", m.HydraulicCylinder, new Vector3(0f, 0f, barrelLen * 0.78f),
                new Vector3(rotRad * 2.85f, h * 0.032f, rotRad * 2.85f), pal.Brass, Quaternion.Euler(90f, 0f, 0f));

            refs.SpinningBarrelPivot = spinPivot;
            refs.LeftBarrelVisual = leftBarrel;
            refs.LeftMuzzle = CreatePivot(leftBarrel, "LeftMuzzle", new Vector3(0f, 0f, h * 0.05f + barrelLen * 0.95f));

            // RIGHT ARM: Hybrid Twin-Barrel Thermal Cannon + Giant Serrated Chain-Cleaver (Hazard Casing!)
            refs.RightArmPivot = CreatePivot(torso, "RightArmPivot", new Vector3(h * 0.32f, h * 0.145f, h * 0.02f));
            AddMeshPart(refs.RightArmPivot, "UpperArmEndo", m.HydraulicCylinder,
                Vector3.zero, new Vector3(h * 0.11f, h * 0.115f, h * 0.11f), pal.Endo, Quaternion.Euler(0f, 0f, 90f));
            AddMeshPart(refs.RightArmPivot, "ElbowBrassPiston", m.HydraulicCylinder,
                new Vector3(h * 0.055f, -h * 0.02f, h * 0.07f), new Vector3(h * 0.028f, h * 0.14f, h * 0.028f),
                pal.Brass, Quaternion.Euler(82f, 0f, 0f));
            AddMeshPart(refs.RightArmPivot, "ArmArmorGauntlet", m.ChamferedBox,
                new Vector3(0f, -h * 0.015f, h * 0.12f), new Vector3(h * 0.135f, h * 0.135f, h * 0.20f), pal.Armor);
            AddMeshPart(refs.RightArmPivot, "ThermalGunShield", m.GunShield,
                new Vector3(h * 0.045f, h * 0.04f, h * 0.22f), new Vector3(h * 0.18f, h * 0.185f, h * 0.17f),
                pal.Armor, Quaternion.Euler(0f, 16f, 0f));
            AddMeshPart(refs.RightArmPivot, "ThermalShieldTrim", m.ChamferedBox,
                new Vector3(h * 0.052f, h * 0.13f, h * 0.23f), new Vector3(h * 0.17f, h * 0.022f, h * 0.04f),
                pal.Trim, Quaternion.Euler(0f, 16f, 0f));

            Transform rightBarrel = CreatePivot(refs.RightArmPivot, "ThermalCleaverGroup", new Vector3(0f, -h * 0.015f, h * 0.23f));

            // Upper Twin-Barrel Thermal Cannon with perforated copper heat-shroud
            AddMeshPart(rightBarrel, "ThermalReceiver", m.ChamferedBox, new Vector3(0f, h * 0.03f, 0f),
                new Vector3(h * 0.11f, h * 0.095f, h * 0.21f), pal.GunMetal);
            for (int t = -1; t <= 1; t += 2)
            {
                string tTag = t < 0 ? "L" : "R";
                AddMeshPart(rightBarrel, $"ThermalTube_{tTag}", m.HydraulicCylinder,
                    new Vector3(t * h * 0.028f, h * 0.038f, h * 0.13f),
                    new Vector3(h * 0.044f, h * 0.22f, h * 0.044f), pal.Copper, Quaternion.Euler(90f, 0f, 0f));
                AddMeshPart(rightBarrel, $"ThermalCoreGlow_{tTag}", m.HydraulicCylinder,
                    new Vector3(t * h * 0.028f, h * 0.038f, h * 0.22f),
                    new Vector3(h * 0.028f, h * 0.045f, h * 0.028f), pal.Reactor, Quaternion.Euler(90f, 0f, 0f));
            }
            AddMeshPart(rightBarrel, "ThermalFuelCanister", m.HydraulicCylinder,
                new Vector3(h * 0.068f, h * 0.03f, -h * 0.01f),
                new Vector3(h * 0.042f, h * 0.12f, h * 0.042f), pal.Brass, Quaternion.Euler(90f, 0f, 0f));

            // Giant Serrated Chain-Cleaver underslung/forward (blade mesh spans z=0..1.0, y=-0.09..+0.16)
            Transform chainsawPivot = CreatePivot(rightBarrel, "ChainsawPivot", new Vector3(0f, -h * 0.055f, h * 0.04f));
            AddMeshPart(chainsawPivot, "ChainCleaverHandguard", m.ChamferedBox,
                new Vector3(0f, h * 0.01f, -h * 0.035f), new Vector3(h * 0.082f, h * 0.115f, h * 0.035f), pal.Trim);
            AddMeshPart(chainsawPivot, "ChainCleaverCasing", m.ChamferedBox,
                new Vector3(0f, h * 0.036f, h * 0.11f), new Vector3(h * 0.056f, h * 0.058f, h * 0.25f), pal.Hazard);
            AddMeshPart(chainsawPivot, "ChainCleaverBlade", m.ChainswordBlade,
                new Vector3(0f, -h * 0.005f, -h * 0.02f), new Vector3(h * 0.036f, h * 0.36f, h * 0.36f), pal.Endo);
            AddMeshPart(chainsawPivot, "ChainCleaverSuperheatedEdge", m.ChamferedBox,
                new Vector3(0f, -h * 0.036f, h * 0.14f), new Vector3(h * 0.018f, h * 0.018f, h * 0.28f), pal.Reactor);

            refs.ChainsawPivot = chainsawPivot;
            refs.RightBarrelVisual = rightBarrel;
            refs.RightMuzzle = CreatePivot(rightBarrel, "RightMuzzle", new Vector3(0f, h * 0.035f, h * 0.26f));

            // Central Dorsal Judgement 8-Tube Rocket Rack atop the vaulted carapace
            BuildMissilePod(torso, "JudgementRocketRack", new Vector3(0f, h * 0.445f, -h * 0.035f),
                new Vector3(h * 0.25f, h * 0.11f, h * 0.18f), 4, 2, pal, m);
            refs.CarapaceMuzzles = new[]
            {
                CreatePivot(torso, "CarapaceMuzzle_0", new Vector3(-h * 0.075f, h * 0.46f, h * 0.07f)),
                CreatePivot(torso, "CarapaceMuzzle_1", new Vector3(h * 0.075f, h * 0.46f, h * 0.07f))
            };

            refs.ThrusterFlames = BuildThrusterPair(torso, h * 0.165f, h * 0.125f, -h * 0.23f, h * 0.085f, pal, m);
        }

        // =====================================================================
        // 3. CATHEDRAL (30m — Heavy Siege Fortress / Walking Citadel)
        // =====================================================================
        private static void BuildCathedralUpper(MechVisualRigRefs refs, float h, MechPalette pal, MechMeshes m)
        {
            Transform torso = refs.TorsoPivot;

            // Monumental Armored Bastion Hull & Domed Fortress Carapace (bottom at y=0, arches up +0.7*scale.y)
            AddMeshPart(torso, "BastionEndoCore", m.ChamferedBox,
                new Vector3(0f, h * 0.17f, 0f), new Vector3(h * 0.42f, h * 0.28f, h * 0.30f), pal.Endo);
            AddMeshPart(torso, "BastionFrontGlacis", m.ChamferedBox,
                new Vector3(0f, h * 0.165f, h * 0.135f), new Vector3(h * 0.38f, h * 0.24f, h * 0.10f), pal.Armor);
            AddMeshPart(torso, "BastionDomedCarapace", m.DomedCarapace,
                new Vector3(0f, h * 0.265f, 0f), new Vector3(h * 0.64f, h * 0.23f, h * 0.39f), pal.Armor);
            AddMeshPart(torso, "BastionCarapaceTrimOverlay", m.DomedCarapace,
                new Vector3(0f, h * 0.259f, h * 0.005f), new Vector3(h * 0.664f, h * 0.196f, h * 0.406f), pal.Trim);
            AddMeshPart(torso, "BastionLowerHazard", m.ChamferedBox,
                new Vector3(0f, h * 0.06f, h * 0.19f), new Vector3(h * 0.34f, h * 0.036f, h * 0.028f), pal.Hazard);

            // Recessed Citadel Head Bunker framed by Pointed Gothic Arch (arch bottom at y=0 -> 0.125h..0.285h)
            AddMeshPart(torso, "CitadelHeadGothicArch", m.GothicArch,
                new Vector3(0f, h * 0.125f, h * 0.205f), new Vector3(h * 0.175f, h * 0.160f, h * 0.065f), pal.Trim);
            Vector3 cHelmPos = new Vector3(0f, h * 0.195f, h * 0.205f);
            Vector3 cHelmScale = new Vector3(h * 0.125f, h * 0.115f, h * 0.125f);
            AddMeshPart(torso, "CitadelHelm", m.ArmoredHelm, cHelmPos, cHelmScale, pal.ArmorDark);
            AddMeshPart(torso, "CitadelVisor", m.ChamferedBox,
                cHelmPos + new Vector3(0f, cHelmScale.y * 0.06f, cHelmScale.z * 0.40f),
                new Vector3(cHelmScale.x * 0.66f, cHelmScale.y * 0.16f, cHelmScale.z * 0.16f), pal.Visor);

            // Twin Symmetrical Heraldic Chest Shields flanking the Head Bunker
            for (int side = -1; side <= 1; side += 2)
            {
                string tag = side < 0 ? "L" : "R";
                Quaternion sRot = Quaternion.Euler(4f, side * 12f, 0f);
                AddMeshPart(torso, $"BastionShieldFace_{tag}", m.ChamferedBox,
                    new Vector3(side * h * 0.145f, h * 0.18f, h * 0.198f),
                    new Vector3(h * 0.085f, h * 0.115f, h * 0.022f), pal.Heraldry, sRot);
                AddMeshPart(torso, $"BastionShieldRim_{tag}", m.ChamferedBox,
                    new Vector3(side * h * 0.145f, h * 0.18f, h * 0.192f),
                    new Vector3(h * 0.102f, h * 0.132f, h * 0.018f), pal.Trim, sRot);
            }

            // Central Crown Spire & Reliquary Belfry between the twin shoulder towers (arch & spire bottom at y=0)
            AddMeshPart(torso, "CentralReliquaryArch", m.GothicArch,
                new Vector3(0f, h * 0.395f, h * 0.04f), new Vector3(h * 0.14f, h * 0.12f, h * 0.09f), pal.ArmorDark);
            AddMeshPart(torso, "CentralReliquarySpire", m.SpireButtress,
                new Vector3(0f, h * 0.46f, h * 0.03f), new Vector3(h * 0.065f, h * 0.16f, h * 0.065f), pal.Trim);

            // TWIN COLOSSAL CURVED PAULDRONS TOPPED BY CRENELLATED GOTHIC CATHEDRAL TOWERS + QUAD BELL-STACK CHIMNEYS
            for (int side = -1; side <= 1; side += 2)
            {
                string tag = side < 0 ? "L" : "R";
                float x = side * h * 0.315f;
                Quaternion pRot = GetSymmetricPauldronRot(side, -3f);

                // Colossal curved shoulder pauldron bastion
                AddMeshPart(torso, $"CathedralPauldron_{tag}", m.CurvedPauldron,
                    new Vector3(x + side * h * 0.025f, h * 0.215f, 0f), new Vector3(h * 0.26f, h * 0.23f, h * 0.342f), pal.Armor, pRot);
                AddMeshPart(torso, $"CathedralPauldronRim_{tag}", m.CurvedPauldron,
                    new Vector3(x + side * h * 0.025f, h * 0.207f, 0f), new Vector3(h * 0.250f, h * 0.220f, h * 0.372f), pal.Trim, pRot);

                // Crenellated Gothic Cathedral Tower rising from shoulder deck
                float towerY = h * 0.405f;
                AddMeshPart(torso, $"CathedralTowerKeep_{tag}", m.ChamferedBox,
                    new Vector3(x, towerY, -h * 0.01f), new Vector3(h * 0.19f, h * 0.18f, h * 0.25f), pal.Armor);
                AddMeshPart(torso, $"CathedralTowerCrown_{tag}", m.ChamferedBox,
                    new Vector3(x, towerY + h * 0.098f, -h * 0.01f), new Vector3(h * 0.21f, h * 0.032f, h * 0.27f), pal.Trim);

                // Gothic pointed arch facade (bottom at y=0) + glowing lancet window slit on front of tower
                AddMeshPart(torso, $"TowerGothicArch_{tag}", m.GothicArch,
                    new Vector3(x, towerY - h * 0.075f, h * 0.125f), new Vector3(h * 0.145f, h * 0.155f, h * 0.035f), pal.Trim);
                AddMeshPart(torso, $"TowerLancetGlow_{tag}", m.ChamferedBox,
                    new Vector3(x, towerY - h * 0.005f, h * 0.118f), new Vector3(h * 0.036f, h * 0.095f, h * 0.022f), pal.Visor);

                // Corner gothic spire buttresses crowning each cathedral tower (bottom at y=0!)
                for (int cz = -1; cz <= 1; cz += 2)
                {
                    string zTag = cz < 0 ? "B" : "F";
                    AddMeshPart(torso, $"TowerSpire_{tag}_{zTag}", m.SpireButtress,
                        new Vector3(x + side * h * 0.088f, towerY + h * 0.105f, -h * 0.01f + cz * h * 0.105f),
                        new Vector3(h * 0.048f, h * 0.155f, h * 0.048f), pal.ArmorDark);
                    AddMeshPart(torso, $"TowerPinnacle_{tag}_{zTag}", m.SpireButtress,
                        new Vector3(x + side * h * 0.088f, towerY + h * 0.235f, -h * 0.01f + cz * h * 0.105f),
                        new Vector3(h * 0.024f, h * 0.055f, h * 0.024f), pal.Trim);
                }

                // Quadruple Bell-Stack Chimneys (2 tall copper-shrouded stacks per shoulder tower = 4 total)
                for (int s = 0; s < 2; s++)
                {
                    float sx = x - side * h * (0.045f + s * 0.055f);
                    float sz = -h * 0.13f - s * h * 0.02f;
                    AddMeshPart(torso, $"BellStack_{tag}_{s}", m.HydraulicCylinder,
                        new Vector3(sx, h * 0.495f, sz),
                        new Vector3(h * 0.044f, h * 0.21f, h * 0.044f), pal.Copper);
                    AddMeshPart(torso, $"BellStackCap_{tag}_{s}", m.HydraulicCylinder,
                        new Vector3(sx, h * 0.60f, sz),
                        new Vector3(h * 0.056f, h * 0.032f, h * 0.056f), pal.DarkIron);
                }

                // Twin Shoulder Apocalypse 8-Tube Batteries (16 tubes total!)
                BuildMissilePod(torso, $"ApocalypsePod_{tag}",
                    new Vector3(x, h * 0.545f, h * 0.04f),
                    new Vector3(h * 0.165f, h * 0.09f, h * 0.155f), 4, 2, pal, m);
            }

            // Huge Rear Siege Furnace + Spinning Rear Turbine Core
            BuildRearExhaustAndTurbine(
                torso, refs, h,
                stackSpread: h * 0.18f, stackY: h * 0.25f, stackZ: -h * 0.23f,
                stackRadius: h * 0.056f, stackHeight: h * 0.24f, stackTiltX: -12f,
                turbineY: h * 0.19f, turbineZ: -h * 0.24f, turbineDiam: h * 0.22f,
                pal: pal, m: m);

            // LEFT ARM: Twin Siege Autocannons with Wide Mantlet Shield
            refs.LeftArmPivot = CreatePivot(torso, "LeftArmPivot", new Vector3(-h * 0.36f, h * 0.125f, h * 0.03f));
            AddMeshPart(refs.LeftArmPivot, "SiegeShoulderDrum", m.HydraulicCylinder,
                Vector3.zero, new Vector3(h * 0.13f, h * 0.14f, h * 0.13f), pal.Endo, Quaternion.Euler(0f, 0f, 90f));
            AddMeshPart(refs.LeftArmPivot, "SiegeArmPiston_In", m.HydraulicCylinder,
                new Vector3(h * 0.055f, -h * 0.02f, h * 0.09f), new Vector3(h * 0.028f, h * 0.15f, h * 0.028f),
                pal.Brass, Quaternion.Euler(84f, 0f, 0f));
            AddMeshPart(refs.LeftArmPivot, "SiegeArmPiston_Out", m.HydraulicCylinder,
                new Vector3(-h * 0.055f, -h * 0.02f, h * 0.09f), new Vector3(h * 0.028f, h * 0.15f, h * 0.028f),
                pal.Brass, Quaternion.Euler(84f, 0f, 0f));
            AddMeshPart(refs.LeftArmPivot, "SiegeArmMount", m.ChamferedBox,
                new Vector3(0f, -h * 0.015f, h * 0.14f), new Vector3(h * 0.155f, h * 0.145f, h * 0.22f), pal.Armor);

            // Wide Siege Mantlet Gun-Shield
            AddMeshPart(refs.LeftArmPivot, "SiegeMantletShield", m.GunShield,
                new Vector3(-h * 0.02f, h * 0.015f, h * 0.26f), new Vector3(h * 0.23f, h * 0.21f, h * 0.18f), pal.Armor);
            AddMeshPart(refs.LeftArmPivot, "SiegeMantletTrim", m.ChamferedBox,
                new Vector3(-h * 0.02f, h * 0.115f, h * 0.27f), new Vector3(h * 0.22f, h * 0.026f, h * 0.045f), pal.Trim);
            AddMeshPart(refs.LeftArmPivot, "SiegeMantletHazard", m.ChamferedBox,
                new Vector3(-h * 0.02f, -h * 0.082f, h * 0.27f), new Vector3(h * 0.21f, h * 0.028f, h * 0.04f), pal.Hazard);

            Transform leftBarrel = CreatePivot(refs.LeftArmPivot, "TwinSiegeBarrels", new Vector3(0f, -h * 0.02f, h * 0.27f));
            AddMeshPart(leftBarrel, "SiegeReceiver", m.ChamferedBox, Vector3.zero,
                new Vector3(h * 0.145f, h * 0.12f, h * 0.26f), pal.GunMetal);
            for (int b = -1; b <= 1; b += 2)
            {
                string bTag = b < 0 ? "L" : "R";
                float bx = b * h * 0.042f;
                AddMeshPart(leftBarrel, $"SiegeJacket_{bTag}", m.HydraulicCylinder,
                    new Vector3(bx, 0f, h * 0.14f), new Vector3(h * 0.056f, h * 0.16f, h * 0.056f),
                    pal.Copper, Quaternion.Euler(90f, 0f, 0f));
                AddMeshPart(leftBarrel, $"SiegeBarrel_{bTag}", m.HydraulicCylinder,
                    new Vector3(bx, 0f, h * 0.24f), new Vector3(h * 0.040f, h * 0.30f, h * 0.040f),
                    pal.GunMetal, Quaternion.Euler(90f, 0f, 0f));
                AddMeshPart(leftBarrel, $"SiegeMuzzleBrake_{bTag}", m.ChamferedBox,
                    new Vector3(bx, 0f, h * 0.37f), new Vector3(h * 0.056f, h * 0.054f, h * 0.065f), pal.DarkIron);
            }
            // Rotating side ammo-drum spindle for Left Arm firing feedback
            Transform ammoSpindle = CreatePivot(leftBarrel, "SiegeAmmoSpindle", new Vector3(-h * 0.095f, -h * 0.01f, -h * 0.02f));
            AddMeshPart(ammoSpindle, "AmmoDrumCore", m.HydraulicCylinder, Vector3.zero,
                new Vector3(h * 0.085f, h * 0.11f, h * 0.085f), pal.Brass, Quaternion.Euler(90f, 0f, 0f));
            AddMeshPart(ammoSpindle, "AmmoDrumRibA", m.ChamferedBox, Vector3.zero,
                new Vector3(h * 0.095f, h * 0.022f, h * 0.095f), pal.DarkIron);
            AddMeshPart(ammoSpindle, "AmmoDrumRibB", m.ChamferedBox, Vector3.zero,
                new Vector3(h * 0.022f, h * 0.095f, h * 0.095f), pal.DarkIron);

            refs.SpinningBarrelPivot = ammoSpindle;
            refs.LeftBarrelVisual = leftBarrel;
            refs.LeftMuzzle = CreatePivot(leftBarrel, "LeftMuzzle", new Vector3(0f, 0f, h * 0.41f));

            // RIGHT ARM: Colossal Multi-Coil Volcano Beam Lance
            refs.RightArmPivot = CreatePivot(torso, "RightArmPivot", new Vector3(h * 0.36f, h * 0.125f, h * 0.03f));
            AddMeshPart(refs.RightArmPivot, "LanceShoulderDrum", m.HydraulicCylinder,
                Vector3.zero, new Vector3(h * 0.135f, h * 0.145f, h * 0.135f), pal.Endo, Quaternion.Euler(0f, 0f, 90f));
            AddMeshPart(refs.RightArmPivot, "LanceMountArmor", m.ChamferedBox,
                new Vector3(0f, -h * 0.01f, h * 0.14f), new Vector3(h * 0.165f, h * 0.155f, h * 0.24f), pal.Armor);
            AddMeshPart(refs.RightArmPivot, "LanceGunShield", m.GunShield,
                new Vector3(h * 0.025f, h * 0.025f, h * 0.27f), new Vector3(h * 0.21f, h * 0.20f, h * 0.18f),
                pal.Armor, Quaternion.Euler(0f, 10f, 0f));
            AddMeshPart(refs.RightArmPivot, "LanceShieldTrim", m.ChamferedBox,
                new Vector3(h * 0.025f, h * 0.12f, h * 0.28f), new Vector3(h * 0.205f, h * 0.026f, h * 0.045f),
                pal.Trim, Quaternion.Euler(0f, 10f, 0f));

            Transform rightBarrel = CreatePivot(refs.RightArmPivot, "VolcanoLanceBarrel", new Vector3(0f, -h * 0.015f, h * 0.30f));
            AddMeshPart(rightBarrel, "LanceChassis", m.ChamferedBox, new Vector3(0f, 0f, h * 0.02f),
                new Vector3(h * 0.135f, h * 0.135f, h * 0.38f), pal.GunMetal);
            AddMeshPart(rightBarrel, "LancePerforatedShroud", m.ChamferedBox, new Vector3(0f, -h * 0.025f, h * 0.05f),
                new Vector3(h * 0.145f, h * 0.075f, h * 0.32f), pal.PerforatedSteel);
            AddMeshPart(rightBarrel, "LanceHazardBand", m.ChamferedBox, new Vector3(0f, h * 0.068f, -h * 0.09f),
                new Vector3(h * 0.142f, h * 0.026f, h * 0.08f), pal.Hazard);

            // 4 Sequential Volcano Accelerator Coils + Copper Capacitors
            for (int c = 0; c < 4; c++)
            {
                float cz = -h * 0.06f + c * h * 0.085f;
                AddMeshPart(rightBarrel, $"VolcanoCoil_{c}", m.HydraulicCylinder,
                    new Vector3(0f, h * 0.02f, cz), new Vector3(h * 0.115f, h * 0.036f, h * 0.115f),
                    pal.Reactor, Quaternion.Euler(90f, 0f, 0f));
                AddMeshPart(rightBarrel, $"VolcanoCopperFin_{c}", m.HydraulicCylinder,
                    new Vector3(0f, h * 0.02f, cz + h * 0.038f), new Vector3(h * 0.125f, h * 0.020f, h * 0.125f),
                    pal.Copper, Quaternion.Euler(90f, 0f, 0f));
            }
            // Twin pronged focusing rails at lance muzzle
            AddMeshPart(rightBarrel, "LanceProngTop", m.ChamferedBox, new Vector3(0f, h * 0.058f, h * 0.24f),
                new Vector3(h * 0.055f, h * 0.028f, h * 0.16f), pal.Trim);
            AddMeshPart(rightBarrel, "LanceProngBot", m.ChamferedBox, new Vector3(0f, -h * 0.048f, h * 0.24f),
                new Vector3(h * 0.055f, h * 0.028f, h * 0.16f), pal.DarkIron);
            AddMeshPart(rightBarrel, "LanceCoreBeamRail", m.HydraulicCylinder, new Vector3(0f, h * 0.01f, h * 0.22f),
                new Vector3(h * 0.048f, h * 0.18f, h * 0.048f), pal.Reactor, Quaternion.Euler(90f, 0f, 0f));

            refs.RightBarrelVisual = rightBarrel;
            refs.RightMuzzle = CreatePivot(rightBarrel, "RightMuzzle", new Vector3(0f, h * 0.01f, h * 0.33f));

            // Twin Shoulder Apocalypse Muzzles
            refs.CarapaceMuzzles = new[]
            {
                CreatePivot(torso, "CarapaceMuzzle_L", new Vector3(-h * 0.315f, h * 0.57f, h * 0.12f)),
                CreatePivot(torso, "CarapaceMuzzle_R", new Vector3(h * 0.315f, h * 0.57f, h * 0.12f))
            };

            refs.ThrusterFlames = BuildThrusterPair(torso, h * 0.22f, h * 0.12f, -h * 0.27f, h * 0.092f, pal, m);
        }

        // =====================================================================
        // Shared Mechanical Sub-Assemblies
        // =====================================================================
        private static Quaternion GetSymmetricPauldronRot(int side, float localTiltZ)
        {
            // CurvedPauldron naturally drapes down +X; rotate 180 deg around Y for the left (-X) shoulder
            // so triangle winding stays outward-facing with crisp specular lighting.
            Quaternion tilt = Quaternion.Euler(0f, 0f, localTiltZ);
            return side > 0 ? tilt : Quaternion.Euler(0f, 180f, 0f) * tilt;
        }

        private static void BuildRearExhaustAndTurbine(
            Transform torso,
            MechVisualRigRefs refs,
            float h,
            float stackSpread,
            float stackY,
            float stackZ,
            float stackRadius,
            float stackHeight,
            float stackTiltX,
            float turbineY,
            float turbineZ,
            float turbineDiam,
            MechPalette pal,
            MechMeshes m)
        {
            // Rear armored reactor backpack housing
            AddMeshPart(torso, "RearReactorHousing", m.ChamferedBox,
                new Vector3(0f, turbineY, turbineZ + h * 0.045f),
                new Vector3(turbineDiam * 1.45f, turbineDiam * 1.15f, h * 0.10f), pal.DarkIron);

            // Glowing rear plasma core recess (Flank weakspot!)
            AddMeshPart(torso, "RearPlasmaCore", m.HydraulicCylinder,
                new Vector3(0f, turbineY, turbineZ - h * 0.008f),
                new Vector3(turbineDiam * 0.88f, h * 0.045f, turbineDiam * 0.88f),
                pal.Reactor, Quaternion.Euler(90f, 0f, 0f));

            // Outer metallic turbine shroud ring
            AddMeshPart(torso, "RearTurbineHousing", m.HydraulicCylinder,
                new Vector3(0f, turbineY, turbineZ - h * 0.002f),
                new Vector3(turbineDiam * 1.04f, h * 0.036f, turbineDiam * 1.04f),
                pal.Endo, Quaternion.Euler(90f, 0f, 0f));

            // Spinning Rear Turbine Wheel (rotates faster as reactor heats up / Redlines!)
            Transform turbinePivot = CreatePivot(torso, "RearTurbinePivot", new Vector3(0f, turbineY, turbineZ - h * 0.025f));
            AddMeshPart(turbinePivot, "TurbineHub", m.HydraulicCylinder, Vector3.zero,
                new Vector3(turbineDiam * 0.28f, h * 0.032f, turbineDiam * 0.28f), pal.Brass, Quaternion.Euler(90f, 0f, 0f));
            for (int b = 0; b < 4; b++)
            {
                float angle = b * 45f;
                AddMeshPart(turbinePivot, $"TurbineBlade_{b}", m.ChamferedBox, Vector3.zero,
                    new Vector3(turbineDiam * 0.82f, turbineDiam * 0.11f, h * 0.016f),
                    pal.GunMetal, Quaternion.Euler(0f, 0f, angle));
            }
            refs.RearTurbinePivot = turbinePivot;

            // Twin Rear Perforated Copper Exhaust Smokestacks
            Quaternion tilt = Quaternion.Euler(stackTiltX, 0f, 0f);
            for (int side = -1; side <= 1; side += 2)
            {
                string tag = side < 0 ? "L" : "R";
                Vector3 basePos = new Vector3(side * stackSpread, stackY, stackZ);
                AddMeshPart(torso, $"ExhaustStackShroud_{tag}", m.HydraulicCylinder, basePos,
                    new Vector3(stackRadius * 2f, stackHeight, stackRadius * 2f), pal.Copper, tilt);
                AddMeshPart(torso, $"ExhaustStackBandA_{tag}", m.HydraulicCylinder,
                    basePos + tilt * new Vector3(0f, -stackHeight * 0.22f, 0f),
                    new Vector3(stackRadius * 2.28f, stackHeight * 0.10f, stackRadius * 2.28f), pal.Brass, tilt);
                AddMeshPart(torso, $"ExhaustStackBandB_{tag}", m.HydraulicCylinder,
                    basePos + tilt * new Vector3(0f, stackHeight * 0.22f, 0f),
                    new Vector3(stackRadius * 2.28f, stackHeight * 0.10f, stackRadius * 2.28f), pal.Brass, tilt);
                AddMeshPart(torso, $"ExhaustStackCrown_{tag}", m.HydraulicCylinder,
                    basePos + tilt * new Vector3(0f, stackHeight * 0.52f, 0f),
                    new Vector3(stackRadius * 2.45f, stackHeight * 0.14f, stackRadius * 2.45f), pal.DarkIron, tilt);
            }
        }

        private static void BuildMissilePod(
            Transform parent, string name, Vector3 localPos, Vector3 podScale, int cols, int rows, MechPalette pal, MechMeshes m)
        {
            Transform podPivot = CreatePivot(parent, name, localPos);
            AddMeshPart(podPivot, "PodBody", m.ChamferedBox, Vector3.zero, podScale, pal.GunMetal);
            AddMeshPart(podPivot, "PodTopArmor", m.ChamferedBox,
                new Vector3(0f, podScale.y * 0.54f, 0f),
                new Vector3(podScale.x * 1.06f, podScale.y * 0.22f, podScale.z * 1.05f), pal.Armor);
            AddMeshPart(podPivot, "PodTrimCap", m.ChamferedBox,
                new Vector3(0f, podScale.y * 0.65f, podScale.z * 0.42f),
                new Vector3(podScale.x * 1.08f, podScale.y * 0.14f, podScale.z * 0.22f), pal.Trim);

            // Visible multi-tube launch array on the front face
            float tubeW = (podScale.x * 0.82f) / Mathf.Max(1, cols);
            float tubeH = (podScale.y * 0.72f) / Mathf.Max(1, rows);
            float tubeDiam = Mathf.Min(tubeW, tubeH) * 0.76f;
            float frontZ = podScale.z * 0.50f;

            for (int r = 0; r < rows; r++)
            {
                float ty = ((r + 0.5f) / rows - 0.5f) * (podScale.y * 0.72f);
                for (int c = 0; c < cols; c++)
                {
                    float tx = ((c + 0.5f) / cols - 0.5f) * (podScale.x * 0.82f);
                    AddMeshPart(podPivot, $"Tube_{r}_{c}", m.HydraulicCylinder,
                        new Vector3(tx, ty, frontZ),
                        new Vector3(tubeDiam, podScale.z * 0.12f, tubeDiam),
                        pal.DarkIron, Quaternion.Euler(90f, 0f, 0f));
                    AddMeshPart(podPivot, $"Warhead_{r}_{c}", m.HydraulicCylinder,
                        new Vector3(tx, ty, frontZ + podScale.z * 0.045f),
                        new Vector3(tubeDiam * 0.56f, podScale.z * 0.06f, tubeDiam * 0.56f),
                        pal.Brass, Quaternion.Euler(90f, 0f, 0f));
                }
            }
        }

        private static Transform[] BuildThrusterPair(
            Transform parent, float xSpread, float yPos, float zPos, float size, MechPalette pal, MechMeshes m)
        {
            Transform[] flames = new Transform[2];
            for (int i = 0; i < 2; i++)
            {
                float x = i == 0 ? -xSpread : xSpread;
                AddMeshPart(parent, $"ThrusterBell_{i}", m.HydraulicCylinder,
                    new Vector3(x, yPos, zPos), new Vector3(size * 1.05f, size * 1.15f, size * 1.05f),
                    pal.DarkIron, Quaternion.Euler(90f, 0f, 0f));
                AddMeshPart(parent, $"ThrusterCollar_{i}", m.HydraulicCylinder,
                    new Vector3(x, yPos, zPos - size * 0.45f), new Vector3(size * 1.18f, size * 0.24f, size * 1.18f),
                    pal.Copper, Quaternion.Euler(90f, 0f, 0f));

                // Unrotated flame pivot anchored right at the nozzle exit so scaling localScale.z stretches cleanly backward!
                Transform flamePivot = CreatePivot(parent, $"ThrusterFlame_{i}", new Vector3(x, yPos, zPos - size * 0.55f));
                flamePivot.localScale = new Vector3(size * 0.62f, size * 0.62f, size * 1.85f);
                GameObject flameMesh = AddMeshPart(flamePivot, "PlumeMesh", m.HydraulicCylinder,
                    new Vector3(0f, 0f, -0.5f), Vector3.one, pal.Flame, Quaternion.Euler(90f, 0f, 0f));
                MeshRenderer flameRenderer = flameMesh.GetComponent<MeshRenderer>();
                flameRenderer.shadowCastingMode = ShadowCastingMode.Off;
                flameRenderer.receiveShadows = false;
                flamePivot.gameObject.SetActive(false);
                flames[i] = flamePivot;
            }
            return flames;
        }

        private static void BuildAegisShieldShell(
            MechVisualRigRefs refs, float h, MechArchetypeId archetype, TeamId team)
        {
            GameObject shieldObj = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            shieldObj.name = "AegisShieldShell";
            shieldObj.transform.SetParent(refs.TorsoPivot, false);
            shieldObj.transform.localPosition = new Vector3(0f, h * 0.14f, 0f);
            float shieldDiam = h * (archetype == MechArchetypeId.Cathedral ? 0.80f : 0.74f);
            shieldObj.transform.localScale = new Vector3(shieldDiam, shieldDiam * 1.14f, shieldDiam);
            Object.Destroy(shieldObj.GetComponent<Collider>());

            Color shieldBase = team == TeamId.Blue
                ? new Color(0.22f, 0.78f, 1.0f, 0.12f)
                : new Color(1.0f, 0.40f, 0.18f, 0.12f);
            string prefix = $"{archetype}_{team}";
            Texture2D hexTex = ProceduralTextureBank.GetHexShieldTexture();

            refs.ShieldShellMat = MaterialFactory.CreateShieldInstance($"{prefix}_AegisShield", shieldBase, hexTex, 1.6f);
            refs.ShieldShellRenderer = shieldObj.GetComponent<Renderer>();
            refs.ShieldShellRenderer.sharedMaterial = refs.ShieldShellMat;
            refs.ShieldShellRenderer.shadowCastingMode = ShadowCastingMode.Off;
            refs.ShieldShellRenderer.receiveShadows = false;
        }

        private static Transform CreatePivot(Transform parent, string name, Vector3 localPos)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            return go.transform;
        }

        private static GameObject AddMeshPart(
            Transform parent,
            string name,
            Mesh mesh,
            Vector3 localPos,
            Vector3 localScale,
            Material mat,
            Quaternion? localRot = null)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = localScale;
            if (localRot.HasValue)
                go.transform.localRotation = localRot.Value;

            MeshFilter mf = go.AddComponent<MeshFilter>();
            mf.sharedMesh = mesh;

            MeshRenderer mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = ShadowCastingMode.On;
            mr.receiveShadows = true;
            return go;
        }
    }
}
