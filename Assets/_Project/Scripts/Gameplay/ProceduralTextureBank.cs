using UnityEngine;

namespace IronReliquary.Gameplay
{
    /// <summary>
    /// Generates and lazily caches crisp, seamlessly tileable 256x256 grimdark procedural
    /// albedo, normal, and energy shield textures at runtime with zero external binary assets.
    /// </summary>
    public static class ProceduralTextureBank
    {
        private const int Size = 256;
        private const int Mask = Size - 1;

        private static Texture2D _armorAlbedo;
        private static Texture2D _armorNormal;
        private static Texture2D _stoneAlbedo;
        private static Texture2D _stoneNormal;
        private static Texture2D _deckFloorAlbedo;
        private static Texture2D _deckFloorNormal;
        private static Texture2D _hazardStripeAlbedo;
        private static Texture2D _perforatedMetalAlbedo;
        private static Texture2D _hexShieldTexture;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticCache()
        {
            _armorAlbedo = null;
            _armorNormal = null;
            _stoneAlbedo = null;
            _stoneNormal = null;
            _deckFloorAlbedo = null;
            _deckFloorNormal = null;
            _hazardStripeAlbedo = null;
            _perforatedMetalAlbedo = null;
            _hexShieldTexture = null;
        }

        /// <summary>
        /// Weathered hammered armor steel with beveled rectangular panel seams, corner rivets,
        /// soot/grime streaks, and scratched metallic edge wear in neutral grayscale for clean tinting.
        /// </summary>
        public static Texture2D GetArmorAlbedo()
        {
            if (_armorAlbedo == null)
                BuildArmorMaps();
            return _armorAlbedo;
        }

        /// <summary>
        /// Tangent-space normal map matching GetArmorAlbedo() panel bevel grooves and raised circular rivets.
        /// </summary>
        public static Texture2D GetArmorNormal()
        {
            if (_armorNormal == null)
                BuildArmorMaps();
            return _armorNormal;
        }

        /// <summary>
        /// Grimdark gothic basalt cathedral ashlar stone blocks with mortar lines, cracks, and soot mottling.
        /// </summary>
        public static Texture2D GetStoneAlbedo()
        {
            if (_stoneAlbedo == null)
                BuildStoneMaps();
            return _stoneAlbedo;
        }

        /// <summary>
        /// Tangent-space normal map matching GetStoneAlbedo() ashlar block bevels, cracks, and rough masonry.
        /// </summary>
        public static Texture2D GetStoneNormal()
        {
            if (_stoneNormal == null)
                BuildStoneMaps();
            return _stoneNormal;
        }

        /// <summary>
        /// Heavy foundry industrial steel diamond-plate / grating floor tiles with recessed seams and oil grime.
        /// </summary>
        public static Texture2D GetDeckFloorAlbedo()
        {
            if (_deckFloorAlbedo == null)
                BuildDeckFloorMaps();
            return _deckFloorAlbedo;
        }

        /// <summary>
        /// Tangent-space normal map matching GetDeckFloorAlbedo() diamond-plate ribs, bolts, and plate seams.
        /// </summary>
        public static Texture2D GetDeckFloorNormal()
        {
            if (_deckFloorNormal == null)
                BuildDeckFloorMaps();
            return _deckFloorNormal;
        }

        /// <summary>
        /// Weathered black and ochre-amber diagonal industrial hazard chevrons with chipped paint wear.
        /// </summary>
        public static Texture2D GetHazardStripeAlbedo()
        {
            if (_hazardStripeAlbedo != null)
                return _hazardStripeAlbedo;

            Color[] pixels = new Color[Size * Size];
            Color ochre = new Color(0.85f, 0.57f, 0.11f, 1f);
            Color blackPaint = new Color(0.11f, 0.11f, 0.12f, 1f);
            Color bareSteel = new Color(0.48f, 0.49f, 0.51f, 1f);

            const float period = 64f;

            for (int y = 0; y < Size; y++)
            {
                float v = y / (float)Size;
                for (int x = 0; x < Size; x++)
                {
                    float u = x / (float)Size;

                    float fineNoise = TileableFbm(u, v, 16, 16, 3, 701);
                    float grimeNoise = TileableFbm(u, v, 4, 4, 3, 733);
                    float scratchNoise = TileableNoise(u, v, 32, 8, 769);

                    float diag = ((x + y) % (int)period) / period;
                    // Perturb paint border slightly to simulate chipped stencil edge
                    float borderWarp = (fineNoise - 0.5f) * 0.045f;
                    float wave = Mathf.Sin((diag + borderWarp) * Mathf.PI * 2f);
                    float nearBorder = Mathf.Abs(wave);
                    float stripeBlend = Smoothstep(-0.085f, 0.085f, wave);

                    Color baseCol = Color.Lerp(blackPaint, ochre, stripeBlend);

                    // Paint chipping concentrated along stripe boundaries and high-noise patches
                    float chipThreshold = nearBorder < 0.24f ? 0.60f : 0.80f;
                    float chipVal = fineNoise * 0.65f + scratchNoise * 0.35f;
                    float chipMask = Smoothstep(chipThreshold, chipThreshold + 0.08f, chipVal);
                    baseCol = Color.Lerp(baseCol, bareSteel, chipMask * 0.82f);

                    // Subtle weathered grime and soot darkening
                    float grimeFactor = Mathf.Lerp(0.76f, 1.06f, grimeNoise);
                    float microWear = Mathf.Lerp(0.93f, 1.05f, fineNoise);
                    baseCol.r = Mathf.Clamp01(baseCol.r * grimeFactor * microWear);
                    baseCol.g = Mathf.Clamp01(baseCol.g * grimeFactor * microWear);
                    baseCol.b = Mathf.Clamp01(baseCol.b * grimeFactor * microWear);
                    baseCol.a = 1f;

                    pixels[y * Size + x] = baseCol;
                }
            }

            _hazardStripeAlbedo = CreateColorTexture("Proc_HazardStripe_Albedo", pixels);
            return _hazardStripeAlbedo;
        }

        /// <summary>
        /// Industrial heat-shroud steel with neat staggered circular ventilation perforations
        /// suitable for exhaust stacks and thermal cannon barrels.
        /// </summary>
        public static Texture2D GetPerforatedMetalAlbedo()
        {
            if (_perforatedMetalAlbedo != null)
                return _perforatedMetalAlbedo;

            Color[] pixels = new Color[Size * Size];
            const int cellStep = 32;
            const float holeRadius = 8.4f;
            const float rimOuter = 10.6f;
            const float scorchOuter = 16.5f;

            for (int y = 0; y < Size; y++)
            {
                float v = y / (float)Size;
                int row = y / cellStep;

                for (int x = 0; x < Size; x++)
                {
                    float u = x / (float)Size;

                    // Brushed steel base (neutral light-mid grayscale for clean material tinting)
                    float brushed = TileableNoise(u, v, 8, 64, 907) * 0.55f + TileableFbm(u, v, 8, 8, 3, 941) * 0.45f;
                    float plateLum = Mathf.Lerp(0.66f, 0.84f, brushed);

                    // Evaluate distance to nearest hole center across local and adjacent staggered rows
                    float minDist = 999f;
                    float bestDx = 0f;
                    float bestDy = 0f;

                    for (int dr = -1; dr <= 1; dr++)
                    {
                        int r = row + dr;
                        int rShift = ((r & 1) != 0) ? (cellStep / 2) : 0;
                        float cy = r * cellStep + cellStep * 0.5f;
                        float dy = y - cy;

                        int colBase = Mathf.FloorToInt((x - rShift) / (float)cellStep);
                        for (int dc = -1; dc <= 1; dc++)
                        {
                            float cx = (colBase + dc) * cellStep + rShift + cellStep * 0.5f;
                            float dx = x - cx;
                            float d = Mathf.Sqrt(dx * dx + dy * dy);
                            if (d < minDist)
                            {
                                minDist = d;
                                bestDx = dx;
                                bestDy = dy;
                            }
                        }
                    }

                    // Faint soot/heat scorch halo around perforations
                    float scorch = 1f - Smoothstep(rimOuter, scorchOuter, minDist);
                    float lum = plateLum * (1f - scorch * 0.16f);

                    // Subtle directional rim highlight/shadow around the stamped vent edge
                    if (minDist >= holeRadius && minDist < rimOuter)
                    {
                        float t = (minDist - holeRadius) / (rimOuter - holeRadius);
                        float invLen = minDist > 0.001f ? (1f / minDist) : 0f;
                        float lightDot = (-bestDx * 0.707f + bestDy * 0.707f) * invLen;
                        float bevelShade = lightDot * 0.16f * Mathf.Sin(t * Mathf.PI);
                        lum = Mathf.Clamp01(lum + bevelShade);
                    }

                    // Dark hollow ventilation interior with smooth anti-aliased edge
                    float holeMask = 1f - Smoothstep(holeRadius - 1.1f, holeRadius + 0.6f, minDist);
                    float interiorLum = Mathf.Lerp(0.04f, 0.11f, Mathf.Clamp01(minDist / holeRadius));
                    lum = Mathf.Lerp(lum, interiorLum, holeMask);

                    // Subtle metallic cool tint on shroud steel, slight warm carbon tint in scorch
                    float rCol = Mathf.Clamp01(lum * (1f + scorch * 0.03f));
                    float gCol = Mathf.Clamp01(lum);
                    float bCol = Mathf.Clamp01(lum * (1.02f - scorch * 0.04f));

                    pixels[y * Size + x] = new Color(rCol, gCol, bCol, 1f);
                }
            }

            _perforatedMetalAlbedo = CreateColorTexture("Proc_PerforatedMetal_Albedo", pixels);
            return _perforatedMetalAlbedo;
        }

        /// <summary>
        /// Transparent texture with glowing hexagonal energy cell lattice and subtle scanlines
        /// for the Aegis Shield sphere.
        /// </summary>
        public static Texture2D GetHexShieldTexture()
        {
            if (_hexShieldTexture != null)
                return _hexShieldTexture;

            Color[] pixels = new Color[Size * Size];

            // 7x4 staggered rectangular tile lattice yields ratio 7/4 = 1.75 (within 1% of sqrt(3))
            // and guarantees 100% seamless wrapping across U and V.
            const int nx = 7;
            const int ny = 4;
            const float tileW = 1.0f;
            const float tileH = nx / (float)ny; // 1.75f
            const float periodX = nx * tileW;   // 7.0f
            const float periodY = ny * tileH;   // 7.0f

            for (int y = 0; y < Size; y++)
            {
                float v = y / (float)Size;
                float py = v * periodY;
                float scanline = 0.87f + 0.13f * Mathf.Sin(v * Mathf.PI * 2f * 32f);

                for (int x = 0; x < Size; x++)
                {
                    float u = x / (float)Size;
                    float px = u * periodX;

                    int baseIx = Mathf.FloorToInt(px / tileW);
                    int baseIy = Mathf.FloorToInt(py / tileH);

                    float d1 = 999f;
                    float d2 = 999f;
                    float d3 = 999f;
                    int bestCellHashX = 0;
                    int bestCellHashY = 0;

                    for (int dy = -1; dy <= 1; dy++)
                    {
                        int iy = baseIy + dy;
                        int wrapIy = ((iy % ny) + ny) % ny;

                        for (int dx = -1; dx <= 1; dx++)
                        {
                            int ix = baseIx + dx;
                            int wrapIx = ((ix % nx) + nx) % nx;

                            // Center A at (ix, iy)
                            EvaluateHexCenter(
                                px, py,
                                ix * tileW, iy * tileH,
                                wrapIx * 2, wrapIy * 2,
                                ref d1, ref d2, ref d3,
                                ref bestCellHashX, ref bestCellHashY);

                            // Center B at (ix + 0.5, iy + 0.5)
                            EvaluateHexCenter(
                                px, py,
                                (ix + 0.5f) * tileW, (iy + 0.5f) * tileH,
                                wrapIx * 2 + 1, wrapIy * 2 + 1,
                                ref d1, ref d2, ref d3,
                                ref bestCellHashX, ref bestCellHashY);
                        }
                    }

                    float edgeDist = d2 - d1;
                    float vertexDist = d3 - d1;

                    float cellEnergy = Hash2D(bestCellHashX, bestCellHashY, nx * 2, ny * 2, 1103);
                    float wire = 1f - Smoothstep(0.025f, 0.085f, edgeDist);
                    float halo = (1f - Smoothstep(0.04f, 0.25f, edgeDist)) * 0.42f;
                    float vertexNode = (1f - Smoothstep(0.02f, 0.14f, vertexDist)) * 0.45f;
                    float cellFill = 0.06f + cellEnergy * 0.10f + (1f - Mathf.Clamp01(d1 * 1.4f)) * 0.04f;

                    float alpha = Mathf.Clamp01((cellFill + halo + wire * 0.88f + vertexNode) * scanline);
                    float brightness = Mathf.Clamp01((0.76f + wire * 0.24f + vertexNode * 0.18f) * (0.94f + 0.06f * scanline));

                    pixels[y * Size + x] = new Color(brightness, brightness, brightness, alpha);
                }
            }

            _hexShieldTexture = CreateColorTexture("Proc_HexShield_Tex", pixels);
            return _hexShieldTexture;
        }

        private static void BuildArmorMaps()
        {
            Color[] albedo = new Color[Size * Size];
            float[] height = new float[Size * Size];

            // Precompute deterministic wrapped metallic scratches across the tile
            const int scratchCount = 26;
            float[] sx0 = new float[scratchCount];
            float[] sy0 = new float[scratchCount];
            float[] sdx = new float[scratchCount];
            float[] sdy = new float[scratchCount];
            float[] sLen = new float[scratchCount];

            for (int i = 0; i < scratchCount; i++)
            {
                sx0[i] = Hash2D(i, 1, 64, 64, 311) * Size;
                sy0[i] = Hash2D(i, 2, 64, 64, 313) * Size;
                float angle = Hash2D(i, 3, 64, 64, 317) * Mathf.PI * 2f;
                sdx[i] = Mathf.Cos(angle);
                sdy[i] = Mathf.Sin(angle);
                sLen[i] = 14f + Hash2D(i, 4, 64, 64, 331) * 34f;
            }

            for (int y = 0; y < Size; y++)
            {
                float v = y / (float)Size;
                int row = y >> 7; // 2 rows of 128px
                int localY = y & 127;
                int xOffset = row == 1 ? 64 : 0;

                for (int x = 0; x < Size; x++)
                {
                    float u = x / (float)Size;
                    int shiftedX = (x + xOffset) & Mask;
                    int col = shiftedX >> 7; // 2 panels of 128px per row
                    int localX = shiftedX & 127;

                    // Distance to nearest panel seam
                    float distX = Mathf.Min(localX, 128 - localX);
                    float distY = Mathf.Min(localY, 128 - localY);
                    float edgeDist = Mathf.Min(distX, distY);

                    // Hammered metal micro-relief and tonal mottling
                    float hammer = TileableFbm(u, v, 8, 8, 4, 101);
                    float fineGrain = TileableFbm(u, v, 24, 24, 2, 137);
                    float grimeStreak = TileableFbm(u, v, 16, 4, 3, 173);

                    // Subtle per-panel tone offset so adjacent armor plates read cleanly
                    float panelTone = (Hash2D(col, row, 4, 4, 199) - 0.5f) * 0.055f;

                    // Base armor height and neutral grayscale luminance (ideal for Blue/Red/Gold/Bronze tint)
                    float h = 0.62f + (hammer - 0.5f) * 0.08f + (fineGrain - 0.5f) * 0.03f;
                    float lum = 0.77f + panelTone + (hammer - 0.5f) * 0.10f + (fineGrain - 0.5f) * 0.05f;

                    // Beveled panel groove and metallic edge wear
                    if (edgeDist < 2.2f)
                    {
                        float grooveT = edgeDist / 2.2f;
                        h = Mathf.Lerp(0.08f, 0.20f, grooveT);
                        lum = Mathf.Lerp(0.24f, 0.36f, grooveT);
                    }
                    else if (edgeDist < 7.5f)
                    {
                        float bevelT = (edgeDist - 2.2f) / 5.3f;
                        h = Mathf.Lerp(0.20f, h, Smoothstep(0f, 1f, bevelT));
                        // Bright worn metallic edge along the upper bevel lip
                        float wearPeak = Mathf.Sin(bevelT * Mathf.PI);
                        float edgeWearNoise = Smoothstep(0.32f, 0.78f, fineGrain * 0.6f + hammer * 0.4f);
                        lum += wearPeak * (0.06f + edgeWearNoise * 0.11f);
                    }

                    // Soot & grime streak accumulating beneath top horizontal seam (localY near 128)
                    float distFromTopSeam = 128f - localY;
                    if (distFromTopSeam >= 2f && distFromTopSeam < 34f)
                    {
                        float streakFade = 1f - (distFromTopSeam - 2f) / 32f;
                        float soot = streakFade * streakFade * Smoothstep(0.35f, 0.85f, grimeStreak);
                        lum -= soot * 0.16f;
                    }

                    // Corner and mid-edge rivets (6 rivets per 128x128 plate)
                    EvaluateArmorRivet(localX, localY, 13f, 13f, grimeStreak, ref h, ref lum);
                    EvaluateArmorRivet(localX, localY, 115f, 13f, grimeStreak, ref h, ref lum);
                    EvaluateArmorRivet(localX, localY, 13f, 115f, grimeStreak, ref h, ref lum);
                    EvaluateArmorRivet(localX, localY, 115f, 115f, grimeStreak, ref h, ref lum);
                    EvaluateArmorRivet(localX, localY, 64f, 13f, grimeStreak, ref h, ref lum);
                    EvaluateArmorRivet(localX, localY, 64f, 115f, grimeStreak, ref h, ref lum);

                    // Subtle metallic battle scratches
                    float scratchIntensity = 0f;
                    for (int i = 0; i < scratchCount; i++)
                    {
                        float d = WrappedPointToSegmentDist(x, y, sx0[i], sy0[i], sdx[i], sdy[i], sLen[i]);
                        if (d < 1.35f)
                        {
                            float s = 1f - d / 1.35f;
                            if (s > scratchIntensity)
                                scratchIntensity = s;
                        }
                    }

                    if (scratchIntensity > 0f && edgeDist > 2.5f)
                    {
                        h -= scratchIntensity * 0.08f;
                        lum += scratchIntensity * 0.11f;
                    }

                    lum = Mathf.Clamp(lum, 0.16f, 0.96f);
                    int idx = y * Size + x;
                    height[idx] = Mathf.Clamp01(h);
                    albedo[idx] = new Color(lum, lum, lum, 1f);
                }
            }

            _armorAlbedo = CreateColorTexture("Proc_Armor_Albedo", albedo);
            _armorNormal = BuildNormalMapFromHeight("Proc_Armor_Normal", height, 2.8f);
        }

        private static void EvaluateArmorRivet(
            float lx, float ly,
            float rx, float ry,
            float grimeNoise,
            ref float height,
            ref float lum)
        {
            float dx = lx - rx;
            float dy = ly - ry;
            float distSq = dx * dx + dy * dy;

            const float rivetRadius = 4.2f;
            const float aoRadius = 6.2f;

            if (distSq < aoRadius * aoRadius)
            {
                float dist = Mathf.Sqrt(distSq);
                if (dist < rivetRadius)
                {
                    float normR = dist / rivetRadius;
                    float dome = Mathf.Sqrt(Mathf.Max(0f, 1f - normR * normR));
                    height = Mathf.Max(height, 0.62f + dome * 0.34f);
                    // Metallic highlight on rivet crown
                    float highlight = Mathf.Clamp01(dome * 0.85f + (-dx * 0.08f + dy * 0.08f));
                    lum = Mathf.Lerp(lum, Mathf.Min(0.95f, lum + 0.14f), highlight * 0.75f);
                }
                else
                {
                    // Dark crevice ambient occlusion ring around rivet base
                    float aoT = 1f - (dist - rivetRadius) / (aoRadius - rivetRadius);
                    height -= aoT * 0.07f;
                    lum -= aoT * 0.18f;
                }
            }

            // Subtle grime drip trailing below each rivet (-Y direction)
            if (dy < -rivetRadius && dy > -26f && Mathf.Abs(dx) < 3.6f)
            {
                float dripLen = 1f - (-dy - rivetRadius) / (26f - rivetRadius);
                float dripWidth = 1f - Mathf.Abs(dx) / 3.6f;
                lum -= dripLen * dripWidth * (0.06f + grimeNoise * 0.09f);
            }
        }

        private static void BuildStoneMaps()
        {
            Color[] albedo = new Color[Size * Size];
            float[] height = new float[Size * Size];

            // 4 staggered ashlar courses (64px each) with varied vertical joint offsets
            int[] rowOffsets = { 0, 52, 104, 28 };

            // Deterministic jagged masonry cracks (wrapped seamlessly)
            const int crackCount = 14;
            float[] cx0 = new float[crackCount];
            float[] cy0 = new float[crackCount];
            float[] cdx = new float[crackCount];
            float[] cdy = new float[crackCount];
            float[] cLen = new float[crackCount];

            for (int i = 0; i < crackCount; i++)
            {
                cx0[i] = Hash2D(i, 7, 64, 64, 503) * Size;
                cy0[i] = Hash2D(i, 9, 64, 64, 509) * Size;
                float angle = Hash2D(i, 11, 64, 64, 521) * Mathf.PI * 2f;
                cdx[i] = Mathf.Cos(angle);
                cdy[i] = Mathf.Sin(angle);
                cLen[i] = 18f + Hash2D(i, 13, 64, 64, 541) * 32f;
            }

            for (int y = 0; y < Size; y++)
            {
                float v = y / (float)Size;
                for (int x = 0; x < Size; x++)
                {
                    float u = x / (float)Size;

                    float warpX = (TileableFbm(u, v, 12, 12, 2, 401) - 0.5f) * 3.0f;
                    float warpY = (TileableFbm(u, v, 12, 12, 2, 409) - 0.5f) * 2.6f;

                    float wy = WrapCoord(y + warpY);
                    int row = ((int)wy) >> 6; // 4 rows of 64px
                    float localY = wy - row * 64f;

                    float wx = WrapCoord(x + rowOffsets[row & 3] + warpX);
                    int col = ((int)wx) >> 7; // 2 wide ashlar blocks of 128px per course
                    float localX = wx - col * 128f;

                    float distX = Mathf.Min(localX, 128f - localX);
                    float distY = Mathf.Min(localY, 64f - localY);
                    float edgeDist = Mathf.Min(distX, distY);

                    // Multi-scale rough basalt masonry grain and gothic soot mottling
                    float coarseRock = TileableFbm(u, v, 6, 6, 4, 431);
                    float fineRock = TileableFbm(u, v, 24, 24, 3, 449);
                    float sootMottle = TileableFbm(u, v, 4, 4, 3, 463);

                    float blockHash = Hash2D(col, row, 4, 4, 479);
                    float blockTone = (blockHash - 0.5f) * 0.12f;

                    float h = 0.66f + (coarseRock - 0.5f) * 0.22f + (fineRock - 0.5f) * 0.12f;
                    float lum = 0.64f + blockTone + (coarseRock - 0.5f) * 0.18f + (fineRock - 0.5f) * 0.10f;

                    // Recessed mortar lines and chiseled ashlar stone bevels
                    if (edgeDist < 2.6f)
                    {
                        float t = edgeDist / 2.6f;
                        h = Mathf.Lerp(0.08f, 0.22f, t);
                        lum = Mathf.Lerp(0.22f, 0.34f, t);
                    }
                    else if (edgeDist < 8.5f)
                    {
                        float bevelT = (edgeDist - 2.6f) / 5.9f;
                        h = Mathf.Lerp(0.22f, h, Smoothstep(0f, 1f, bevelT));
                        // Slight dusty chisel edge highlight and mortar grime transition
                        float chiselEdge = Mathf.Sin(bevelT * Mathf.PI) * 0.055f;
                        lum = Mathf.Lerp(0.42f, lum, Smoothstep(0f, 1f, bevelT)) + chiselEdge;
                    }

                    // Weathering hairline cracks
                    float crackMask = 0f;
                    for (int i = 0; i < crackCount; i++)
                    {
                        float d = WrappedPointToSegmentDist(
                            x + warpX * 1.4f, y + warpY * 1.4f,
                            cx0[i], cy0[i], cdx[i], cdy[i], cLen[i]);
                        if (d < 1.8f)
                        {
                            float c = 1f - d / 1.8f;
                            if (c > crackMask)
                                crackMask = c;
                        }
                    }

                    if (crackMask > 0f && edgeDist > 2.6f)
                    {
                        h -= crackMask * 0.26f;
                        lum -= crackMask * 0.26f;
                    }

                    // Gothic cathedral soot mottling
                    float soot = Smoothstep(0.42f, 0.90f, sootMottle);
                    lum *= Mathf.Lerp(1.04f, 0.72f, soot);

                    lum = Mathf.Clamp(lum, 0.14f, 0.92f);
                    // Subtle cool basalt-charcoal chromatic character (remains easy to tint)
                    float rCol = Mathf.Clamp01(lum * 0.98f);
                    float gCol = Mathf.Clamp01(lum * 0.99f);
                    float bCol = Mathf.Clamp01(lum * 1.03f);

                    int idx = y * Size + x;
                    height[idx] = Mathf.Clamp01(h);
                    albedo[idx] = new Color(rCol, gCol, bCol, 1f);
                }
            }

            _stoneAlbedo = CreateColorTexture("Proc_Stone_Albedo", albedo);
            _stoneNormal = BuildNormalMapFromHeight("Proc_Stone_Normal", height, 3.2f);
        }

        private static void BuildDeckFloorMaps()
        {
            Color[] albedo = new Color[Size * Size];
            float[] height = new float[Size * Size];

            for (int y = 0; y < Size; y++)
            {
                float v = y / (float)Size;
                int localY = y & 127; // 2x2 heavy foundry floor plates (128x128 each)

                for (int x = 0; x < Size; x++)
                {
                    float u = x / (float)Size;
                    int localX = x & 127;

                    float distX = Mathf.Min(localX, 128 - localX);
                    float distY = Mathf.Min(localY, 128 - localY);
                    float edgeDist = Mathf.Min(distX, distY);

                    float metalNoise = TileableFbm(u, v, 12, 12, 3, 601);
                    float oilGrime = TileableFbm(u, v, 4, 4, 3, 619);

                    float h = 0.48f + (metalNoise - 0.5f) * 0.05f;
                    float lum = 0.62f + (metalNoise - 0.5f) * 0.10f;

                    // Outer deep recessed seams between deck plates
                    if (edgeDist < 3.0f)
                    {
                        float t = edgeDist / 3.0f;
                        h = Mathf.Lerp(0.06f, 0.18f, t);
                        lum = Mathf.Lerp(0.18f, 0.28f, t);
                    }
                    else if (edgeDist < 10.0f)
                    {
                        // Heavy beveled perimeter frame of each steel deck tile
                        float frameT = (edgeDist - 3.0f) / 7.0f;
                        h = Mathf.Lerp(0.18f, 0.56f, Smoothstep(0f, 0.45f, frameT));
                        lum = Mathf.Lerp(0.40f, 0.70f, Smoothstep(0f, 0.45f, frameT));
                    }
                    else
                    {
                        // Inner recessed drainage seam cross-ribs through the plate center
                        float midDist = Mathf.Min(Mathf.Abs(localX - 64f), Mathf.Abs(localY - 64f));
                        if (midDist < 2.2f)
                        {
                            float mt = midDist / 2.2f;
                            h = Mathf.Lerp(0.20f, 0.44f, mt);
                            lum = Mathf.Lerp(0.28f, 0.50f, mt);
                        }
                        else
                        {
                            // Classic alternating 45-degree industrial diamond-plate tread ribs (16x16 sub-cells)
                            int subX = localX >> 4;
                            int subY = localY >> 4;
                            float cx = (localX & 15) - 7.5f;
                            float cy = (localY & 15) - 7.5f;

                            bool flip = ((subX + subY) & 1) == 1;
                            float rx = flip ? (cx + cy) * 0.7071f : (cx - cy) * 0.7071f;
                            float ry = flip ? (-cx + cy) * 0.7071f : (cx + cy) * 0.7071f;

                            // Elongated diamond/lozenge tread bump
                            float diamondMetric = Mathf.Abs(rx) / 5.4f + Mathf.Abs(ry) / 2.2f;
                            if (diamondMetric < 1.0f)
                            {
                                float tread = Smoothstep(1.0f, 0.25f, diamondMetric);
                                h += tread * 0.36f;
                                // Scuffed shiny steel crown on raised tread ribs
                                lum += tread * 0.19f;
                            }
                            else
                            {
                                // Subtle recessed grating groove background between treads
                                lum -= 0.05f;
                            }
                        }
                    }

                    // Recessed deck corner bolts inside the plate border
                    EvaluateDeckBolt(localX, localY, 7f, 7f, ref h, ref lum);
                    EvaluateDeckBolt(localX, localY, 121f, 7f, ref h, ref lum);
                    EvaluateDeckBolt(localX, localY, 7f, 121f, ref h, ref lum);
                    EvaluateDeckBolt(localX, localY, 121f, 121f, ref h, ref lum);

                    // Subtle industrial oil-grime mottling
                    float grimeMask = Smoothstep(0.45f, 0.88f, oilGrime);
                    lum *= Mathf.Lerp(1.04f, 0.74f, grimeMask);

                    lum = Mathf.Clamp(lum, 0.14f, 0.94f);
                    int idx = y * Size + x;
                    height[idx] = Mathf.Clamp01(h);
                    albedo[idx] = new Color(lum, lum, lum * 1.01f, 1f);
                }
            }

            _deckFloorAlbedo = CreateColorTexture("Proc_DeckFloor_Albedo", albedo);
            _deckFloorNormal = BuildNormalMapFromHeight("Proc_DeckFloor_Normal", height, 3.0f);
        }

        private static void EvaluateDeckBolt(float lx, float ly, float bx, float by, ref float height, ref float lum)
        {
            float dx = lx - bx;
            float dy = ly - by;
            float distSq = dx * dx + dy * dy;
            if (distSq > 16f)
                return;

            float dist = Mathf.Sqrt(distSq);
            if (dist < 2.6f)
            {
                float dome = 1f - (dist / 2.6f);
                height = Mathf.Max(height, 0.60f + dome * 0.26f);
                lum = Mathf.Min(0.90f, lum + 0.10f * dome);
            }
            else
            {
                float ring = 1f - (dist - 2.6f) / 1.4f;
                height -= ring * 0.12f;
                lum -= ring * 0.20f;
            }
        }

        private static void EvaluateHexCenter(
            float px, float py,
            float cx, float cy,
            int hashX, int hashY,
            ref float d1, ref float d2, ref float d3,
            ref int bestHashX, ref int bestHashY)
        {
            float dx = px - cx;
            float dy = py - cy;
            float d = Mathf.Sqrt(dx * dx + dy * dy);

            if (d < d1)
            {
                d3 = d2;
                d2 = d1;
                d1 = d;
                bestHashX = hashX;
                bestHashY = hashY;
            }
            else if (d < d2)
            {
                d3 = d2;
                d2 = d;
            }
            else if (d < d3)
            {
                d3 = d;
            }
        }

        private static Texture2D CreateColorTexture(string name, Color[] pixels)
        {
            Texture2D tex = new Texture2D(Size, Size, TextureFormat.RGBA32, true, false)
            {
                name = name,
                wrapMode = TextureWrapMode.Repeat,
                filterMode = FilterMode.Bilinear,
                anisoLevel = 4
            };
            tex.SetPixels(pixels);
            tex.Apply(true, false);
            return tex;
        }

        private static Texture2D BuildNormalMapFromHeight(string name, float[] height, float strength)
        {
            Color[] pixels = new Color[Size * Size];

            for (int y = 0; y < Size; y++)
            {
                int ym = (y - 1) & Mask;
                int yp = (y + 1) & Mask;

                for (int x = 0; x < Size; x++)
                {
                    int xm = (x - 1) & Mask;
                    int xp = (x + 1) & Mask;

                    float tl = height[ym * Size + xm];
                    float t  = height[ym * Size + x];
                    float tr = height[ym * Size + xp];
                    float l  = height[y  * Size + xm];
                    float r  = height[y  * Size + xp];
                    float bl = height[yp * Size + xm];
                    float b  = height[yp * Size + x];
                    float br = height[yp * Size + xp];

                    float dx = (tr + 2f * r + br) - (tl + 2f * l + bl);
                    float dy = (bl + 2f * b + br) - (tl + 2f * t + tr);

                    Vector3 normal = new Vector3(-dx * strength, -dy * strength, 1f).normalized;
                    // Alpha = 1.0f ensures identical unpacking across both DXT5nm RG-or-AG and RGB paths.
                    pixels[y * Size + x] = new Color(
                        normal.x * 0.5f + 0.5f,
                        normal.y * 0.5f + 0.5f,
                        normal.z * 0.5f + 0.5f,
                        1f);
                }
            }

            Texture2D tex = new Texture2D(Size, Size, TextureFormat.RGBA32, true, true)
            {
                name = name,
                wrapMode = TextureWrapMode.Repeat,
                filterMode = FilterMode.Bilinear,
                anisoLevel = 4
            };
            tex.SetPixels(pixels);
            tex.Apply(true, false);
            return tex;
        }

        private static float WrappedPointToSegmentDist(
            float px, float py,
            float ax, float ay,
            float dirX, float dirY,
            float length)
        {
            float dx = px - ax;
            float dy = py - ay;

            // Shortest toroidal delta across 256x256 tile wrap
            if (dx > Size * 0.5f) dx -= Size;
            else if (dx < -Size * 0.5f) dx += Size;

            if (dy > Size * 0.5f) dy -= Size;
            else if (dy < -Size * 0.5f) dy += Size;

            float proj = Mathf.Clamp(dx * dirX + dy * dirY, 0f, length);
            float rx = dx - dirX * proj;
            float ry = dy - dirY * proj;
            return Mathf.Sqrt(rx * rx + ry * ry);
        }

        private static float WrapCoord(float c)
        {
            float m = c % Size;
            if (m < 0f) m += Size;
            return m >= Size ? 0f : m;
        }

        private static float TileableFbm(float u, float v, int baseFreqX, int baseFreqY, int octaves, int seed)
        {
            float sum = 0f;
            float amp = 0.5f;
            float norm = 0f;
            int fx = baseFreqX;
            int fy = baseFreqY;

            for (int i = 0; i < octaves; i++)
            {
                sum += TileableNoise(u, v, fx, fy, seed + i * 37) * amp;
                norm += amp;
                fx <<= 1;
                fy <<= 1;
                amp *= 0.5f;
            }

            return norm > 0f ? sum / norm : 0f;
        }

        private static float TileableNoise(float u, float v, int freqX, int freqY, int seed)
        {
            float x = u * freqX;
            float y = v * freqY;
            int x0 = Mathf.FloorToInt(x);
            int y0 = Mathf.FloorToInt(y);
            float tx = Smoothstep(0f, 1f, x - x0);
            float ty = Smoothstep(0f, 1f, y - y0);

            float c00 = Hash2D(x0, y0, freqX, freqY, seed);
            float c10 = Hash2D(x0 + 1, y0, freqX, freqY, seed);
            float c01 = Hash2D(x0, y0 + 1, freqX, freqY, seed);
            float c11 = Hash2D(x0 + 1, y0 + 1, freqX, freqY, seed);

            float a = Mathf.Lerp(c00, c10, tx);
            float b = Mathf.Lerp(c01, c11, tx);
            return Mathf.Lerp(a, b, ty);
        }

        private static float Hash2D(int x, int y, int periodX, int periodY, int seed)
        {
            int wx = ((x % periodX) + periodX) % periodX;
            int wy = ((y % periodY) + periodY) % periodY;
            uint h = (uint)(wx * 374761393 + wy * 668265263 + seed * 1442695041);
            h = (h ^ (h >> 13)) * 1274126177u;
            h ^= h >> 16;
            return (h & 0x00FFFFFFu) / 16777215f;
        }

        private static float Smoothstep(float edge0, float edge1, float x)
        {
            if (Mathf.Approximately(edge0, edge1))
                return x < edge0 ? 0f : 1f;
            float t = Mathf.Clamp01((x - edge0) / (edge1 - edge0));
            return t * t * (3f - 2f * t);
        }
    }
}
