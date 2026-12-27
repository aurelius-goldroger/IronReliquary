using System.Collections.Generic;
using IronReliquary.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace IronReliquary.Gameplay
{
    public sealed class ArenaBeaconVisual
    {
        public int Index;
        public string Label;
        public Vector3 Position;
        public float CaptureRadius;
        public Renderer PillarRenderer;
        public Renderer RingRenderer;
        public Material PillarMat;
        public Material RingMat;

        public void SetOwnerVisual(BeaconOwner owner, float progress)
        {
            Color targetColor;
            if (owner == BeaconOwner.Blue)
                targetColor = new Color(0.20f, 0.65f, 1.0f, 0.55f);
            else if (owner == BeaconOwner.Red)
                targetColor = new Color(1.0f, 0.25f, 0.20f, 0.55f);
            else if (progress > 0.1f)
                targetColor = Color.Lerp(new Color(0.85f, 0.85f, 0.75f, 0.45f), new Color(0.20f, 0.65f, 1.0f, 0.55f), progress);
            else if (progress < -0.1f)
                targetColor = Color.Lerp(new Color(0.85f, 0.85f, 0.75f, 0.45f), new Color(1.0f, 0.25f, 0.20f, 0.55f), -progress);
            else
                targetColor = new Color(0.95f, 0.82f, 0.35f, 0.45f);

            Color emissive = new Color(targetColor.r, targetColor.g, targetColor.b, 1f) * 1.9f;
            MaterialFactory.SetMaterialColorAndEmission(PillarMat, targetColor, emissive);
            MaterialFactory.SetMaterialColorAndEmission(RingMat, targetColor, emissive);
        }
    }

    public sealed class ArenaLayoutData
    {
        public float HalfExtent = 185f;
        public readonly List<Vector3> BlueSpawns = new List<Vector3>();
        public readonly List<Vector3> RedSpawns = new List<Vector3>();
        public readonly List<ArenaBeaconVisual> Beacons = new List<ArenaBeaconVisual>();
        public readonly List<Vector3> TacticalWaypoints = new List<Vector3>();
    }

    /// <summary>
    /// Procedurally constructs the 360m x 360m "Foundry Basilica" grimdark gothic industrial 7v7 arena:
    /// deck-plated basalt floor, stone nave avenue with hazard chevrons, multi-tier gothic cathedral buttress
    /// pillars with amber stained-glass lancets, 38m pointed gothic nave arches, fortress walls with furnace
    /// smokestacks, jump-jet steel grating overpasses, ornate Reactor Beacon shrines, and micro-scale props
    /// to sell 15m-30m colossus tonnage immediately.
    /// </summary>
    public static class ArenaBuilder
    {
        private const string PrimarySunName = "FoundrySun_DirectionalLight";
        private const string SecondaryRimName = "FoundryRim_DirectionalLight";

        private sealed class ArenaPalette
        {
            public Material FloorDeck;
            public Material NaveStone;
            public Material CrossStone;
            public Material GothicStone;
            public Material WallStone;
            public Material ArchStone;
            public Material DarkIron;
            public Material BrassTrim;
            public Material GratingDeck;
            public Material RampGrating;
            public Material HazardLong;
            public Material HazardCross;
            public Material HazardDeck;
            public Material HazardProp;
            public Material BluePad;
            public Material RedPad;
            public Material ContainerOrange;
            public Material ContainerTeal;
            public Material WreckTank;
            public Material CoolingPipe;
            public Material StainedGlassAmber;
            public Material FurnaceEmber;
            public Material LampGlow;
            public Material RampBeaconGlow;
            public Material BluePadGlow;
            public Material RedPadGlow;
        }

        private sealed class ArenaMeshes
        {
            public Mesh ChamferedBox;
            public Mesh HydraulicCylinder;
            public Mesh GothicArch;
            public Mesh SpireButtress;
        }

        public static ArenaLayoutData BuildFoundryBasilica(Transform parent)
        {
            ArenaLayoutData layout = new ArenaLayoutData();
            ArenaPalette mat = BuildPalette();
            ArenaMeshes meshes = LoadMeshes();

            // 1. Rich Textured Ground, Central Nave Avenue & Hazard Borders
            BuildGroundAndLanes(parent, mat, meshes);

            // 2. Perimeter Fortress Walls, Cathedral Buttresses, Arched Niches & Furnace Smokestacks
            BuildPerimeterFortress(parent, layout.HalfExtent, mat, meshes);

            // 3. 7v7 Team Launch Pads (Blue = South, Red = North)
            BuildTeamLaunchPads(parent, layout, mat, meshes);

            // Spawn cover bastions (prevent direct spawn-to-spawn sniping, clean BoxColliders)
            BuildFortifiedBastion(parent, "BlueBastion_W", new Vector3(-48f, 0f, -112f), mat, meshes);
            BuildFortifiedBastion(parent, "BlueBastion_E", new Vector3(48f, 0f, -112f), mat, meshes);
            BuildFortifiedBastion(parent, "RedBastion_W", new Vector3(-48f, 0f, 112f), mat, meshes);
            BuildFortifiedBastion(parent, "RedBastion_E", new Vector3(48f, 0f, 112f), mat, meshes);

            // 4. Multi-Tier Gothic Cathedral Buttress Pillars (dash-peeking landmarks, clean BoxColliders)
            Vector3[] pillarCoords =
            {
                new Vector3(-52f, 0f, -54f),
                new Vector3(52f, 0f, -54f),
                new Vector3(-52f, 0f, 54f),
                new Vector3(52f, 0f, 54f),
                new Vector3(-126f, 0f, -45f),
                new Vector3(-126f, 0f, 45f),
                new Vector3(126f, 0f, -45f),
                new Vector3(126f, 0f, 45f),
                new Vector3(-28f, 0f, -24f),
                new Vector3(28f, 0f, -24f),
                new Vector3(-28f, 0f, 24f),
                new Vector3(28f, 0f, 24f)
            };

            for (int i = 0; i < pillarCoords.Length; i++)
            {
                Vector3 p = pillarCoords[i];
                bool inner = Mathf.Abs(p.x) < 40f;
                float height = inner ? 36f : 32f;
                float width = inner ? 10f : 13f;
                BuildGothicCathedralPillar(parent, $"GothicPillar_{i}", p, width, height, inner, mat, meshes);
            }

            // Monumental 38m-tall, 68m-wide Pointed Gothic Cathedral Nave Arches spanning the central avenue
            BuildNaveCathedralArch(parent, "NaveArch_South", -24f, mat, meshes);
            BuildNaveCathedralArch(parent, "NaveArch_North", 24f, mat, meshes);
            BuildNaveCathedralArch(parent, "NaveArch_SouthGate", -112f, mat, meshes);
            BuildNaveCathedralArch(parent, "NaveArch_NorthGate", 112f, mat, meshes);

            // 5. Elevated Jump-Jet Walkways / Overpasses (West & East Flanks, y = 13m)
            BuildElevatedDeck(parent, "WestOverpass", new Vector3(-86f, 13f, -68f), 22f, 46f, mat, meshes);
            BuildElevatedDeck(parent, "WestOverpass_N", new Vector3(-86f, 13f, 68f), 22f, 46f, mat, meshes);
            BuildElevatedDeck(parent, "EastOverpass", new Vector3(86f, 13f, -68f), 22f, 46f, mat, meshes);
            BuildElevatedDeck(parent, "EastOverpass_N", new Vector3(86f, 13f, 68f), 22f, 46f, mat, meshes);

            // Low Waist-High Industrial Barriers around Beacons (shootable over / jump-jettable)
            BuildLowBeaconBarrier(parent, "AlphaCover_N", new Vector3(-104f, 0f, 22f), mat, meshes);
            BuildLowBeaconBarrier(parent, "AlphaCover_S", new Vector3(-104f, 0f, -22f), mat, meshes);
            BuildLowBeaconBarrier(parent, "CharlieCover_N", new Vector3(104f, 0f, 22f), mat, meshes);
            BuildLowBeaconBarrier(parent, "CharlieCover_S", new Vector3(104f, 0f, -22f), mat, meshes);

            // 6. 3 Ornate Reactor Control Beacons (Alpha, Bravo, Charlie)
            layout.Beacons.Add(CreateBeacon(parent, 0, "ALPHA", new Vector3(-104f, 0f, 0f), 26f, mat, meshes));
            layout.Beacons.Add(CreateBeacon(parent, 1, "BRAVO", new Vector3(0f, 0f, 0f), 28f, mat, meshes));
            layout.Beacons.Add(CreateBeacon(parent, 2, "CHARLIE", new Vector3(104f, 0f, 0f), 26f, mat, meshes));

            // 7. High-Craft Micro-Scale Props (containers, wrecked mini-tanks, gothic street lamps, cooling pipes)
            BuildScaleReferenceProps(parent, mat, meshes);

            // 8. Tactical Waypoints for 7v7 Bot Pathing across 3 lanes
            layout.TacticalWaypoints.AddRange(new[]
            {
                new Vector3(-104f, 0f, -80f),
                new Vector3(-104f, 0f, 0f),   // Alpha
                new Vector3(-104f, 0f, 80f),
                new Vector3(0f, 0f, -85f),
                new Vector3(0f, 0f, 0f),      // Bravo
                new Vector3(0f, 0f, 85f),
                new Vector3(104f, 0f, -80f),
                new Vector3(104f, 0f, 0f),    // Charlie
                new Vector3(104f, 0f, 80f),
                new Vector3(-52f, 0f, 0f),
                new Vector3(52f, 0f, 0f)
            });

            // 9. Apply grimdark industrial foundry atmosphere & skybox
            ApplyGrimdarkAtmosphere();

            return layout;
        }

        /// <summary>
        /// Configures dramatic grimdark foundry lighting, cool steel rim light, balanced Trilight ambient,
        /// long-range atmospheric foundry haze, and procedural skybox. Idempotent and safe to call repeatedly.
        /// </summary>
        public static void ApplyGrimdarkAtmosphere()
        {
            Light primarySun = null;
            Light secondaryRim = null;

            Light[] existingLights = Object.FindObjectsByType<Light>(FindObjectsSortMode.None);
            for (int i = 0; i < existingLights.Length; i++)
            {
                Light l = existingLights[i];
                if (l == null || l.type != LightType.Directional)
                    continue;

                if (l.gameObject.name == SecondaryRimName)
                {
                    secondaryRim = l;
                }
                else if (primarySun == null || l.gameObject.name == PrimarySunName)
                {
                    primarySun = l;
                }
            }

            if (primarySun == null)
            {
                GameObject sunGo = new GameObject(PrimarySunName);
                primarySun = sunGo.AddComponent<Light>();
                primarySun.type = LightType.Directional;
            }

            primarySun.color = new Color(1.0f, 0.87f, 0.72f);
            primarySun.intensity = 1.85f;
            primarySun.shadows = LightShadows.Soft;
            primarySun.shadowStrength = 0.85f;
            primarySun.shadowBias = 0.05f;
            primarySun.shadowNormalBias = 0.4f;
            primarySun.transform.rotation = Quaternion.Euler(42f, -38f, 0f);

            if (secondaryRim == null)
            {
                GameObject rimGo = new GameObject(SecondaryRimName);
                secondaryRim = rimGo.AddComponent<Light>();
                secondaryRim.type = LightType.Directional;
            }

            secondaryRim.color = new Color(0.45f, 0.62f, 0.85f);
            secondaryRim.intensity = 0.55f;
            secondaryRim.shadows = LightShadows.None;
            secondaryRim.transform.rotation = Quaternion.Euler(26f, 142f, 0f);

            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.36f, 0.42f, 0.50f);
            RenderSettings.ambientEquatorColor = new Color(0.26f, 0.25f, 0.26f);
            RenderSettings.ambientGroundColor = new Color(0.16f, 0.14f, 0.13f);

            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = new Color(0.16f, 0.18f, 0.22f);
            RenderSettings.fogDensity = 0.0016f;

            Material skyMat = MaterialFactory.CreateProceduralSkyboxMaterial();
            if (skyMat != null)
            {
                RenderSettings.skybox = skyMat;
                Camera mainCam = Camera.main;
                if (mainCam != null)
                {
                    mainCam.clearFlags = CameraClearFlags.Skybox;
                }
            }
        }

        private static ArenaPalette BuildPalette()
        {
            Texture2D deckAlbedo = ProceduralTextureBank.GetDeckFloorAlbedo();
            Texture2D deckNormal = ProceduralTextureBank.GetDeckFloorNormal();
            Texture2D stoneAlbedo = ProceduralTextureBank.GetStoneAlbedo();
            Texture2D stoneNormal = ProceduralTextureBank.GetStoneNormal();
            Texture2D armorAlbedo = ProceduralTextureBank.GetArmorAlbedo();
            Texture2D armorNormal = ProceduralTextureBank.GetArmorNormal();
            Texture2D hazardAlbedo = ProceduralTextureBank.GetHazardStripeAlbedo();
            Texture2D perforatedAlbedo = ProceduralTextureBank.GetPerforatedMetalAlbedo();

            return new ArenaPalette
            {
                FloorDeck = MaterialFactory.GetTexturedOpaque(
                    "Arena_DeckFloor", new Color(0.40f, 0.43f, 0.47f), deckAlbedo, deckNormal,
                    0.38f, 0.40f, new Vector2(48f, 48f), 1.15f),
                NaveStone = MaterialFactory.GetTexturedOpaque(
                    "Arena_NaveStone", new Color(0.56f, 0.54f, 0.52f), stoneAlbedo, stoneNormal,
                    0.14f, 0.28f, new Vector2(6f, 45f), 1.25f),
                CrossStone = MaterialFactory.GetTexturedOpaque(
                    "Arena_CrossStone", new Color(0.54f, 0.52f, 0.50f), stoneAlbedo, stoneNormal,
                    0.14f, 0.28f, new Vector2(18f, 4f), 1.20f),
                GothicStone = MaterialFactory.GetTexturedOpaque(
                    "Arena_GothicStone", new Color(0.50f, 0.49f, 0.52f), stoneAlbedo, stoneNormal,
                    0.16f, 0.30f, new Vector2(2f, 5f), 1.30f),
                WallStone = MaterialFactory.GetTexturedOpaque(
                    "Arena_WallStone", new Color(0.44f, 0.43f, 0.46f), stoneAlbedo, stoneNormal,
                    0.18f, 0.28f, new Vector2(18f, 4f), 1.25f),
                ArchStone = MaterialFactory.GetTexturedOpaque(
                    "Arena_ArchStone", new Color(0.58f, 0.56f, 0.53f), stoneAlbedo, stoneNormal,
                    0.22f, 0.34f, new Vector2(4f, 4f), 1.25f),
                DarkIron = MaterialFactory.GetTexturedOpaque(
                    "Arena_DarkIron", new Color(0.32f, 0.34f, 0.38f), armorAlbedo, armorNormal,
                    0.74f, 0.54f, new Vector2(2f, 2f), 1.0f),
                BrassTrim = MaterialFactory.GetTexturedOpaque(
                    "Arena_BrassTrim", new Color(0.72f, 0.57f, 0.32f), armorAlbedo, armorNormal,
                    0.82f, 0.60f, new Vector2(2f, 2f), 0.85f),
                GratingDeck = MaterialFactory.GetTexturedOpaque(
                    "Arena_GratingDeck", new Color(0.48f, 0.47f, 0.45f), perforatedAlbedo, deckNormal,
                    0.64f, 0.46f, new Vector2(5f, 10f), 1.10f),
                RampGrating = MaterialFactory.GetTexturedOpaque(
                    "Arena_RampGrating", new Color(0.50f, 0.48f, 0.46f), perforatedAlbedo, deckNormal,
                    0.60f, 0.44f, new Vector2(4f, 7f), 1.10f),
                HazardLong = MaterialFactory.GetTexturedOpaque(
                    "Arena_HazardLong", new Color(0.95f, 0.88f, 0.72f), hazardAlbedo, null,
                    0.22f, 0.40f, new Vector2(1f, 62f), 0.5f),
                HazardCross = MaterialFactory.GetTexturedOpaque(
                    "Arena_HazardCross", new Color(0.95f, 0.88f, 0.72f), hazardAlbedo, null,
                    0.22f, 0.40f, new Vector2(22f, 1f), 0.5f),
                HazardDeck = MaterialFactory.GetTexturedOpaque(
                    "Arena_HazardDeck", new Color(0.95f, 0.88f, 0.70f), hazardAlbedo, null,
                    0.25f, 0.42f, new Vector2(1f, 11f), 0.5f),
                HazardProp = MaterialFactory.GetTexturedOpaque(
                    "Arena_HazardProp", new Color(0.95f, 0.88f, 0.70f), hazardAlbedo, null,
                    0.25f, 0.42f, new Vector2(2f, 1f), 0.5f),
                BluePad = MaterialFactory.GetTexturedOpaque(
                    "Arena_BluePad", new Color(0.24f, 0.48f, 0.78f), deckAlbedo, deckNormal,
                    0.52f, 0.54f, new Vector2(2f, 2f), 0.9f),
                RedPad = MaterialFactory.GetTexturedOpaque(
                    "Arena_RedPad", new Color(0.76f, 0.26f, 0.22f), deckAlbedo, deckNormal,
                    0.52f, 0.54f, new Vector2(2f, 2f), 0.9f),
                ContainerOrange = MaterialFactory.GetTexturedOpaque(
                    "Prop_ContainerOrange", new Color(0.76f, 0.36f, 0.16f), armorAlbedo, armorNormal,
                    0.38f, 0.38f, new Vector2(2f, 1f), 1.0f),
                ContainerTeal = MaterialFactory.GetTexturedOpaque(
                    "Prop_ContainerTeal", new Color(0.22f, 0.46f, 0.50f), armorAlbedo, armorNormal,
                    0.38f, 0.38f, new Vector2(2f, 1f), 1.0f),
                WreckTank = MaterialFactory.GetTexturedOpaque(
                    "Prop_WreckTank", new Color(0.36f, 0.40f, 0.32f), armorAlbedo, armorNormal,
                    0.55f, 0.32f, new Vector2(1.5f, 1.5f), 1.1f),
                CoolingPipe = MaterialFactory.GetTexturedOpaque(
                    "Prop_CoolingPipe", new Color(0.42f, 0.45f, 0.49f), armorAlbedo, armorNormal,
                    0.70f, 0.56f, new Vector2(2f, 6f), 0.85f),
                StainedGlassAmber = MaterialFactory.GetEmissive(
                    "Arena_StainedGlassAmber", new Color(1.0f, 0.68f, 0.22f), 2.35f),
                FurnaceEmber = MaterialFactory.GetEmissive(
                    "Arena_FurnaceEmber", new Color(1.0f, 0.34f, 0.08f), 2.85f),
                LampGlow = MaterialFactory.GetEmissive(
                    "Prop_LampGlow", new Color(1.0f, 0.78f, 0.38f), 2.6f),
                RampBeaconGlow = MaterialFactory.GetEmissive(
                    "Arena_RampBeacon", new Color(1.0f, 0.62f, 0.14f), 2.4f),
                BluePadGlow = MaterialFactory.GetEmissive(
                    "Arena_BluePadGlow", new Color(0.22f, 0.68f, 1.0f), 2.1f),
                RedPadGlow = MaterialFactory.GetEmissive(
                    "Arena_RedPadGlow", new Color(1.0f, 0.26f, 0.20f), 2.1f)
            };
        }

        private static ArenaMeshes LoadMeshes()
        {
            return new ArenaMeshes
            {
                ChamferedBox = ProceduralMeshLibrary.GetChamferedBoxMesh(),
                HydraulicCylinder = ProceduralMeshLibrary.GetHydraulicCylinderMesh(),
                GothicArch = ProceduralMeshLibrary.GetGothicArchMesh(),
                SpireButtress = ProceduralMeshLibrary.GetSpireButtressMesh()
            };
        }

        private static void BuildGroundAndLanes(Transform parent, ArenaPalette mat, ArenaMeshes meshes)
        {
            // Main Arena Floor (380m x 380m, textured basalt-iron deck plate, clean BoxCollider)
            CreateBox(parent, "ArenaFloor", new Vector3(0f, -1f, 0f), new Vector3(380f, 2f, 380f), mat.FloorDeck, true);

            Transform lanesRoot = CreateEmptyChild(parent, "BasilicaLanes");

            // Central Basilica Nave Avenue (Gothic Stone, 30m wide x 310m long)
            CreateBox(lanesRoot, "CenterAvenueStrip", new Vector3(0f, 0.04f, 0f), new Vector3(30f, 0.08f, 310f), mat.NaveStone, false);

            // Hazard Chevron Strips flanking Central Nave
            CreateBox(lanesRoot, "NaveHazard_West", new Vector3(-15.85f, 0.055f, 0f), new Vector3(1.7f, 0.09f, 310f), mat.HazardLong, false);
            CreateBox(lanesRoot, "NaveHazard_East", new Vector3(15.85f, 0.055f, 0f), new Vector3(1.7f, 0.09f, 310f), mat.HazardLong, false);

            // Chamfered Iron Curb Rails bordering Central Nave (gapped across center intersection)
            float[] sideSigns = { -1f, 1f };
            float[] halfZCenters = { -84.5f, 84.5f };
            for (int s = 0; s < sideSigns.Length; s++)
            {
                float curbX = sideSigns[s] * 17.15f;
                for (int h = 0; h < halfZCenters.Length; h++)
                {
                    CreateMeshCentered(
                        lanesRoot,
                        $"NaveCurb_{s}_{h}",
                        meshes.ChamferedBox,
                        new Vector3(curbX, 0.24f, halfZCenters[h]),
                        new Vector3(0.85f, 0.48f, 141f),
                        Quaternion.identity,
                        mat.DarkIron);
                }

                // Brass curb clamps spaced down the nave for visual speed cues
                for (int z = -140; z <= 140; z += 28)
                {
                    if (Mathf.Abs(z) < 18) continue;
                    CreateMeshCentered(
                        lanesRoot,
                        $"NaveCurbClamp_{s}_{z}",
                        meshes.ChamferedBox,
                        new Vector3(curbX, 0.30f, z),
                        new Vector3(1.15f, 0.60f, 1.4f),
                        Quaternion.identity,
                        mat.BrassTrim);
                }
            }

            // Cross Avenue connecting ALPHA <-> BRAVO <-> CHARLIE (split West/East so zero z-fighting at center)
            CreateBox(lanesRoot, "CrossAvenueStrip_W", new Vector3(-67.5f, 0.035f, 0f), new Vector3(105f, 0.07f, 24f), mat.CrossStone, false);
            CreateBox(lanesRoot, "CrossAvenueStrip_E", new Vector3(67.5f, 0.035f, 0f), new Vector3(105f, 0.07f, 24f), mat.CrossStone, false);

            for (int sx = 0; sx < sideSigns.Length; sx++)
            {
                float cx = sideSigns[sx] * 68.5f;
                for (int sz = 0; sz < sideSigns.Length; sz++)
                {
                    float hz = sideSigns[sz] * 12.75f;
                    CreateBox(lanesRoot, $"CrossHazard_{sx}_{sz}", new Vector3(cx, 0.05f, hz), new Vector3(103f, 0.08f, 1.5f), mat.HazardCross, false);

                    // Chamfered iron curb along cross avenue stopping cleanly outside Alpha/Charlie plazas
                    float curbX = sideSigns[sx] * 52f;
                    CreateMeshCentered(
                        lanesRoot,
                        $"CrossCurb_{sx}_{sz}",
                        meshes.ChamferedBox,
                        new Vector3(curbX, 0.22f, sideSigns[sz] * 13.9f),
                        new Vector3(66f, 0.44f, 0.78f),
                        Quaternion.identity,
                        mat.DarkIron);
                }
            }
        }

        private static void BuildPerimeterFortress(Transform parent, float ext, ArenaPalette mat, ArenaMeshes meshes)
        {
            Transform wallRoot = CreateEmptyChild(parent, "PerimeterFortress");

            // 4 Clean BoxCollider Fortress Walls (exact gameplay bounds)
            CreateBox(wallRoot, "Wall_North", new Vector3(0f, 20f, ext), new Vector3(ext * 2f + 12f, 40f, 10f), mat.WallStone, true);
            CreateBox(wallRoot, "Wall_South", new Vector3(0f, 20f, -ext), new Vector3(ext * 2f + 12f, 40f, 10f), mat.WallStone, true);
            CreateBox(wallRoot, "Wall_East", new Vector3(ext, 20f, 0f), new Vector3(10f, 40f, ext * 2f + 12f), mat.WallStone, true);
            CreateBox(wallRoot, "Wall_West", new Vector3(-ext, 20f, 0f), new Vector3(10f, 40f, ext * 2f + 12f), mat.WallStone, true);

            // Iron Parapet Cornice Bands running top of all 4 fortress walls
            CreateMeshCentered(wallRoot, "Parapet_N", meshes.ChamferedBox, new Vector3(0f, 40.8f, ext - 1.5f), new Vector3(ext * 2f + 14f, 2.4f, 12.5f), Quaternion.identity, mat.DarkIron);
            CreateMeshCentered(wallRoot, "Parapet_S", meshes.ChamferedBox, new Vector3(0f, 40.8f, -ext + 1.5f), new Vector3(ext * 2f + 14f, 2.4f, 12.5f), Quaternion.identity, mat.DarkIron);
            CreateMeshCentered(wallRoot, "Parapet_E", meshes.ChamferedBox, new Vector3(ext - 1.5f, 40.8f, 0f), new Vector3(12.5f, 2.4f, ext * 2f + 14f), Quaternion.identity, mat.DarkIron);
            CreateMeshCentered(wallRoot, "Parapet_W", meshes.ChamferedBox, new Vector3(-ext + 1.5f, 40.8f, 0f), new Vector3(12.5f, 2.4f, ext * 2f + 14f), Quaternion.identity, mat.DarkIron);

            // Cathedral Wall Buttresses & Arched Wall Niches along all 4 walls
            BuildWallCathedralArcade(wallRoot, "NorthArcade", new Vector3(0f, 0f, ext - 5.2f), Quaternion.identity, ext * 2f - 20f, mat, meshes);
            BuildWallCathedralArcade(wallRoot, "SouthArcade", new Vector3(0f, 0f, -ext + 5.2f), Quaternion.Euler(0f, 180f, 0f), ext * 2f - 20f, mat, meshes);
            BuildWallCathedralArcade(wallRoot, "EastArcade", new Vector3(ext - 5.2f, 0f, 0f), Quaternion.Euler(0f, 90f, 0f), ext * 2f - 20f, mat, meshes);
            BuildWallCathedralArcade(wallRoot, "WestArcade", new Vector3(-ext + 5.2f, 0f, 0f), Quaternion.Euler(0f, -90f, 0f), ext * 2f - 20f, mat, meshes);

            // Towering Industrial Furnace Smokestacks rising behind the perimeter walls
            float stackOffset = ext + 10f;
            Vector3[] stackPositions =
            {
                new Vector3(-stackOffset, 0f, -stackOffset),
                new Vector3(stackOffset, 0f, -stackOffset),
                new Vector3(-stackOffset, 0f, stackOffset),
                new Vector3(stackOffset, 0f, stackOffset),
                new Vector3(-96f, 0f, stackOffset),
                new Vector3(96f, 0f, stackOffset),
                new Vector3(-96f, 0f, -stackOffset),
                new Vector3(96f, 0f, -stackOffset),
                new Vector3(-stackOffset, 0f, -72f),
                new Vector3(-stackOffset, 0f, 72f),
                new Vector3(stackOffset, 0f, -72f),
                new Vector3(stackOffset, 0f, 72f)
            };

            for (int i = 0; i < stackPositions.Length; i++)
            {
                bool corner = i < 4;
                float height = corner ? 90f : (i % 2 == 0 ? 78f : 72f);
                float diameter = corner ? 12.5f : 9.6f;
                BuildFurnaceSmokestack(wallRoot, $"FurnaceStack_{i}", stackPositions[i], diameter, height, mat, meshes);
            }
        }

        private static void BuildWallCathedralArcade(
            Transform parent,
            string name,
            Vector3 origin,
            Quaternion rot,
            float spanLength,
            ArenaPalette mat,
            ArenaMeshes meshes)
        {
            Transform arcadeRoot = CreateEmptyChild(parent, name);
            arcadeRoot.localPosition = origin;
            arcadeRoot.localRotation = rot;

            const int bayCount = 9;
            float bayWidth = spanLength / bayCount;
            float halfSpan = spanLength * 0.5f;

            for (int i = 0; i <= bayCount; i++)
            {
                float x = -halfSpan + i * bayWidth;

                // Buttress pier hugging inner wall face
                CreateMeshCentered(
                    arcadeRoot,
                    $"WallButtressBase_{i}",
                    meshes.ChamferedBox,
                    new Vector3(x, 3.5f, -1.6f),
                    new Vector3(6.8f, 7.0f, 5.4f),
                    Quaternion.identity,
                    mat.GothicStone);

                CreateMeshCentered(
                    arcadeRoot,
                    $"WallButtressShaft_{i}",
                    meshes.ChamferedBox,
                    new Vector3(x, 22f, -1.2f),
                    new Vector3(5.2f, 36f, 4.4f),
                    Quaternion.identity,
                    mat.GothicStone);

                CreateMeshCentered(
                    arcadeRoot,
                    $"WallButtressTrim_{i}",
                    meshes.ChamferedBox,
                    new Vector3(x, 24f, -1.35f),
                    new Vector3(5.8f, 1.3f, 4.9f),
                    Quaternion.identity,
                    mat.BrassTrim);

                CreateMeshOnBase(
                    arcadeRoot,
                    $"WallButtressSpire_{i}",
                    meshes.SpireButtress,
                    new Vector3(x, 40f, -1.1f),
                    new Vector3(5.6f, 11.5f, 5.2f),
                    Quaternion.identity,
                    mat.DarkIron);

                // Arched wall niche & glowing lancet slit between buttresses
                if (i < bayCount)
                {
                    float bayCenterX = x + bayWidth * 0.5f;

                    CreateArchOnBase(
                        arcadeRoot,
                        $"WallNicheArch_{i}",
                        meshes.GothicArch,
                        new Vector3(bayCenterX, 5f, -0.9f),
                        new Vector3(bayWidth - 3.6f, 32f, 2.8f),
                        Quaternion.identity,
                        mat.ArchStone);

                    // Recessed dark iron window casing & warm amber lancet glow high on the wall
                    CreateMeshCentered(
                        arcadeRoot,
                        $"WallLancetFrame_{i}",
                        meshes.ChamferedBox,
                        new Vector3(bayCenterX, 23.5f, -0.45f),
                        new Vector3(3.4f, 13.5f, 1.1f),
                        Quaternion.identity,
                        mat.DarkIron);

                    CreateBox(
                        arcadeRoot,
                        $"WallLancetGlow_{i}",
                        new Vector3(bayCenterX, 23.5f, -0.95f),
                        new Vector3(1.6f, 11.4f, 0.35f),
                        mat.StainedGlassAmber,
                        false);
                }
            }
        }

        private static void BuildFurnaceSmokestack(
            Transform parent,
            string name,
            Vector3 basePos,
            float diameter,
            float height,
            ArenaPalette mat,
            ArenaMeshes meshes)
        {
            Transform stackRoot = CreateEmptyChild(parent, name);
            stackRoot.localPosition = basePos;

            // Heavy octagonal-chamfered industrial base
            CreateMeshOnBase(
                stackRoot,
                "BasePlinth",
                meshes.ChamferedBox,
                Vector3.zero,
                new Vector3(diameter * 1.45f, 18f, diameter * 1.45f),
                Quaternion.identity,
                mat.GothicStone);

            // Tall chimney flue
            CreateMeshOnBase(
                stackRoot,
                "FlueShaft",
                meshes.HydraulicCylinder,
                new Vector3(0f, 16f, 0f),
                new Vector3(diameter, height - 16f, diameter),
                Quaternion.identity,
                mat.DarkIron);

            // Structural iron collar bands up the stack
            for (int b = 1; b <= 3; b++)
            {
                float bandY = 18f + (height - 24f) * (b / 3.5f);
                CreateMeshCentered(
                    stackRoot,
                    $"Collar_{b}",
                    meshes.HydraulicCylinder,
                    new Vector3(0f, bandY, 0f),
                    new Vector3(diameter * 1.16f, 1.8f, diameter * 1.16f),
                    Quaternion.identity,
                    mat.BrassTrim);
            }

            // Flared crown lip
            CreateMeshOnBase(
                stackRoot,
                "CrownRim",
                meshes.HydraulicCylinder,
                new Vector3(0f, height - 3.2f, 0f),
                new Vector3(diameter * 1.24f, 3.2f, diameter * 1.24f),
                Quaternion.identity,
                mat.DarkIron);

            // Glowing molten furnace ember mouth
            CreateMeshOnBase(
                stackRoot,
                "EmberMouth",
                meshes.HydraulicCylinder,
                new Vector3(0f, height - 1.2f, 0f),
                new Vector3(diameter * 0.86f, 1.8f, diameter * 0.86f),
                Quaternion.identity,
                mat.FurnaceEmber);
        }

        private static void BuildTeamLaunchPads(Transform parent, ArenaLayoutData layout, ArenaPalette mat, ArenaMeshes meshes)
        {
            Transform padsRoot = CreateEmptyChild(parent, "TeamLaunchPads");
            float[] spawnOffsetsX = { 0f, -32f, 32f, -64f, 64f, -96f, 96f };

            for (int i = 0; i < 7; i++)
            {
                float zOffset = (i % 2 == 0) ? 0f : -12f;
                Vector3 bluePos = new Vector3(spawnOffsetsX[i], 0.1f, -148f + zOffset);
                Vector3 redPos = new Vector3(spawnOffsetsX[i], 0.1f, 148f - zOffset);

                layout.BlueSpawns.Add(bluePos);
                layout.RedSpawns.Add(redPos);

                BuildSingleLaunchPad(padsRoot, $"BluePad_{i}", bluePos, mat.BluePad, mat.BluePadGlow, mat, meshes);
                BuildSingleLaunchPad(padsRoot, $"RedPad_{i}", redPos, mat.RedPad, mat.RedPadGlow, mat, meshes);
            }
        }

        private static void BuildSingleLaunchPad(
            Transform parent,
            string name,
            Vector3 pos,
            Material teamMat,
            Material glowMat,
            ArenaPalette mat,
            ArenaMeshes meshes)
        {
            Transform padRoot = CreateEmptyChild(parent, name);
            padRoot.localPosition = new Vector3(pos.x, 0f, pos.z);

            CreateMeshOnBase(padRoot, "OuterFrame", meshes.ChamferedBox, Vector3.zero, new Vector3(13.2f, 0.24f, 13.2f), Quaternion.identity, mat.DarkIron);
            CreateBox(padRoot, "DeckPlate", new Vector3(0f, 0.18f, 0f), new Vector3(11.4f, 0.24f, 11.4f), teamMat, false);

            // Four subtle glowing corner beacons on the pad apron
            float c = 5.4f;
            CreateBox(padRoot, "Glow_NW", new Vector3(-c, 0.27f, c), new Vector3(1.5f, 0.10f, 0.55f), glowMat, false);
            CreateBox(padRoot, "Glow_NE", new Vector3(c, 0.27f, c), new Vector3(1.5f, 0.10f, 0.55f), glowMat, false);
            CreateBox(padRoot, "Glow_SW", new Vector3(-c, 0.27f, -c), new Vector3(1.5f, 0.10f, 0.55f), glowMat, false);
            CreateBox(padRoot, "Glow_SE", new Vector3(c, 0.27f, -c), new Vector3(1.5f, 0.10f, 0.55f), glowMat, false);
        }

        private static void BuildFortifiedBastion(
            Transform parent,
            string name,
            Vector3 basePos,
            ArenaPalette mat,
            ArenaMeshes meshes)
        {
            GameObject root = new GameObject(name);
            root.transform.SetParent(parent, false);
            root.transform.localPosition = basePos;

            // Clean BoxCollider matching exact original 28m x 24m x 10m footprint
            BoxCollider col = root.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 12f, 0f);
            col.size = new Vector3(28f, 24f, 10f);

            // Stepped stone foundation plinth
            CreateMeshOnBase(root.transform, "Plinth", meshes.ChamferedBox, Vector3.zero, new Vector3(30f, 3.4f, 12f), Quaternion.identity, mat.GothicStone);
            CreateMeshOnBase(root.transform, "IronCollar", meshes.ChamferedBox, new Vector3(0f, 3.4f, 0f), new Vector3(29.2f, 1.0f, 11.4f), Quaternion.identity, mat.DarkIron);

            // Main chamfered armored bastion block
            CreateMeshOnBase(root.transform, "BastionCore", meshes.ChamferedBox, new Vector3(0f, 4.2f, 0f), new Vector3(27.6f, 18.2f, 9.8f), Quaternion.identity, mat.WallStone);

            // Brass mid-band and dark iron parapet crown
            CreateMeshCentered(root.transform, "BrassBand", meshes.ChamferedBox, new Vector3(0f, 13.5f, 0f), new Vector3(28.4f, 1.2f, 10.6f), Quaternion.identity, mat.BrassTrim);
            CreateMeshOnBase(root.transform, "ParapetCap", meshes.ChamferedBox, new Vector3(0f, 22.0f, 0f), new Vector3(29.4f, 2.4f, 11.2f), Quaternion.identity, mat.DarkIron);

            // Twin flanking gothic spires crowning the bastion ends
            CreateMeshOnBase(root.transform, "Spire_W", meshes.SpireButtress, new Vector3(-11.5f, 24.2f, 0f), new Vector3(5.6f, 9.5f, 6.2f), Quaternion.identity, mat.GothicStone);
            CreateMeshOnBase(root.transform, "Spire_E", meshes.SpireButtress, new Vector3(11.5f, 24.2f, 0f), new Vector3(5.6f, 9.5f, 6.2f), Quaternion.identity, mat.GothicStone);

            // Recessed amber stained-glass lancet embrasures on front & back faces
            float[] slitX = { -7f, 0f, 7f };
            for (int i = 0; i < slitX.Length; i++)
            {
                for (int face = -1; face <= 1; face += 2)
                {
                    float zFace = face * 4.95f;
                    CreateMeshCentered(root.transform, $"EmbrasureFrame_{i}_{face}", meshes.ChamferedBox, new Vector3(slitX[i], 14.5f, zFace), new Vector3(2.2f, 9.2f, 0.7f), Quaternion.identity, mat.DarkIron);
                    CreateBox(root.transform, $"EmbrasureGlow_{i}_{face}", new Vector3(slitX[i], 14.5f, zFace + face * 0.25f), new Vector3(0.95f, 7.6f, 0.3f), mat.StainedGlassAmber, false);
                }
            }
        }

        private static void BuildGothicCathedralPillar(
            Transform parent,
            string name,
            Vector3 basePos,
            float width,
            float height,
            bool isInnerNavePillar,
            ArenaPalette mat,
            ArenaMeshes meshes)
        {
            GameObject root = new GameObject(name);
            root.transform.SetParent(parent, false);
            root.transform.localPosition = basePos;

            // Single clean BoxCollider matching exact original pillar physics footprint
            BoxCollider col = root.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, height * 0.5f, 0f);
            col.size = new Vector3(width, height, width);

            // Tier 1: Heavy Stone Base Plinth + Dark Iron Bevel Collar
            float plinthH = 3.8f;
            CreateMeshOnBase(
                root.transform,
                "BasePlinth",
                meshes.ChamferedBox,
                Vector3.zero,
                new Vector3(width + 2.4f, plinthH, width + 2.4f),
                Quaternion.identity,
                mat.GothicStone);

            CreateMeshOnBase(
                root.transform,
                "BaseIronCollar",
                meshes.ChamferedBox,
                new Vector3(0f, plinthH, 0f),
                new Vector3(width + 2.8f, 0.95f, width + 2.8f),
                Quaternion.identity,
                mat.DarkIron);

            // Tier 2: Chamfered Fluted Column Shaft + 4 Corner Buttress Ribs
            float shaftStart = plinthH + 0.8f;
            float shaftH = height - shaftStart - 1.2f;
            CreateMeshOnBase(
                root.transform,
                "ColumnShaft",
                meshes.ChamferedBox,
                new Vector3(0f, shaftStart, 0f),
                new Vector3(width * 0.90f, shaftH, width * 0.90f),
                Quaternion.identity,
                mat.GothicStone);

            float ribOffset = width * 0.37f;
            float ribSize = width * 0.31f;
            Vector2[] corners =
            {
                new Vector2(-ribOffset, -ribOffset),
                new Vector2(ribOffset, -ribOffset),
                new Vector2(-ribOffset, ribOffset),
                new Vector2(ribOffset, ribOffset)
            };

            for (int c = 0; c < corners.Length; c++)
            {
                CreateMeshOnBase(
                    root.transform,
                    $"FlutedRib_{c}",
                    meshes.ChamferedBox,
                    new Vector3(corners[c].x, shaftStart - 0.3f, corners[c].y),
                    new Vector3(ribSize, shaftH + 0.6f, ribSize),
                    Quaternion.identity,
                    mat.WallStone);
            }

            // Metallic Horizontal Trim Bands wrapping the column
            float[] bandHeights = { height * 0.34f, height * 0.68f, height - 2.2f };
            for (int b = 0; b < bandHeights.Length; b++)
            {
                Material bandMat = (b == 1) ? mat.BrassTrim : mat.DarkIron;
                CreateMeshCentered(
                    root.transform,
                    $"TrimBand_{b}",
                    meshes.ChamferedBox,
                    new Vector3(0f, bandHeights[b], 0f),
                    new Vector3(width + 1.15f, 1.15f, width + 1.15f),
                    Quaternion.identity,
                    bandMat);
            }

            // Recessed Glowing Warm Amber Stained-Glass Lancet Slit Windows on all 4 faces
            float windowCenterY = height * 0.51f;
            float windowH = height * 0.36f;
            float faceDist = width * 0.46f;
            for (int face = 0; face < 4; face++)
            {
                Quaternion faceRot = Quaternion.Euler(0f, face * 90f, 0f);
                Vector3 dir = faceRot * Vector3.forward;

                // Dark iron recessed frame surround
                CreateMeshCentered(
                    root.transform,
                    $"LancetFrame_{face}",
                    meshes.ChamferedBox,
                    new Vector3(dir.x * faceDist, windowCenterY, dir.z * faceDist),
                    new Vector3(2.35f, windowH + 1.4f, 0.9f),
                    faceRot,
                    mat.DarkIron);

                // Warm amber stained-glass lancet slit
                GameObject slit = CreateBox(
                    root.transform,
                    $"LancetGlow_{face}",
                    new Vector3(dir.x * (faceDist + 0.32f), windowCenterY, dir.z * (faceDist + 0.32f)),
                    new Vector3(1.1f, windowH, 0.36f),
                    mat.StainedGlassAmber,
                    false);
                slit.transform.localRotation = faceRot;

                // Brass horizontal mullion crossbar across the stained-glass slit
                CreateMeshCentered(
                    root.transform,
                    $"LancetMullion_{face}",
                    meshes.ChamferedBox,
                    new Vector3(dir.x * (faceDist + 0.44f), windowCenterY, dir.z * (faceDist + 0.44f)),
                    new Vector3(1.55f, 0.45f, 0.35f),
                    faceRot,
                    mat.BrassTrim);
            }

            // Tier 3: Capital Cornice + Stepped Gothic Spires (GetSpireButtressMesh!)
            CreateMeshOnBase(
                root.transform,
                "CapitalCornice",
                meshes.ChamferedBox,
                new Vector3(0f, height - 1.2f, 0f),
                new Vector3(width + 3.2f, 2.8f, width + 3.2f),
                Quaternion.identity,
                mat.DarkIron);

            CreateMeshOnBase(
                root.transform,
                "CapitalBrassRim",
                meshes.ChamferedBox,
                new Vector3(0f, height + 1.6f, 0f),
                new Vector3(width + 2.1f, 0.9f, width + 2.1f),
                Quaternion.identity,
                mat.BrassTrim);

            float mainSpireH = isInnerNavePillar ? 13.5f : 11.5f;
            CreateMeshOnBase(
                root.transform,
                "CrownSpire",
                meshes.SpireButtress,
                new Vector3(0f, height + 2.4f, 0f),
                new Vector3(width * 0.72f, mainSpireH, width * 0.72f),
                Quaternion.identity,
                mat.ArchStone);

            // Four corner gothic pinnacles around the capital cornice
            float pinOffset = width * 0.44f;
            for (int c = 0; c < corners.Length; c++)
            {
                float px = Mathf.Sign(corners[c].x) * pinOffset;
                float pz = Mathf.Sign(corners[c].y) * pinOffset;
                CreateMeshOnBase(
                    root.transform,
                    $"CornerPinnacle_{c}",
                    meshes.SpireButtress,
                    new Vector3(px, height + 1.6f, pz),
                    new Vector3(width * 0.25f, 6.8f, width * 0.25f),
                    Quaternion.identity,
                    mat.DarkIron);
            }
        }

        private static void BuildNaveCathedralArch(
            Transform parent,
            string name,
            float zPos,
            ArenaPalette mat,
            ArenaMeshes meshes)
        {
            Transform archRoot = CreateEmptyChild(parent, name);
            archRoot.localPosition = new Vector3(0f, 0f, zPos);

            // True Pointed Gothic Cathedral Nave Arch (68m wide x 38m tall, visual only — no MeshCollider!)
            CreateArchOnBase(
                archRoot,
                "PointedVaultStone",
                meshes.GothicArch,
                Vector3.zero,
                new Vector3(68f, 38f, 8.2f),
                Quaternion.identity,
                mat.ArchStone);

            // High-contrast recessed iron inner gothic rib framing the arch profile
            CreateArchOnBase(
                archRoot,
                "PointedVaultIronRib",
                meshes.GothicArch,
                Vector3.zero,
                new Vector3(65.4f, 36.6f, 9.2f),
                Quaternion.identity,
                mat.DarkIron);

            // Overhead industrial iron truss tucked cleanly inside the upper pointed haunches above the 31.7m apex
            CreateMeshCentered(
                archRoot,
                "OverheadIronTruss",
                meshes.ChamferedBox,
                new Vector3(0f, 33.4f, 0f),
                new Vector3(31f, 1.8f, 9.6f),
                Quaternion.identity,
                mat.DarkIron);

            CreateMeshCentered(
                archRoot,
                "TrussBrassCord",
                meshes.ChamferedBox,
                new Vector3(0f, 34.5f, 0f),
                new Vector3(27f, 0.65f, 10.1f),
                Quaternion.identity,
                mat.BrassTrim);

            // Keystone medallion & crowning reliquary spire at the 38m vault apex
            CreateMeshCentered(
                archRoot,
                "ApexKeystone",
                meshes.ChamferedBox,
                new Vector3(0f, 37.2f, 0f),
                new Vector3(4.2f, 3.6f, 9.8f),
                Quaternion.identity,
                mat.BrassTrim);

            CreateMeshOnBase(
                archRoot,
                "ApexSpire",
                meshes.SpireButtress,
                new Vector3(0f, 38.4f, 0f),
                new Vector3(4.2f, 9.2f, 4.2f),
                Quaternion.identity,
                mat.DarkIron);
        }

        private static void BuildElevatedDeck(
            Transform parent,
            string name,
            Vector3 center,
            float width,
            float length,
            ArenaPalette mat,
            ArenaMeshes meshes)
        {
            Transform deckRoot = CreateEmptyChild(parent, $"{name}_Group");

            // Main Steel Grating Overpass Deck (clean BoxCollider)
            CreateBox(deckRoot, name, center, new Vector3(width, 2f, length), mat.GratingDeck, true);

            // Under-deck chamfered structural iron girder frame (visual only)
            CreateMeshCentered(
                deckRoot,
                $"{name}_UnderGirder",
                meshes.ChamferedBox,
                center + new Vector3(0f, -1.35f, 0f),
                new Vector3(width - 1.8f, 1.1f, length - 1.2f),
                Quaternion.identity,
                mat.DarkIron);

            // Hazard-striped edge bumpers & low chamfered safety curbs along West & East flanks (visual only)
            for (int s = -1; s <= 1; s += 2)
            {
                float edgeX = center.x + s * (width * 0.5f - 0.55f);
                CreateBox(
                    deckRoot,
                    $"{name}_HazardEdge_{s}",
                    new Vector3(edgeX, center.y + 1.06f, center.z),
                    new Vector3(1.1f, 0.14f, length),
                    mat.HazardDeck,
                    false);

                CreateMeshCentered(
                    deckRoot,
                    $"{name}_EdgeRail_{s}",
                    meshes.ChamferedBox,
                    new Vector3(center.x + s * (width * 0.5f + 0.15f), center.y + 1.35f, center.z),
                    new Vector3(0.65f, 0.95f, length + 0.6f),
                    Quaternion.identity,
                    mat.DarkIron);
            }

            // Support Stanchions (exact clean BoxCollider footprint + gothic footing plinths & brass collars)
            float legH = center.y - 1f;
            float[] zOffsets = { -length * 0.4f, length * 0.4f };
            string[] suffix = { "SupportS", "SupportN" };

            for (int i = 0; i < 2; i++)
            {
                Vector3 supCenter = new Vector3(center.x, legH * 0.5f, center.z + zOffsets[i]);
                CreateBox(deckRoot, $"{name}_{suffix[i]}", supCenter, new Vector3(width * 0.65f, legH, 4f), mat.DarkIron, true);

                // Stone base footing & brass flange collar (visual)
                CreateMeshOnBase(
                    deckRoot,
                    $"{name}_{suffix[i]}_Footing",
                    meshes.ChamferedBox,
                    new Vector3(center.x, 0f, center.z + zOffsets[i]),
                    new Vector3(width * 0.76f, 2.2f, 5.4f),
                    Quaternion.identity,
                    mat.GothicStone);

                CreateMeshCentered(
                    deckRoot,
                    $"{name}_{suffix[i]}_Collar",
                    meshes.ChamferedBox,
                    new Vector3(center.x, legH - 1.0f, center.z + zOffsets[i]),
                    new Vector3(width * 0.74f, 1.1f, 4.9f),
                    Quaternion.identity,
                    mat.BrassTrim);
            }

            // Approach ramp on the inner side (exact geometry & BoxCollider preserved)
            float sign = center.z < 0f ? -1f : 1f;
            Vector3 rampPos = new Vector3(center.x, center.y * 0.5f - 0.5f, center.z + sign * (length * 0.5f + 13f));
            Quaternion rampRot = Quaternion.Euler(sign * 24f, 0f, 0f);
            float rampWidth = width * 0.72f;
            float rampLen = 30f;

            GameObject ramp = GameObject.CreatePrimitive(PrimitiveType.Cube);
            ramp.name = $"{name}_Ramp";
            ramp.transform.SetParent(deckRoot, false);
            ramp.transform.localPosition = rampPos;
            ramp.transform.localScale = new Vector3(rampWidth, 1.5f, rampLen);
            ramp.transform.localRotation = rampRot;
            ramp.GetComponent<Renderer>().sharedMaterial = mat.RampGrating;

            // Ramp hazard curbs + ascending glowing warm amber guide beacons (visual only)
            Transform rampDecor = CreateEmptyChild(deckRoot, $"{name}_RampDecor");
            rampDecor.localPosition = rampPos;
            rampDecor.localRotation = rampRot;

            for (int s = -1; s <= 1; s += 2)
            {
                float railX = s * (rampWidth * 0.5f + 0.35f);
                CreateBox(
                    rampDecor,
                    $"RampHazard_{s}",
                    new Vector3(railX - s * 0.65f, 0.80f, 0f),
                    new Vector3(0.85f, 0.12f, rampLen),
                    mat.HazardDeck,
                    false);

                CreateMeshCentered(
                    rampDecor,
                    $"RampCurb_{s}",
                    meshes.ChamferedBox,
                    new Vector3(railX, 0.95f, 0f),
                    new Vector3(0.55f, 0.85f, rampLen),
                    Quaternion.identity,
                    mat.DarkIron);

                // 4 glowing amber guide beacons climbing each side of the ramp
                for (int b = 0; b < 4; b++)
                {
                    float bz = -11f + b * 7.3f;
                    CreateMeshCentered(
                        rampDecor,
                        $"BeaconPost_{s}_{b}",
                        meshes.ChamferedBox,
                        new Vector3(railX, 1.7f, bz),
                        new Vector3(0.45f, 1.1f, 0.45f),
                        Quaternion.identity,
                        mat.DarkIron);

                    CreateBox(
                        rampDecor,
                        $"BeaconLamp_{s}_{b}",
                        new Vector3(railX, 2.4f, bz),
                        new Vector3(0.52f, 0.42f, 0.52f),
                        mat.RampBeaconGlow,
                        false);
                }
            }
        }

        private static void BuildLowBeaconBarrier(
            Transform parent,
            string name,
            Vector3 basePos,
            ArenaPalette mat,
            ArenaMeshes meshes)
        {
            GameObject root = new GameObject(name);
            root.transform.SetParent(parent, false);
            root.transform.localPosition = basePos;

            // Clean BoxCollider matching exact original 24m x 9m x 5m barrier
            BoxCollider col = root.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 4.5f, 0f);
            col.size = new Vector3(24f, 9f, 5f);

            // Chamfered armored gothic stone barrier core
            CreateMeshOnBase(root.transform, "BarrierBody", meshes.ChamferedBox, Vector3.zero, new Vector3(23.8f, 8.2f, 4.8f), Quaternion.identity, mat.GothicStone);
            CreateMeshOnBase(root.transform, "TopArmorCap", meshes.ChamferedBox, new Vector3(0f, 8.0f, 0f), new Vector3(24.6f, 1.2f, 5.4f), Quaternion.identity, mat.DarkIron);

            // Hazard warning strips on front & back faces
            CreateBox(root.transform, "HazardBand_N", new Vector3(0f, 6.2f, 2.48f), new Vector3(20f, 1.15f, 0.2f), mat.HazardProp, false);
            CreateBox(root.transform, "HazardBand_S", new Vector3(0f, 6.2f, -2.48f), new Vector3(20f, 1.15f, 0.2f), mat.HazardProp, false);

            // End reinforcement buttresses
            CreateMeshOnBase(root.transform, "EndButtress_W", meshes.ChamferedBox, new Vector3(-11.6f, 0f, 0f), new Vector3(2.2f, 9.4f, 5.8f), Quaternion.identity, mat.DarkIron);
            CreateMeshOnBase(root.transform, "EndButtress_E", meshes.ChamferedBox, new Vector3(11.6f, 0f, 0f), new Vector3(2.2f, 9.4f, 5.8f), Quaternion.identity, mat.DarkIron);
        }

        private static ArenaBeaconVisual CreateBeacon(
            Transform parent,
            int index,
            string label,
            Vector3 pos,
            float captureRadius,
            ArenaPalette mat,
            ArenaMeshes meshes)
        {
            GameObject root = new GameObject($"ReactorBeacon_{label}");
            root.transform.SetParent(parent, false);
            root.transform.position = pos;

            // Stepped octagonal/chamfered shrine pedestal (3 concentric dual-rotated tiers, non-colliding)
            CreateOctagonalTier(root.transform, "ShrineTier1", 0f, 9.6f, 0.55f, mat.GothicStone, meshes);
            CreateOctagonalTier(root.transform, "ShrineTier2", 0.55f, 7.6f, 0.55f, mat.DarkIron, meshes);
            CreateOctagonalTier(root.transform, "ShrineTier3", 1.10f, 5.4f, 0.45f, mat.BrassTrim, meshes);

            // Central reactor emitter housing
            CreateMeshOnBase(root.transform, "ReactorCoreBase", meshes.HydraulicCylinder, new Vector3(0f, 1.50f, 0f), new Vector3(3.8f, 1.6f, 3.8f), Quaternion.identity, mat.DarkIron);
            CreateMeshOnBase(root.transform, "ReactorCoreCollar", meshes.HydraulicCylinder, new Vector3(0f, 2.85f, 0f), new Vector3(4.2f, 0.55f, 4.2f), Quaternion.identity, mat.BrassTrim);

            // 4 Gothic Corner Obelisks guarding the shrine pedestal
            float obDist = 4.65f;
            Vector3[] obOffsets =
            {
                new Vector3(-obDist, 0f, -obDist),
                new Vector3(obDist, 0f, -obDist),
                new Vector3(-obDist, 0f, obDist),
                new Vector3(obDist, 0f, obDist)
            };

            for (int o = 0; o < obOffsets.Length; o++)
            {
                Vector3 op = obOffsets[o];
                CreateMeshOnBase(root.transform, $"ObeliskPlinth_{o}", meshes.ChamferedBox, op, new Vector3(2.2f, 1.8f, 2.2f), Quaternion.identity, mat.GothicStone);
                CreateMeshOnBase(root.transform, $"ObeliskSpire_{o}", meshes.SpireButtress, op + new Vector3(0f, 1.8f, 0f), new Vector3(1.85f, 6.2f, 1.85f), Quaternion.identity, mat.DarkIron);
                CreateBox(root.transform, $"ObeliskGlow_{o}", op + new Vector3(0f, 3.6f, 0f), new Vector3(0.45f, 2.2f, 1.95f), mat.StainedGlassAmber, false);
            }

            // Warm Metallic Reliquary Halo framing the plasma spire at y = 9.5m
            Transform haloRoot = CreateEmptyChild(root.transform, "ReliquaryHalo");
            haloRoot.localPosition = new Vector3(0f, 9.5f, 0f);
            const int haloSegments = 8;
            float haloRadius = 3.85f;
            for (int s = 0; s < haloSegments; s++)
            {
                float angleDeg = s * (360f / haloSegments);
                float rad = angleDeg * Mathf.Deg2Rad;
                Vector3 segPos = new Vector3(Mathf.Sin(rad) * haloRadius, 0f, Mathf.Cos(rad) * haloRadius);
                Quaternion segRot = Quaternion.Euler(0f, angleDeg, 0f);

                CreateMeshCentered(
                    haloRoot,
                    $"HaloArc_{s}",
                    meshes.ChamferedBox,
                    segPos,
                    new Vector3(3.15f, 0.72f, 0.72f),
                    segRot,
                    mat.BrassTrim);

                // Cardinal gothic spikes crowning the reliquary halo
                if (s % 2 == 0)
                {
                    CreateMeshOnBase(
                        haloRoot,
                        $"HaloFinial_{s}",
                        meshes.SpireButtress,
                        segPos + new Vector3(0f, 0.35f, 0f),
                        new Vector3(0.95f, 2.4f, 0.95f),
                        segRot,
                        mat.BrassTrim);
                }
            }

            // Translucent Team-Colored Plasma Spire Beam
            Material pillarMat = MaterialFactory.CreateTransparentInstance($"BeaconPillar_{label}", new Color(0.95f, 0.82f, 0.35f, 0.38f), 2.1f);
            GameObject pillar = CreateCylinder(root.transform, "LightPillar", new Vector3(0f, 36f, 0f), new Vector3(2.6f, 36f, 2.6f), pillarMat, false);

            // Ground Capture Zone Ring
            Material ringMat = MaterialFactory.CreateTransparentInstance($"BeaconRing_{label}", new Color(0.95f, 0.82f, 0.35f, 0.22f), 1.6f);
            GameObject ring = CreateCylinder(root.transform, "CaptureZone", new Vector3(0f, 0.12f, 0f), new Vector3(captureRadius * 2f, 0.08f, captureRadius * 2f), ringMat, false);

            // Subtle dark iron perimeter markers around capture circle edge
            const int edgeMarkers = 12;
            for (int m = 0; m < edgeMarkers; m++)
            {
                float deg = m * (360f / edgeMarkers);
                float rad = deg * Mathf.Deg2Rad;
                Vector3 mp = new Vector3(Mathf.Sin(rad) * captureRadius, 0.16f, Mathf.Cos(rad) * captureRadius);
                CreateMeshCentered(
                    root.transform,
                    $"CaptureEdgeMarker_{m}",
                    meshes.ChamferedBox,
                    mp,
                    new Vector3(3.6f, 0.26f, 0.65f),
                    Quaternion.Euler(0f, deg, 0f),
                    mat.DarkIron);
            }

            ArenaBeaconVisual visual = new ArenaBeaconVisual
            {
                Index = index,
                Label = label,
                Position = pos,
                CaptureRadius = captureRadius,
                PillarRenderer = pillar.GetComponent<Renderer>(),
                RingRenderer = ring.GetComponent<Renderer>(),
                PillarMat = pillarMat,
                RingMat = ringMat
            };
            visual.SetOwnerVisual(BeaconOwner.Neutral, 0f);
            return visual;
        }

        private static void CreateOctagonalTier(
            Transform parent,
            string name,
            float baseY,
            float diameter,
            float height,
            Material tierMat,
            ArenaMeshes meshes)
        {
            CreateMeshOnBase(parent, $"{name}_A", meshes.ChamferedBox, new Vector3(0f, baseY, 0f), new Vector3(diameter, height, diameter), Quaternion.identity, tierMat);
            CreateMeshOnBase(parent, $"{name}_B", meshes.ChamferedBox, new Vector3(0f, baseY + 0.01f, 0f), new Vector3(diameter, height - 0.02f, diameter), Quaternion.Euler(0f, 45f, 0f), tierMat);
        }

        private static void BuildScaleReferenceProps(Transform parent, ArenaPalette mat, ArenaMeshes meshes)
        {
            Transform propsRoot = CreateEmptyChild(parent, "MicroScaleProps");

            // 1. Detailed Stacked Cargo Containers (2.6m tall — knee-high to a Jackal!)
            Vector3[] containers =
            {
                new Vector3(-16f, 0f, -62f),
                new Vector3(-19.5f, 0f, -62f),
                new Vector3(-17.8f, 2.6f, -62f),
                new Vector3(18f, 0f, 62f),
                new Vector3(21.5f, 0f, 62f),
                new Vector3(19.7f, 2.6f, 62f),
                new Vector3(-72f, 0f, 14f),
                new Vector3(-75.4f, 0f, 14f),
                new Vector3(72f, 0f, -14f),
                new Vector3(75.4f, 0f, -14f),
                new Vector3(-140f, 0f, -18f),
                new Vector3(140f, 0f, 18f)
            };

            for (int i = 0; i < containers.Length; i++)
            {
                float yaw = (i == 2 || i == 5) ? 6f : (i >= 10 ? 90f : 0f);
                BuildCargoContainer(
                    propsRoot,
                    $"Container_{i}",
                    containers[i],
                    yaw,
                    i % 2 == 0 ? mat.ContainerOrange : mat.ContainerTeal,
                    mat,
                    meshes);
            }

            // 2. Wrecked Armored Mini-Tanks (5.4m long — emphasizes 22m-30m Colossus dominance)
            Vector3[] wrecks =
            {
                new Vector3(-18f, 0f, -12f),
                new Vector3(22f, 0f, 16f),
                new Vector3(-68f, 0f, -28f),
                new Vector3(68f, 0f, 28f)
            };

            for (int i = 0; i < wrecks.Length; i++)
            {
                BuildWreckedMiniTank(propsRoot, $"WreckedTank_{i}", wrecks[i], 25f + i * 73f, mat, meshes);
            }

            // 3. Gothic Iron Street Lamps along Central Nave (7.4m tall — below Paladin waist!)
            for (int z = -120; z <= 120; z += 40)
            {
                if (z == 0) continue;
                BuildGothicStreetLamp(propsRoot, $"StreetLamp_W_{z}", new Vector3(-18.2f, 0f, z), 1f, mat, meshes);
                BuildGothicStreetLamp(propsRoot, $"StreetLamp_E_{z}", new Vector3(18.2f, 0f, z), -1f, mat, meshes);
            }

            // 4. Industrial Cooling Pipe Runs along Outer Flanks (zero lane obstruction)
            BuildIndustrialCoolingPipes(propsRoot, mat, meshes);
        }

        private static void BuildCargoContainer(
            Transform parent,
            string name,
            Vector3 basePos,
            float yawDeg,
            Material bodyMat,
            ArenaPalette mat,
            ArenaMeshes meshes)
        {
            Transform root = CreateEmptyChild(parent, name);
            root.localPosition = basePos;
            root.localRotation = Quaternion.Euler(0f, yawDeg, 0f);

            // Chamfered main body (3.0m W x 2.6m H x 6.8m L)
            CreateMeshOnBase(root, "Body", meshes.ChamferedBox, Vector3.zero, new Vector3(3.0f, 2.6f, 6.8f), Quaternion.identity, bodyMat);

            // End dark iron structural corner frames
            CreateMeshCentered(root, "EndFrame_F", meshes.ChamferedBox, new Vector3(0f, 1.3f, 3.35f), new Vector3(3.12f, 2.68f, 0.28f), Quaternion.identity, mat.DarkIron);
            CreateMeshCentered(root, "EndFrame_B", meshes.ChamferedBox, new Vector3(0f, 1.3f, -3.35f), new Vector3(3.12f, 2.68f, 0.28f), Quaternion.identity, mat.DarkIron);

            // Corrugated vertical ribs along sides
            for (int r = -2; r <= 2; r++)
            {
                CreateBox(root, $"Rib_{r}", new Vector3(0f, 1.3f, r * 1.15f), new Vector3(3.10f, 2.3f, 0.24f), bodyMat, false);
            }

            // Hazard warning band near cargo doors
            CreateBox(root, "HazardBand", new Vector3(0f, 0.55f, 2.75f), new Vector3(3.14f, 0.42f, 0.9f), mat.HazardProp, false);
        }

        private static void BuildWreckedMiniTank(
            Transform parent,
            string name,
            Vector3 basePos,
            float yawDeg,
            ArenaPalette mat,
            ArenaMeshes meshes)
        {
            Transform wreck = CreateEmptyChild(parent, name);
            wreck.localPosition = basePos;
            wreck.localRotation = Quaternion.Euler(0f, yawDeg, 0f);

            // Armored Left & Right Tread Sponsons
            CreateMeshOnBase(wreck, "Tread_L", meshes.ChamferedBox, new Vector3(-1.45f, 0f, 0f), new Vector3(0.75f, 1.10f, 5.6f), Quaternion.identity, mat.DarkIron);
            CreateMeshOnBase(wreck, "Tread_R", meshes.ChamferedBox, new Vector3(1.45f, 0f, 0f), new Vector3(0.75f, 1.10f, 5.6f), Quaternion.identity, mat.DarkIron);

            // Sloped Armored Hull
            CreateMeshOnBase(wreck, "LowerHull", meshes.ChamferedBox, new Vector3(0f, 0.28f, 0f), new Vector3(2.8f, 1.25f, 5.1f), Quaternion.identity, mat.WreckTank);
            CreateMeshCentered(wreck, "GlacisSlope", meshes.ChamferedBox, new Vector3(0f, 1.15f, 1.95f), new Vector3(2.45f, 0.72f, 1.55f), Quaternion.Euler(24f, 0f, 0f), mat.WreckTank);

            // Engine deck louver & faint dying ember vent on the damaged rear
            CreateMeshCentered(wreck, "EngineDeck", meshes.ChamferedBox, new Vector3(0f, 1.56f, -1.55f), new Vector3(2.1f, 0.24f, 1.45f), Quaternion.identity, mat.DarkIron);
            CreateBox(wreck, "DamagedEmberVent", new Vector3(0.35f, 1.66f, -1.6f), new Vector3(0.75f, 0.14f, 0.55f), mat.FurnaceEmber, false);

            // Offset Canted Turret + Cylindrical Main Gun Barrel
            Transform turret = CreateEmptyChild(wreck, "TurretPivot");
            turret.localPosition = new Vector3(0f, 1.55f, 0.3f);
            turret.localRotation = Quaternion.Euler(2f, -18f, -4f);

            CreateMeshOnBase(turret, "TurretHull", meshes.ChamferedBox, Vector3.zero, new Vector3(2.05f, 0.95f, 2.35f), Quaternion.identity, mat.WreckTank);
            CreateMeshOnBase(turret, "CupolaHatch", meshes.HydraulicCylinder, new Vector3(-0.4f, 0.92f, -0.3f), new Vector3(0.72f, 0.28f, 0.72f), Quaternion.identity, mat.DarkIron);

            // Cylindrical Gun Barrel pitched slightly upward
            CreateMeshCentered(
                turret,
                "GunBarrel",
                meshes.HydraulicCylinder,
                new Vector3(0f, 0.54f, 2.45f),
                new Vector3(0.32f, 3.35f, 0.32f),
                Quaternion.Euler(84f, 0f, 0f),
                mat.DarkIron);
        }

        private static void BuildGothicStreetLamp(
            Transform parent,
            string name,
            Vector3 basePos,
            float inwardDirX,
            ArenaPalette mat,
            ArenaMeshes meshes)
        {
            Transform lamp = CreateEmptyChild(parent, name);
            lamp.localPosition = basePos;

            // Stepped stone & iron pedestal base
            CreateMeshOnBase(lamp, "Base", meshes.ChamferedBox, Vector3.zero, new Vector3(1.15f, 1.1f, 1.15f), Quaternion.identity, mat.GothicStone);
            CreateMeshOnBase(lamp, "Pole", meshes.HydraulicCylinder, new Vector3(0f, 1.0f, 0f), new Vector3(0.38f, 6.2f, 0.38f), Quaternion.identity, mat.DarkIron);
            CreateMeshOnBase(lamp, "Finial", meshes.SpireButtress, new Vector3(0f, 7.15f, 0f), new Vector3(0.68f, 1.55f, 0.68f), Quaternion.identity, mat.BrassTrim);

            // Inward gothic bracket arm + glowing warm lantern head
            float armX = inwardDirX * 0.95f;
            CreateMeshCentered(lamp, "BracketArm", meshes.ChamferedBox, new Vector3(armX * 0.55f, 6.65f, 0f), new Vector3(1.45f, 0.24f, 0.24f), Quaternion.identity, mat.DarkIron);
            CreateMeshCentered(lamp, "LanternCap", meshes.ChamferedBox, new Vector3(armX, 6.52f, 0f), new Vector3(0.95f, 0.22f, 0.95f), Quaternion.identity, mat.BrassTrim);
            CreateBox(lamp, "LanternHead", new Vector3(armX, 6.0f, 0f), new Vector3(0.68f, 0.82f, 0.68f), mat.LampGlow, false);
            CreateMeshCentered(lamp, "LanternBase", meshes.ChamferedBox, new Vector3(armX, 5.52f, 0f), new Vector3(0.82f, 0.18f, 0.82f), Quaternion.identity, mat.DarkIron);
        }

        private static void BuildIndustrialCoolingPipes(Transform parent, ArenaPalette mat, ArenaMeshes meshes)
        {
            Transform pipeRoot = CreateEmptyChild(parent, "IndustrialCoolingPipes");

            // Twin cooling pipe runs hugging the outer East & West foundry flanks (x = ±158m)
            for (int side = -1; side <= 1; side += 2)
            {
                float xBase = side * 158f;
                float[] zSegments = { -78f, 0f, 78f };

                for (int seg = 0; seg < zSegments.Length; seg++)
                {
                    float zc = zSegments[seg];

                    // Lower and upper horizontal cooling conduits
                    CreateMeshCentered(
                        pipeRoot,
                        $"PipeLow_{side}_{seg}",
                        meshes.HydraulicCylinder,
                        new Vector3(xBase, 2.2f, zc),
                        new Vector3(2.2f, 64f, 2.2f),
                        Quaternion.Euler(90f, 0f, 0f),
                        mat.CoolingPipe);

                    CreateMeshCentered(
                        pipeRoot,
                        $"PipeHigh_{side}_{seg}",
                        meshes.HydraulicCylinder,
                        new Vector3(xBase + side * 3.0f, 4.6f, zc),
                        new Vector3(1.75f, 64f, 1.75f),
                        Quaternion.Euler(90f, 0f, 0f),
                        mat.CoolingPipe);

                    // Support cradles & brass flange joints
                    for (int c = -1; c <= 1; c++)
                    {
                        float cz = zc + c * 22f;
                        CreateMeshOnBase(
                            pipeRoot,
                            $"PipeCradle_{side}_{seg}_{c}",
                            meshes.ChamferedBox,
                            new Vector3(xBase + side * 1.4f, 0f, cz),
                            new Vector3(6.8f, 5.8f, 1.6f),
                            Quaternion.identity,
                            mat.DarkIron);

                        CreateMeshCentered(
                            pipeRoot,
                            $"PipeFlange_{side}_{seg}_{c}",
                            meshes.HydraulicCylinder,
                            new Vector3(xBase, 2.2f, cz),
                            new Vector3(2.65f, 0.9f, 2.65f),
                            Quaternion.Euler(90f, 0f, 0f),
                            mat.BrassTrim);
                    }
                }
            }
        }

        private static Transform CreateEmptyChild(Transform parent, string name)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            return go.transform;
        }

        /// <summary>
        /// Places a procedural mesh so its bounding-box center aligns with localCenter and its extents
        /// match desiredSize, regardless of whether the mesh's authored pivot is at bottom or center.
        /// Visual only (no collider).
        /// </summary>
        private static GameObject CreateMeshCentered(
            Transform parent,
            string name,
            Mesh mesh,
            Vector3 localCenter,
            Vector3 desiredSize,
            Quaternion localRotation,
            Material mat)
        {
            if (mesh == null)
            {
                GameObject fallback = CreateBox(parent, name, localCenter, desiredSize, mat, false);
                fallback.transform.localRotation = localRotation;
                return fallback;
            }

            Bounds b = mesh.bounds;
            Vector3 srcSize = new Vector3(
                Mathf.Max(0.001f, b.size.x),
                Mathf.Max(0.001f, b.size.y),
                Mathf.Max(0.001f, b.size.z));
            Vector3 scale = new Vector3(
                desiredSize.x / srcSize.x,
                desiredSize.y / srcSize.y,
                desiredSize.z / srcSize.z);

            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localRotation = localRotation;
            go.transform.localScale = scale;
            go.transform.localPosition = localCenter - localRotation * Vector3.Scale(b.center, scale);

            MeshFilter mf = go.AddComponent<MeshFilter>();
            mf.sharedMesh = mesh;
            MeshRenderer mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            return go;
        }

        /// <summary>
        /// Places a procedural mesh so its bounding-box bottom-center rests flush on basePos and its
        /// extents match desiredSize. Visual only (no collider).
        /// </summary>
        private static GameObject CreateMeshOnBase(
            Transform parent,
            string name,
            Mesh mesh,
            Vector3 basePos,
            Vector3 desiredSize,
            Quaternion localRotation,
            Material mat)
        {
            if (mesh == null)
            {
                Vector3 fallbackCenter = basePos + localRotation * new Vector3(0f, desiredSize.y * 0.5f, 0f);
                GameObject fallback = CreateBox(parent, name, fallbackCenter, desiredSize, mat, false);
                fallback.transform.localRotation = localRotation;
                return fallback;
            }

            Bounds b = mesh.bounds;
            Vector3 srcSize = new Vector3(
                Mathf.Max(0.001f, b.size.x),
                Mathf.Max(0.001f, b.size.y),
                Mathf.Max(0.001f, b.size.z));
            Vector3 scale = new Vector3(
                desiredSize.x / srcSize.x,
                desiredSize.y / srcSize.y,
                desiredSize.z / srcSize.z);

            Vector3 baseLocal = new Vector3(b.center.x, b.min.y, b.center.z);

            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localRotation = localRotation;
            go.transform.localScale = scale;
            go.transform.localPosition = basePos - localRotation * Vector3.Scale(baseLocal, scale);

            MeshFilter mf = go.AddComponent<MeshFilter>();
            mf.sharedMesh = mesh;
            MeshRenderer mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            return go;
        }

        /// <summary>
        /// Places a gothic arch mesh so its span axis aligns cleanly with local X (width), height with Y,
        /// and depth with Z, even if the procedural mesh was authored along Z instead of X.
        /// </summary>
        private static GameObject CreateArchOnBase(
            Transform parent,
            string name,
            Mesh archMesh,
            Vector3 basePos,
            Vector3 desiredSize,
            Quaternion localRotation,
            Material mat)
        {
            if (archMesh == null)
            {
                return CreateMeshOnBase(parent, name, null, basePos, desiredSize, localRotation, mat);
            }

            Bounds b = archMesh.bounds;
            if (b.size.z > b.size.x * 1.5f)
            {
                Quaternion alignedRot = localRotation * Quaternion.Euler(0f, 90f, 0f);
                Vector3 swappedSize = new Vector3(desiredSize.z, desiredSize.y, desiredSize.x);
                return CreateMeshOnBase(parent, name, archMesh, basePos, swappedSize, alignedRot, mat);
            }

            return CreateMeshOnBase(parent, name, archMesh, basePos, desiredSize, localRotation, mat);
        }

        private static GameObject CreateBox(Transform parent, string name, Vector3 localPos, Vector3 scale, Material mat, bool keepCollider = true)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = scale;
            go.GetComponent<Renderer>().sharedMaterial = mat;
            if (!keepCollider)
            {
                Collider col = go.GetComponent<Collider>();
                if (col != null) Object.Destroy(col);
            }
            return go;
        }

        private static GameObject CreateCylinder(Transform parent, string name, Vector3 localPos, Vector3 scale, Material mat, bool keepCollider = true)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = scale;
            go.GetComponent<Renderer>().sharedMaterial = mat;
            if (!keepCollider)
            {
                Collider col = go.GetComponent<Collider>();
                if (col != null) Object.Destroy(col);
            }
            return go;
        }
    }
}
