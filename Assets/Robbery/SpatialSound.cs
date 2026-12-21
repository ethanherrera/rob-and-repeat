using System.Collections.Generic;
using UnityEngine;

namespace RobAndRepeat
{
    // LoadVolumes resets the source registry and restores preferences on each play session.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    internal static class SpatialSound
    {
        static AudioSource playerAlert;
        static double nextAlertTime;

        // All NPCs share one notification channel. Suppressed alerts never queue.
        public static void PlayAlert()
        {
            double now = AudioSettings.dspTime;
            if (playerAlert && now < nextAlertTime) return;
            if (!playerAlert)
            {
                playerAlert = Attach(new GameObject("Player alert"), "Audio/PlayerAlert");
                playerAlert.spatialBlend = 0f;
            }
            if (!playerAlert.clip) return;
            playerAlert.Stop();
            playerAlert.PlayOneShot(playerAlert.clip, .85f);
            nextAlertTime = now + 3d;
        }

        const string MasterKey = "Audio.Master";
        const string EffectsKey = "Audio.Effects";
        static readonly List<AudioSource> effects = new();
        public static float Master => AudioListener.volume;
        public static float Effects { get; private set; } = .9f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void LoadVolumes()
        {
            effects.Clear();
            playerAlert = null;
            nextAlertTime = 0;
            AudioListener.volume = Mathf.Clamp01(PlayerPrefs.GetFloat(MasterKey, 1f));
            Effects = Mathf.Clamp01(PlayerPrefs.GetFloat(EffectsKey, .9f));
        }

        public static void SetMaster(float value)
        {
            AudioListener.volume = Mathf.Clamp01(value);
            PlayerPrefs.SetFloat(MasterKey, Master);
        }

        public static void SetEffects(float value)
        {
            Effects = Mathf.Clamp01(value);
            PlayerPrefs.SetFloat(EffectsKey, Effects);
            foreach (var source in effects)
                if (source) source.volume = Effects;
        }

        public static AudioSource Attach(GameObject owner, string path = null)
        {
            var source = owner.AddComponent<AudioSource>();
            effects.RemoveAll(item => !item);
            effects.Add(source);
            source.volume = Effects;
            source.playOnAwake = false;
            source.spatialBlend = 1f;
            source.dopplerLevel = 0f;
            source.rolloffMode = AudioRolloffMode.Linear;
            source.minDistance = 1f;
            source.maxDistance = 8f;
            if (path != null) source.clip = Resources.Load<AudioClip>(path);
            return source;
        }
    }
}
