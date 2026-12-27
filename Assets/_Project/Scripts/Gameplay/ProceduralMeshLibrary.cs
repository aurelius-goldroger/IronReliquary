using System.Collections.Generic;
using UnityEngine;

namespace IronReliquary.Gameplay
{
    /// <summary>
    /// Builds and caches sculpted, grimdark gothic/Knight-inspired procedural 3D meshes
    /// with verified outward-facing triangle winding, clean planar/cylindrical UVs, normals,
    /// tangents, and bounds so URP PBR normal maps and metallic specular highlights render crisply.
    /// </summary>
    public static class ProceduralMeshLibrary
    {
        private static readonly Dictionary<string, Mesh> Cache = new Dictionary<string, Mesh>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticCache()
        {
            Cache.Clear();
        }

        /// <summary>
        /// Vaulted Knight carapace shell (~1.0 X width, ~0.7 Y height bottom at 0, ~1.15 Z length)
        /// with smooth curved upper dome, subtle dorsal ridge, beveled side eaves, overhanging
        /// front brow arch (+Z), and sloped rear reactor cowling (-Z).
        /// </summary>
        public static Mesh GetDomedCarapaceMesh()
        {
            const string key = "DomedCarapace";
            if (Cache.TryGetValue(key, out Mesh cached) && cached != null)
                return cached;

            MeshBuilder mb = new MeshBuilder();

            // Longitudinal stations along Z from rear reactor cowling (-0.575) to front brow overhang (+0.575)
            float[] zPos = { -0.575f, -0.440f, -0.220f, 0.000f, 0.230f, 0.430f, 0.575f };
            float[] halfW = { 0.340f, 0.440f, 0.490f, 0.500f, 0.480f, 0.420f, 0.315f };
            float[] baseY = { 0.100f, 0.040f, 0.000f, 0.000f, 0.000f, 0.080f, 0.220f };
            float[] eaveY = { 0.165f, 0.125f, 0.115f, 0.115f, 0.120f, 0.180f, 0.285f };
            float[] peakY = { 0.355f, 0.550f, 0.675f, 0.700f, 0.670f, 0.580f, 0.460f };
            float[] ridge = { 0.015f, 0.024f, 0.028f, 0.028f, 0.026f, 0.022f, 0.018f };
            float[] bellyArch = { 0.000f, 0.000f, 0.000f, 0.000f, 0.015f, 0.045f, 0.075f };

            int nz = zPos.Length;
            const int nu = 9; // transverse samples across dome (-1..+1)

            Vector3[,] domePts = new Vector3[nz, nu];
            Vector3[,] eaveOutL = new Vector3[nz, 1];
            Vector3[,] eaveOutR = new Vector3[nz, 1];
            Vector3[,] underPts = new Vector3[nz, nu];

            for (int iz = 0; iz < nz; iz++)
            {
                float z = zPos[iz];
                float hw = halfW[iz];
                float domeHw = hw - 0.042f;
                float rimHw = hw - 0.028f;
                float bY = baseY[iz];
                float eY = eaveY[iz];
                float pY = peakY[iz];
                float rBoost = ridge[iz];
                float midEaveY = (eY + bY) * 0.52f;

                eaveOutL[iz, 0] = new Vector3(-hw, midEaveY, z);
                eaveOutR[iz, 0] = new Vector3(hw, midEaveY, z);

                for (int iu = 0; iu < nu; iu++)
                {
                    float uNorm = iu / (float)(nu - 1); // 0..1
                    float t = uNorm * 2f - 1f;          // -1..+1
                    float absT = Mathf.Abs(t);

                    float cosTerm = Mathf.Max(0f, Mathf.Cos(t * Mathf.PI * 0.5f));
                    float arch = Mathf.Pow(cosTerm, 0.72f);
                    float crest = (1f - absT) * (1f - absT) * rBoost;
                    float y = eY + (pY - eY - rBoost) * arch + crest;
                    domePts[iz, iu] = new Vector3(t * domeHw, y, z);

                    // Gently recessed belly arch underneath (especially under front brow cowl)
                    float uBelly = bY + bellyArch[iz] * (1f - t * t);
                    underPts[iz, iu] = new Vector3(t * rimHw, uBelly, z);
                }
            }

            // 1. Smooth curved upper carapace dome (shared vertices for continuous normals)
            int[,] domeIdx = new int[nz, nu];
            for (int iz = 0; iz < nz; iz++)
            {
                float v = (zPos[iz] + 0.575f) / 1.15f;
                for (int iu = 0; iu < nu; iu++)
                {
                    float u = iu / (float)(nu - 1);
                    domeIdx[iz, iu] = mb.AddVertex(domePts[iz, iu], new Vector2(u, v));
                }
            }

            for (int iz = 0; iz < nz - 1; iz++)
            {
                for (int iu = 0; iu < nu - 1; iu++)
                {
                    int a = domeIdx[iz, iu];
                    int b = domeIdx[iz + 1, iu];
                    int c = domeIdx[iz + 1, iu + 1];
                    int d = domeIdx[iz, iu + 1];
                    // Outward is +Y: (b-a) is +Z, (d-a) is +X => Cross(+Z, +X) = +Y
                    mb.AddQuad(a, b, c, d);
                }
            }

            // 2. Crisp beveled side eaves (hard-edged facets for sharp armor rim highlights)
            for (int iz = 0; iz < nz - 1; iz++)
            {
                float v0 = (zPos[iz] + 0.575f) / 1.15f;
                float v1 = (zPos[iz + 1] + 0.575f) / 1.15f;

                // Left upper eave bevel (-X, +Y)
                mb.AddFlatQuad(
                    domePts[iz, 0], eaveOutL[iz, 0], eaveOutL[iz + 1, 0], domePts[iz + 1, 0],
                    new Vector2(0.08f, v0), new Vector2(0.0f, v0), new Vector2(0.0f, v1), new Vector2(0.08f, v1),
                    new Vector3(-1f, 0.35f, 0f));

                // Left lower eave tuck (-X, -Y)
                mb.AddFlatQuad(
                    eaveOutL[iz, 0], underPts[iz, 0], underPts[iz + 1, 0], eaveOutL[iz + 1, 0],
                    new Vector2(0.0f, v0), new Vector2(0.08f, v0), new Vector2(0.08f, v1), new Vector2(0.0f, v1),
                    new Vector3(-1f, -0.45f, 0f));

                // Right upper eave bevel (+X, +Y)
                mb.AddFlatQuad(
                    domePts[iz, nu - 1], domePts[iz + 1, nu - 1], eaveOutR[iz + 1, 0], eaveOutR[iz, 0],
                    new Vector2(0.92f, v0), new Vector2(0.92f, v1), new Vector2(1.0f, v1), new Vector2(1.0f, v0),
                    new Vector3(1f, 0.35f, 0f));

                // Right lower eave tuck (+X, -Y)
                mb.AddFlatQuad(
                    eaveOutR[iz, 0], eaveOutR[iz + 1, 0], underPts[iz + 1, nu - 1], underPts[iz, nu - 1],
                    new Vector2(1.0f, v0), new Vector2(1.0f, v1), new Vector2(0.92f, v1), new Vector2(0.92f, v0),
                    new Vector3(1f, -0.45f, 0f));
            }

            // 3. Underside belly plate (smoothly follows lower rim, outward -Y)
            int[,] underIdx = new int[nz, nu];
            for (int iz = 0; iz < nz; iz++)
            {
                float v = (zPos[iz] + 0.575f) / 1.15f;
                for (int iu = 0; iu < nu; iu++)
                {
                    float u = iu / (float)(nu - 1);
                    underIdx[iz, iu] = mb.AddVertex(underPts[iz, iu], new Vector2(u, v));
                }
            }

            for (int iz = 0; iz < nz - 1; iz++)
            {
                for (int iu = 0; iu < nu - 1; iu++)
                {
                    int a = underIdx[iz, iu];
                    int b = underIdx[iz, iu + 1];
                    int c = underIdx[iz + 1, iu + 1];
                    int d = underIdx[iz + 1, iu];
                    // Outward is -Y: (b-a) is +X, (d-a) is +Z => Cross(+X, +Z) = -Y
                    mb.AddQuad(a, b, c, d);
                }
            }

            // 4. Rear reactor cowling end-cap (z = -0.575, outward -Z) & Front brow arch cap (z = +0.575, outward +Z)
            AddCarapaceEndCap(mb, domePts, underPts, eaveOutL[0, 0], eaveOutR[0, 0], 0, nu, Vector3.back);
            AddCarapaceEndCap(mb, domePts, underPts, eaveOutL[nz - 1, 0], eaveOutR[nz - 1, 0], nz - 1, nu, Vector3.forward);

            Mesh mesh = mb.Build("Procedural_DomedCarapace");
            Cache[key] = mesh;
            return mesh;
        }

        private static void AddCarapaceEndCap(
            MeshBuilder mb,
            Vector3[,] domePts,
            Vector3[,] underPts,
            Vector3 eaveL,
            Vector3 eaveR,
            int iz,
            int nu,
            Vector3 outward)
        {
            for (int iu = 0; iu < nu - 1; iu++)
            {
                Vector3 d0 = domePts[iz, iu];
                Vector3 d1 = domePts[iz, iu + 1];
                Vector3 u0 = underPts[iz, iu];
                Vector3 u1 = underPts[iz, iu + 1];
                mb.AddFlatQuadAutoUV(u0, d0, d1, u1, outward, 1.0f);
            }

            // Close left and right eave triangular pockets
            mb.AddFlatTriangleAutoUV(domePts[iz, 0], underPts[iz, 0], eaveL, outward, 1.0f);
            mb.AddFlatTriangleAutoUV(domePts[iz, nu - 1], eaveR, underPts[iz, nu - 1], outward, 1.0f);
        }

        /// <summary>
        /// Curved flared Knight shoulder pauldron (~1.0 span) arching over +Y and draping down +X
        /// with a flared outer lower skirt lip and raised beveled front/back trim bands.
        /// Mirrors cleanly to the opposite shoulder via negative X scale or 180-degree Y rotation.
        /// </summary>
        public static Mesh GetCurvedPauldronMesh()
        {
            const string key = "CurvedPauldron";
            if (Cache.TryGetValue(key, out Mesh cached) && cached != null)
                return cached;

            MeshBuilder mb = new MeshBuilder();

            const int nu = 10; // arch steps from top-inner collar (u=0) to flared bottom-outer rim (u=1)
            // v stops along Z (-1..+1): raised rear trim, smooth dome center, raised front trim
            float[] vStops = { -1.00f, -0.84f, -0.76f, -0.40f, 0.00f, 0.40f, 0.76f, 0.84f, 1.00f };
            float[] trimBoost = { 0.028f, 0.028f, 0.000f, 0.000f, 0.000f, 0.000f, 0.000f, 0.028f, 0.028f };
            int nv = vStops.Length;

            // Cubic Bezier backbone in XY: arches over +Y and drapes down +X
            Vector2 p0 = new Vector2(-0.36f, 0.40f);
            Vector2 p1 = new Vector2(0.16f, 0.68f);
            Vector2 p2 = new Vector2(0.46f, 0.18f);
            Vector2 p3 = new Vector2(0.50f, -0.48f);

            const float shellThickness = 0.082f;

            Vector3[,] outerPts = new Vector3[nu, nv];
            Vector3[,] innerPts = new Vector3[nu, nv];

            for (int iu = 0; iu < nu; iu++)
            {
                float u = iu / (float)(nu - 1);
                Vector2 baseXY = EvalCubicBezier(p0, p1, p2, p3, u);
                Vector2 tangXY = EvalCubicBezierTangent(p0, p1, p2, p3, u);

                // Iconic sweeping outward flare on the lower skirt lip (u > 0.72)
                float flareT = Mathf.Clamp01((u - 0.72f) / 0.28f);
                float flareKick = flareT * flareT * 0.065f;
                baseXY.x += flareKick;
                baseXY.y -= flareT * 0.015f;

                // Outward normal in XY: (-dy, dx) points toward (+Y) at crown and (+X) along drape
                Vector2 nXY = new Vector2(-tangXY.y, tangXY.x).normalized;

                // Pauldron widens gently in Z from upper collar to flared lower lip
                float halfZ = Mathf.Lerp(0.39f, 0.50f, u);

                for (int iv = 0; iv < nv; iv++)
                {
                    float v = vStops[iv];
                    // Double-curved spherical dome crowning along Z
                    float domeBulge = 0.068f * (1f - v * v);
                    float outerOffset = domeBulge + trimBoost[iv];
                    float innerOffset = domeBulge - shellThickness;

                    float zOuter = v * halfZ;
                    float zInner = v * (halfZ - 0.012f);

                    outerPts[iu, iv] = new Vector3(
                        baseXY.x + nXY.x * outerOffset,
                        baseXY.y + nXY.y * outerOffset,
                        zOuter);

                    innerPts[iu, iv] = new Vector3(
                        baseXY.x + nXY.x * innerOffset,
                        baseXY.y + nXY.y * innerOffset,
                        zInner);
                }
            }

            // 1. Outer surface split into 5 longitudinal bands so raised trim bevels have crisp hard edges
            //    while the central dome (iv 2..6) and trim tops stay silky-smooth along the arch!
            AddPauldronBand(mb, outerPts, 0, 1, nu, vStops, false); // Rear trim top
            AddPauldronBand(mb, outerPts, 1, 2, nu, vStops, false); // Rear trim bevel step
            AddPauldronBand(mb, outerPts, 2, 6, nu, vStops, false); // Main smooth domed armor plate
            AddPauldronBand(mb, outerPts, 6, 7, nu, vStops, false); // Front trim bevel step
            AddPauldronBand(mb, outerPts, 7, 8, nu, vStops, false); // Front trim top

            // 2. Inner concave armor lining (smooth across entire underside, opposite winding)
            AddPauldronBand(mb, innerPts, 0, nv - 1, nu, vStops, true);

            // 3. Closed crisp perimeter edges (rear, front, top collar, bottom flared rim)
            for (int iu = 0; iu < nu - 1; iu++)
            {
                float u0 = iu / (float)(nu - 1);
                float u1 = (iu + 1) / (float)(nu - 1);

                // Rear edge (iv = 0, outward ~ -Z)
                mb.AddFlatQuad(
                    outerPts[iu, 0], outerPts[iu + 1, 0], innerPts[iu + 1, 0], innerPts[iu, 0],
                    new Vector2(u0, 0f), new Vector2(u1, 0f), new Vector2(u1, 0.12f), new Vector2(u0, 0.12f),
                    Vector3.back);

                // Front edge (iv = nv - 1, outward ~ +Z)
                mb.AddFlatQuad(
                    outerPts[iu, nv - 1], innerPts[iu, nv - 1], innerPts[iu + 1, nv - 1], outerPts[iu + 1, nv - 1],
                    new Vector2(u0, 0f), new Vector2(u0, 0.12f), new Vector2(u1, 0.12f), new Vector2(u1, 0f),
                    Vector3.forward);
            }

            for (int iv = 0; iv < nv - 1; iv++)
            {
                float v0 = (vStops[iv] + 1f) * 0.5f;
                float v1 = (vStops[iv + 1] + 1f) * 0.5f;

                // Top-inner collar rim (iu = 0, outward ~ -X, -Y)
                Vector3 topDir = (outerPts[0, iv] - outerPts[1, iv]).normalized;
                mb.AddFlatQuad(
                    outerPts[0, iv], innerPts[0, iv], innerPts[0, iv + 1], outerPts[0, iv + 1],
                    new Vector2(v0, 0f), new Vector2(v0, 0.12f), new Vector2(v1, 0.12f), new Vector2(v1, 0f),
                    topDir);

                // Bottom-outer flared lip rim (iu = nu - 1, outward ~ +X, -Y)
                Vector3 botDir = (outerPts[nu - 1, iv] - outerPts[nu - 2, iv]).normalized;
                mb.AddFlatQuad(
                    outerPts[nu - 1, iv], outerPts[nu - 1, iv + 1], innerPts[nu - 1, iv + 1], innerPts[nu - 1, iv],
                    new Vector2(v0, 0f), new Vector2(v1, 0f), new Vector2(v1, 0.12f), new Vector2(v0, 0.12f),
                    botDir);
            }

            Mesh mesh = mb.Build("Procedural_CurvedPauldron");
            Cache[key] = mesh;
            return mesh;
        }

        private static void AddPauldronBand(
            MeshBuilder mb,
            Vector3[,] pts,
            int ivStart,
            int ivEnd,
            int nu,
            float[] vStops,
            bool invertWinding)
        {
            int cols = ivEnd - ivStart + 1;
            int[,] idx = new int[nu, cols];

            for (int iu = 0; iu < nu; iu++)
            {
                float u = iu / (float)(nu - 1);
                for (int c = 0; c < cols; c++)
                {
                    int iv = ivStart + c;
                    float v = (vStops[iv] + 1f) * 0.5f;
                    idx[iu, c] = mb.AddVertex(pts[iu, iv], new Vector2(v, u));
                }
            }

            for (int iu = 0; iu < nu - 1; iu++)
            {
                for (int c = 0; c < cols - 1; c++)
                {
                    int a = idx[iu, c];
                    int b = idx[iu + 1, c];
                    int cc = idx[iu + 1, c + 1];
                    int d = idx[iu, c + 1];

                    // On outer surface: (b-a) moves along +u (+X/-Y), (d-a) moves along +v (+Z).
                    // Cross((d-a), (b-a)) = Cross(+Z, +X/-Y) = (+Y/+X) outward!
                    if (!invertWinding)
                        mb.AddQuad(a, d, cc, b);
                    else
                        mb.AddQuad(a, b, cc, d);
                }
            }
        }

        /// <summary>
        /// Angled chivalric/titan armored faceplate mask facing +Z: sloped V-shaped armored
        /// jaw/cheeks, prominent overhanging brow ridge, deeply recessed visor strip, and
        /// tapered sagittal crown crest.
        /// </summary>
        public static Mesh GetArmoredHelmMesh()
        {
            const string key = "ArmoredHelm";
            if (Cache.TryGetValue(key, out Mesh cached) && cached != null)
                return cached;

            MeshBuilder mb = new MeshBuilder();

            // 8 horizontal cross-section rings from chin (-0.48) to crown (+0.45)
            // Each ring has 10 vertices clockwise around Y when viewed from +Y:
            // 0: front prow (x=0, +Z), 1: R front-cheek, 2: R side-cheek, 3: R rear-temple,
            // 4: R rear-skull, 5: rear center (x=0, -Z), 6..9 mirrored on -X.
            Vector3[][] rings =
            {
                // 0: Chin tip
                MakeSymmetricHelmRing(-0.48f, 0.36f, 0.22f, 0.16f, 0.28f, -0.08f, 0.24f, -0.30f, 0.15f, -0.40f, -0.43f),
                // 1: Lower jaw / armored respirator prow
                MakeSymmetricHelmRing(-0.30f, 0.47f, 0.31f, 0.24f, 0.37f, -0.06f, 0.33f, -0.34f, 0.22f, -0.44f, -0.46f),
                // 2: Upper cheek / lower visor sill
                MakeSymmetricHelmRing(-0.04f, 0.46f, 0.39f, 0.22f, 0.43f, -0.06f, 0.38f, -0.35f, 0.25f, -0.46f, -0.48f),
                // 3: Recessed visor strip bottom
                MakeSymmetricHelmRing(0.01f, 0.34f, 0.31f, 0.14f, 0.41f, -0.06f, 0.38f, -0.35f, 0.25f, -0.46f, -0.48f),
                // 4: Recessed visor strip top
                MakeSymmetricHelmRing(0.11f, 0.34f, 0.31f, 0.14f, 0.41f, -0.06f, 0.38f, -0.35f, 0.25f, -0.46f, -0.48f),
                // 5: Prominent overhanging brow ridge underside (sloped chivalric brow!)
                MakeSymmetricHelmRing(0.16f, 0.52f, 0.42f, 0.26f, 0.45f, -0.05f, 0.39f, -0.35f, 0.26f, -0.46f, -0.48f, -0.03f, 0.02f),
                // 6: Brow ridge upper bevel
                MakeSymmetricHelmRing(0.24f, 0.48f, 0.40f, 0.23f, 0.43f, -0.06f, 0.37f, -0.35f, 0.25f, -0.45f, -0.47f, -0.01f, 0.01f),
                // 7: Vaulted helm dome upper tier
                MakeSymmetricHelmRing(0.39f, 0.31f, 0.28f, 0.12f, 0.33f, -0.10f, 0.28f, -0.32f, 0.19f, -0.40f, -0.42f),
                // 8: Crown cap ring
                MakeSymmetricHelmRing(0.45f, 0.16f, 0.15f, 0.05f, 0.18f, -0.12f, 0.15f, -0.26f, 0.10f, -0.32f, -0.34f)
            };

            int ringCount = rings.Length;
            int segCount = rings[0].Length;

            // Connect consecutive rings with crisp hard-edged armor facets
            for (int r = 0; r < ringCount - 1; r++)
            {
                Vector3[] bot = rings[r];
                Vector3[] top = rings[r + 1];

                for (int s = 0; s < segCount; s++)
                {
                    int next = (s + 1) % segCount;
                    Vector3 mid = (bot[s] + bot[next] + top[s] + top[next]) * 0.25f;
                    Vector3 hint = new Vector3(mid.x, 0f, mid.z);
                    if (hint.sqrMagnitude < 0.0001f) hint = Vector3.forward;

                    // Special outward hints for the horizontal brow overhang underside and visor sill
                    if (r == 2 && (s == 0 || s == 9)) hint = Vector3.up;
                    else if (r == 4 && (s == 0 || s == 9)) hint = Vector3.down;

                    mb.AddFlatQuadAutoUV(bot[s], top[s], top[next], bot[next], hint, 1.0f);
                }
            }

            // Bottom chin cap (outward -Y)
            Vector3 chinCenter = new Vector3(0f, -0.49f, -0.05f);
            for (int s = 0; s < segCount; s++)
            {
                int next = (s + 1) % segCount;
                mb.AddFlatTriangleAutoUV(chinCenter, rings[0][s], rings[0][next], Vector3.down, 1.0f);
            }

            // Top crown cap (outward +Y)
            Vector3 crownCenter = new Vector3(0f, 0.46f, -0.09f);
            for (int s = 0; s < segCount; s++)
            {
                int next = (s + 1) % segCount;
                mb.AddFlatTriangleAutoUV(crownCenter, rings[ringCount - 1][next], rings[ringCount - 1][s], Vector3.up, 1.0f);
            }

            // Tapered Gothic sagittal crown crest running along top center (z = -0.34..+0.34)
            AddHelmCrest(mb);

            Mesh mesh = mb.Build("Procedural_ArmoredHelm");
            Cache[key] = mesh;
            return mesh;
        }

        private static Vector3[] MakeSymmetricHelmRing(
            float y,
            float frontZ,
            float cheekX, float cheekZ,
            float sideX, float sideZ,
            float templeX, float templeZ,
            float rearX, float rearZ,
            float backZ,
            float prowYOffset = 0f,
            float cheekYOffset = 0f)
        {
            return new Vector3[]
            {
                new Vector3(0f,       y + prowYOffset,  frontZ),
                new Vector3(cheekX,   y + cheekYOffset, cheekZ),
                new Vector3(sideX,    y,                sideZ),
                new Vector3(templeX,  y,                templeZ),
                new Vector3(rearX,    y,                rearZ),
                new Vector3(0f,       y,                backZ),
                new Vector3(-rearX,   y,                rearZ),
                new Vector3(-templeX, y,                templeZ),
                new Vector3(-sideX,   y,                sideZ),
                new Vector3(-cheekX,  y + cheekYOffset, cheekZ)
            };
        }

        private static void AddHelmCrest(MeshBuilder mb)
        {
            // 4 longitudinal stations along the crown crest fin
            float[] z = { -0.32f, -0.14f, 0.14f, 0.34f };
            float[] yBot = { 0.40f, 0.43f, 0.43f, 0.33f };
            float[] yTop = { 0.48f, 0.53f, 0.52f, 0.40f };
            float[] wBot = { 0.045f, 0.052f, 0.050f, 0.036f };
            float[] wTop = { 0.016f, 0.018f, 0.018f, 0.012f };

            int n = z.Length;
            for (int i = 0; i < n - 1; i++)
            {
                Vector3 bl0 = new Vector3(-wBot[i], yBot[i], z[i]);
                Vector3 br0 = new Vector3(wBot[i], yBot[i], z[i]);
                Vector3 tl0 = new Vector3(-wTop[i], yTop[i], z[i]);
                Vector3 tr0 = new Vector3(wTop[i], yTop[i], z[i]);

                Vector3 bl1 = new Vector3(-wBot[i + 1], yBot[i + 1], z[i + 1]);
                Vector3 br1 = new Vector3(wBot[i + 1], yBot[i + 1], z[i + 1]);
                Vector3 tl1 = new Vector3(-wTop[i + 1], yTop[i + 1], z[i + 1]);
                Vector3 tr1 = new Vector3(wTop[i + 1], yTop[i + 1], z[i + 1]);

                mb.AddFlatQuadAutoUV(bl0, bl1, tl1, tl0, Vector3.left, 1.5f);
                mb.AddFlatQuadAutoUV(br0, tr0, tr1, br1, Vector3.right, 1.5f);
                mb.AddFlatQuadAutoUV(tl0, tl1, tr1, tr0, Vector3.up, 1.5f);
                mb.AddFlatQuadAutoUV(bl0, br0, br1, bl1, Vector3.down, 1.5f);
            }

            // Rear crest cap (-Z)
            mb.AddFlatQuadAutoUV(
                new Vector3(-wBot[0], yBot[0], z[0]),
                new Vector3(-wTop[0], yTop[0], z[0]),
                new Vector3(wTop[0], yTop[0], z[0]),
                new Vector3(wBot[0], yBot[0], z[0]),
                Vector3.back, 1.5f);

            // Front crest cap (+Z)
            int last = n - 1;
            mb.AddFlatQuadAutoUV(
                new Vector3(-wBot[last], yBot[last], z[last]),
                new Vector3(wBot[last], yBot[last], z[last]),
                new Vector3(wTop[last], yTop[last], z[last]),
                new Vector3(-wTop[last], yTop[last], z[last]),
                Vector3.forward, 1.5f);
        }

        /// <summary>
        /// Unit 1x1x1 cube with clean 45-degree chamfered edges and corners (26-face beveled prism:
        /// 6 main faces, 12 edge bevels, 8 corner chamfers) that catches crisp specular highlights.
        /// </summary>
        public static Mesh GetChamferedBoxMesh()
        {
            const string key = "ChamferedBox";
            if (Cache.TryGetValue(key, out Mesh cached) && cached != null)
                return cached;

            MeshBuilder mb = new MeshBuilder();

            const float h = 0.5f;
            const float b = 0.085f;
            const float a = h - b; // 0.415

            // 6 Main square faces
            // +Z (Front)
            mb.AddFlatQuadAutoUV(
                new Vector3(-a, -a, h), new Vector3(a, -a, h), new Vector3(a, a, h), new Vector3(-a, a, h),
                Vector3.forward, 1.0f);
            // -Z (Back)
            mb.AddFlatQuadAutoUV(
                new Vector3(a, -a, -h), new Vector3(-a, -a, -h), new Vector3(-a, a, -h), new Vector3(a, a, -h),
                Vector3.back, 1.0f);
            // +X (Right)
            mb.AddFlatQuadAutoUV(
                new Vector3(h, -a, -a), new Vector3(h, a, -a), new Vector3(h, a, a), new Vector3(h, -a, a),
                Vector3.right, 1.0f);
            // -X (Left)
            mb.AddFlatQuadAutoUV(
                new Vector3(-h, -a, a), new Vector3(-h, a, a), new Vector3(-h, a, -a), new Vector3(-h, -a, -a),
                Vector3.left, 1.0f);
            // +Y (Top)
            mb.AddFlatQuadAutoUV(
                new Vector3(-a, h, -a), new Vector3(-a, h, a), new Vector3(a, h, a), new Vector3(a, h, -a),
                Vector3.up, 1.0f);
            // -Y (Bottom)
            mb.AddFlatQuadAutoUV(
                new Vector3(-a, -h, a), new Vector3(-a, -h, -a), new Vector3(a, -h, -a), new Vector3(a, -h, a),
                Vector3.down, 1.0f);

            // 12 Edge bevels (4 along X, 4 along Y, 4 along Z)
            int[] signs = { -1, 1 };

            // 4 edges parallel to X (varying sy, sz)
            for (int iy = 0; iy < 2; iy++)
            {
                float sy = signs[iy];
                for (int iz = 0; iz < 2; iz++)
                {
                    float sz = signs[iz];
                    Vector3 hint = new Vector3(0f, sy, sz).normalized;
                    mb.AddFlatQuadAutoUV(
                        new Vector3(-a, sy * h, sz * a),
                        new Vector3(a, sy * h, sz * a),
                        new Vector3(a, sy * a, sz * h),
                        new Vector3(-a, sy * a, sz * h),
                        hint, 1.0f);
                }
            }

            // 4 edges parallel to Y (varying sx, sz)
            for (int ix = 0; ix < 2; ix++)
            {
                float sx = signs[ix];
                for (int iz = 0; iz < 2; iz++)
                {
                    float sz = signs[iz];
                    Vector3 hint = new Vector3(sx, 0f, sz).normalized;
                    mb.AddFlatQuadAutoUV(
                        new Vector3(sx * h, -a, sz * a),
                        new Vector3(sx * h, a, sz * a),
                        new Vector3(sx * a, a, sz * h),
                        new Vector3(sx * a, -a, sz * h),
                        hint, 1.0f);
                }
            }

            // 4 edges parallel to Z (varying sx, sy)
            for (int ix = 0; ix < 2; ix++)
            {
                float sx = signs[ix];
                for (int iy = 0; iy < 2; iy++)
                {
                    float sy = signs[iy];
                    Vector3 hint = new Vector3(sx, sy, 0f).normalized;
                    mb.AddFlatQuadAutoUV(
                        new Vector3(sx * h, sy * a, -a),
                        new Vector3(sx * h, sy * a, a),
                        new Vector3(sx * a, sy * h, a),
                        new Vector3(sx * a, sy * h, -a),
                        hint, 1.0f);
                }
            }

            // 8 Triangular corner chamfers
            for (int ix = 0; ix < 2; ix++)
            {
                float sx = signs[ix];
                for (int iy = 0; iy < 2; iy++)
                {
                    float sy = signs[iy];
                    for (int iz = 0; iz < 2; iz++)
                    {
                        float sz = signs[iz];
                        Vector3 hint = new Vector3(sx, sy, sz).normalized;
                        Vector3 px = new Vector3(sx * h, sy * a, sz * a);
                        Vector3 py = new Vector3(sx * a, sy * h, sz * a);
                        Vector3 pz = new Vector3(sx * a, sy * a, sz * h);
                        mb.AddFlatTriangleAutoUV(px, py, pz, hint, 1.0f);
                    }
                }
            }

            Mesh mesh = mb.Build("Procedural_ChamferedBox");
            Cache[key] = mesh;
            return mesh;
        }

        /// <summary>
        /// 16-sided smooth hydraulic cylinder along Y (y = -0.5 to +0.5, max radius 0.5)
        /// with slightly flared machined collar rings and crisp bevels at top and bottom.
        /// </summary>
        public static Mesh GetHydraulicCylinderMesh()
        {
            const string key = "HydraulicCylinder";
            if (Cache.TryGetValue(key, out Mesh cached) && cached != null)
                return cached;

            MeshBuilder mb = new MeshBuilder();

            const int segs = 16;

            // Machined profile bands: (y0, r0, y1, r1, v0, v1)
            // Separate rings per band produce crisp specular ridges at collar transitions
            // while radial vertices are shared around the 16-sided circumference for smooth lighting.
            float[,] bands =
            {
                { -0.500f, 0.470f, -0.480f, 0.500f, 0.00f, 0.03f }, // Bottom chamfer
                { -0.480f, 0.500f, -0.385f, 0.500f, 0.03f, 0.14f }, // Bottom flared collar
                { -0.385f, 0.500f, -0.360f, 0.435f, 0.14f, 0.19f }, // Bottom collar step-in
                { -0.360f, 0.435f,  0.360f, 0.435f, 0.19f, 0.81f }, // Main smooth hydraulic barrel
                {  0.360f, 0.435f,  0.385f, 0.500f, 0.81f, 0.86f }, // Top collar step-out
                {  0.385f, 0.500f,  0.480f, 0.500f, 0.86f, 0.97f }, // Top flared collar
                {  0.480f, 0.500f,  0.500f, 0.470f, 0.97f, 1.00f }  // Top chamfer
            };

            int bandCount = bands.GetLength(0);
            for (int b = 0; b < bandCount; b++)
            {
                float y0 = bands[b, 0];
                float r0 = bands[b, 1];
                float y1 = bands[b, 2];
                float r1 = bands[b, 3];
                float v0 = bands[b, 4];
                float v1 = bands[b, 5];

                int[] ringBot = new int[segs + 1];
                int[] ringTop = new int[segs + 1];

                for (int i = 0; i <= segs; i++)
                {
                    float u = i / (float)segs;
                    float ang = u * Mathf.PI * 2f;
                    float cosA = Mathf.Cos(ang);
                    float sinA = Mathf.Sin(ang);

                    ringBot[i] = mb.AddVertex(new Vector3(cosA * r0, y0, sinA * r0), new Vector2(u, v0));
                    ringTop[i] = mb.AddVertex(new Vector3(cosA * r1, y1, sinA * r1), new Vector2(u, v1));
                }

                for (int i = 0; i < segs; i++)
                {
                    // As ang increases (from +X toward +Z), tangent is (-sin, 0, +cos).
                    // Up is (0, +1, 0). Cross(Up, Tang) = (+cos, 0, +sin) outward!
                    mb.AddQuad(ringBot[i], ringTop[i], ringTop[i + 1], ringBot[i + 1]);
                }
            }

            // Bottom flat cap (y = -0.5, outward -Y)
            int botCenter = mb.AddVertex(new Vector3(0f, -0.500f, 0f), new Vector2(0.5f, 0.5f));
            int[] botRim = new int[segs];
            for (int i = 0; i < segs; i++)
            {
                float ang = (i / (float)segs) * Mathf.PI * 2f;
                float c = Mathf.Cos(ang);
                float s = Mathf.Sin(ang);
                botRim[i] = mb.AddVertex(new Vector3(c * 0.470f, -0.500f, s * 0.470f), new Vector2(0.5f + c * 0.48f, 0.5f + s * 0.48f));
            }
            for (int i = 0; i < segs; i++)
            {
                int next = (i + 1) % segs;
                // From center: r_i = (c,0,s), r_next = next -> Cross(r_i, r_next) = (0, -sin(dAng), 0) = -Y!
                mb.AddTriangle(botCenter, botRim[i], botRim[next]);
            }

            // Top flat cap (y = +0.5, outward +Y)
            int topCenter = mb.AddVertex(new Vector3(0f, 0.500f, 0f), new Vector2(0.5f, 0.5f));
            int[] topRim = new int[segs];
            for (int i = 0; i < segs; i++)
            {
                float ang = (i / (float)segs) * Mathf.PI * 2f;
                float c = Mathf.Cos(ang);
                float s = Mathf.Sin(ang);
                topRim[i] = mb.AddVertex(new Vector3(c * 0.470f, 0.500f, s * 0.470f), new Vector2(0.5f + c * 0.48f, 0.5f + s * 0.48f));
            }
            for (int i = 0; i < segs; i++)
            {
                int next = (i + 1) % segs;
                // Cross(r_next, r_i) = (0, +sin(dAng), 0) = +Y!
                mb.AddTriangle(topCenter, topRim[next], topRim[i]);
            }

            Mesh mesh = mb.Build("Procedural_HydraulicCylinder");
            Cache[key] = mesh;
            return mesh;
        }

        /// <summary>
        /// Heavy armored mechanical chainsword blade extending along +Z (z = 0 to 1.0):
        /// armored upper spine housing (y = 0 to +0.16), tapered cleaver tip, and 9 crisp
        /// forward-raked serrated saw teeth protruding along -Y (y = -0.09 to 0).
        /// </summary>
        public static Mesh GetChainswordBladeMesh()
        {
            const string key = "ChainswordBlade";
            if (Cache.TryGetValue(key, out Mesh cached) && cached != null)
                return cached;

            MeshBuilder mb = new MeshBuilder();

            // 1. Armored upper spine housing (lofted 6-point chamfered cross-section along Z)
            float[] zStations = { 0.00f, 0.14f, 0.17f, 0.84f, 0.96f, 1.00f };
            float[] wBot = { 0.068f, 0.068f, 0.052f, 0.050f, 0.032f, 0.016f };
            float[] wMid = { 0.072f, 0.072f, 0.056f, 0.054f, 0.034f, 0.018f };
            float[] wTop = { 0.042f, 0.042f, 0.028f, 0.026f, 0.016f, 0.008f };
            float[] yMid = { 0.115f, 0.115f, 0.112f, 0.108f, 0.048f, 0.020f };
            float[] yTop = { 0.162f, 0.162f, 0.160f, 0.155f, 0.074f, 0.030f };

            int nz = zStations.Length;
            Vector3[][] sections = new Vector3[nz][];

            for (int i = 0; i < nz; i++)
            {
                float z = zStations[i];
                sections[i] = new Vector3[]
                {
                    new Vector3(-wBot[i], 0.00f,   z), // 0: bottom-left
                    new Vector3(-wMid[i], yMid[i], z), // 1: mid-left
                    new Vector3(-wTop[i], yTop[i], z), // 2: top-left
                    new Vector3( wTop[i], yTop[i], z), // 3: top-right
                    new Vector3( wMid[i], yMid[i], z), // 4: mid-right
                    new Vector3( wBot[i], 0.00f,   z)  // 5: bottom-right
                };
            }

            Vector3[] sideHints =
            {
                Vector3.left,
                new Vector3(-1f, 1f, 0f).normalized,
                Vector3.up,
                new Vector3(1f, 1f, 0f).normalized,
                Vector3.right,
                Vector3.down
            };

            for (int i = 0; i < nz - 1; i++)
            {
                Vector3[] s0 = sections[i];
                Vector3[] s1 = sections[i + 1];
                for (int e = 0; e < 6; e++)
                {
                    int next = (e + 1) % 6;
                    mb.AddFlatQuadAutoUV(s0[e], s0[next], s1[next], s1[e], sideHints[e], 1.5f);
                }
            }

            // Rear housing cap (z = 0, outward -Z) & Front nose cap (z = 1.0, outward +Z)
            AddHexCap(mb, sections[0], Vector3.back);
            AddHexCap(mb, sections[nz - 1], Vector3.forward);

            // 2. 9 crisp triangular forward-raked serrated saw teeth protruding along -Y (y = -0.09 to 0)
            const int toothCount = 9;
            const float zStart = 0.075f;
            const float zEnd = 0.915f;
            float pitch = (zEnd - zStart) / toothCount;
            float baseLen = pitch * 0.78f;

            for (int t = 0; t < toothCount; t++)
            {
                float z0 = zStart + t * pitch;
                float z1 = z0 + baseLen;
                float zTip = z1 + pitch * 0.14f; // aggressive forward-raked chain tooth

                const float rootHalfX = 0.022f;
                const float tipHalfX = 0.006f;
                const float toothTipY = -0.090f;

                // Closed 6-vertex 3D serrated tooth wedge
                Vector3 bl0 = new Vector3(-rootHalfX, 0f, z0);
                Vector3 br0 = new Vector3(rootHalfX, 0f, z0);
                Vector3 bl1 = new Vector3(-rootHalfX, 0f, z1);
                Vector3 br1 = new Vector3(rootHalfX, 0f, z1);
                Vector3 tl = new Vector3(-tipHalfX, toothTipY, zTip);
                Vector3 tr = new Vector3(tipHalfX, toothTipY, zTip);

                // Left & right triangular tooth flanks
                mb.AddFlatTriangleAutoUV(bl0, bl1, tl, Vector3.left, 4.0f);
                mb.AddFlatTriangleAutoUV(br0, tr, br1, Vector3.right, 4.0f);

                // Leading cutting edge (+Z, -Y)
                mb.AddFlatQuadAutoUV(bl1, br1, tr, tl, new Vector3(0f, -0.35f, 1f).normalized, 4.0f);

                // Trailing sloped rake edge (-Z, -Y)
                mb.AddFlatQuadAutoUV(bl0, tl, tr, br0, new Vector3(0f, -0.7f, -0.7f).normalized, 4.0f);

                // Top root closure (embedded cleanly at y = 0, outward +Y)
                mb.AddFlatQuadAutoUV(bl0, br0, br1, bl1, Vector3.up, 4.0f);
            }

            Mesh mesh = mb.Build("Procedural_ChainswordBlade");
            Cache[key] = mesh;
            return mesh;
        }

        private static void AddHexCap(MeshBuilder mb, Vector3[] hex, Vector3 outward)
        {
            // hex order: 0(BL), 1(ML), 2(TL), 3(TR), 4(MR), 5(BR)
            mb.AddFlatQuadAutoUV(hex[0], hex[1], hex[4], hex[5], outward, 1.5f);
            mb.AddFlatQuadAutoUV(hex[1], hex[2], hex[3], hex[4], outward, 1.5f);
        }

        /// <summary>
        /// Curved cylindrical-arc protective armor gun-mantlet facing +Z
        /// (width ~1.0, height ~1.0, thickness ~0.12) with beveled top and bottom armor edges.
        /// </summary>
        public static Mesh GetGunShieldMesh()
        {
            const string key = "GunShield";
            if (Cache.TryGetValue(key, out Mesh cached) && cached != null)
                return cached;

            MeshBuilder mb = new MeshBuilder();

            const int arcSegs = 10;
            const float halfArcRad = 48.0f * Mathf.Deg2Rad;
            const float rOuterMain = 0.672f; // 2 * 0.672 * sin(48 deg) = 0.999 (~1.0 width)
            const float thickness = 0.120f;
            const float rInnerMain = rOuterMain - thickness;
            const float zOffset = -0.520f;   // centers curved plate near z = 0

            // Y profile rows: bottom lip -> bottom bevel -> top bevel -> top lip
            float[] yRows = { -0.500f, -0.435f, 0.435f, 0.500f };
            float[] rOutRows = { rOuterMain - 0.040f, rOuterMain, rOuterMain, rOuterMain - 0.040f };
            float[] rInRows = { rInnerMain + 0.020f, rInnerMain, rInnerMain, rInnerMain + 0.020f };
            int ny = yRows.Length;

            Vector3[,] outerPts = new Vector3[ny, arcSegs + 1];
            Vector3[,] innerPts = new Vector3[ny, arcSegs + 1];

            for (int iy = 0; iy < ny; iy++)
            {
                float y = yRows[iy];
                float rO = rOutRows[iy];
                float rI = rInRows[iy];

                for (int ix = 0; ix <= arcSegs; ix++)
                {
                    float u = ix / (float)arcSegs;
                    float theta = Mathf.Lerp(-halfArcRad, halfArcRad, u);
                    float s = Mathf.Sin(theta);
                    float c = Mathf.Cos(theta);

                    outerPts[iy, ix] = new Vector3(s * rO, y, c * rO + zOffset);
                    innerPts[iy, ix] = new Vector3(s * rI, y, c * rI + zOffset);
                }
            }

            // 1. Outer curved faces (3 separate horizontal bands for crisp top/bottom bevel creases,
            //    smooth curvature across the cylindrical arc)
            for (int iy = 0; iy < ny - 1; iy++)
            {
                float v0 = yRows[iy] + 0.5f;
                float v1 = yRows[iy + 1] + 0.5f;
                int[] rowBot = new int[arcSegs + 1];
                int[] rowTop = new int[arcSegs + 1];

                for (int ix = 0; ix <= arcSegs; ix++)
                {
                    float u = ix / (float)arcSegs;
                    rowBot[ix] = mb.AddVertex(outerPts[iy, ix], new Vector2(u, v0));
                    rowTop[ix] = mb.AddVertex(outerPts[iy + 1, ix], new Vector2(u, v1));
                }

                for (int ix = 0; ix < arcSegs; ix++)
                {
                    // (rowBot[ix+1] - rowBot[ix]) is +X; (rowTop[ix] - rowBot[ix]) is +Y.
                    // Cross(+X, +Y) = +Z (outward)!
                    mb.AddQuad(rowBot[ix], rowBot[ix + 1], rowTop[ix + 1], rowTop[ix]);
                }
            }

            // 2. Inner concave curved faces (outward ~ -Z)
            for (int iy = 0; iy < ny - 1; iy++)
            {
                float v0 = yRows[iy] + 0.5f;
                float v1 = yRows[iy + 1] + 0.5f;
                int[] rowBot = new int[arcSegs + 1];
                int[] rowTop = new int[arcSegs + 1];

                for (int ix = 0; ix <= arcSegs; ix++)
                {
                    float u = ix / (float)arcSegs;
                    rowBot[ix] = mb.AddVertex(innerPts[iy, ix], new Vector2(u, v0));
                    rowTop[ix] = mb.AddVertex(innerPts[iy + 1, ix], new Vector2(u, v1));
                }

                for (int ix = 0; ix < arcSegs; ix++)
                {
                    // Opposite winding for inner face: Cross(+Y, +X) = -Z (outward from solid)
                    mb.AddQuad(rowBot[ix], rowTop[ix], rowTop[ix + 1], rowBot[ix + 1]);
                }
            }

            // 3. Top rim (outward +Y) & Bottom rim (outward -Y)
            for (int ix = 0; ix < arcSegs; ix++)
            {
                float u0 = ix / (float)arcSegs;
                float u1 = (ix + 1) / (float)arcSegs;

                mb.AddFlatQuad(
                    innerPts[ny - 1, ix], outerPts[ny - 1, ix], outerPts[ny - 1, ix + 1], innerPts[ny - 1, ix + 1],
                    new Vector2(u0, 0f), new Vector2(u0, 0.12f), new Vector2(u1, 0.12f), new Vector2(u1, 0f),
                    Vector3.up);

                mb.AddFlatQuad(
                    outerPts[0, ix], innerPts[0, ix], innerPts[0, ix + 1], outerPts[0, ix + 1],
                    new Vector2(u0, 0.12f), new Vector2(u0, 0f), new Vector2(u1, 0f), new Vector2(u1, 0.12f),
                    Vector3.down);
            }

            // 4. Left (-X, -Z) & Right (+X, -Z) armored end caps (tangent to arc pointing outward)
            Vector3 leftHint = new Vector3(-Mathf.Cos(halfArcRad), 0f, -Mathf.Sin(halfArcRad)).normalized;
            Vector3 rightHint = new Vector3(Mathf.Cos(halfArcRad), 0f, -Mathf.Sin(halfArcRad)).normalized;

            for (int iy = 0; iy < ny - 1; iy++)
            {
                mb.AddFlatQuadAutoUV(
                    innerPts[iy, 0], outerPts[iy, 0], outerPts[iy + 1, 0], innerPts[iy + 1, 0],
                    leftHint, 1.0f);

                mb.AddFlatQuadAutoUV(
                    outerPts[iy, arcSegs], innerPts[iy, arcSegs], innerPts[iy + 1, arcSegs], outerPts[iy + 1, arcSegs],
                    rightHint, 1.0f);
            }

            Mesh mesh = mb.Build("Procedural_GunShield");
            Cache[key] = mesh;
            return mesh;
        }

        /// <summary>
        /// Tapered heavy armored mechanical foot talon/toe extending forward along +Z
        /// (z = 0 to 1.0, y = 0 to 0.4), wide armored rear tapering to a beveled chisel prow.
        /// </summary>
        public static Mesh GetArmoredToeMesh()
        {
            const string key = "ArmoredToe";
            if (Cache.TryGetValue(key, out Mesh cached) && cached != null)
                return cached;

            MeshBuilder mb = new MeshBuilder();

            float[] zStations = { 0.00f, 0.24f, 0.76f, 0.94f, 1.00f };
            float[] wBot = { 0.50f, 0.48f, 0.33f, 0.24f, 0.21f };
            float[] wMid = { 0.50f, 0.48f, 0.32f, 0.23f, 0.20f };
            float[] wTop = { 0.36f, 0.34f, 0.20f, 0.14f, 0.12f };
            float[] yMid = { 0.26f, 0.26f, 0.15f, 0.07f, 0.03f };
            float[] yTop = { 0.40f, 0.40f, 0.23f, 0.11f, 0.05f };

            int nz = zStations.Length;
            Vector3[][] sections = new Vector3[nz][];

            for (int i = 0; i < nz; i++)
            {
                float z = zStations[i];
                sections[i] = new Vector3[]
                {
                    new Vector3(-wBot[i], 0.00f,   z), // 0: bottom-left
                    new Vector3(-wMid[i], yMid[i], z), // 1: mid-left
                    new Vector3(-wTop[i], yTop[i], z), // 2: top-left
                    new Vector3( wTop[i], yTop[i], z), // 3: top-right
                    new Vector3( wMid[i], yMid[i], z), // 4: mid-right
                    new Vector3( wBot[i], 0.00f,   z)  // 5: bottom-right
                };
            }

            Vector3[] sideHints =
            {
                Vector3.left,
                new Vector3(-1f, 1f, 0f).normalized,
                Vector3.up,
                new Vector3(1f, 1f, 0f).normalized,
                Vector3.right,
                Vector3.down
            };

            for (int i = 0; i < nz - 1; i++)
            {
                Vector3[] s0 = sections[i];
                Vector3[] s1 = sections[i + 1];
                for (int e = 0; e < 6; e++)
                {
                    int next = (e + 1) % 6;
                    mb.AddFlatQuadAutoUV(s0[e], s0[next], s1[next], s1[e], sideHints[e], 1.0f);
                }
            }

            // Rear ankle cap (z = 0, outward -Z) & Front chisel face (z = 1.0, outward +Z)
            AddHexCap(mb, sections[0], Vector3.back);
            AddHexCap(mb, sections[nz - 1], Vector3.forward);

            Mesh mesh = mb.Build("Procedural_ArmoredToe");
            Cache[key] = mesh;
            return mesh;
        }

        /// <summary>
        /// True pointed ogival gothic cathedral arch spanning x = -0.5..+0.5, y = 0..1.0
        /// (pointed keystone peak at x = 0, y = 1.0), depth z = -0.5..+0.5, with a hollow
        /// pointed arched opening underneath (inner half-span 0.34) and extruded front/back/soffit faces.
        /// </summary>
        public static Mesh GetGothicArchMesh()
        {
            const string key = "GothicArch";
            if (Cache.TryGetValue(key, out Mesh cached) && cached != null)
                return cached;

            MeshBuilder mb = new MeshBuilder();

            const int archStepsPerSide = 8;
            const float halfDepth = 0.5f;

            // Two-centered pointed ogival arch geometry:
            // Inner opening: half-span wIn = 0.34, springline yIn = 0.32, center offset cIn = 0.22 => R_in = 0.56
            // Inner apex at x = 0: y = 0.32 + sqrt(0.56^2 - 0.22^2) = 0.835
            const float wIn = 0.34f;
            const float ySpringIn = 0.32f;
            const float cIn = 0.22f;
            const float rIn = wIn + cIn; // 0.56
            float alphaApexIn = Mathf.Acos(-cIn / rIn);

            // Outer extrados: half-span wOut = 0.50, springline yOut = 0.34, exact peak at (0, 1.00)
            // hOut = 0.66 => (0.50 + cOut)^2 - cOut^2 = 0.66^2 => cOut = 0.66^2 - 0.25 = 0.1856
            const float wOut = 0.50f;
            const float ySpringOut = 0.34f;
            const float hOut = 1.00f - ySpringOut; // 0.66
            float cOut = hOut * hOut - wOut * wOut; // 0.1856
            float rOut = wOut + cOut;               // 0.6856
            float alphaApexOut = Mathf.Acos(-cOut / rOut);

            // Build 2D arch contour pairs (outer[i], inner[i]) from left pier base (i=0)
            // up to pointed keystone (i=mid) and down to right pier base (i=total-1).
            int halfPts = 1 + archStepsPerSide; // springline + 8 steps to apex (index 0 is base -> +1)
            int totalPts = 2 * halfPts + 1;     // baseL(0), springL(1), ..., apex(halfPts), ..., springR, baseR
            Vector2[] outer2D = new Vector2[totalPts];
            Vector2[] inner2D = new Vector2[totalPts];

            // Index 0: left pier foot
            outer2D[0] = new Vector2(-wOut, 0.0f);
            inner2D[0] = new Vector2(-wIn, 0.0f);

            // Indices 1..halfPts: left springline up to pointed keystone apex
            for (int k = 0; k <= archStepsPerSide; k++)
            {
                float t = k / (float)archStepsPerSide;
                float aIn = Mathf.Lerp(Mathf.PI, alphaApexIn, t);
                float aOut = Mathf.Lerp(Mathf.PI, alphaApexOut, t);

                float xI = cIn + rIn * Mathf.Cos(aIn);
                float yI = ySpringIn + rIn * Mathf.Sin(aIn);
                float xO = cOut + rOut * Mathf.Cos(aOut);
                float yO = ySpringOut + rOut * Mathf.Sin(aOut);

                if (k == archStepsPerSide)
                {
                    xI = 0f;
                    xO = 0f;
                    yO = 1.0f;
                }

                outer2D[1 + k] = new Vector2(xO, yO);
                inner2D[1 + k] = new Vector2(xI, yI);
            }

            // Mirror right half cleanly around x = 0
            for (int i = 0; i < halfPts; i++)
            {
                int mirrorIdx = totalPts - 1 - i;
                outer2D[mirrorIdx] = new Vector2(-outer2D[i].x, outer2D[i].y);
                inner2D[mirrorIdx] = new Vector2(-inner2D[i].x, inner2D[i].y);
            }

            // 1. Front face (z = +0.5, outward +Z) & Back face (z = -0.5, outward -Z)
            int[] frontOut = new int[totalPts];
            int[] frontIn = new int[totalPts];
            int[] backOut = new int[totalPts];
            int[] backIn = new int[totalPts];

            for (int i = 0; i < totalPts; i++)
            {
                Vector2 o = outer2D[i];
                Vector2 n = inner2D[i];

                Vector2 uvO = new Vector2(o.x + 0.5f, o.y);
                Vector2 uvN = new Vector2(n.x + 0.5f, n.y);

                frontOut[i] = mb.AddVertex(new Vector3(o.x, o.y, halfDepth), uvO);
                frontIn[i] = mb.AddVertex(new Vector3(n.x, n.y, halfDepth), uvN);

                backOut[i] = mb.AddVertex(new Vector3(o.x, o.y, -halfDepth), new Vector2(1f - uvO.x, uvO.y));
                backIn[i] = mb.AddVertex(new Vector3(n.x, n.y, -halfDepth), new Vector2(1f - uvN.x, uvN.y));
            }

            for (int i = 0; i < totalPts - 1; i++)
            {
                // On front face (+Z): moving i->i+1 goes clockwise around the arch (up left, over peak, down right).
                // Let e1 = frontIn[i] - frontOut[i] (+X at left pier), e2 = frontOut[i+1] - frontOut[i] (+Y at left pier).
                // Cross(e1, e2) = Cross(+X, +Y) = +Z (outward)!
                mb.AddQuad(frontOut[i], frontIn[i], frontIn[i + 1], frontOut[i + 1]);

                // On back face (-Z): reversed winding => Cross(+Y, +X) = -Z (outward)!
                mb.AddQuad(backOut[i], backOut[i + 1], backIn[i + 1], backIn[i]);
            }

            // 2. Outer extrados wall (crisp at pier/springline/keystone, smooth along each curved half-arch)
            AddArchExtrudedStrip(mb, outer2D, 0, 1, halfDepth, false);                  // Left vertical pier
            AddArchExtrudedStrip(mb, outer2D, 1, halfPts, halfDepth, false);            // Left outer ogival arch
            AddArchExtrudedStrip(mb, outer2D, halfPts, totalPts - 2, halfDepth, false); // Right outer ogival arch
            AddArchExtrudedStrip(mb, outer2D, totalPts - 2, totalPts - 1, halfDepth, false); // Right vertical pier

            // 3. Inner hollow soffit wall (outward from solid = pointing INTO the archway opening!)
            AddArchExtrudedStrip(mb, inner2D, 0, 1, halfDepth, true);                   // Left inner pier wall
            AddArchExtrudedStrip(mb, inner2D, 1, halfPts, halfDepth, true);             // Left inner ogival soffit
            AddArchExtrudedStrip(mb, inner2D, halfPts, totalPts - 2, halfDepth, true);  // Right inner ogival soffit
            AddArchExtrudedStrip(mb, inner2D, totalPts - 2, totalPts - 1, halfDepth, true); // Right inner pier wall

            // 4. Left & right pier bottom caps (y = 0, outward -Y)
            mb.AddFlatQuadAutoUV(
                new Vector3(-wOut, 0f, -halfDepth),
                new Vector3(-wIn, 0f, -halfDepth),
                new Vector3(-wIn, 0f, halfDepth),
                new Vector3(-wOut, 0f, halfDepth),
                Vector3.down, 1.0f);

            mb.AddFlatQuadAutoUV(
                new Vector3(wIn, 0f, -halfDepth),
                new Vector3(wOut, 0f, -halfDepth),
                new Vector3(wOut, 0f, halfDepth),
                new Vector3(wIn, 0f, halfDepth),
                Vector3.down, 1.0f);

            Mesh mesh = mb.Build("Procedural_GothicArch");
            Cache[key] = mesh;
            return mesh;
        }

        private static void AddArchExtrudedStrip(
            MeshBuilder mb,
            Vector2[] contour,
            int startIdx,
            int endIdx,
            float halfDepth,
            bool isInnerSoffit)
        {
            int count = endIdx - startIdx + 1;
            int[] backVerts = new int[count];
            int[] frontVerts = new int[count];

            float arcLen = 0f;
            for (int k = 0; k < count; k++)
            {
                int i = startIdx + k;
                if (k > 0)
                    arcLen += Vector2.Distance(contour[i - 1], contour[i]);

                Vector2 p = contour[i];
                backVerts[k] = mb.AddVertex(new Vector3(p.x, p.y, -halfDepth), new Vector2(0f, arcLen));
                frontVerts[k] = mb.AddVertex(new Vector3(p.x, p.y, halfDepth), new Vector2(1f, arcLen));
            }

            for (int k = 0; k < count - 1; k++)
            {
                // Moving k->k+1 on left pier is +Y; back->front is +Z.
                // Cross(+Z, +Y) = -X (outward on outer left pier!).
                // Cross(+Y, +Z) = +X (into opening on inner left pier!).
                if (!isInnerSoffit)
                    mb.AddQuad(backVerts[k], frontVerts[k], frontVerts[k + 1], backVerts[k + 1]);
                else
                    mb.AddQuad(backVerts[k], backVerts[k + 1], frontVerts[k + 1], frontVerts[k]);
            }
        }

        /// <summary>
        /// Stepped gothic flying buttress / crenellated cathedral tower spire
        /// (y = 0 to 1.0, width ~1.0, depth ~1.0) tapering through 3 chamfered gothic tiers
        /// with 4 corner mini-pinnacles to a razor-sharp architectural pinnacle at (0, 1.0, 0).
        /// </summary>
        public static Mesh GetSpireButtressMesh()
        {
            const string key = "SpireButtress";
            if (Cache.TryGetValue(key, out Mesh cached) && cached != null)
                return cached;

            MeshBuilder mb = new MeshBuilder();

            // Main 3-tier stepped chamfered Gothic tower stack (closed watertight frustum stack)
            // Tier 1: Plinth + Buttress Base + Sloped Weather-Ledge
            AddOctagonalTier(mb, 0.00f, 0.06f, 0.50f, 0.47f, 0.16f, 0.18f, true, false);
            AddOctagonalTier(mb, 0.06f, 0.34f, 0.47f, 0.44f, 0.18f, 0.20f, false, false);
            AddOctagonalTier(mb, 0.34f, 0.39f, 0.44f, 0.34f, 0.20f, 0.22f, false, false);

            // Tier 2: Crenellated Mid-Belfry Shaft + Cornice Collar
            AddOctagonalTier(mb, 0.39f, 0.63f, 0.34f, 0.30f, 0.22f, 0.24f, false, false);
            AddOctagonalTier(mb, 0.63f, 0.68f, 0.30f, 0.20f, 0.24f, 0.26f, false, false);

            // Tier 3: Upper Lancet Lantern + Razor-Sharp Gothic Pinnacle to y = 1.00
            AddOctagonalTier(mb, 0.68f, 0.77f, 0.20f, 0.165f, 0.26f, 0.26f, false, false);
            AddOctagonalSpireCone(mb, 0.77f, 1.00f, 0.165f, 0.26f);

            // 4 Crenellated Corner Mini-Pinnacles perched on Tier 1's buttress shoulders
            int[] signs = { -1, 1 };
            for (int ix = 0; ix < 2; ix++)
            {
                float cx = signs[ix] * 0.355f;
                for (int iz = 0; iz < 2; iz++)
                {
                    float cz = signs[iz] * 0.355f;
                    AddCornerPinnacle(mb, cx, cz, 0.31f, 0.45f, 0.57f, 0.075f);
                }
            }

            Mesh mesh = mb.Build("Procedural_SpireButtress");
            Cache[key] = mesh;
            return mesh;
        }

        private static Vector3[] MakeChamferedSquareRing(float y, float halfSize, float bevelRatio)
        {
            float h = halfSize;
            float a = halfSize * (1f - bevelRatio);
            // 8 vertices ordered clockwise around Y when viewed from +Y
            return new Vector3[]
            {
                new Vector3(-a, y,  h),
                new Vector3( a, y,  h),
                new Vector3( h, y,  a),
                new Vector3( h, y, -a),
                new Vector3( a, y, -h),
                new Vector3(-a, y, -h),
                new Vector3(-h, y, -a),
                new Vector3(-h, y,  a)
            };
        }

        private static void AddOctagonalTier(
            MeshBuilder mb,
            float yBot,
            float yTop,
            float halfBot,
            float halfTop,
            float bevelBot,
            float bevelTop,
            bool capBottom,
            bool capTop)
        {
            Vector3[] bot = MakeChamferedSquareRing(yBot, halfBot, bevelBot);
            Vector3[] top = MakeChamferedSquareRing(yTop, halfTop, bevelTop);

            for (int i = 0; i < 8; i++)
            {
                int next = (i + 1) % 8;
                Vector3 mid = (bot[i] + bot[next] + top[i] + top[next]) * 0.25f;
                Vector3 hint = new Vector3(mid.x, 0f, mid.z).normalized;
                mb.AddFlatQuadAutoUV(bot[i], top[i], top[next], bot[next], hint, 1.0f);
            }

            if (capBottom)
            {
                Vector3 center = new Vector3(0f, yBot, 0f);
                for (int i = 0; i < 8; i++)
                {
                    int next = (i + 1) % 8;
                    mb.AddFlatTriangleAutoUV(center, bot[i], bot[next], Vector3.down, 1.0f);
                }
            }

            if (capTop)
            {
                Vector3 center = new Vector3(0f, yTop, 0f);
                for (int i = 0; i < 8; i++)
                {
                    int next = (i + 1) % 8;
                    mb.AddFlatTriangleAutoUV(center, top[next], top[i], Vector3.up, 1.0f);
                }
            }
        }

        private static void AddOctagonalSpireCone(MeshBuilder mb, float yBase, float yApex, float halfBase, float bevelRatio)
        {
            Vector3[] ring = MakeChamferedSquareRing(yBase, halfBase, bevelRatio);
            Vector3 apex = new Vector3(0f, yApex, 0f);

            for (int i = 0; i < 8; i++)
            {
                int next = (i + 1) % 8;
                Vector3 mid = (ring[i] + ring[next]) * 0.5f;
                Vector3 hint = new Vector3(mid.x, 0.25f, mid.z).normalized;
                mb.AddFlatTriangleAutoUV(ring[i], apex, ring[next], hint, 1.2f);
            }
        }

        private static void AddCornerPinnacle(
            MeshBuilder mb,
            float cx,
            float cz,
            float yBase,
            float yEave,
            float yTip,
            float halfW)
        {
            Vector3[] bot =
            {
                new Vector3(cx - halfW, yBase, cz + halfW),
                new Vector3(cx + halfW, yBase, cz + halfW),
                new Vector3(cx + halfW, yBase, cz - halfW),
                new Vector3(cx - halfW, yBase, cz - halfW)
            };

            float topW = halfW * 0.88f;
            Vector3[] mid =
            {
                new Vector3(cx - topW, yEave, cz + topW),
                new Vector3(cx + topW, yEave, cz + topW),
                new Vector3(cx + topW, yEave, cz - topW),
                new Vector3(cx - topW, yEave, cz - topW)
            };

            Vector3 tip = new Vector3(cx, yTip, cz);
            Vector3[] hints = { Vector3.forward, Vector3.right, Vector3.back, Vector3.left };

            for (int i = 0; i < 4; i++)
            {
                int next = (i + 1) % 4;
                mb.AddFlatQuadAutoUV(bot[i], mid[i], mid[next], bot[next], hints[i], 2.0f);
                mb.AddFlatTriangleAutoUV(mid[i], tip, mid[next], (hints[i] + Vector3.up * 0.35f).normalized, 2.0f);
            }

            // Bottom cap so every corner turret is a closed watertight solid
            mb.AddFlatQuadAutoUV(bot[0], bot[1], bot[2], bot[3], Vector3.down, 2.0f);
        }

        private static Vector2 EvalCubicBezier(Vector2 p0, Vector2 p1, Vector2 p2, Vector2 p3, float t)
        {
            float u = 1f - t;
            float tt = t * t;
            float uu = u * u;
            return (uu * u) * p0 + (3f * uu * t) * p1 + (3f * u * tt) * p2 + (tt * t) * p3;
        }

        private static Vector2 EvalCubicBezierTangent(Vector2 p0, Vector2 p1, Vector2 p2, Vector2 p3, float t)
        {
            float u = 1f - t;
            return 3f * u * u * (p1 - p0) + 6f * u * t * (p2 - p1) + 3f * t * t * (p3 - p2);
        }

        /// <summary>
        /// Lightweight internal mesh accumulator enforcing Unity's outward-facing winding
        /// convention (Cross(b - a, c - a) pointing outward), non-degenerate planar UVs,
        /// normals, tangents, and bounds.
        /// </summary>
        private sealed class MeshBuilder
        {
            private readonly List<Vector3> _verts = new List<Vector3>(256);
            private readonly List<Vector2> _uvs = new List<Vector2>(256);
            private readonly List<int> _tris = new List<int>(512);

            public int AddVertex(Vector3 pos, Vector2 uv)
            {
                int idx = _verts.Count;
                _verts.Add(pos);
                _uvs.Add(uv);
                return idx;
            }

            public void AddTriangle(int a, int b, int c)
            {
                _tris.Add(a);
                _tris.Add(b);
                _tris.Add(c);
            }

            public void AddQuad(int a, int b, int c, int d)
            {
                _tris.Add(a);
                _tris.Add(b);
                _tris.Add(c);
                _tris.Add(a);
                _tris.Add(c);
                _tris.Add(d);
            }

            public void AddFlatTriangle(
                Vector3 p0, Vector3 p1, Vector3 p2,
                Vector2 uv0, Vector2 uv1, Vector2 uv2,
                Vector3 outwardHint)
            {
                Vector3 n = Vector3.Cross(p1 - p0, p2 - p0);
                if (n.sqrMagnitude < 1e-10f)
                    return;

                int i0 = AddVertex(p0, uv0);
                int i1 = AddVertex(p1, uv1);
                int i2 = AddVertex(p2, uv2);

                if (Vector3.Dot(n, outwardHint) >= 0f)
                    AddTriangle(i0, i1, i2);
                else
                    AddTriangle(i0, i2, i1);
            }

            public void AddFlatQuad(
                Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3,
                Vector2 uv0, Vector2 uv1, Vector2 uv2, Vector2 uv3,
                Vector3 outwardHint)
            {
                Vector3 n = Vector3.Cross(p1 - p0, p2 - p0);
                if (n.sqrMagnitude < 1e-10f)
                    n = Vector3.Cross(p2 - p0, p3 - p0);
                if (n.sqrMagnitude < 1e-10f)
                    return;

                int i0 = AddVertex(p0, uv0);
                int i1 = AddVertex(p1, uv1);
                int i2 = AddVertex(p2, uv2);
                int i3 = AddVertex(p3, uv3);

                if (Vector3.Dot(n, outwardHint) >= 0f)
                    AddQuad(i0, i1, i2, i3);
                else
                    AddQuad(i0, i3, i2, i1);
            }

            public void AddFlatTriangleAutoUV(Vector3 p0, Vector3 p1, Vector3 p2, Vector3 outwardHint, float uvScale)
            {
                Vector3 n = Vector3.Cross(p1 - p0, p2 - p0);
                if (n.sqrMagnitude < 1e-10f)
                    return;
                if (Vector3.Dot(n, outwardHint) < 0f)
                {
                    Vector3 tmp = p1;
                    p1 = p2;
                    p2 = tmp;
                    n = -n;
                }

                ComputePlanarBasis(n.normalized, out Vector3 uAxis, out Vector3 vAxis);
                int i0 = AddVertex(p0, ProjectUV(p0, uAxis, vAxis, uvScale));
                int i1 = AddVertex(p1, ProjectUV(p1, uAxis, vAxis, uvScale));
                int i2 = AddVertex(p2, ProjectUV(p2, uAxis, vAxis, uvScale));
                AddTriangle(i0, i1, i2);
            }

            public void AddFlatQuadAutoUV(Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, Vector3 outwardHint, float uvScale)
            {
                Vector3 n = Vector3.Cross(p1 - p0, p2 - p0);
                if (n.sqrMagnitude < 1e-10f)
                    n = Vector3.Cross(p2 - p0, p3 - p0);
                if (n.sqrMagnitude < 1e-10f)
                    return;

                if (Vector3.Dot(n, outwardHint) < 0f)
                {
                    Vector3 tmp = p1;
                    p1 = p3;
                    p3 = tmp;
                    n = -n;
                }

                ComputePlanarBasis(n.normalized, out Vector3 uAxis, out Vector3 vAxis);
                int i0 = AddVertex(p0, ProjectUV(p0, uAxis, vAxis, uvScale));
                int i1 = AddVertex(p1, ProjectUV(p1, uAxis, vAxis, uvScale));
                int i2 = AddVertex(p2, ProjectUV(p2, uAxis, vAxis, uvScale));
                int i3 = AddVertex(p3, ProjectUV(p3, uAxis, vAxis, uvScale));
                AddQuad(i0, i1, i2, i3);
            }

            private static void ComputePlanarBasis(Vector3 normal, out Vector3 uAxis, out Vector3 vAxis)
            {
                Vector3 upRef = Mathf.Abs(normal.y) > 0.92f ? Vector3.forward : Vector3.up;
                uAxis = Vector3.Cross(upRef, normal).normalized;
                vAxis = Vector3.Cross(normal, uAxis).normalized;
            }

            private static Vector2 ProjectUV(Vector3 p, Vector3 uAxis, Vector3 vAxis, float uvScale)
            {
                return new Vector2(Vector3.Dot(p, uAxis) * uvScale + 0.5f, Vector3.Dot(p, vAxis) * uvScale + 0.5f);
            }

            public Mesh Build(string meshName)
            {
                Mesh mesh = new Mesh
                {
                    name = meshName
                };
                mesh.SetVertices(_verts);
                mesh.SetUVs(0, _uvs);
                mesh.SetTriangles(_tris, 0);
                mesh.RecalculateNormals();
                mesh.RecalculateTangents();
                mesh.RecalculateBounds();
                return mesh;
            }
        }
    }
}
