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
                playerAlert = Attach(new GameObject("Player alert"), Cue.PlayerAlert);
            }
            if (!playerAlert.clip) return;
            playerAlert.Stop();
            playerAlert.Play();
            nextAlertTime = now + 3d;
        }

        const string MasterKey = "Audio.Master";
        const string EffectsKey = "Audio.Effects";
        static readonly List<(AudioSource source,float gain)> effects = new();
        public static float Master => AudioListener.volume;
        public static float Effects { get; private set; } = .9f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void LoadVolumes()
        {
            effects.Clear();
            transients.Clear();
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
            foreach (var (source,gain) in effects)
                if (source) source.volume = Effects*gain;
        }

        static readonly List<AudioSource> transients = new();

        // Pooled sources stay at the contact point while the player moves.
        internal static AudioSource PlayAt(Cue cue, Vector3 point, float pitch=1f)
        {
            if (cue == Cue.Silent) return null;
            if (cue.Loops() || cue.Route() == AudioRoute.Music)
                throw new System.ArgumentException("Expected a one-shot effect", nameof(cue));
            var clip = cue.Clip();
            if (!clip) return null;
            transients.RemoveAll(source => !source);
            AudioSource channel = null;
            foreach (var source in transients)
                if (source.clip == clip && !source.isPlaying) { channel = source; break; }
            if (!channel)
            {
                channel = Attach(new GameObject(cue.ToString()), cue);
                transients.Add(channel);
            }
            channel.pitch = pitch;
            channel.transform.position = point;
            channel.Play();
            return channel;
        }

        public static AudioSource Attach(GameObject owner, Cue cue)
        {
            if (cue.Route() == AudioRoute.Music) throw new System.ArgumentException("Use SceneMusic", nameof(cue));
            var source = Attach(owner, cue.Route(), cue.Gain());
            source.maxDistance = cue.Range();
            source.clip = cue.Clip();
            source.loop = cue.Loops();
            source.pitch = cue == Cue.LockpickTurn ? 1.5f : 1f;
            return source;
        }

        // Empty channels are for generated tones and pooled, variable one-shots.
        public static AudioSource Attach(GameObject owner, AudioRoute route = AudioRoute.World, float gain = 1f)
        {
            var source = owner.AddComponent<AudioSource>();
            effects.RemoveAll(item => !item.source);
            effects.Add((source,gain));
            source.volume = Effects*gain;
            source.playOnAwake = false;
            source.spatialBlend = route == AudioRoute.World ? 1f : 0f;
            source.dopplerLevel = 0f;
            source.rolloffMode = AudioRolloffMode.Linear;
            source.minDistance = 1f;
            source.maxDistance = 8f;
            return source;
        }
    }
}
