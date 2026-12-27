using System;
using UnityEngine;

namespace IronReliquary.Gameplay
{
    public enum MechSfxId
    {
        FootstepHeavy,
        DashBurst,
        Autocannon,
        PlasmaShot,
        ThermalLance,
        VolcanoBeam,
        MissileLaunch,
        ShieldImpact,
        ShieldCollapse,
        Explosion,
        HitMarker,
        RearCritMarker,
        SteamVent,
        AbilityTrigger
    }

    /// <summary>
    /// Synthesizes punchy procedural AudioClips at runtime so the geometric prototype
    /// ships with immediate heavy footstep, thruster, cannon, beam, and shield feedback
    /// without external binary audio assets.
    /// </summary>
    public sealed class ProceduralAudioBank : MonoBehaviour
    {
        public static ProceduralAudioBank Instance { get; private set; }

        private AudioClip[] _clips;
        private AudioSource _uiSource;
        private const int SampleRate = 22050;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatic()
        {
            Instance = null;
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            _uiSource = gameObject.AddComponent<AudioSource>();
            _uiSource.spatialBlend = 0f;
            _uiSource.playOnAwake = false;

            BuildAllClips();
        }

        public void PlayAtPosition(MechSfxId sfx, Vector3 position, float volume = 0.65f, float pitch = 1.0f, float maxDistance = 190f)
        {
            AudioClip clip = GetClip(sfx);
            if (clip == null)
                return;

            Camera cam = Camera.main;
            if (cam != null)
            {
                float dist = Vector3.Distance(cam.transform.position, position);
                if (dist > maxDistance)
                    return;

                float atten = Mathf.Clamp01(1f - (dist / maxDistance));
                volume *= atten * atten;
            }

            if (volume <= 0.01f)
                return;

            _uiSource.pitch = Mathf.Clamp(pitch, 0.5f, 1.8f);
            _uiSource.PlayOneShot(clip, Mathf.Clamp01(volume));
        }

        public void PlayUi(MechSfxId sfx, float volume = 0.55f, float pitch = 1.0f)
        {
            AudioClip clip = GetClip(sfx);
            if (clip == null)
                return;

            _uiSource.pitch = Mathf.Clamp(pitch, 0.6f, 1.8f);
            _uiSource.PlayOneShot(clip, Mathf.Clamp01(volume));
        }

        private AudioClip GetClip(MechSfxId sfx)
        {
            if (_clips == null) return null;
            int idx = (int)sfx;
            return idx >= 0 && idx < _clips.Length ? _clips[idx] : null;
        }

        private void BuildAllClips()
        {
            int count = Enum.GetValues(typeof(MechSfxId)).Length;
            _clips = new AudioClip[count];

            _clips[(int)MechSfxId.FootstepHeavy] = GenerateClip("SFX_Footstep", 0.28f, (t, dur, rng) =>
            {
                float env = Mathf.Exp(-t * 11f);
                float freq = Mathf.Lerp(78f, 34f, t / dur);
                float thud = Mathf.Sin(2f * Mathf.PI * freq * t);
                float clank = Mathf.Sin(2f * Mathf.PI * 240f * t) * Mathf.Exp(-t * 28f) * 0.25f;
                float grit = ((float)rng.NextDouble() * 2f - 1f) * Mathf.Exp(-t * 24f) * 0.35f;
                return (thud * 0.85f + clank + grit) * env;
            });

            _clips[(int)MechSfxId.DashBurst] = GenerateClip("SFX_Dash", 0.30f, (t, dur, rng) =>
            {
                float env = Mathf.Sin(Mathf.Min(1f, t / 0.04f) * Mathf.PI * 0.5f) * Mathf.Exp(-t * 6.5f);
                float noise = ((float)rng.NextDouble() * 2f - 1f) * 0.65f;
                float roar = Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(160f, 65f, t / dur) * t) * 0.45f;
                return (noise + roar) * env;
            });

            _clips[(int)MechSfxId.Autocannon] = GenerateClip("SFX_Autocannon", 0.14f, (t, dur, rng) =>
            {
                float env = Mathf.Exp(-t * 22f);
                float punch = Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(190f, 55f, t / dur) * t);
                float snap = ((float)rng.NextDouble() * 2f - 1f) * Mathf.Exp(-t * 36f) * 0.7f;
                return (punch * 0.7f + snap) * env;
            });

            _clips[(int)MechSfxId.PlasmaShot] = GenerateClip("SFX_Plasma", 0.34f, (t, dur, rng) =>
            {
                float env = Mathf.Exp(-t * 7f);
                float f = Mathf.Lerp(540f, 110f, t / dur);
                float wave = Mathf.Sin(2f * Mathf.PI * f * t) + 0.35f * Mathf.Sin(2f * Mathf.PI * f * 2.02f * t);
                float sizzle = ((float)rng.NextDouble() * 2f - 1f) * 0.22f;
                return (wave * 0.65f + sizzle) * env;
            });

            _clips[(int)MechSfxId.ThermalLance] = GenerateClip("SFX_Thermal", 0.28f, (t, dur, rng) =>
            {
                float env = Mathf.Exp(-t * 8.5f);
                float buzz = Mathf.Sign(Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(320f, 95f, t / dur) * t)) * 0.45f;
                float hiss = ((float)rng.NextDouble() * 2f - 1f) * 0.5f;
                return (buzz + hiss) * env;
            });

            _clips[(int)MechSfxId.VolcanoBeam] = GenerateClip("SFX_Volcano", 0.55f, (t, dur, rng) =>
            {
                float env = Mathf.Exp(-t * 4.2f);
                float sub = Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(130f, 42f, t / dur) * t) * 0.7f;
                float harmonic = Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(680f, 180f, t / dur) * t) * 0.35f;
                float noise = ((float)rng.NextDouble() * 2f - 1f) * 0.35f;
                return Mathf.Clamp(sub + harmonic + noise, -1f, 1f) * env;
            });

            _clips[(int)MechSfxId.MissileLaunch] = GenerateClip("SFX_Missile", 0.22f, (t, dur, rng) =>
            {
                float env = Mathf.Exp(-t * 10f);
                float whoosh = ((float)rng.NextDouble() * 2f - 1f) * 0.7f;
                float whine = Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(280f, 620f, t / dur) * t) * 0.25f;
                return (whoosh + whine) * env;
            });

            _clips[(int)MechSfxId.ShieldImpact] = GenerateClip("SFX_ShieldHit", 0.16f, (t, dur, rng) =>
            {
                float env = Mathf.Exp(-t * 18f);
                return (Mathf.Sin(2f * Mathf.PI * 880f * t) * 0.5f + Mathf.Sin(2f * Mathf.PI * 1320f * t) * 0.35f) * env;
            });

            _clips[(int)MechSfxId.ShieldCollapse] = GenerateClip("SFX_ShieldCollapse", 0.52f, (t, dur, rng) =>
            {
                float env = Mathf.Exp(-t * 4.5f);
                float drop = Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(950f, 65f, t / dur) * t) * 0.65f;
                float shatter = ((float)rng.NextDouble() * 2f - 1f) * Mathf.Exp(-t * 9f) * 0.55f;
                return (drop + shatter) * env;
            });

            _clips[(int)MechSfxId.Explosion] = GenerateClip("SFX_Explosion", 0.65f, (t, dur, rng) =>
            {
                float env = Mathf.Exp(-t * 3.8f);
                float rumble = Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(90f, 28f, t / dur) * t) * 0.8f;
                float blast = ((float)rng.NextDouble() * 2f - 1f) * 0.7f;
                return Mathf.Clamp(rumble + blast, -1f, 1f) * env;
            });

            _clips[(int)MechSfxId.HitMarker] = GenerateClip("SFX_HitMarker", 0.06f, (t, dur, rng) =>
                Mathf.Sin(2f * Mathf.PI * 1450f * t) * Mathf.Exp(-t * 45f) * 0.55f);

            _clips[(int)MechSfxId.RearCritMarker] = GenerateClip("SFX_RearCrit", 0.12f, (t, dur, rng) =>
                (Mathf.Sin(2f * Mathf.PI * 1760f * t) + 0.5f * Mathf.Sin(2f * Mathf.PI * 2340f * t)) * Mathf.Exp(-t * 25f) * 0.55f);

            _clips[(int)MechSfxId.SteamVent] = GenerateClip("SFX_SteamVent", 0.38f, (t, dur, rng) =>
                ((float)rng.NextDouble() * 2f - 1f) * Mathf.Exp(-t * 5.2f) * 0.5f);

            _clips[(int)MechSfxId.AbilityTrigger] = GenerateClip("SFX_Ability", 0.25f, (t, dur, rng) =>
                Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(260f, 780f, t / dur) * t) * Mathf.Exp(-t * 7.5f) * 0.65f);
        }

        private static AudioClip GenerateClip(string clipName, float durationSeconds, Func<float, float, System.Random, float> sampleFunc)
        {
            int sampleCount = Mathf.Max(128, Mathf.RoundToInt(durationSeconds * SampleRate));
            float[] samples = new float[sampleCount];
            System.Random rng = new System.Random(clipName.GetHashCode());

            for (int i = 0; i < sampleCount; i++)
            {
                float t = (float)i / SampleRate;
                samples[i] = Mathf.Clamp(sampleFunc(t, durationSeconds, rng), -1f, 1f);
            }

            AudioClip clip = AudioClip.Create(clipName, sampleCount, 1, SampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }
    }
}
