using IronReliquary.Gameplay;
using UnityEngine;

namespace IronReliquary.UI
{
    /// <summary>
    /// Scene entry-point that starts the 7v7 Foundry Basilica prototype cleanly.
    /// Also provides an automatic AfterSceneLoad safeguard so pressing Play in ANY empty scene
    /// immediately launches a playable 7v7 match with zero manual wiring required.
    /// </summary>
    public sealed class IronReliquaryBootstrap : MonoBehaviour
    {
        public IronReliquaryConfigAsset MatchConfig;
        [Header("Standalone Build Shader Retention (populated by Editor Bootstrapper)")]
        public Material LitReferenceMaterial;
        public Material UnlitReferenceMaterial;
        private bool _started;

        private void Start()
        {
            LaunchPrototype();
        }

        public void LaunchPrototype()
        {
            if (_started) return;
            _started = true;

            MaterialFactory.RegisterShaders(
                LitReferenceMaterial != null ? LitReferenceMaterial.shader : null,
                UnlitReferenceMaterial != null ? UnlitReferenceMaterial.shader : null);

            MatchManager7v7 match = FindFirstObjectByType<MatchManager7v7>();
            if (match == null)
            {
                GameObject matchGo = new GameObject("MatchManager7v7");
                match = matchGo.AddComponent<MatchManager7v7>();
                match.ConfigAsset = MatchConfig;
            }
            else if (match.ConfigAsset == null && MatchConfig != null)
            {
                match.ConfigAsset = MatchConfig;
            }

            match.BootstrapAndStart();

            MechHudController hud = FindFirstObjectByType<MechHudController>();
            if (hud == null)
            {
                GameObject hudGo = new GameObject("MechHudController");
                hud = hudGo.AddComponent<MechHudController>();
            }
            hud.Initialize(match);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void EnsurePrototypeBootsInEmptyScene()
        {
            if (FindFirstObjectByType<IronReliquaryBootstrap>() != null)
                return;
            if (FindFirstObjectByType<MatchManager7v7>() != null)
                return;

            GameObject bootGo = new GameObject("IronReliquary_AutoBootstrap");
            bootGo.AddComponent<IronReliquaryBootstrap>();
        }
    }
}
