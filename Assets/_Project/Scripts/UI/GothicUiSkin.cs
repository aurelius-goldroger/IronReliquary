using UnityEngine;

namespace IronReliquary.UI
{
    /// <summary>
    /// Procedural Grimdark Gothic UI texture & 9-slice sprite generator for Iron Reliquary.
    /// Produces crisp wrought-iron frames, tarnished antique-brass borders, metallic sheen meters,
    /// tactical reticles, and radar emblems without requiring external art assets.
    /// </summary>
    public static class GothicUiSkin
    {
        private static Sprite _panelSprite;
        private static Sprite _buttonSprite;
        private static Sprite _meterFrameSprite;
        private static Sprite _meterFillSprite;
        private static Sprite _reticleSprite;
        private static Sprite _diamondSprite;
        private static Sprite _circleSprite;
        private static Sprite _radarBackdropSprite;
        private static Sprite _arrowSprite;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticCache()
        {
            _panelSprite = null;
            _buttonSprite = null;
            _meterFrameSprite = null;
            _meterFillSprite = null;
            _reticleSprite = null;
            _diamondSprite = null;
            _circleSprite = null;
            _radarBackdropSprite = null;
            _arrowSprite = null;
        }

        /// <summary>
        /// Dark wrought-iron panel (64x64, 9-slice border 14,14,14,14) with subtle metallic vertical
        /// gradient, antique-brass double border, dark inner recess, chamfered corners, and corner rivets.
        /// </summary>
        public static Sprite GetGothicPanelSprite()
        {
            if (_panelSprite != null)
                return _panelSprite;

            const int size = 64;
            Texture2D tex = CreateTexture("GothicPanel_64", size, size);
            Color[] pixels = new Color[size * size];

            Color outerRimDark = new Color(0.02f, 0.02f, 0.03f, 0.96f);
            Color brassBright = new Color(0.88f, 0.73f, 0.37f, 1.0f);
            Color brassMid = new Color(0.68f, 0.54f, 0.25f, 1.0f);
            Color brassDark = new Color(0.38f, 0.30f, 0.14f, 0.95f);
            Color recessDark = new Color(0.03f, 0.04f, 0.05f, 0.96f);
            Color ironTop = new Color(0.11f, 0.125f, 0.155f, 0.93f);
            Color ironBottom = new Color(0.045f, 0.052f, 0.068f, 0.94f);
            Color rivetSpec = new Color(0.98f, 0.88f, 0.56f, 1.0f);

            const int chamfer = 5;

            for (int y = 0; y < size; y++)
            {
                float v = (float)y / (size - 1);
                Color ironGrad = Color.Lerp(ironBottom, ironTop, v);
                // Subtle metallic horizontal sheen band near top
                float sheen = Mathf.Exp(-Mathf.Pow((v - 0.84f) * 7.5f, 2f)) * 0.035f;
                ironGrad.r += sheen;
                ironGrad.g += sheen;
                ironGrad.b += sheen * 1.15f;

                Color brassGrad = Color.Lerp(brassMid, brassBright, v);

                for (int x = 0; x < size; x++)
                {
                    int dx = Mathf.Min(x, size - 1 - x);
                    int dy = Mathf.Min(y, size - 1 - y);
                    int edgeDist = Mathf.Min(dx, dy);
                    int cornerSum = dx + dy;

                    // Angular gothic corner chamfer
                    if (cornerSum < chamfer)
                    {
                        pixels[y * size + x] = Color.clear;
                        continue;
                    }

                    Color col = ironGrad;

                    // Outer dark bevel rim & chamfer edge
                    if (edgeDist == 0 || cornerSum == chamfer)
                    {
                        col = outerRimDark;
                    }
                    // Outer antique-brass double border (2px)
                    else if (edgeDist == 1 || edgeDist == 2 || cornerSum == chamfer + 1 || cornerSum == chamfer + 2)
                    {
                        col = edgeDist == 1 || cornerSum == chamfer + 1 ? brassGrad : brassMid;
                    }
                    // Dark recessed iron channel between double borders
                    else if (edgeDist == 3 || edgeDist == 4 || cornerSum == chamfer + 3)
                    {
                        col = recessDark;
                    }
                    // Inner fine tarnished-brass trim line
                    else if (edgeDist == 5 || cornerSum == chamfer + 4)
                    {
                        col = brassDark;
                    }
                    // Inner subtle dark shadow just inside trim
                    else if (edgeDist == 6)
                    {
                        col = Color.Lerp(ironGrad, recessDark, 0.45f);
                    }

                    // Gothic corner notches / reinforcement brackets inside 14px corner border
                    bool inCornerBracket = (dx <= 11 && dy <= 11) && (dx >= 6 && dy >= 6);
                    if (inCornerBracket)
                    {
                        // Small corner steel plate & rivet at (8,8) from each corner
                        if ((dx == 11 && dy <= 9) || (dy == 11 && dx <= 9))
                        {
                            col = brassDark;
                        }
                        else if (dx == 8 && dy == 8)
                        {
                            col = rivetSpec;
                        }
                        else if ((dx == 9 && dy == 8) || (dx == 8 && dy == 7))
                        {
                            col = outerRimDark;
                        }
                        else if ((dx == 7 && dy == 8) || (dx == 8 && dy == 9))
                        {
                            col = brassMid;
                        }
                    }

                    pixels[y * size + x] = col;
                }
            }

            tex.SetPixels(pixels);
            tex.Apply(false, true);

            _panelSprite = Sprite.Create(
                tex,
                new Rect(0f, 0f, size, size),
                new Vector2(0.5f, 0.5f),
                100f,
                0,
                SpriteMeshType.FullRect,
                new Vector4(14f, 14f, 14f, 14f));
            _panelSprite.hideFlags = HideFlags.HideAndDontSave;
            return _panelSprite;
        }

        /// <summary>
        /// Stylish beveled armored button (64x64, 9-slice border 12,12,12,12) with bright metallic
        /// gold-tinted edge, chamfered corners, and crisp inner highlight line designed to multiply
        /// cleanly with any Image.color tint.
        /// </summary>
        public static Sprite GetGothicButtonSprite()
        {
            if (_buttonSprite != null)
                return _buttonSprite;

            const int size = 64;
            Texture2D tex = CreateTexture("GothicButton_64", size, size);
            Color[] pixels = new Color[size * size];

            const int chamfer = 4;

            for (int y = 0; y < size; y++)
            {
                float v = (float)y / (size - 1);
                // Metallic armored plate gradient (white-neutral so Image.color tints cleanly)
                float bodyVal = Mathf.Lerp(0.62f, 0.88f, v);
                // Specular top bevel sheen
                if (v > 0.78f)
                    bodyVal += (v - 0.78f) * 0.45f;
                bodyVal = Mathf.Clamp01(bodyVal);

                Color bodyCol = new Color(bodyVal, bodyVal, bodyVal * 1.02f, 0.96f);
                Color goldEdge = Color.Lerp(new Color(0.86f, 0.78f, 0.58f, 1f), new Color(1.0f, 0.96f, 0.82f, 1f), v);
                Color innerHi = new Color(0.98f, 0.95f, 0.88f, 0.95f);
                Color innerLo = new Color(0.24f, 0.24f, 0.26f, 0.96f);
                Color outerDark = new Color(0.08f, 0.08f, 0.10f, 0.98f);

                for (int x = 0; x < size; x++)
                {
                    int dx = Mathf.Min(x, size - 1 - x);
                    int dy = Mathf.Min(y, size - 1 - y);
                    int edgeDist = Mathf.Min(dx, dy);
                    int cornerSum = dx + dy;

                    if (cornerSum < chamfer)
                    {
                        pixels[y * size + x] = Color.clear;
                        continue;
                    }

                    Color col = bodyCol;

                    if (edgeDist == 0 || cornerSum == chamfer)
                    {
                        col = outerDark;
                    }
                    else if (edgeDist == 1 || edgeDist == 2 || cornerSum == chamfer + 1)
                    {
                        col = goldEdge;
                    }
                    else if (edgeDist == 3 || cornerSum == chamfer + 2)
                    {
                        col = innerLo;
                    }
                    else if (edgeDist == 4)
                    {
                        // Top & left crisp inner highlight line, bottom & right recessed shadow
                        bool isTopOrLeft = (y >= size - 5) || (x <= 4);
                        col = isTopOrLeft ? innerHi : Color.Lerp(bodyCol, innerLo, 0.45f);
                    }

                    // Corner rivets inside 12px border
                    if (dx == 7 && dy == 7)
                    {
                        col = innerHi;
                    }
                    else if ((dx == 8 && dy == 7) || (dx == 7 && dy == 6))
                    {
                        col = innerLo;
                    }

                    pixels[y * size + x] = col;
                }
            }

            tex.SetPixels(pixels);
            tex.Apply(false, true);

            _buttonSprite = Sprite.Create(
                tex,
                new Rect(0f, 0f, size, size),
                new Vector2(0.5f, 0.5f),
                100f,
                0,
                SpriteMeshType.FullRect,
                new Vector4(12f, 12f, 12f, 12f));
            _buttonSprite.hideFlags = HideFlags.HideAndDontSave;
            return _buttonSprite;
        }

        /// <summary>
        /// Sleek recessed metallic gauge housing (64x24, 9-slice border 6,6,6,6) with sharp iron-brass border.
        /// </summary>
        public static Sprite GetMeterFrameSprite()
        {
            if (_meterFrameSprite != null)
                return _meterFrameSprite;

            const int w = 64;
            const int h = 24;
            Texture2D tex = CreateTexture("GothicMeterFrame_64x24", w, h);
            Color[] pixels = new Color[w * h];

            Color outerShadow = new Color(0.02f, 0.02f, 0.03f, 0.96f);
            Color ironEdgeTop = new Color(0.62f, 0.53f, 0.34f, 0.95f);
            Color ironEdgeBot = new Color(0.34f, 0.30f, 0.22f, 0.95f);
            Color wellTop = new Color(0.035f, 0.040f, 0.052f, 0.94f);
            Color wellBot = new Color(0.075f, 0.085f, 0.105f, 0.92f);

            for (int y = 0; y < h; y++)
            {
                float v = (float)y / (h - 1);
                Color wellCol = Color.Lerp(wellBot, wellTop, v);
                Color edgeCol = Color.Lerp(ironEdgeBot, ironEdgeTop, v);

                for (int x = 0; x < w; x++)
                {
                    int dx = Mathf.Min(x, w - 1 - x);
                    int dy = Mathf.Min(y, h - 1 - y);
                    int edgeDist = Mathf.Min(dx, dy);
                    int cornerSum = dx + dy;

                    if (cornerSum < 2)
                    {
                        pixels[y * w + x] = Color.clear;
                        continue;
                    }

                    Color col = wellCol;
                    if (edgeDist == 0 || cornerSum == 2)
                    {
                        col = outerShadow;
                    }
                    else if (edgeDist == 1 || cornerSum == 3)
                    {
                        col = edgeCol;
                    }
                    else if (edgeDist == 2)
                    {
                        col = outerShadow;
                    }

                    pixels[y * w + x] = col;
                }
            }

            tex.SetPixels(pixels);
            tex.Apply(false, true);

            _meterFrameSprite = Sprite.Create(
                tex,
                new Rect(0f, 0f, w, h),
                new Vector2(0.5f, 0.5f),
                100f,
                0,
                SpriteMeshType.FullRect,
                new Vector4(6f, 6f, 6f, 6f));
            _meterFrameSprite.hideFlags = HideFlags.HideAndDontSave;
            return _meterFrameSprite;
        }

        /// <summary>
        /// Crisp horizontally-fillable bar texture with subtle vertical metallic sheen gradient
        /// so telemetry bars look glossy and tactile under any Image.color tint.
        /// </summary>
        public static Sprite GetMeterFillSprite()
        {
            if (_meterFillSprite != null)
                return _meterFillSprite;

            const int w = 64;
            const int h = 16;
            Texture2D tex = CreateTexture("GothicMeterFill_64x16", w, h);
            Color[] pixels = new Color[w * h];

            for (int y = 0; y < h; y++)
            {
                float v = (float)y / (h - 1);
                // Glossy metallic bar profile: dark bottom edge, smooth body, bright upper specular band
                float lum = Mathf.Lerp(0.68f, 0.94f, v);
                float highlight = Mathf.Exp(-Mathf.Pow((v - 0.78f) * 6.5f, 2f)) * 0.24f;
                lum = Mathf.Clamp01(lum + highlight);

                if (y == 0)
                    lum *= 0.62f;
                else if (y == h - 1)
                    lum = Mathf.Min(1f, lum + 0.08f);

                for (int x = 0; x < w; x++)
                {
                    // Subtle micro-rib texture so high-energy gauges feel forged/machined
                    float rib = ((x + y) % 8 == 0) ? 0.965f : 1.0f;
                    float finalLum = lum * rib;
                    pixels[y * w + x] = new Color(finalLum, finalLum, finalLum, 1f);
                }
            }

            tex.SetPixels(pixels);
            tex.Apply(false, true);

            _meterFillSprite = Sprite.Create(
                tex,
                new Rect(0f, 0f, w, h),
                new Vector2(0.5f, 0.5f),
                100f);
            _meterFillSprite.hideFlags = HideFlags.HideAndDontSave;
            return _meterFillSprite;
        }

        /// <summary>
        /// High-precision sci-fi/gothic tactical crosshair (64x64, transparent bg):
        /// sharp outer brackets, precision center dot, and angular range ticks with subtle dark halo.
        /// </summary>
        public static Sprite GetReticleSprite()
        {
            if (_reticleSprite != null)
                return _reticleSprite;

            const int size = 64;
            Texture2D tex = CreateTexture("GothicReticle_64", size, size);
            bool[] bright = new bool[size * size];
            Color[] pixels = new Color[size * size];

            float center = (size - 1) * 0.5f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = x - center;
                    float dy = y - center;
                    float ax = Mathf.Abs(dx);
                    float ay = Mathf.Abs(dy);
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);

                    bool draw = false;

                    // Precision center dot
                    if (dist <= 1.65f)
                        draw = true;

                    // Cardinal range ticks (clean gap around center for sight clarity)
                    if (ay <= 0.85f && ax >= 7.5f && ax <= 15.5f)
                        draw = true;
                    if (ax <= 0.85f && ay >= 7.5f && ay <= 15.5f)
                        draw = true;

                    // Outer gothic sight brackets (left & right curved/angular arcs at x ~ 22..25)
                    if (ax >= 21.5f && ax <= 23.4f && ay <= 10.5f)
                        draw = true;
                    // Bracket inward gothic hooks
                    if (ay >= 9.5f && ay <= 11.2f && ax >= 18.0f && ax <= 23.4f)
                        draw = true;

                    // Subtle diagonal range pips (45-degree gothic corner ticks)
                    if (Mathf.Abs(ax - ay) <= 0.9f && dist >= 16.5f && dist <= 20.5f)
                        draw = true;

                    // Top vertical stadia pip
                    if (ax <= 0.85f && dy >= 20.5f && dy <= 25.5f)
                        draw = true;

                    bright[y * size + x] = draw;
                }
            }

            // Render crisp white strokes + 1px dark contrast halo so reticle reads over bright skies & blasts
            Color strokeCol = new Color(0.98f, 0.96f, 0.90f, 0.96f);
            Color haloCol = new Color(0.02f, 0.02f, 0.03f, 0.65f);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    if (bright[y * size + x])
                    {
                        pixels[y * size + x] = strokeCol;
                        continue;
                    }

                    bool hasNeighbor = false;
                    for (int oy = -1; oy <= 1 && !hasNeighbor; oy++)
                    {
                        int ny = y + oy;
                        if (ny < 0 || ny >= size) continue;
                        for (int ox = -1; ox <= 1; ox++)
                        {
                            int nx = x + ox;
                            if (nx < 0 || nx >= size) continue;
                            if (bright[ny * size + nx])
                            {
                                hasNeighbor = true;
                                break;
                            }
                        }
                    }

                    pixels[y * size + x] = hasNeighbor ? haloCol : Color.clear;
                }
            }

            tex.SetPixels(pixels);
            tex.Apply(false, true);

            _reticleSprite = Sprite.Create(
                tex,
                new Rect(0f, 0f, size, size),
                new Vector2(0.5f, 0.5f),
                100f);
            _reticleSprite.hideFlags = HideFlags.HideAndDontSave;
            return _reticleSprite;
        }

        /// <summary>
        /// Crisp gothic diamond/lozenge emblem (32x32) for Beacon indicators, Radar blips, and Hitmarker crits.
        /// </summary>
        public static Sprite GetDiamondSprite()
        {
            if (_diamondSprite != null)
                return _diamondSprite;

            const int size = 32;
            Texture2D tex = CreateTexture("GothicDiamond_32", size, size);
            Color[] pixels = new Color[size * size];

            float center = (size - 1) * 0.5f;
            float outerRadius = 13.5f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = x - center;
                    float dy = y - center;
                    float manhattan = Mathf.Abs(dx) + Mathf.Abs(dy);

                    if (manhattan > outerRadius + 1.0f)
                    {
                        pixels[y * size + x] = Color.clear;
                        continue;
                    }

                    float alpha = Mathf.Clamp01(outerRadius + 0.6f - manhattan);
                    if (manhattan > outerRadius - 1.5f)
                    {
                        // Crisp dark metallic outer rim
                        pixels[y * size + x] = new Color(0.14f, 0.14f, 0.16f, alpha);
                    }
                    else
                    {
                        // Faceted gem/lozenge bevel shading (upper-left brighter)
                        float facet = 0.82f + (dy - dx) / (outerRadius * 4.5f);
                        float coreBoost = manhattan < 5.5f ? 0.14f : 0f;
                        float lum = Mathf.Clamp01(facet + coreBoost);
                        pixels[y * size + x] = new Color(lum, lum, lum, alpha);
                    }
                }
            }

            tex.SetPixels(pixels);
            tex.Apply(false, true);

            _diamondSprite = Sprite.Create(
                tex,
                new Rect(0f, 0f, size, size),
                new Vector2(0.5f, 0.5f),
                100f);
            _diamondSprite.hideFlags = HideFlags.HideAndDontSave;
            return _diamondSprite;
        }

        /// <summary>
        /// Smooth anti-aliased circle (32x32) for radar ring accents and 7v7 unit blips.
        /// </summary>
        public static Sprite GetCircleSprite()
        {
            if (_circleSprite != null)
                return _circleSprite;

            const int size = 32;
            Texture2D tex = CreateTexture("GothicCircle_32", size, size);
            Color[] pixels = new Color[size * size];

            float center = (size - 1) * 0.5f;
            float radius = 13.5f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = x - center;
                    float dy = y - center;
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);
                    float alpha = Mathf.Clamp01(radius + 0.7f - dist);

                    if (alpha <= 0.001f)
                    {
                        pixels[y * size + x] = Color.clear;
                        continue;
                    }

                    // Subtle specular highlight toward upper-left
                    float shade = dist > radius - 1.6f
                        ? 0.45f
                        : Mathf.Clamp01(0.86f + (dy - dx) * 0.015f);
                    pixels[y * size + x] = new Color(shade, shade, shade, alpha);
                }
            }

            tex.SetPixels(pixels);
            tex.Apply(false, true);

            _circleSprite = Sprite.Create(
                tex,
                new Rect(0f, 0f, size, size),
                new Vector2(0.5f, 0.5f),
                100f);
            _circleSprite.hideFlags = HideFlags.HideAndDontSave;
            return _circleSprite;
        }

        /// <summary>
        /// Tactical gothic circular radar scope (128x128) with tarnished-brass bezel,
        /// concentric range rings, and subtle cardinal gridlines.
        /// </summary>
        public static Sprite GetRadarBackdropSprite()
        {
            if (_radarBackdropSprite != null)
                return _radarBackdropSprite;

            const int size = 128;
            Texture2D tex = CreateTexture("GothicRadarScope_128", size, size);
            Color[] pixels = new Color[size * size];

            float center = (size - 1) * 0.5f;
            float outerR = 61.5f;

            Color bgInner = new Color(0.05f, 0.065f, 0.085f, 0.88f);
            Color bgOuter = new Color(0.03f, 0.04f, 0.055f, 0.92f);
            Color brassRim = new Color(0.84f, 0.69f, 0.34f, 0.96f);
            Color darkRim = new Color(0.02f, 0.02f, 0.03f, 0.98f);
            Color gridCol = new Color(0.55f, 0.48f, 0.30f, 0.28f);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = x - center;
                    float dy = y - center;
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);

                    if (dist > outerR + 1.2f)
                    {
                        pixels[y * size + x] = Color.clear;
                        continue;
                    }

                    float alpha = Mathf.Clamp01(outerR + 0.8f - dist);
                    Color col;

                    if (dist >= outerR - 1.2f)
                    {
                        col = darkRim;
                        col.a *= alpha;
                    }
                    else if (dist >= outerR - 3.6f)
                    {
                        col = brassRim;
                    }
                    else if (dist >= outerR - 5.2f)
                    {
                        col = darkRim;
                    }
                    else
                    {
                        float t = dist / outerR;
                        col = Color.Lerp(bgInner, bgOuter, t);

                        // Concentric range rings at 33% and 66%
                        bool onRing = Mathf.Abs(dist - outerR * 0.33f) <= 0.75f ||
                                      Mathf.Abs(dist - outerR * 0.66f) <= 0.75f;
                        // Cardinal crosshair lines
                        bool onAxis = (Mathf.Abs(dx) <= 0.65f || Mathf.Abs(dy) <= 0.65f) && dist > 6f;

                        if (onRing || onAxis)
                            col = Color.Lerp(col, gridCol, gridCol.a + 0.15f);
                    }

                    pixels[y * size + x] = col;
                }
            }

            tex.SetPixels(pixels);
            tex.Apply(false, true);

            _radarBackdropSprite = Sprite.Create(
                tex,
                new Rect(0f, 0f, size, size),
                new Vector2(0.5f, 0.5f),
                100f);
            _radarBackdropSprite.hideFlags = HideFlags.HideAndDontSave;
            return _radarBackdropSprite;
        }

        /// <summary>
        /// Sharp gothic directional chevron arrow (32x32, pointing +Y) for the player's radar heading.
        /// </summary>
        public static Sprite GetArrowSprite()
        {
            if (_arrowSprite != null)
                return _arrowSprite;

            const int size = 32;
            Texture2D tex = CreateTexture("GothicArrow_32", size, size);
            Color[] pixels = new Color[size * size];

            float center = (size - 1) * 0.5f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float nx = (x - center) / 13f; // -1..1
                    float ny = (y - center) / 13f; // -1..1

                    // Sleek chevron arrowhead pointing UP (+ny)
                    float halfWidthAtY = (0.95f - ny) * 0.56f;
                    float tailNotchY = -0.35f - Mathf.Abs(nx) * 0.55f;

                    bool inside = ny <= 0.95f && ny >= tailNotchY && Mathf.Abs(nx) <= halfWidthAtY;
                    bool border = inside && (
                        Mathf.Abs(nx) >= halfWidthAtY - 0.14f ||
                        ny <= tailNotchY + 0.14f ||
                        ny >= 0.80f);

                    if (!inside)
                    {
                        pixels[y * size + x] = Color.clear;
                    }
                    else if (border)
                    {
                        pixels[y * size + x] = new Color(0.18f, 0.14f, 0.06f, 0.98f);
                    }
                    else
                    {
                        float shade = Mathf.Clamp01(0.86f + ny * 0.16f - Mathf.Abs(nx) * 0.12f);
                        pixels[y * size + x] = new Color(shade, shade, shade, 1f);
                    }
                }
            }

            tex.SetPixels(pixels);
            tex.Apply(false, true);

            _arrowSprite = Sprite.Create(
                tex,
                new Rect(0f, 0f, size, size),
                new Vector2(0.5f, 0.5f),
                100f);
            _arrowSprite.hideFlags = HideFlags.HideAndDontSave;
            return _arrowSprite;
        }

        private static Texture2D CreateTexture(string name, int width, int height)
        {
            Texture2D tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
            tex.name = name;
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.hideFlags = HideFlags.HideAndDontSave;
            return tex;
        }
    }
}
