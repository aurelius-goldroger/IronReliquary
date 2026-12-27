using System.Collections.Generic;
using IronReliquary.Core;
using UnityEngine;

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
    /// Procedurally constructs the 360m x 360m "Foundry Basilica" geometric 7v7 arena:
    /// massive gothic cover pillars, jump-jet accessible nave bridges, 3 Reactor Beacons,
    /// 7v7 team launch pads, and micro-scale reference props (shipping containers, wrecked tanks,
    /// gantry poles) to sell 15m-30m colossus tonnage immediately.
    /// </summary>
    public static class ArenaBuilder
    {
        public static ArenaLayoutData BuildFoundryBasilica(Transform parent)
        {
            ArenaLayoutData layout = new ArenaLayoutData();

            Material floorMat = MaterialFactory.GetOpaque("Arena_Floor", new Color(0.17f, 0.18f, 0.20f), 0.2f, 0.25f);
            Material trimMat = MaterialFactory.GetOpaque("Arena_Trim", new Color(0.26f, 0.25f, 0.24f), 0.45f, 0.35f);
            Material wallMat = MaterialFactory.GetOpaque("Arena_Wall", new Color(0.21f, 0.20f, 0.22f), 0.35f, 0.3f);
            Material bridgeMat = MaterialFactory.GetOpaque("Arena_Bridge", new Color(0.30f, 0.28f, 0.25f), 0.5f, 0.4f);
            Material bluePadMat = MaterialFactory.GetOpaque("Arena_BluePad", new Color(0.16f, 0.32f, 0.52f), 0.4f, 0.5f);
            Material redPadMat = MaterialFactory.GetOpaque("Arena_RedPad", new Color(0.52f, 0.18f, 0.16f), 0.4f, 0.5f);
            Material containerMatA = MaterialFactory.GetOpaque("Prop_ContainerOrange", new Color(0.68f, 0.32f, 0.14f), 0.3f, 0.35f);
            Material containerMatB = MaterialFactory.GetOpaque("Prop_ContainerTeal", new Color(0.18f, 0.40f, 0.42f), 0.3f, 0.35f);
            Material tankMat = MaterialFactory.GetOpaque("Prop_WreckTank", new Color(0.28f, 0.31f, 0.25f), 0.5f, 0.3f);
            Material lampEmissive = MaterialFactory.GetEmissive("Prop_LampGlow", new Color(1.0f, 0.78f, 0.38f), 2.4f);

            // 1. Main Floor (380m x 380m)
            CreateBox(parent, "ArenaFloor", new Vector3(0f, -1f, 0f), new Vector3(380f, 2f, 380f), floorMat);

            // Central decorative industrial lane stripes
            CreateBox(parent, "CenterAvenueStrip", new Vector3(0f, 0.04f, 0f), new Vector3(30f, 0.08f, 310f), trimMat, false);
            CreateBox(parent, "CrossAvenueStrip", new Vector3(0f, 0.04f, 0f), new Vector3(240f, 0.08f, 24f), trimMat, false);

            // 2. Perimeter Fortress Walls
            float ext = layout.HalfExtent;
            CreateBox(parent, "Wall_North", new Vector3(0f, 20f, ext), new Vector3(ext * 2f + 12f, 40f, 10f), wallMat);
            CreateBox(parent, "Wall_South", new Vector3(0f, 20f, -ext), new Vector3(ext * 2f + 12f, 40f, 10f), wallMat);
            CreateBox(parent, "Wall_East", new Vector3(ext, 20f, 0f), new Vector3(10f, 40f, ext * 2f + 12f), wallMat);
            CreateBox(parent, "Wall_West", new Vector3(-ext, 20f, 0f), new Vector3(10f, 40f, ext * 2f + 12f), wallMat);

            // 3. 7v7 Team Launch Pads (Blue = South, Red = North)
            float[] spawnOffsetsX = { 0f, -32f, 32f, -64f, 64f, -96f, 96f };
            for (int i = 0; i < 7; i++)
            {
                float zOffset = (i % 2 == 0) ? 0f : -12f;
                Vector3 bluePos = new Vector3(spawnOffsetsX[i], 0.1f, -148f + zOffset);
                Vector3 redPos = new Vector3(spawnOffsetsX[i], 0.1f, 148f - zOffset);

                layout.BlueSpawns.Add(bluePos);
                layout.RedSpawns.Add(redPos);

                CreateBox(parent, $"BluePad_{i}", bluePos + new Vector3(0f, 0.1f, 0f), new Vector3(12f, 0.3f, 12f), bluePadMat, false);
                CreateBox(parent, $"RedPad_{i}", redPos + new Vector3(0f, 0.1f, 0f), new Vector3(12f, 0.3f, 12f), redPadMat, false);
            }

            // Spawn cover bastions (prevent direct spawn-to-spawn sniping)
            CreateBox(parent, "BlueBastion_W", new Vector3(-48f, 12f, -112f), new Vector3(28f, 24f, 10f), wallMat);
            CreateBox(parent, "BlueBastion_E", new Vector3(48f, 12f, -112f), new Vector3(28f, 24f, 10f), wallMat);
            CreateBox(parent, "RedBastion_W", new Vector3(-48f, 12f, 112f), new Vector3(28f, 24f, 10f), wallMat);
            CreateBox(parent, "RedBastion_E", new Vector3(48f, 12f, 112f), new Vector3(28f, 24f, 10f), wallMat);

            // 4. Massive Gothic Cover Pillars & Nave Arches (dash-peeking landmarks)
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

                CreateBox(parent, $"GothicPillar_{i}", new Vector3(p.x, height * 0.5f, p.z), new Vector3(width, height, width), wallMat);
                CreateBox(parent, $"GothicPillarCap_{i}", new Vector3(p.x, height + 1.5f, p.z), new Vector3(width + 3f, 3f, width + 3f), trimMat);
            }

            // Overhead Basilica Nave Arch Beams spanning central pillars (visual scale frame!)
            CreateBox(parent, "NaveArch_South", new Vector3(0f, 37f, -24f), new Vector3(66f, 4.5f, 8f), trimMat);
            CreateBox(parent, "NaveArch_North", new Vector3(0f, 37f, 24f), new Vector3(66f, 4.5f, 8f), trimMat);

            // 5. Elevated Jump-Jet Walkways / Overpasses (West & East Flanks, y = 13m)
            BuildElevatedDeck(parent, "WestOverpass", new Vector3(-86f, 13f, -68f), 22f, 46f, bridgeMat, trimMat);
            BuildElevatedDeck(parent, "WestOverpass_N", new Vector3(-86f, 13f, 68f), 22f, 46f, bridgeMat, trimMat);
            BuildElevatedDeck(parent, "EastOverpass", new Vector3(86f, 13f, -68f), 22f, 46f, bridgeMat, trimMat);
            BuildElevatedDeck(parent, "EastOverpass_N", new Vector3(86f, 13f, 68f), 22f, 46f, bridgeMat, trimMat);

            // Low Waist-High Industrial Barriers around Beacons (shootable over / jump-jettable)
            CreateBox(parent, "AlphaCover_N", new Vector3(-104f, 4.5f, 22f), new Vector3(24f, 9f, 5f), trimMat);
            CreateBox(parent, "AlphaCover_S", new Vector3(-104f, 4.5f, -22f), new Vector3(24f, 9f, 5f), trimMat);
            CreateBox(parent, "CharlieCover_N", new Vector3(104f, 4.5f, 22f), new Vector3(24f, 9f, 5f), trimMat);
            CreateBox(parent, "CharlieCover_S", new Vector3(104f, 4.5f, -22f), new Vector3(24f, 9f, 5f), trimMat);

            // 6. 3 Reactor Control Beacons (Alpha, Bravo, Charlie)
            layout.Beacons.Add(CreateBeacon(parent, 0, "ALPHA", new Vector3(-104f, 0f, 0f), 26f));
            layout.Beacons.Add(CreateBeacon(parent, 1, "BRAVO", new Vector3(0f, 0f, 0f), 28f));
            layout.Beacons.Add(CreateBeacon(parent, 2, "CHARLIE", new Vector3(104f, 0f, 0f), 26f));

            // 7. Micro-Scale Reference Props (shipping containers, wrecked mini-tanks, light pylons)
            BuildScaleReferenceProps(parent, containerMatA, containerMatB, tankMat, trimMat, lampEmissive);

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

            return layout;
        }

        private static void BuildElevatedDeck(Transform parent, string name, Vector3 center, float width, float length, Material deckMat, Material pillarMat)
        {
            CreateBox(parent, name, center, new Vector3(width, 2f, length), deckMat);
            float legH = center.y - 1f;
            CreateBox(parent, $"{name}_SupportS", new Vector3(center.x, legH * 0.5f, center.z - length * 0.4f), new Vector3(width * 0.65f, legH, 4f), pillarMat);
            CreateBox(parent, $"{name}_SupportN", new Vector3(center.x, legH * 0.5f, center.z + length * 0.4f), new Vector3(width * 0.65f, legH, 4f), pillarMat);

            // Approach ramp on the inner side
            GameObject ramp = GameObject.CreatePrimitive(PrimitiveType.Cube);
            ramp.name = $"{name}_Ramp";
            ramp.transform.SetParent(parent, false);
            float sign = center.z < 0f ? -1f : 1f;
            ramp.transform.position = new Vector3(center.x, center.y * 0.5f - 0.5f, center.z + sign * (length * 0.5f + 13f));
            ramp.transform.localScale = new Vector3(width * 0.72f, 1.5f, 30f);
            ramp.transform.rotation = Quaternion.Euler(sign * 24f, 0f, 0f);
            ramp.GetComponent<Renderer>().sharedMaterial = deckMat;
        }

        private static ArenaBeaconVisual CreateBeacon(Transform parent, int index, string label, Vector3 pos, float captureRadius)
        {
            GameObject root = new GameObject($"ReactorBeacon_{label}");
            root.transform.SetParent(parent, false);
            root.transform.position = pos;

            Material pedestalMat = MaterialFactory.GetOpaque("Beacon_Pedestal", new Color(0.24f, 0.25f, 0.28f), 0.6f, 0.5f);
            CreateCylinder(root.transform, "Pedestal", new Vector3(0f, 0.45f, 0f), new Vector3(7f, 0.45f, 7f), pedestalMat, false);

            Material pillarMat = MaterialFactory.CreateTransparentInstance($"BeaconPillar_{label}", new Color(0.95f, 0.82f, 0.35f, 0.38f), 2.1f);
            GameObject pillar = CreateCylinder(root.transform, "LightPillar", new Vector3(0f, 34f, 0f), new Vector3(2.8f, 34f, 2.8f), pillarMat, false);

            Material ringMat = MaterialFactory.CreateTransparentInstance($"BeaconRing_{label}", new Color(0.95f, 0.82f, 0.35f, 0.22f), 1.6f);
            GameObject ring = CreateCylinder(root.transform, "CaptureZone", new Vector3(0f, 0.12f, 0f), new Vector3(captureRadius * 2f, 0.08f, captureRadius * 2f), ringMat, false);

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

        private static void BuildScaleReferenceProps(
            Transform parent,
            Material containerA,
            Material containerB,
            Material tankMat,
            Material metalMat,
            Material lampGlow)
        {
            Transform propsRoot = new GameObject("MicroScaleProps").transform;
            propsRoot.SetParent(parent, false);

            // Tiny 2.6m-tall shipping containers (knee-high to a Jackal!)
            Vector3[] containers =
            {
                new Vector3(-16f, 1.3f, -62f),
                new Vector3(-19.5f, 1.3f, -62f),
                new Vector3(-17.8f, 3.9f, -62f),
                new Vector3(18f, 1.3f, 62f),
                new Vector3(21.5f, 1.3f, 62f),
                new Vector3(-72f, 1.3f, 14f),
                new Vector3(72f, 1.3f, -14f),
                new Vector3(-140f, 1.3f, -18f),
                new Vector3(140f, 1.3f, 18f)
            };

            for (int i = 0; i < containers.Length; i++)
            {
                CreateBox(
                    propsRoot,
                    $"Container_{i}",
                    containers[i],
                    new Vector3(3.0f, 2.6f, 6.8f),
                    i % 2 == 0 ? containerA : containerB,
                    false);
            }

            // Tiny wrecked 4m-long armored tanks (emphasizes 22m-30m Titan dominance)
            Vector3[] wrecks =
            {
                new Vector3(-18f, 0.9f, -12f),
                new Vector3(22f, 0.9f, 16f),
                new Vector3(-68f, 0.9f, -28f),
                new Vector3(68f, 0.9f, 28f)
            };

            for (int i = 0; i < wrecks.Length; i++)
            {
                GameObject wreck = new GameObject($"WreckedTank_{i}");
                wreck.transform.SetParent(propsRoot, false);
                wreck.transform.position = wrecks[i];
                wreck.transform.rotation = Quaternion.Euler(0f, 25f + i * 73f, 0f);
                CreateBox(wreck.transform, "Hull", Vector3.zero, new Vector3(3.2f, 1.6f, 5.4f), tankMat, false);
                CreateBox(wreck.transform, "Turret", new Vector3(0f, 1.1f, 0.2f), new Vector3(2.0f, 1.0f, 2.4f), tankMat, false);
                CreateBox(wreck.transform, "Barrel", new Vector3(0f, 1.2f, 2.6f), new Vector3(0.32f, 0.32f, 3.2f), metalMat, false);
            }

            // Street-lamp scale pylons along central avenue (7m tall — below Paladin waist!)
            for (int z = -120; z <= 120; z += 40)
            {
                if (z == 0) continue;
                BuildStreetLamp(propsRoot, new Vector3(-17f, 0f, z), metalMat, lampGlow);
                BuildStreetLamp(propsRoot, new Vector3(17f, 0f, z), metalMat, lampGlow);
            }
        }

        private static void BuildStreetLamp(Transform parent, Vector3 pos, Material metalMat, Material glowMat)
        {
            CreateBox(parent, "LampPole", pos + new Vector3(0f, 3.5f, 0f), new Vector3(0.35f, 7f, 0.35f), metalMat, false);
            CreateBox(parent, "LampHead", pos + new Vector3(0f, 7.2f, 0f), new Vector3(1.1f, 0.55f, 1.1f), glowMat, false);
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
