using System;
using System.IO;
using System.Reflection;
using IronReliquary.Gameplay;
using IronReliquary.UI;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace IronReliquary.Editor
{
    /// <summary>
    /// Deterministic Unity 6 URP auto-configurator, one-click prototype scene generator,
    /// and desktop build helper for Iron Reliquary.
    /// Eliminates the magenta/pink Built-in fallback permanently by creating and assigning
    /// native UniversalRenderPipelineAsset + UniversalRendererData assets automatically on Editor load.
    /// Uses reflection for all URP/CoreRP APIs so it compiles cleanly across Unity 6.0 / 6.3 LTS / 6.7 LTS.
    /// </summary>
    [InitializeOnLoad]
    public static class MvpProjectBootstrapper
    {
        private const string ProjectRootFolder = "Assets/_Project";
        private const string ConfigFolder = ProjectRootFolder + "/Config";
        private const string MaterialsFolder = ProjectRootFolder + "/Materials";
        private const string RenderingFolder = ProjectRootFolder + "/Rendering";
        private const string ScenesFolder = ProjectRootFolder + "/Scenes";

        private const string ConfigAssetPath = ConfigFolder + "/IronSkirmish7v7Config.asset";
        private const string LitMatPath = MaterialsFolder + "/URP_Lit_Reference.mat";
        private const string UnlitMatPath = MaterialsFolder + "/URP_Unlit_Reference.mat";
        private const string UrpRendererAssetPath = RenderingFolder + "/IronReliquary_URPRenderer.asset";
        private const string UrpPipelineAssetPath = RenderingFolder + "/IronReliquary_URPAsset.asset";
        private const string PostProcessProfilePath = RenderingFolder + "/IronReliquary_PostProcessProfile.asset";
        private const string SkyboxMatPath = RenderingFolder + "/IronReliquary_GrimdarkSky.mat";
        private const string MainScenePath = ScenesFolder + "/IronSkirmish_7v7.unity";

        private const string UrpAssetTypeName = "UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset";
        private const string UrpRendererDataTypeName = "UnityEngine.Rendering.Universal.UniversalRendererData";
        private const string UrpPostProcessDataTypeName = "UnityEngine.Rendering.Universal.PostProcessData";
        private const string UrpCameraDataTypeName = "UnityEngine.Rendering.Universal.UniversalAdditionalCameraData";
        private const string VolumeTypeName = "UnityEngine.Rendering.Volume";
        private const string VolumeProfileTypeName = "UnityEngine.Rendering.VolumeProfile";
        private const string BloomTypeName = "UnityEngine.Rendering.Universal.Bloom";
        private const string TonemappingTypeName = "UnityEngine.Rendering.Universal.Tonemapping";
        private const string VignetteTypeName = "UnityEngine.Rendering.Universal.Vignette";

        static MvpProjectBootstrapper()
        {
            EditorApplication.delayCall += EnsureUrpRenderPipelineConfiguredQuietly;
        }

        private static void EnsureUrpRenderPipelineConfiguredQuietly()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode ||
                EditorApplication.isCompiling ||
                EditorApplication.isUpdating)
            {
                return;
            }

            if (!IsUrpPackageLoaded())
                return;

            bool needsPipeline = GraphicsSettings.defaultRenderPipeline == null || !AllQualityTiersHavePipelineAssigned();
            bool needsMaterials = NeedsReferenceMaterialRepair();

            if (!needsPipeline && !needsMaterials)
                return;

            EnsureUrpRenderPipelineConfigured(forceAssignAllTiers: needsPipeline, logVerbose: true);
        }

        /// <summary>
        /// Guarantees a valid URP RenderPipelineAsset and UniversalRendererData exist,
        /// assigns them to GraphicsSettings.defaultRenderPipeline and every QualitySettings tier,
        /// and repairs shader-retention reference materials to match the active pipeline.
        /// </summary>
        public static bool EnsureUrpRenderPipelineConfigured(bool forceAssignAllTiers = true, bool logVerbose = true)
        {
            EnsureFolder(ProjectRootFolder);
            EnsureFolder(MaterialsFolder);
            EnsureFolder(RenderingFolder);

            bool urpConfigured = false;

            Type urpAssetType = FindType(UrpAssetTypeName);
            Type rendererDataType = FindType(UrpRendererDataTypeName);

            if (urpAssetType != null && rendererDataType != null)
            {
                RenderPipelineAsset urpAsset = AssetDatabase.LoadAssetAtPath<RenderPipelineAsset>(UrpPipelineAssetPath);
                if (urpAsset == null || !urpAssetType.IsInstanceOfType(urpAsset))
                {
                    urpAsset = CreateUrpPipelineAndRendererAssets(urpAssetType, rendererDataType);
                }
                else
                {
                    ScriptableObject existingRenderer = AssetDatabase.LoadAssetAtPath<ScriptableObject>(UrpRendererAssetPath);
                    if (existingRenderer != null && rendererDataType.IsInstanceOfType(existingRenderer))
                        EnsureRendererPostProcessData(existingRenderer);
                }

                if (urpAsset != null)
                {
                    ConfigureUrpAssetQualitySettings(urpAsset);
                    AssignRenderPipelineGlobally(urpAsset, forceAssignAllTiers);
                    urpConfigured = true;
                }
            }
            else if (logVerbose)
            {
                Debug.LogWarning("[Iron Reliquary] URP package types were not found; keeping current render pipeline.");
            }

            // Always ensure reference materials match the now-active pipeline (URP or Built-in fallback)
            LoadOrRepairReferenceMaterial(LitMatPath, urpConfigured ? "Universal Render Pipeline/Lit" : "Standard", "Standard");
            LoadOrRepairReferenceMaterial(UnlitMatPath, urpConfigured ? "Universal Render Pipeline/Unlit" : "Sprites/Default", "Sprites/Default");

            AssetDatabase.SaveAssets();

            if (urpConfigured && logVerbose)
            {
                Debug.Log($"[Iron Reliquary] URP 6 pipeline auto-configured ({UrpPipelineAssetPath}) across GraphicsSettings and all {QualitySettings.names.Length} Quality tiers.");
            }

            return urpConfigured;
        }

        [MenuItem("Tools/Iron Reliquary/1. Generate 7v7 Prototype Scene", false, 10)]
        public static void GeneratePrototypeScene()
        {
            ConfigureProjectDefaults();
            EnsureFolder(ProjectRootFolder);
            EnsureFolder(ConfigFolder);
            EnsureFolder(MaterialsFolder);
            EnsureFolder(RenderingFolder);
            EnsureFolder(ScenesFolder);

            // Guarantee URP is active BEFORE creating/saving materials and scene objects
            bool urpActive = EnsureUrpRenderPipelineConfigured(forceAssignAllTiers: true, logVerbose: true);

            IronReliquaryConfigAsset config = LoadOrCreateConfig();
            Material litRef = LoadOrRepairReferenceMaterial(
                LitMatPath,
                urpActive ? "Universal Render Pipeline/Lit" : "Standard",
                "Standard");
            Material unlitRef = LoadOrRepairReferenceMaterial(
                UnlitMatPath,
                urpActive ? "Universal Render Pipeline/Unlit" : "Sprites/Default",
                "Sprites/Default");

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // Grimdark Skybox, Ambient & Atmospheric Fog
            ConfigureSceneAtmosphere(out bool hasSkybox);

            // Main Camera (with URP UniversalAdditionalCameraData post-processing enabled)
            GameObject camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            Camera cam = camGo.AddComponent<Camera>();
            cam.clearFlags = hasSkybox ? CameraClearFlags.Skybox : CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.09f, 0.11f, 0.15f);
            cam.nearClipPlane = 0.4f;
            cam.farClipPlane = 950f;
            cam.fieldOfView = 66f;
            cam.allowHDR = true;
            cam.allowMSAA = true;
            camGo.AddComponent<AudioListener>();
            camGo.transform.position = new Vector3(0f, 35f, -180f);
            camGo.transform.rotation = Quaternion.Euler(14f, 0f, 0f);
            if (urpActive)
            {
                ConfigureUrpCameraData(camGo);
            }

            // Grimdark Directional Foundry Sun (warm gothic ember light)
            GameObject sunGo = new GameObject("FoundrySun_DirectionalLight");
            Light sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.intensity = 1.75f;
            sun.color = new Color(1.0f, 0.84f, 0.64f);
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 0.85f;
            sun.shadowBias = 0.04f;
            sun.shadowNormalBias = 0.35f;
            sunGo.transform.rotation = Quaternion.Euler(38f, -32f, 0f);
            RenderSettings.sun = sun;

            // Cool Steel-Blue Rim Fill Light for colossal silhouette separation
            GameObject rimGo = new GameObject("BasilicaRim_DirectionalLight");
            Light rim = rimGo.AddComponent<Light>();
            rim.type = LightType.Directional;
            rim.intensity = 0.48f;
            rim.color = new Color(0.45f, 0.62f, 0.86f);
            rim.shadows = LightShadows.None;
            rimGo.transform.rotation = Quaternion.Euler(24f, 148f, 0f);

            // URP Global Post-Processing Volume (Bloom + ACES Tonemapping + Vignette)
            if (urpActive)
            {
                CreateGrimdarkPostProcessVolume();
            }

            // Scene Bootstrapper wired to Config + Shader Retention Materials
            GameObject bootGo = new GameObject("IronReliquaryBootstrap");
            IronReliquaryBootstrap boot = bootGo.AddComponent<IronReliquaryBootstrap>();
            boot.MatchConfig = config;
            boot.LitReferenceMaterial = litRef;
            boot.UnlitReferenceMaterial = unlitRef;

            EditorSceneManager.SaveScene(scene, MainScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(MainScenePath, true) };
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log($"[Iron Reliquary] Cena 7v7 gerada com sucesso em {MainScenePath} (URP ativo: {urpActive}). Clique em Play para testar!");
        }

        [MenuItem("Tools/Iron Reliquary/2. Build Windows x64", false, 20)]
        public static void BuildWindows64()
        {
            BuildDesktopPlayer(BuildTarget.StandaloneWindows64, "Builds/Windows/IronReliquary.exe");
        }

        [MenuItem("Tools/Iron Reliquary/3. Build Linux x64", false, 21)]
        public static void BuildLinux64()
        {
            BuildDesktopPlayer(BuildTarget.StandaloneLinux64, "Builds/Linux/IronReliquary.x86_64");
        }

        [MenuItem("Tools/Iron Reliquary/4. Open Free Asset Store Packs (Grimdark/VFX)", false, 40)]
        public static void OpenFreeAssetStorePacks()
        {
            Application.OpenURL("https://assetstore.unity.com/3d?category=3d&price=0-0&q=sci-fi%20industrial%20mech&orderBy=1");
            Application.OpenURL("https://assetstore.unity.com/vfx?category=vfx&price=0-0&q=urp%20explosion%20sparks&orderBy=1");
            Application.OpenURL("https://assetstore.unity.com/3d/environments?category=3d%2Fenvironments&price=0-0&q=gothic%20cathedral%20ruins&orderBy=1");
            Debug.Log("[Iron Reliquary] Opened curated free Unity Asset Store searches (Grimdark Industrial, URP VFX, Gothic Ruins). All packs are optional — the project runs standalone with procedural geometry.");
        }

        private static void BuildDesktopPlayer(BuildTarget target, string outputPath)
        {
            EnsureUrpRenderPipelineConfigured(forceAssignAllTiers: true, logVerbose: false);

            if (!File.Exists(MainScenePath))
                GeneratePrototypeScene();

            string dir = Path.GetDirectoryName(outputPath);
            if (!string.IsNullOrEmpty(dir))
                Directory.CreateDirectory(dir);

            BuildPlayerOptions opts = new BuildPlayerOptions
            {
                scenes = new[] { MainScenePath },
                locationPathName = outputPath,
                target = target,
                options = BuildOptions.None
            };

            BuildReport report = BuildPipeline.BuildPlayer(opts);
            if (report.summary.result == BuildResult.Succeeded)
            {
                Debug.Log($"[Iron Reliquary] Build {target} concluido em: {outputPath} ({report.summary.totalSize / (1024f * 1024f):F1} MB)");
            }
            else
            {
                Debug.LogError($"[Iron Reliquary] Falha no build {target}: {report.summary.result}");
            }
        }

        private static RenderPipelineAsset CreateUrpPipelineAndRendererAssets(Type urpAssetType, Type rendererDataType)
        {
            ScriptableObject rendererData = AssetDatabase.LoadAssetAtPath<ScriptableObject>(UrpRendererAssetPath);
            if (rendererData == null || !rendererDataType.IsInstanceOfType(rendererData))
            {
                rendererData = ScriptableObject.CreateInstance(rendererDataType);
                rendererData.name = Path.GetFileNameWithoutExtension(UrpRendererAssetPath);
                EnsureRendererPostProcessData(rendererData);
                AssetDatabase.CreateAsset(rendererData, UrpRendererAssetPath);
            }
            else
            {
                EnsureRendererPostProcessData(rendererData);
            }

            RenderPipelineAsset urpAsset = InvokeUrpAssetCreate(urpAssetType, rendererData);
            if (urpAsset == null)
            {
                Debug.LogError("[Iron Reliquary] Failed to invoke UniversalRenderPipelineAsset.Create(rendererData).");
                return null;
            }

            urpAsset.name = Path.GetFileNameWithoutExtension(UrpPipelineAssetPath);
            AssetDatabase.CreateAsset(urpAsset, UrpPipelineAssetPath);
            EditorUtility.SetDirty(rendererData);
            EditorUtility.SetDirty(urpAsset);
            return urpAsset;
        }

        private static void EnsureRendererPostProcessData(ScriptableObject rendererData)
        {
            if (rendererData == null)
                return;

            // Invoke ReloadAllNullProperties() if URP exposes it so shaders & PostProcessData bind cleanly
            MethodInfo reloadMethod = rendererData.GetType().GetMethod(
                "ReloadAllNullProperties",
                BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            if (reloadMethod != null && reloadMethod.GetParameters().Length == 0)
            {
                try
                {
                    reloadMethod.Invoke(rendererData, null);
                }
                catch
                {
                    // Ignore if internal reload throws during early domain import; fallback below handles PostProcessData.
                }
            }

            // Explicitly verify postProcessData is non-null so URP Bloom/Tonemapping/Vignette always execute
            object existingPp = GetMemberValue(rendererData, "postProcessData");
            if (existingPp == null)
            {
                Type ppDataType = FindType(UrpPostProcessDataTypeName);
                if (ppDataType != null)
                {
                    UnityEngine.Object ppAsset = AssetDatabase.LoadAssetAtPath(
                        "Packages/com.unity.render-pipelines.universal/Runtime/Data/PostProcessData.asset",
                        ppDataType);
                    if (ppAsset != null)
                    {
                        SetMemberValue(rendererData, "postProcessData", ppAsset);
                        EditorUtility.SetDirty(rendererData);
                    }
                }
            }
        }

        private static RenderPipelineAsset InvokeUrpAssetCreate(Type urpAssetType, ScriptableObject rendererData)
        {
            MethodInfo[] methods = urpAssetType.GetMethods(BindingFlags.Public | BindingFlags.Static);
            for (int i = 0; i < methods.Length; i++)
            {
                MethodInfo m = methods[i];
                if (m.Name != "Create")
                    continue;

                ParameterInfo[] parms = m.GetParameters();
                if (parms.Length == 1 && (rendererData == null || parms[0].ParameterType.IsInstanceOfType(rendererData)))
                {
                    return m.Invoke(null, new object[] { rendererData }) as RenderPipelineAsset;
                }
            }

            // Fallback: parameterless Create() if an exotic URP version adds one
            MethodInfo zeroArg = urpAssetType.GetMethod("Create", BindingFlags.Public | BindingFlags.Static, null, Type.EmptyTypes, null);
            if (zeroArg != null)
                return zeroArg.Invoke(null, null) as RenderPipelineAsset;

            return null;
        }

        private static void ConfigureUrpAssetQualitySettings(RenderPipelineAsset urpAsset)
        {
            if (urpAsset == null)
                return;

            // Public writable properties on UniversalRenderPipelineAsset (URP 14–17+)
            SetMemberValue(urpAsset, "supportsHDR", true);
            SetMemberValue(urpAsset, "msaaSampleCount", 4);
            SetMemberValue(urpAsset, "shadowDistance", 260f);
            SetMemberValue(urpAsset, "shadowCascadeCount", 4);
            SetMemberValue(urpAsset, "supportsCameraDepthTexture", true);
            SetMemberValue(urpAsset, "supportsCameraOpaqueTexture", true);
            SetMemberValue(urpAsset, "maxAdditionalLightsCount", 8);

            // Serialized fields whose C# properties are get-only in URP (soft shadows & main shadowmap resolution)
            SerializedObject so = new SerializedObject(urpAsset);
            SetSerializedBool(so, "m_SoftShadowsSupported", true);
            SetSerializedBool(so, "m_MainLightShadowsSupported", true);
            SetSerializedInt(so, "m_MainLightShadowmapResolution", 2048);
            so.ApplyModifiedPropertiesWithoutUndo();

            EditorUtility.SetDirty(urpAsset);
        }

        private static void AssignRenderPipelineGlobally(RenderPipelineAsset urpAsset, bool forceAssignAllTiers)
        {
            if (urpAsset == null)
                return;

            if (GraphicsSettings.defaultRenderPipeline != urpAsset)
            {
                GraphicsSettings.defaultRenderPipeline = urpAsset;
            }

            int qualityCount = QualitySettings.names != null ? QualitySettings.names.Length : 0;
            if (qualityCount > 0)
            {
                int originalLevel = QualitySettings.GetQualityLevel();
                for (int i = 0; i < qualityCount; i++)
                {
                    QualitySettings.SetQualityLevel(i, false);
                    if (forceAssignAllTiers || QualitySettings.renderPipeline == null)
                    {
                        QualitySettings.renderPipeline = urpAsset;
                    }
                }
                QualitySettings.SetQualityLevel(originalLevel, false);
            }
            else if (forceAssignAllTiers || QualitySettings.renderPipeline == null)
            {
                QualitySettings.renderPipeline = urpAsset;
            }
        }

        private static void ConfigureUrpCameraData(GameObject camGo)
        {
            Type camDataType = FindType(UrpCameraDataTypeName);
            if (camDataType == null)
                return;

            Component camData = camGo.GetComponent(camDataType);
            if (camData == null)
                camData = camGo.AddComponent(camDataType);

            if (camData != null)
            {
                SetMemberValue(camData, "renderPostProcessing", true);
                SetMemberValue(camData, "renderShadows", true);
                SetMemberValue(camData, "dithering", true);
            }
        }

        private static void ConfigureSceneAtmosphere(out bool hasSkybox)
        {
            hasSkybox = false;

            Shader skyShader = Shader.Find("Skybox/Procedural");
            if (skyShader != null)
            {
                Material skyMat = AssetDatabase.LoadAssetAtPath<Material>(SkyboxMatPath);
                if (skyMat == null)
                {
                    skyMat = new Material(skyShader);
                    AssetDatabase.CreateAsset(skyMat, SkyboxMatPath);
                }
                else if (skyMat.shader != skyShader)
                {
                    skyMat.shader = skyShader;
                }

                if (skyMat.HasProperty("_SunSize")) skyMat.SetFloat("_SunSize", 0.035f);
                if (skyMat.HasProperty("_SunSizeConvergence")) skyMat.SetFloat("_SunSizeConvergence", 6f);
                if (skyMat.HasProperty("_AtmosphereThickness")) skyMat.SetFloat("_AtmosphereThickness", 1.35f);
                if (skyMat.HasProperty("_SkyTint")) skyMat.SetColor("_SkyTint", new Color(0.18f, 0.21f, 0.28f));
                if (skyMat.HasProperty("_GroundColor")) skyMat.SetColor("_GroundColor", new Color(0.08f, 0.08f, 0.10f));
                if (skyMat.HasProperty("_Exposure")) skyMat.SetFloat("_Exposure", 0.85f);
                EditorUtility.SetDirty(skyMat);

                RenderSettings.skybox = skyMat;
                hasSkybox = true;
            }

            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.24f, 0.30f, 0.38f);
            RenderSettings.ambientEquatorColor = new Color(0.18f, 0.16f, 0.15f);
            RenderSettings.ambientGroundColor = new Color(0.09f, 0.08f, 0.08f);

            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = new Color(0.11f, 0.13f, 0.17f);
            RenderSettings.fogDensity = 0.0024f;
        }

        private static void CreateGrimdarkPostProcessVolume()
        {
            Type volumeType = FindType(VolumeTypeName);
            Type profileType = FindType(VolumeProfileTypeName);
            if (volumeType == null || profileType == null)
                return;

            ScriptableObject profile = AssetDatabase.LoadAssetAtPath<ScriptableObject>(PostProcessProfilePath);
            if (profile == null || !profileType.IsInstanceOfType(profile))
            {
                profile = ScriptableObject.CreateInstance(profileType);
                profile.name = Path.GetFileNameWithoutExtension(PostProcessProfilePath);
                AssetDatabase.CreateAsset(profile, PostProcessProfilePath);
            }

            // Subtle Bloom for reactor cores, plasma cannons & ember lights
            ScriptableObject bloom = GetOrAddVolumeComponent(profile, FindType(BloomTypeName));
            if (bloom != null)
            {
                SetVolumeParam(bloom, "threshold", 0.92f);
                SetVolumeParam(bloom, "intensity", 0.48f);
                SetVolumeParam(bloom, "scatter", 0.68f);
                EditorUtility.SetDirty(bloom);
            }

            // ACES Filmic Tonemapping for grimdark contrast & HDR specular rolloff
            ScriptableObject tonemapping = GetOrAddVolumeComponent(profile, FindType(TonemappingTypeName));
            if (tonemapping != null)
            {
                SetVolumeParam(tonemapping, "mode", "ACES");
                EditorUtility.SetDirty(tonemapping);
            }

            // Subtle Vignette framing the colossal battlefield
            ScriptableObject vignette = GetOrAddVolumeComponent(profile, FindType(VignetteTypeName));
            if (vignette != null)
            {
                SetVolumeParam(vignette, "intensity", 0.28f);
                SetVolumeParam(vignette, "smoothness", 0.42f);
                SetVolumeParam(vignette, "color", new Color(0.04f, 0.04f, 0.06f, 1f));
                EditorUtility.SetDirty(vignette);
            }

            EditorUtility.SetDirty(profile);

            GameObject volGo = new GameObject("GrimdarkPostProcessVolume");
            Component volume = volGo.AddComponent(volumeType);
            SetMemberValue(volume, "isGlobal", true);
            SetMemberValue(volume, "priority", 1f);
            SetMemberValue(volume, "weight", 1f);
            SetMemberValue(volume, "sharedProfile", profile);
        }

        private static ScriptableObject GetOrAddVolumeComponent(ScriptableObject profile, Type componentType)
        {
            if (profile == null || componentType == null)
                return null;

            Type profileType = profile.GetType();

            // Check existing components list on VolumeProfile first so re-running is idempotent
            object componentsObj = GetMemberValue(profile, "components");
            if (componentsObj is System.Collections.IList list)
            {
                for (int i = 0; i < list.Count; i++)
                {
                    if (list[i] != null && componentType.IsInstanceOfType(list[i]))
                        return list[i] as ScriptableObject;
                }
            }

            // Call VolumeProfile.Add(Type, bool)
            MethodInfo addMethod = profileType.GetMethod(
                "Add",
                BindingFlags.Public | BindingFlags.Instance,
                null,
                new[] { typeof(Type), typeof(bool) },
                null);

            if (addMethod == null)
                return null;

            ScriptableObject comp = addMethod.Invoke(profile, new object[] { componentType, false }) as ScriptableObject;
            if (comp != null)
            {
                comp.hideFlags = HideFlags.HideInInspector | HideFlags.HideInHierarchy;
                AssetDatabase.AddObjectToAsset(comp, profile);
            }
            return comp;
        }

        private static void SetVolumeParam(object volumeComponent, string paramFieldName, object value)
        {
            if (volumeComponent == null)
                return;

            object paramObj = GetMemberValue(volumeComponent, paramFieldName);
            if (paramObj == null)
                return;

            SetMemberValue(paramObj, "overrideState", true);
            SetMemberValue(paramObj, "value", value);
        }

        private static bool IsUrpPackageLoaded()
        {
            return FindType(UrpAssetTypeName) != null && FindType(UrpRendererDataTypeName) != null;
        }

        private static bool AllQualityTiersHavePipelineAssigned()
        {
            int count = QualitySettings.names != null ? QualitySettings.names.Length : 0;
            if (count == 0)
                return QualitySettings.renderPipeline != null;

            MethodInfo getAt = typeof(QualitySettings).GetMethod(
                "GetRenderPipelineAssetAt",
                BindingFlags.Public | BindingFlags.Static,
                null,
                new[] { typeof(int) },
                null);

            if (getAt != null)
            {
                for (int i = 0; i < count; i++)
                {
                    if (getAt.Invoke(null, new object[] { i }) == null)
                        return false;
                }
                return true;
            }

            return QualitySettings.renderPipeline != null;
        }

        private static bool NeedsReferenceMaterialRepair()
        {
            Shader urpLit = Shader.Find("Universal Render Pipeline/Lit");
            Shader urpUnlit = Shader.Find("Universal Render Pipeline/Unlit");
            if (urpLit == null || urpUnlit == null)
                return false;

            Material litMat = AssetDatabase.LoadAssetAtPath<Material>(LitMatPath);
            Material unlitMat = AssetDatabase.LoadAssetAtPath<Material>(UnlitMatPath);

            if (litMat == null || litMat.shader == null || litMat.shader != urpLit)
                return true;
            if (unlitMat == null || unlitMat.shader == null || unlitMat.shader != urpUnlit)
                return true;

            return false;
        }

        private static void ConfigureProjectDefaults()
        {
            EditorSettings.serializationMode = SerializationMode.ForceText;
            PlayerSettings.companyName = "IronReliquaryStudio";
            PlayerSettings.productName = "Iron Reliquary";
        }

        private static IronReliquaryConfigAsset LoadOrCreateConfig()
        {
            IronReliquaryConfigAsset config = AssetDatabase.LoadAssetAtPath<IronReliquaryConfigAsset>(ConfigAssetPath);
            if (config == null)
            {
                config = ScriptableObject.CreateInstance<IronReliquaryConfigAsset>();
                AssetDatabase.CreateAsset(config, ConfigAssetPath);
            }
            return config;
        }

        private static Material LoadOrRepairReferenceMaterial(string path, string primaryShader, string fallbackShader)
        {
            Shader targetShader = Shader.Find(primaryShader) ?? Shader.Find(fallbackShader) ?? Shader.Find("Sprites/Default");
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (targetShader == null)
                return mat;

            if (mat != null)
            {
                bool needsRepair = mat.shader == null || mat.shader != targetShader;
                if (needsRepair || !mat.enableInstancing)
                {
                    mat.shader = targetShader;
                    mat.enableInstancing = true;
                    EditorUtility.SetDirty(mat);
                }
                return mat;
            }

            mat = new Material(targetShader) { enableInstancing = true };
            AssetDatabase.CreateAsset(mat, path);
            return mat;
        }

        private static void EnsureFolder(string assetFolderPath)
        {
            if (AssetDatabase.IsValidFolder(assetFolderPath))
                return;

            string parent = Path.GetDirectoryName(assetFolderPath)?.Replace("\\", "/");
            string name = Path.GetFileName(assetFolderPath);
            if (!string.IsNullOrEmpty(parent) && !string.IsNullOrEmpty(name))
            {
                if (!AssetDatabase.IsValidFolder(parent))
                    EnsureFolder(parent);
                AssetDatabase.CreateFolder(parent, name);
            }
        }

        private static Type FindType(string fullTypeName)
        {
            Assembly[] assemblies = AppDomain.CurrentDomain.GetAssemblies();
            for (int i = 0; i < assemblies.Length; i++)
            {
                Type t = assemblies[i].GetType(fullTypeName, throwOnError: false);
                if (t != null)
                    return t;
            }
            return null;
        }

        private static object GetMemberValue(object target, string name)
        {
            if (target == null)
                return null;

            Type type = target.GetType();
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

            PropertyInfo prop = type.GetProperty(name, flags);
            if (prop != null && prop.CanRead)
                return prop.GetValue(target);

            FieldInfo field = type.GetField(name, flags);
            if (field != null)
                return field.GetValue(target);

            return null;
        }

        private static bool SetMemberValue(object target, string name, object value)
        {
            if (target == null)
                return false;

            Type type = target.GetType();
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

            PropertyInfo prop = type.GetProperty(name, flags);
            if (prop != null && prop.CanWrite)
            {
                object converted = ConvertValue(value, prop.PropertyType);
                if (converted != null || !prop.PropertyType.IsValueType)
                {
                    prop.SetValue(target, converted);
                    return true;
                }
            }

            FieldInfo field = type.GetField(name, flags);
            if (field != null)
            {
                object converted = ConvertValue(value, field.FieldType);
                if (converted != null || !field.FieldType.IsValueType)
                {
                    field.SetValue(target, converted);
                    return true;
                }
            }

            return false;
        }

        private static object ConvertValue(object value, Type targetType)
        {
            if (value == null)
                return null;

            if (targetType.IsInstanceOfType(value))
                return value;

            if (targetType.IsEnum)
            {
                if (value is string enumName)
                    return Enum.Parse(targetType, enumName, ignoreCase: true);
                return Enum.ToObject(targetType, value);
            }

            try
            {
                return Convert.ChangeType(value, targetType);
            }
            catch
            {
                return null;
            }
        }

        private static void SetSerializedBool(SerializedObject so, string propName, bool val)
        {
            SerializedProperty prop = so.FindProperty(propName);
            if (prop != null && prop.propertyType == SerializedPropertyType.Boolean)
                prop.boolValue = val;
        }

        private static void SetSerializedInt(SerializedObject so, string propName, int val)
        {
            SerializedProperty prop = so.FindProperty(propName);
            if (prop != null && prop.propertyType == SerializedPropertyType.Integer)
                prop.intValue = val;
        }
    }
}
