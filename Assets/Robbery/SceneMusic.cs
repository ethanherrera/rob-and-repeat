using UnityEngine;

namespace RobAndRepeat
{
    internal static class SceneMusic
    {
        public const string Key = "Audio.Music";
        public const float Gain = .1f;
        public static float SavedLevel => Mathf.Clamp01(PlayerPrefs.GetFloat(Key, .5f));

        public static AudioSource PlayLoop(GameObject owner, Cue cue)
        {
            if (cue.Route() != AudioRoute.Music || !cue.Loops()) throw new System.ArgumentException(nameof(cue));
            var source = owner.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.loop = true;
            source.spatialBlend = 0f;
            source.volume = SavedLevel * Gain;
            source.clip = cue.Clip();
            if (source.clip) source.Play();
            return source;
        }
    }
}
