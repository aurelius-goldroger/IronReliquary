using System.IO;
using IronReliquary.Gameplay;
using IronReliquary.UI;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace IronReliquary.Editor
{
    /// <summary>
    /// Deterministic one-click Unity Editor bootstrapper and desktop build helper.
    /// Generates valid native Unity scenes, ScriptableObjects, and URP shader-retention materials
    /// with zero hand-crafted YAML or fake GUIDs.
    /// </summary>
    public static class MvpProjectBootstrapper
    {
        private const string ConfigFolder = "Assets/_Project/Config";
        private const string MaterialsFolder = "Assets/_Project/Materials";
        private const string ScenesFolder = "Assets/_Project/Scenes";
        private const string ConfigAssetPath = ConfigFolder + "/IronSkirmish7v7Config.asset";
        private const string LitMatPath = MaterialsFolder + "/URP_Lit_Reference.mat";
        private const string UnlitMatPath = MaterialsFolder + "/URP_Unlit_Reference.mat";
        private const string MainScenePath = ScenesFolder + "/IronSkirmish_7v7.unity";

        [MenuItem("Tools/Iron Reliquary/1. Generate 7v7 Prototype Scene", false, 10)]
        public static void GeneratePrototypeScene()
        {
            ConfigureProjectDefaults();
            EnsureFolder("Assets/_Project");
            EnsureFolder(ConfigFolder);
            EnsureFolder(MaterialsFolder);
            EnsureFolder(ScenesFolder);

            IronReliquaryConfigAsset config = LoadOrCreateConfig();
            Material litRef = LoadOrCreateReferenceMaterial(LitMatPath, "Universal Render Pipeline/Lit", "Standard");
            Material unlitRef = LoadOrCreateReferenceMaterial(UnlitMatPath, "Universal Render Pipeline/Unlit", "Sprites/Default");

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // Main Camera
            GameObject camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            Camera cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.11f, 0.13f, 0.16f);
            camGo.AddComponent<AudioListener>();
            camGo.transform.position = new Vector3(0f, 35f, -180f);
            camGo.transform.rotation = Quaternion.Euler(14f, 0f, 0f);

            // Directional Foundry Sun
            GameObject sunGo = new GameObject("FoundrySun_DirectionalLight");
            Light sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.intensity = 1.45f;
            sun.color = new Color(1.0f, 0.90f, 0.78f);
            sun.shadows = LightShadows.Soft;
            sunGo.transform.rotation = Quaternion.Euler(48f, -35f, 0f);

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

            Debug.Log($"[Iron Reliquary] Cena 7v7 gerada com sucesso em {MainScenePath}. Clique em Play para testar!");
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

        private static void BuildDesktopPlayer(BuildTarget target, string outputPath)
        {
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
                Debug.Log($"[Iron Reliquary] Build {target} concluído em: {outputPath} ({report.summary.totalSize / (1024f * 1024f):F1} MB)");
            }
            else
            {
                Debug.LogError($"[Iron Reliquary] Falha no build {target}: {report.summary.result}");
            }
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

        private static Material LoadOrCreateReferenceMaterial(string path, string primaryShader, string fallbackShader)
        {
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat != null)
                return mat;

            Shader shader = Shader.Find(primaryShader) ?? Shader.Find(fallbackShader) ?? Shader.Find("Sprites/Default");
            mat = new Material(shader) { enableInstancing = true };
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
    }
}
