using UnityEngine;

namespace RobAndRepeat
{
    internal static class SceneMusic
    {
        public const string Key = "Audio.Music";
        public const float Gain = .1f;
        public static float SavedLevel => Mathf.Clamp01(PlayerPrefs.GetFloat(Key, .5f));

        public static AudioSource PlayLoop(GameObject owner, string path)
        {
            var source = owner.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.loop = true;
            source.spatialBlend = 0f;
            source.volume = SavedLevel * Gain;
            source.clip = Resources.Load<AudioClip>(path);
            if (source.clip) source.Play();
            return source;
        }
    }
}
