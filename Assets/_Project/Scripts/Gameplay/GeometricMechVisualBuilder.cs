using IronReliquary.Core;
using UnityEngine;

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
    }

    /// <summary>
    /// Assembles distinct, articulated brutalist/gothic geometric silhouettes for
    /// Jackal (15m digitigrade scout), Paladin (22m vaulted brawler), and Cathedral (30m twin-tower fortress).
    /// Zero external FBX or Blender rigging dependencies required for the MVP.
    /// </summary>
    public static class GeometricMechVisualBuilder
    {
        public static MechVisualRigRefs Build(Transform root, MechChassisDefinition chassis, TeamId team)
        {
            MechVisualRigRefs refs = new MechVisualRigRefs
            {
                ReverseJoint = chassis.ReverseJointLegs
            };

            Color teamPrimary = team == TeamId.Blue
                ? new Color(0.18f, 0.36f, 0.62f)
                : new Color(0.62f, 0.17f, 0.15f);
            Color teamAccent = team == TeamId.Blue
                ? new Color(0.84f, 0.72f, 0.32f)
                : new Color(0.95f, 0.56f, 0.18f);
            Color darkIron = new Color(0.17f, 0.18f, 0.21f);
            Color gunMetal = new Color(0.26f, 0.28f, 0.32f);
            Color visorColor = team == TeamId.Blue
                ? new Color(0.25f, 0.88f, 1.0f)
                : new Color(1.0f, 0.32f, 0.18f);

            string prefix = $"{chassis.ArchetypeId}_{team}";
            Material armorMat = MaterialFactory.GetOpaque($"{prefix}_Armor", teamPrimary, 0.52f, 0.42f);
            Material accentMat = MaterialFactory.GetOpaque($"{prefix}_Accent", teamAccent, 0.65f, 0.55f);
            Material ironMat = MaterialFactory.GetOpaque("Mech_DarkIron", darkIron, 0.62f, 0.35f);
            Material gunMat = MaterialFactory.GetOpaque("Mech_GunMetal", gunMetal, 0.72f, 0.48f);
            Material visorMat = MaterialFactory.GetEmissive($"{prefix}_Visor", visorColor, 2.8f);
            Material flameMat = MaterialFactory.GetEmissive("Mech_ThrusterFlame", new Color(0.32f, 0.78f, 1.0f), 3.2f);
            Material reactorMat = MaterialFactory.CreateEmissiveInstance($"{prefix}_ReactorVent", new Color(0.9f, 0.35f, 0.1f), 0.8f);
            refs.ReactorVentMat = reactorMat;

            // Scale proportions cleanly to chassis height (15m / 22m / 30m)
            float h = chassis.HeightMeters;
            float hipHeight = h * 0.47f;
            float legSpread = h * 0.16f;
            float torsoHeight = h * 0.52f;

            refs.LowerBodyPivot = CreatePivot(root, "LowerBodyPivot", Vector3.zero);
            refs.PelvisPivot = CreatePivot(refs.LowerBodyPivot, "PelvisPivot", new Vector3(0f, hipHeight, 0f));

            // Pelvis block
            AddPart(refs.PelvisPivot, "PelvisCore", Vector3.zero, new Vector3(legSpread * 2.2f, h * 0.08f, h * 0.16f), ironMat);
            AddPart(refs.PelvisPivot, "PelvisFrontPlate", new Vector3(0f, -h * 0.01f, h * 0.09f), new Vector3(legSpread * 1.15f, h * 0.10f, h * 0.04f), armorMat);

            // Articulated Legs
            BuildLeg(refs.PelvisPivot, "LeftLeg", -legSpread, hipHeight, h, chassis.ReverseJointLegs, armorMat, ironMat, accentMat, out refs.LeftHip, out refs.LeftKnee);
            BuildLeg(refs.PelvisPivot, "RightLeg", legSpread, hipHeight, h, chassis.ReverseJointLegs, armorMat, ironMat, accentMat, out refs.RightHip, out refs.RightKnee);

            // Upper Torso Pivot (decoupled Yaw)
            refs.TorsoPivot = CreatePivot(root, "TorsoPivot", new Vector3(0f, torsoHeight, 0f));

            // Chassis-specific Torso, Head/Cowl, Arms, Carapace, and Thrusters
            switch (chassis.ArchetypeId)
            {
                case MechArchetypeId.Jackal:
                    BuildJackalUpper(refs, h, armorMat, accentMat, ironMat, gunMat, visorMat, reactorMat, flameMat);
                    break;
                case MechArchetypeId.Cathedral:
                    BuildCathedralUpper(refs, h, armorMat, accentMat, ironMat, gunMat, visorMat, reactorMat, flameMat);
                    break;
                default:
                    BuildPaladinUpper(refs, h, armorMat, accentMat, ironMat, gunMat, visorMat, reactorMat, flameMat);
                    break;
            }

            // Layered Aegis Shield translucent sphere around torso
            GameObject shieldObj = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            shieldObj.name = "AegisShieldShell";
            shieldObj.transform.SetParent(refs.TorsoPivot, false);
            shieldObj.transform.localPosition = new Vector3(0f, h * 0.12f, 0f);
            float shieldDiam = h * 0.72f;
            shieldObj.transform.localScale = new Vector3(shieldDiam, shieldDiam * 1.15f, shieldDiam);
            Object.Destroy(shieldObj.GetComponent<Collider>());

            Color shieldBase = team == TeamId.Blue
                ? new Color(0.22f, 0.76f, 1.0f, 0.11f)
                : new Color(1.0f, 0.42f, 0.22f, 0.11f);
            refs.ShieldShellMat = MaterialFactory.CreateTransparentInstance($"{prefix}_AegisShield", shieldBase, 1.2f);
            refs.ShieldShellRenderer = shieldObj.GetComponent<Renderer>();
            refs.ShieldShellRenderer.sharedMaterial = refs.ShieldShellMat;

            // Camera & Floating World Health Bar anchors
            refs.CameraAnchor = CreatePivot(root, "CameraAnchor", new Vector3(0f, h * 0.78f, 0f));
            refs.WorldBarAnchor = CreatePivot(root, "WorldBarAnchor", new Vector3(0f, h * 1.16f, 0f));

            return refs;
        }

        private static void BuildLeg(
            Transform pelvis,
            string label,
            float xOffset,
            float hipHeight,
            float totalHeight,
            bool reverseJoint,
            Material armorMat,
            Material ironMat,
            Material accentMat,
            out Transform hipPivot,
            out Transform kneePivot)
        {
            hipPivot = CreatePivot(pelvis, $"{label}_Hip", new Vector3(xOffset, 0f, 0f));
            float upperLen = hipHeight * 0.50f;
            float lowerLen = hipHeight * 0.50f;
            float legThick = totalHeight * 0.085f;

            if (reverseJoint)
            {
                // Digitigrade scout leg: thigh sweeps slightly forward, shin angles back
                AddPart(hipPivot, "HipJoint", Vector3.zero, Vector3.one * (legThick * 1.15f), ironMat);
                AddPart(hipPivot, "Thigh", new Vector3(0f, -upperLen * 0.48f, upperLen * 0.22f), new Vector3(legThick, upperLen * 1.05f, legThick * 1.1f), armorMat, Quaternion.Euler(-22f, 0f, 0f));

                kneePivot = CreatePivot(hipPivot, $"{label}_Knee", new Vector3(0f, -upperLen * 0.90f, upperLen * 0.42f));
                AddPart(kneePivot, "KneeActuator", Vector3.zero, new Vector3(legThick * 1.1f, legThick, legThick * 1.1f), accentMat);
                AddPart(kneePivot, "Shin", new Vector3(0f, -lowerLen * 0.48f, -lowerLen * 0.24f), new Vector3(legThick * 0.85f, lowerLen * 1.08f, legThick * 0.95f), ironMat, Quaternion.Euler(22f, 0f, 0f));
                AddPart(kneePivot, "ClawFoot", new Vector3(0f, -lowerLen * 0.95f, -lowerLen * 0.12f), new Vector3(legThick * 1.6f, totalHeight * 0.045f, legThick * 2.5f), armorMat);
            }
            else
            {
                // Upright heavy bipedal Titan leg
                AddPart(hipPivot, "HipJoint", Vector3.zero, Vector3.one * (legThick * 1.25f), ironMat);
                AddPart(hipPivot, "Thigh", new Vector3(0f, -upperLen * 0.5f, 0f), new Vector3(legThick * 1.15f, upperLen, legThick * 1.25f), armorMat);

                kneePivot = CreatePivot(hipPivot, $"{label}_Knee", new Vector3(0f, -upperLen, 0f));
                AddPart(kneePivot, "KneeShield", new Vector3(0f, 0f, legThick * 0.65f), new Vector3(legThick * 1.25f, legThick * 1.35f, legThick * 0.45f), accentMat);
                AddPart(kneePivot, "Greave", new Vector3(0f, -lowerLen * 0.5f, 0f), new Vector3(legThick * 1.30f, lowerLen, legThick * 1.40f), armorMat);
                AddPart(kneePivot, "PistonBack", new Vector3(0f, -lowerLen * 0.45f, -legThick * 0.6f), new Vector3(legThick * 0.5f, lowerLen * 0.85f, legThick * 0.5f), ironMat);
                AddPart(kneePivot, "FootBase", new Vector3(0f, -lowerLen + totalHeight * 0.03f, legThick * 0.25f), new Vector3(legThick * 1.85f, totalHeight * 0.06f, legThick * 2.4f), ironMat);
            }
        }

        private static void BuildJackalUpper(
            MechVisualRigRefs refs, float h,
            Material armor, Material accent, Material iron, Material gun, Material visor, Material reactor, Material flame)
        {
            // Hunched predatory forward hull
            AddPart(refs.TorsoPivot, "HunchedCarapace", new Vector3(0f, h * 0.14f, h * 0.08f), new Vector3(h * 0.34f, h * 0.22f, h * 0.44f), armor, Quaternion.Euler(14f, 0f, 0f));
            AddPart(refs.TorsoPivot, "HoundCowlHead", new Vector3(0f, h * 0.13f, h * 0.30f), new Vector3(h * 0.18f, h * 0.13f, h * 0.22f), armor, Quaternion.Euler(18f, 0f, 0f));
            AddPart(refs.TorsoPivot, "VisorSlit", new Vector3(0f, h * 0.13f, h * 0.405f), new Vector3(h * 0.14f, h * 0.035f, h * 0.03f), visor);
            AddPart(refs.TorsoPivot, "DorsalSpineTrim", new Vector3(0f, h * 0.26f, h * 0.02f), new Vector3(h * 0.12f, h * 0.05f, h * 0.34f), accent);

            // Exposed Rear Reactor Vent
            AddPart(refs.TorsoPivot, "RearReactorCore", new Vector3(0f, h * 0.14f, -h * 0.18f), new Vector3(h * 0.20f, h * 0.14f, h * 0.08f), reactor);

            // Left Arm: Twin Vulcan Shredder
            refs.LeftArmPivot = CreatePivot(refs.TorsoPivot, "LeftArmPivot", new Vector3(-h * 0.26f, h * 0.09f, h * 0.06f));
            AddPart(refs.LeftArmPivot, "Mount", Vector3.zero, new Vector3(h * 0.10f, h * 0.10f, h * 0.16f), iron);
            Transform leftBarrel = CreatePivot(refs.LeftArmPivot, "VulcanBarrelGroup", new Vector3(0f, 0f, h * 0.24f));
            AddPart(leftBarrel, "BarrelA", new Vector3(-h * 0.03f, 0f, 0f), new Vector3(h * 0.035f, h * 0.035f, h * 0.34f), gun);
            AddPart(leftBarrel, "BarrelB", new Vector3(h * 0.03f, 0f, 0f), new Vector3(h * 0.035f, h * 0.035f, h * 0.34f), gun);
            refs.LeftBarrelVisual = leftBarrel;
            refs.LeftMuzzle = CreatePivot(leftBarrel, "LeftMuzzle", new Vector3(0f, 0f, h * 0.19f));

            // Right Arm: Sunfire Plasma Gun
            refs.RightArmPivot = CreatePivot(refs.TorsoPivot, "RightArmPivot", new Vector3(h * 0.26f, h * 0.09f, h * 0.06f));
            AddPart(refs.RightArmPivot, "Mount", Vector3.zero, new Vector3(h * 0.12f, h * 0.12f, h * 0.18f), armor);
            Transform rightBarrel = CreatePivot(refs.RightArmPivot, "PlasmaHousing", new Vector3(0f, 0f, h * 0.22f));
            AddPart(rightBarrel, "Chassis", Vector3.zero, new Vector3(h * 0.11f, h * 0.12f, h * 0.30f), gun);
            AddPart(rightBarrel, "PlasmaCoils", new Vector3(0f, h * 0.04f, 0f), new Vector3(h * 0.07f, h * 0.06f, h * 0.22f), visor);
            refs.RightBarrelVisual = rightBarrel;
            refs.RightMuzzle = CreatePivot(rightBarrel, "RightMuzzle", new Vector3(0f, 0f, h * 0.18f));

            // Carapace Micro-Swarm Pod
            AddPart(refs.TorsoPivot, "MicroSwarmPod", new Vector3(0f, h * 0.31f, -h * 0.02f), new Vector3(h * 0.18f, h * 0.08f, h * 0.14f), gun);
            refs.CarapaceMuzzles = new[]
            {
                CreatePivot(refs.TorsoPivot, "CarapaceMuzzle_0", new Vector3(-h * 0.05f, h * 0.36f, h * 0.02f)),
                CreatePivot(refs.TorsoPivot, "CarapaceMuzzle_1", new Vector3(h * 0.05f, h * 0.36f, h * 0.02f))
            };

            // Large Hip/Dorsal Vernier Thrusters
            refs.ThrusterFlames = BuildThrusterPair(refs.TorsoPivot, h * 0.19f, h * 0.12f, -h * 0.22f, h * 0.09f, iron, flame);
        }

        private static void BuildPaladinUpper(
            MechVisualRigRefs refs, float h,
            Material armor, Material accent, Material iron, Material gun, Material visor, Material reactor, Material flame)
        {
            // Upright chivalric torso + vaulted gothic pauldrons
            AddPart(refs.TorsoPivot, "ChestCore", new Vector3(0f, h * 0.17f, 0f), new Vector3(h * 0.32f, h * 0.27f, h * 0.26f), armor);
            AddPart(refs.TorsoPivot, "ChestCrest", new Vector3(0f, h * 0.19f, h * 0.14f), new Vector3(h * 0.16f, h * 0.14f, h * 0.04f), accent);
            AddPart(refs.TorsoPivot, "HelmCowl", new Vector3(0f, h * 0.26f, h * 0.13f), new Vector3(h * 0.14f, h * 0.12f, h * 0.14f), armor);
            AddPart(refs.TorsoPivot, "Visor", new Vector3(0f, h * 0.26f, h * 0.205f), new Vector3(h * 0.11f, h * 0.03f, h * 0.02f), visor);

            // Vaulted Shoulder Pauldrons
            AddPart(refs.TorsoPivot, "Pauldron_L", new Vector3(-h * 0.24f, h * 0.27f, 0f), new Vector3(h * 0.18f, h * 0.15f, h * 0.26f), armor, Quaternion.Euler(0f, 0f, 16f));
            AddPart(refs.TorsoPivot, "Pauldron_R", new Vector3(h * 0.24f, h * 0.27f, 0f), new Vector3(h * 0.18f, h * 0.15f, h * 0.26f), armor, Quaternion.Euler(0f, 0f, -16f));
            AddPart(refs.TorsoPivot, "PauldronTrim_L", new Vector3(-h * 0.26f, h * 0.35f, 0f), new Vector3(h * 0.16f, h * 0.03f, h * 0.27f), accent, Quaternion.Euler(0f, 0f, 16f));
            AddPart(refs.TorsoPivot, "PauldronTrim_R", new Vector3(h * 0.26f, h * 0.35f, 0f), new Vector3(h * 0.16f, h * 0.03f, h * 0.27f), accent, Quaternion.Euler(0f, 0f, -16f));

            // Glowing Dorsal Rear Reactor (Flank weakspot)
            AddPart(refs.TorsoPivot, "RearReactorHousing", new Vector3(0f, h * 0.18f, -h * 0.16f), new Vector3(h * 0.22f, h * 0.20f, h * 0.10f), iron);
            AddPart(refs.TorsoPivot, "RearReactorVents", new Vector3(0f, h * 0.19f, -h * 0.21f), new Vector3(h * 0.16f, h * 0.14f, h * 0.04f), reactor);

            // Left Arm: Assault Autocannon
            refs.LeftArmPivot = CreatePivot(refs.TorsoPivot, "LeftArmPivot", new Vector3(-h * 0.28f, h * 0.16f, h * 0.02f));
            AddPart(refs.LeftArmPivot, "ArmHousing", Vector3.zero, new Vector3(h * 0.11f, h * 0.12f, h * 0.20f), iron);
            Transform leftBarrel = CreatePivot(refs.LeftArmPivot, "AutocannonBarrel", new Vector3(0f, -h * 0.02f, h * 0.23f));
            AddPart(leftBarrel, "Receiver", Vector3.zero, new Vector3(h * 0.09f, h * 0.09f, h * 0.24f), gun);
            AddPart(leftBarrel, "Tube", new Vector3(0f, 0f, h * 0.15f), new Vector3(h * 0.045f, h * 0.045f, h * 0.22f), gun);
            refs.LeftBarrelVisual = leftBarrel;
            refs.LeftMuzzle = CreatePivot(leftBarrel, "LeftMuzzle", new Vector3(0f, 0f, h * 0.26f));

            // Right Arm: Cinder Thermal Lance / Saw-Cleaver
            refs.RightArmPivot = CreatePivot(refs.TorsoPivot, "RightArmPivot", new Vector3(h * 0.28f, h * 0.16f, h * 0.02f));
            AddPart(refs.RightArmPivot, "ArmHousing", Vector3.zero, new Vector3(h * 0.12f, h * 0.12f, h * 0.20f), armor);
            Transform rightBarrel = CreatePivot(refs.RightArmPivot, "ThermalLanceBody", new Vector3(0f, -h * 0.02f, h * 0.24f));
            AddPart(rightBarrel, "Core", Vector3.zero, new Vector3(h * 0.10f, h * 0.11f, h * 0.28f), gun);
            AddPart(rightBarrel, "SuperheatedEdge", new Vector3(0f, -h * 0.06f, h * 0.08f), new Vector3(h * 0.03f, h * 0.06f, h * 0.28f), reactor);
            refs.RightBarrelVisual = rightBarrel;
            refs.RightMuzzle = CreatePivot(rightBarrel, "RightMuzzle", new Vector3(0f, 0f, h * 0.22f));

            // Central Carapace Judgement Rocket Rack
            AddPart(refs.TorsoPivot, "JudgementRack", new Vector3(0f, h * 0.37f, -h * 0.02f), new Vector3(h * 0.22f, h * 0.11f, h * 0.18f), gun);
            AddPart(refs.TorsoPivot, "JudgementCap", new Vector3(0f, h * 0.43f, -h * 0.02f), new Vector3(h * 0.24f, h * 0.03f, h * 0.20f), accent);
            refs.CarapaceMuzzles = new[]
            {
                CreatePivot(refs.TorsoPivot, "CarapaceMuzzle_0", new Vector3(-h * 0.06f, h * 0.44f, h * 0.05f)),
                CreatePivot(refs.TorsoPivot, "CarapaceMuzzle_1", new Vector3(h * 0.06f, h * 0.44f, h * 0.05f))
            };

            refs.ThrusterFlames = BuildThrusterPair(refs.TorsoPivot, h * 0.16f, h * 0.14f, -h * 0.22f, h * 0.085f, iron, flame);
        }

        private static void BuildCathedralUpper(
            MechVisualRigRefs refs, float h,
            Material armor, Material accent, Material iron, Material gun, Material visor, Material reactor, Material flame)
        {
            // Colossal walking bastion with twin shoulder citadel towers
            AddPart(refs.TorsoPivot, "BastionHull", new Vector3(0f, h * 0.18f, 0f), new Vector3(h * 0.40f, h * 0.30f, h * 0.30f), armor);
            AddPart(refs.TorsoPivot, "FrontBulwarkPlate", new Vector3(0f, h * 0.18f, h * 0.17f), new Vector3(h * 0.30f, h * 0.22f, h * 0.06f), accent);
            AddPart(refs.TorsoPivot, "CitadelHead", new Vector3(0f, h * 0.20f, h * 0.21f), new Vector3(h * 0.14f, h * 0.11f, h * 0.11f), iron);
            AddPart(refs.TorsoPivot, "CitadelVisor", new Vector3(0f, h * 0.20f, h * 0.27f), new Vector3(h * 0.10f, h * 0.03f, h * 0.02f), visor);

            // Twin Crenellated Shoulder Citadel Towers + Exhaust Stacks
            for (int side = -1; side <= 1; side += 2)
            {
                string tag = side < 0 ? "L" : "R";
                float x = side * h * 0.27f;
                AddPart(refs.TorsoPivot, $"ShoulderTower_{tag}", new Vector3(x, h * 0.35f, -h * 0.01f), new Vector3(h * 0.18f, h * 0.20f, h * 0.26f), armor);
                AddPart(refs.TorsoPivot, $"TowerCrown_{tag}", new Vector3(x, h * 0.46f, -h * 0.01f), new Vector3(h * 0.20f, h * 0.04f, h * 0.28f), accent);
                AddPart(refs.TorsoPivot, $"BellStack_{tag}", new Vector3(x * 0.72f, h * 0.47f, -h * 0.11f), new Vector3(h * 0.06f, h * 0.14f, h * 0.06f), iron);
                AddPart(refs.TorsoPivot, $"ApocalypsePod_{tag}", new Vector3(x, h * 0.50f, h * 0.03f), new Vector3(h * 0.15f, h * 0.09f, h * 0.16f), gun);
            }

            // Huge Rear Reactor Furnace (Critical flank target!)
            AddPart(refs.TorsoPivot, "RearFurnaceFrame", new Vector3(0f, h * 0.20f, -h * 0.19f), new Vector3(h * 0.26f, h * 0.24f, h * 0.11f), iron);
            AddPart(refs.TorsoPivot, "RearFurnaceGlow", new Vector3(0f, h * 0.20f, -h * 0.25f), new Vector3(h * 0.20f, h * 0.18f, h * 0.04f), reactor);

            // Left Arm: Twin Siege Autocannons
            refs.LeftArmPivot = CreatePivot(refs.TorsoPivot, "LeftArmPivot", new Vector3(-h * 0.33f, h * 0.13f, h * 0.03f));
            AddPart(refs.LeftArmPivot, "Mount", Vector3.zero, new Vector3(h * 0.14f, h * 0.14f, h * 0.22f), armor);
            Transform leftBarrel = CreatePivot(refs.LeftArmPivot, "TwinSiegeBarrels", new Vector3(0f, -h * 0.02f, h * 0.26f));
            AddPart(leftBarrel, "SiegeReceiver", Vector3.zero, new Vector3(h * 0.13f, h * 0.11f, h * 0.26f), gun);
            AddPart(leftBarrel, "BarrelTop", new Vector3(-h * 0.035f, 0f, h * 0.16f), new Vector3(h * 0.045f, h * 0.045f, h * 0.26f), gun);
            AddPart(leftBarrel, "BarrelBot", new Vector3(h * 0.035f, 0f, h * 0.16f), new Vector3(h * 0.045f, h * 0.045f, h * 0.26f), gun);
            refs.LeftBarrelVisual = leftBarrel;
            refs.LeftMuzzle = CreatePivot(leftBarrel, "LeftMuzzle", new Vector3(0f, 0f, h * 0.30f));

            // Right Arm: Volcano Beam Lance
            refs.RightArmPivot = CreatePivot(refs.TorsoPivot, "RightArmPivot", new Vector3(h * 0.33f, h * 0.13f, h * 0.03f));
            AddPart(refs.RightArmPivot, "Mount", Vector3.zero, new Vector3(h * 0.15f, h * 0.15f, h * 0.24f), armor);
            Transform rightBarrel = CreatePivot(refs.RightArmPivot, "VolcanoLanceBarrel", new Vector3(0f, -h * 0.02f, h * 0.30f));
            AddPart(rightBarrel, "LanceBody", Vector3.zero, new Vector3(h * 0.14f, h * 0.14f, h * 0.36f), gun);
            AddPart(rightBarrel, "LanceCore", new Vector3(0f, h * 0.02f, h * 0.05f), new Vector3(h * 0.06f, h * 0.06f, h * 0.34f), reactor);
            refs.RightBarrelVisual = rightBarrel;
            refs.RightMuzzle = CreatePivot(rightBarrel, "RightMuzzle", new Vector3(0f, 0f, h * 0.24f));

            // Twin Shoulder Apocalypse Muzzles
            refs.CarapaceMuzzles = new[]
            {
                CreatePivot(refs.TorsoPivot, "CarapaceMuzzle_L", new Vector3(-h * 0.27f, h * 0.56f, h * 0.08f)),
                CreatePivot(refs.TorsoPivot, "CarapaceMuzzle_R", new Vector3(h * 0.27f, h * 0.56f, h * 0.08f))
            };

            refs.ThrusterFlames = BuildThrusterPair(refs.TorsoPivot, h * 0.20f, h * 0.12f, -h * 0.26f, h * 0.09f, iron, flame);
        }

        private static Transform[] BuildThrusterPair(
            Transform parent, float xSpread, float yPos, float zPos, float size, Material nozzleMat, Material flameMat)
        {
            Transform[] flames = new Transform[2];
            for (int i = 0; i < 2; i++)
            {
                float x = i == 0 ? -xSpread : xSpread;
                AddPart(parent, $"ThrusterNozzle_{i}", new Vector3(x, yPos, zPos), new Vector3(size, size, size * 1.1f), nozzleMat);

                GameObject flame = GameObject.CreatePrimitive(PrimitiveType.Cube);
                flame.name = $"ThrusterFlame_{i}";
                flame.transform.SetParent(parent, false);
                flame.transform.localPosition = new Vector3(x, yPos, zPos - size * 1.15f);
                flame.transform.localScale = new Vector3(size * 0.65f, size * 0.65f, size * 1.8f);
                flame.GetComponent<Renderer>().sharedMaterial = flameMat;
                Object.Destroy(flame.GetComponent<Collider>());
                flame.SetActive(false);
                flames[i] = flame.transform;
            }
            return flames;
        }

        private static Transform CreatePivot(Transform parent, string name, Vector3 localPos)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            return go.transform;
        }

        private static GameObject AddPart(
            Transform parent, string name, Vector3 localPos, Vector3 localScale, Material mat, Quaternion? localRot = null)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = localScale;
            if (localRot.HasValue)
                go.transform.localRotation = localRot.Value;
            go.GetComponent<Renderer>().sharedMaterial = mat;
            Object.Destroy(go.GetComponent<Collider>());
            return go;
        }
    }
}
