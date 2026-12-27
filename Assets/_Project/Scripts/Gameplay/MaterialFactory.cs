using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace IronReliquary.Gameplay
{
    /// <summary>
    /// Creates and caches lightweight URP-compatible materials with Built-in fallback
    /// and GPU Instancing enabled (optimal for 14 geometric mechs on Desktop and future Android).
    /// </summary>
    public static class MaterialFactory
    {
        private static readonly Dictionary<string, Material> Cache = new Dictionary<string, Material>();
        private static Shader _registeredLitShader;
        private static Shader _registeredUnlitShader;
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int LegacyColorId = Shader.PropertyToID("_Color");
        private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");
        private static readonly int MetallicId = Shader.PropertyToID("_Metallic");
        private static readonly int SmoothnessId = Shader.PropertyToID("_Smoothness");
        private static readonly int GlossinessId = Shader.PropertyToID("_Glossiness");

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticCache()
        {
            Cache.Clear();
            _registeredLitShader = null;
            _registeredUnlitShader = null;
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
            Shader shader = _registeredUnlitShader;
            if (shader == null)
                shader = Shader.Find("Universal Render Pipeline/Unlit");
            if (shader == null)
                shader = _registeredLitShader;
            if (shader == null)
                shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null)
                shader = Shader.Find("Standard");
            if (shader == null)
                shader = Shader.Find("Sprites/Default");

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

        private static Shader FindLitShader()
        {
            if (_registeredLitShader != null) return _registeredLitShader;
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader != null) return shader;
            shader = Shader.Find("Universal Render Pipeline/Simple Lit");
            if (shader != null) return shader;
            shader = Shader.Find("Standard");
            if (shader != null) return shader;
            return Shader.Find("Sprites/Default");
        }

        private static void SetColor(Material mat, Color color)
        {
            if (mat.HasProperty(BaseColorId)) mat.SetColor(BaseColorId, color);
            if (mat.HasProperty(LegacyColorId)) mat.SetColor(LegacyColorId, color);
        }

        private static void ConfigureTransparent(Material mat)
        {
            if (mat.HasProperty("_Surface"))
            {
                mat.SetFloat("_Surface", 1f); // Transparent
                mat.SetFloat("_Blend", 0f);   // Alpha
                mat.SetFloat("_ZWrite", 0f);
                mat.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
                mat.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
                mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                mat.SetOverrideTag("RenderType", "Transparent");
                mat.renderQueue = (int)RenderQueue.Transparent;
            }
            else if (mat.HasProperty("_Mode"))
            {
                mat.SetFloat("_Mode", 3f); // Standard Transparent
                mat.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
                mat.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
                mat.SetInt("_ZWrite", 0);
                mat.DisableKeyword("_ALPHATEST_ON");
                mat.EnableKeyword("_ALPHABLEND_ON");
                mat.DisableKeyword("_ALPHAPREMULTIPLY_ON");
                mat.renderQueue = (int)RenderQueue.Transparent;
            }
        }
    }
}
