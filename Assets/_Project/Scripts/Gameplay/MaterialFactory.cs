using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace IronReliquary.Gameplay
{
    /// <summary>
    /// Creates and caches lightweight render-pipeline-safe PBR materials (URP or Built-in RP)
    /// with GPU Instancing enabled (optimal for 14 geometric mechs on Desktop and future Android).
    /// Strictly enforces pipeline-compatible shader selection so URP shaders are never bound
    /// under Built-in RP and Built-in Standard is never bound under URP.
    /// </summary>
    public static class MaterialFactory
    {
        private static readonly Dictionary<string, Material> Cache = new Dictionary<string, Material>();
        private static Shader _registeredLitShader;
        private static Shader _registeredUnlitShader;

        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int LegacyColorId = Shader.PropertyToID("_Color");
        private static readonly int BaseMapId = Shader.PropertyToID("_BaseMap");
        private static readonly int MainTexId = Shader.PropertyToID("_MainTex");
        private static readonly int BumpMapId = Shader.PropertyToID("_BumpMap");
        private static readonly int BumpScaleId = Shader.PropertyToID("_BumpScale");
        private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");
        private static readonly int EmissionMapId = Shader.PropertyToID("_EmissionMap");
        private static readonly int MetallicId = Shader.PropertyToID("_Metallic");
        private static readonly int SmoothnessId = Shader.PropertyToID("_Smoothness");
        private static readonly int GlossinessId = Shader.PropertyToID("_Glossiness");

        private static readonly int SurfaceId = Shader.PropertyToID("_Surface");
        private static readonly int BlendId = Shader.PropertyToID("_Blend");
        private static readonly int AlphaClipId = Shader.PropertyToID("_AlphaClip");
        private static readonly int ModeId = Shader.PropertyToID("_Mode");
        private static readonly int SrcBlendId = Shader.PropertyToID("_SrcBlend");
        private static readonly int DstBlendId = Shader.PropertyToID("_DstBlend");
        private static readonly int SrcBlendAlphaId = Shader.PropertyToID("_SrcBlendAlpha");
        private static readonly int DstBlendAlphaId = Shader.PropertyToID("_DstBlendAlpha");
        private static readonly int ZWriteId = Shader.PropertyToID("_ZWrite");

        private static readonly int SunDiskId = Shader.PropertyToID("_SunDisk");
        private static readonly int SunSizeId = Shader.PropertyToID("_SunSize");
        private static readonly int SunSizeConvergenceId = Shader.PropertyToID("_SunSizeConvergence");
        private static readonly int AtmosphereThicknessId = Shader.PropertyToID("_AtmosphereThickness");
        private static readonly int SkyTintId = Shader.PropertyToID("_SkyTint");
        private static readonly int GroundColorId = Shader.PropertyToID("_GroundColor");
        private static readonly int ExposureId = Shader.PropertyToID("_Exposure");

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticCache()
        {
            Cache.Clear();
            _registeredLitShader = null;
            _registeredUnlitShader = null;
        }

        /// <summary>
        /// Returns true only when Universal Render Pipeline is actively assigned as the current
        /// render pipeline. Prevents selecting installed-but-inactive URP shaders under Built-in RP.
        /// </summary>
        public static bool IsUrpActive()
        {
            RenderPipelineAsset currentPipeline = GraphicsSettings.currentRenderPipeline;
            return currentPipeline != null
                && currentPipeline.GetType().Name.Contains("Universal");
        }

        public static void RegisterShaders(Shader litShader, Shader unlitShader)
        {
            if (litShader != null) _registeredLitShader = litShader;
            if (unlitShader != null) _registeredUnlitShader = unlitShader;
        }

        public static Material GetOpaque(string key, Color color, float metallic = 0.35f, float smoothness = 0.45f)
        {
            if (Cache.TryGetValue(key, out Material cached) && cached != null)
                return cached;

            Shader shader = FindLitShader();
            Material mat = new Material(shader)
            {
                name = $"Mat_{key}",
                enableInstancing = true
            };
            SetColor(mat, color);
            if (mat.HasProperty(MetallicId)) mat.SetFloat(MetallicId, metallic);
            if (mat.HasProperty(SmoothnessId)) mat.SetFloat(SmoothnessId, smoothness);
            if (mat.HasProperty(GlossinessId)) mat.SetFloat(GlossinessId, smoothness);

            Cache[key] = mat;
            return mat;
        }

        public static Material GetTexturedOpaque(
            string key,
            Color tint,
            Texture2D albedo,
            Texture2D normal,
            float metallic = 0.45f,
            float smoothness = 0.48f,
            Vector2? tiling = null,
            float bumpScale = 1.0f)
        {
            if (Cache.TryGetValue(key, out Material cached) && cached != null)
                return cached;

            Shader shader = FindLitShader();
            Material mat = new Material(shader)
            {
                name = $"Mat_{key}",
                enableInstancing = true
            };

            SetColor(mat, tint);
            if (mat.HasProperty(MetallicId)) mat.SetFloat(MetallicId, metallic);
            if (mat.HasProperty(SmoothnessId)) mat.SetFloat(SmoothnessId, smoothness);
            if (mat.HasProperty(GlossinessId)) mat.SetFloat(GlossinessId, smoothness);

            Vector2 scale = tiling ?? Vector2.one;

            if (albedo != null)
            {
                if (mat.HasProperty(BaseMapId))
                {
                    mat.SetTexture(BaseMapId, albedo);
                    mat.SetTextureScale(BaseMapId, scale);
                }
                if (mat.HasProperty(MainTexId))
                {
                    mat.SetTexture(MainTexId, albedo);
                    mat.SetTextureScale(MainTexId, scale);
                }
                if (mat.HasProperty(BaseMapId) || mat.HasProperty(MainTexId))
                    mat.mainTextureScale = scale;
            }
            else if (mat.HasProperty(BaseMapId) || mat.HasProperty(MainTexId))
            {
                if (mat.HasProperty(BaseMapId)) mat.SetTextureScale(BaseMapId, scale);
                if (mat.HasProperty(MainTexId)) mat.SetTextureScale(MainTexId, scale);
                mat.mainTextureScale = scale;
            }

            if (normal != null && mat.HasProperty(BumpMapId))
            {
                mat.SetTexture(BumpMapId, normal);
                mat.SetTextureScale(BumpMapId, scale);
                mat.EnableKeyword("_NORMALMAP");
                if (mat.HasProperty(BumpScaleId))
                    mat.SetFloat(BumpScaleId, bumpScale);
            }

            Cache[key] = mat;
            return mat;
        }

        public static Material GetEmissive(string key, Color color, float intensity = 2.0f)
        {
            if (Cache.TryGetValue(key, out Material cached) && cached != null)
                return cached;

            Material mat = CreateEmissiveInstance($"Mat_{key}", color, intensity);
            Cache[key] = mat;
            return mat;
        }

        public static Material CreateEmissiveInstance(string name, Color color, float intensity = 2.0f)
        {
            Shader shader = FindLitShader();
            Material mat = new Material(shader)
            {
                name = name,
                enableInstancing = true
            };
            SetColor(mat, color);
            if (mat.HasProperty(EmissionColorId))
            {
                mat.EnableKeyword("_EMISSION");
                mat.SetColor(EmissionColorId, color * intensity);
            }
            return mat;
        }

        public static Material CreateTransparentInstance(string name, Color color, float emissionIntensity = 1.1f)
        {
            Shader shader = FindTransparentShader(preferLit: false);

            Material mat = new Material(shader)
            {
                name = name,
                enableInstancing = true
            };

            SetColor(mat, color);
            ConfigureTransparent(mat);

            if (mat.HasProperty(EmissionColorId))
            {
                mat.EnableKeyword("_EMISSION");
                mat.SetColor(EmissionColorId, new Color(color.r, color.g, color.b, 1f) * emissionIntensity);
            }
            return mat;
        }

        public static Material CreateShieldInstance(string name, Color color, Texture2D hexTex, float emissionIntensity = 1.6f)
        {
            Shader shader = FindTransparentShader(preferLit: true);

            Material mat = new Material(shader)
            {
                name = name,
                enableInstancing = true
            };

            SetColor(mat, color);
            if (mat.HasProperty(MetallicId)) mat.SetFloat(MetallicId, 0f);
            if (mat.HasProperty(SmoothnessId)) mat.SetFloat(SmoothnessId, 0.25f);
            if (mat.HasProperty(GlossinessId)) mat.SetFloat(GlossinessId, 0.25f);

            ConfigureTransparent(mat);

            Vector2 shieldTiling = new Vector2(6f, 6f);
            if (hexTex != null)
            {
                if (mat.HasProperty(BaseMapId))
                {
                    mat.SetTexture(BaseMapId, hexTex);
                    mat.SetTextureScale(BaseMapId, shieldTiling);
                }
                if (mat.HasProperty(MainTexId))
                {
                    mat.SetTexture(MainTexId, hexTex);
                    mat.SetTextureScale(MainTexId, shieldTiling);
                }
                if (mat.HasProperty(BaseMapId) || mat.HasProperty(MainTexId))
                    mat.mainTextureScale = shieldTiling;
                if (mat.HasProperty(EmissionMapId))
                {
                    mat.SetTexture(EmissionMapId, hexTex);
                    mat.SetTextureScale(EmissionMapId, shieldTiling);
                }
            }

            if (mat.HasProperty(EmissionColorId))
            {
                mat.EnableKeyword("_EMISSION");
                mat.SetColor(EmissionColorId, new Color(color.r, color.g, color.b, 1f) * emissionIntensity);
            }

            return mat;
        }

        public static Material CreateProceduralSkyboxMaterial()
        {
            Shader shader = Shader.Find("Skybox/Procedural");
            if (shader == null || !shader.isSupported)
                return null;

            Material mat = new Material(shader)
            {
                name = "Mat_FoundryBasilica_Skybox"
            };

            if (mat.HasProperty(SunDiskId))
            {
                mat.SetFloat(SunDiskId, 1f); // Simple sun disk
                mat.DisableKeyword("_SUNDISK_NONE");
                mat.EnableKeyword("_SUNDISK_SIMPLE");
                mat.DisableKeyword("_SUNDISK_HIGH_QUALITY");
            }
            if (mat.HasProperty(SunSizeId)) mat.SetFloat(SunSizeId, 0.035f);
            if (mat.HasProperty(SunSizeConvergenceId)) mat.SetFloat(SunSizeConvergenceId, 6.0f);
            if (mat.HasProperty(AtmosphereThicknessId)) mat.SetFloat(AtmosphereThicknessId, 1.22f);
            if (mat.HasProperty(SkyTintId)) mat.SetColor(SkyTintId, new Color(0.17f, 0.21f, 0.28f, 1f));
            if (mat.HasProperty(GroundColorId)) mat.SetColor(GroundColorId, new Color(0.28f, 0.16f, 0.09f, 1f));
            if (mat.HasProperty(ExposureId)) mat.SetFloat(ExposureId, 0.85f);

            return mat;
        }

        public static void SetMaterialColorAndEmission(Material mat, Color color, Color emission)
        {
            if (mat == null)
                return;

            SetColor(mat, color);
            if (mat.HasProperty(EmissionColorId))
            {
                mat.EnableKeyword("_EMISSION");
                mat.SetColor(EmissionColorId, emission);
            }
        }

        private static bool IsShaderCompatible(Shader shader, bool urpActive)
        {
            if (shader == null || !shader.isSupported)
                return false;

            string shaderName = shader.name;
            if (string.IsNullOrEmpty(shaderName))
                return false;

            if (shaderName.StartsWith("Hidden/", StringComparison.Ordinal))
                return false;

            bool isUrpShader = shaderName.StartsWith("Universal Render Pipeline/", StringComparison.Ordinal);
            bool isBuiltinStandard = string.Equals(shaderName, "Standard", StringComparison.Ordinal)
                || shaderName.StartsWith("Standard ", StringComparison.Ordinal)
                || shaderName.StartsWith("Legacy Shaders/", StringComparison.Ordinal);

            if (urpActive)
                return !isBuiltinStandard;

            return !isUrpShader;
        }

        private static Shader TryFindCompatibleShader(string shaderName, bool urpActive)
        {
            Shader shader = Shader.Find(shaderName);
            return IsShaderCompatible(shader, urpActive) ? shader : null;
        }

        private static Shader FindLitShader()
        {
            bool urpActive = IsUrpActive();

            if (IsShaderCompatible(_registeredLitShader, urpActive))
                return _registeredLitShader;

            if (urpActive)
            {
                Shader shader = TryFindCompatibleShader("Universal Render Pipeline/Lit", true);
                if (shader != null) return shader;
                shader = TryFindCompatibleShader("Universal Render Pipeline/Simple Lit", true);
                if (shader != null) return shader;
                shader = TryFindCompatibleShader("Universal Render Pipeline/Unlit", true);
                if (shader != null) return shader;
            }
            else
            {
                Shader shader = TryFindCompatibleShader("Standard", false);
                if (shader != null) return shader;
                shader = TryFindCompatibleShader("Legacy Shaders/Diffuse", false);
                if (shader != null) return shader;
            }

            return Shader.Find("Sprites/Default");
        }

        private static Shader FindTransparentShader(bool preferLit)
        {
            bool urpActive = IsUrpActive();

            if (urpActive)
            {
                if (preferLit)
                {
                    if (IsShaderCompatible(_registeredLitShader, true))
                        return _registeredLitShader;
                    Shader shader = TryFindCompatibleShader("Universal Render Pipeline/Lit", true);
                    if (shader != null) return shader;
                    if (IsShaderCompatible(_registeredUnlitShader, true))
                        return _registeredUnlitShader;
                    shader = TryFindCompatibleShader("Universal Render Pipeline/Unlit", true);
                    if (shader != null) return shader;
                    shader = TryFindCompatibleShader("Universal Render Pipeline/Simple Lit", true);
                    if (shader != null) return shader;
                }
                else
                {
                    if (IsShaderCompatible(_registeredUnlitShader, true))
                        return _registeredUnlitShader;
                    Shader shader = TryFindCompatibleShader("Universal Render Pipeline/Unlit", true);
                    if (shader != null) return shader;
                    if (IsShaderCompatible(_registeredLitShader, true))
                        return _registeredLitShader;
                    shader = TryFindCompatibleShader("Universal Render Pipeline/Lit", true);
                    if (shader != null) return shader;
                    shader = TryFindCompatibleShader("Universal Render Pipeline/Simple Lit", true);
                    if (shader != null) return shader;
                }
            }
            else
            {
                if (IsShaderCompatible(_registeredLitShader, false))
                    return _registeredLitShader;
                Shader shader = TryFindCompatibleShader("Standard", false);
                if (shader != null) return shader;
                if (IsShaderCompatible(_registeredUnlitShader, false))
                    return _registeredUnlitShader;
            }

            return Shader.Find("Sprites/Default");
        }

        private static void SetColor(Material mat, Color color)
        {
            if (mat.HasProperty(BaseColorId)) mat.SetColor(BaseColorId, color);
            if (mat.HasProperty(LegacyColorId)) mat.SetColor(LegacyColorId, color);
        }

        private static void ConfigureTransparent(Material mat)
        {
            if (mat.HasProperty(SurfaceId))
            {
                mat.SetFloat(SurfaceId, 1f); // Transparent
                if (mat.HasProperty(BlendId)) mat.SetFloat(BlendId, 0f); // Alpha
                if (mat.HasProperty(AlphaClipId)) mat.SetFloat(AlphaClipId, 0f);
                if (mat.HasProperty(ZWriteId)) mat.SetFloat(ZWriteId, 0f);
                if (mat.HasProperty(SrcBlendId)) mat.SetInt(SrcBlendId, (int)BlendMode.SrcAlpha);
                if (mat.HasProperty(DstBlendId)) mat.SetInt(DstBlendId, (int)BlendMode.OneMinusSrcAlpha);
                if (mat.HasProperty(SrcBlendAlphaId)) mat.SetInt(SrcBlendAlphaId, (int)BlendMode.One);
                if (mat.HasProperty(DstBlendAlphaId)) mat.SetInt(DstBlendAlphaId, (int)BlendMode.OneMinusSrcAlpha);
                mat.DisableKeyword("_ALPHATEST_ON");
                mat.DisableKeyword("_ALPHAPREMULTIPLY_ON");
                mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                mat.SetOverrideTag("RenderType", "Transparent");
                mat.renderQueue = (int)RenderQueue.Transparent;
            }
            else if (mat.HasProperty(ModeId))
            {
                mat.SetFloat(ModeId, 2f); // Standard Fade (alpha-blended transparent)
                if (mat.HasProperty(SrcBlendId)) mat.SetInt(SrcBlendId, (int)BlendMode.SrcAlpha);
                if (mat.HasProperty(DstBlendId)) mat.SetInt(DstBlendId, (int)BlendMode.OneMinusSrcAlpha);
                if (mat.HasProperty(ZWriteId)) mat.SetInt(ZWriteId, 0);
                mat.DisableKeyword("_ALPHATEST_ON");
                mat.EnableKeyword("_ALPHABLEND_ON");
                mat.DisableKeyword("_ALPHAPREMULTIPLY_ON");
                mat.SetOverrideTag("RenderType", "Transparent");
                mat.renderQueue = (int)RenderQueue.Transparent;
            }
        }
    }
}
