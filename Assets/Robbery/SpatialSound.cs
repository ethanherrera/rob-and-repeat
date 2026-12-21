using UnityEngine;

namespace RobAndRepeat
{
    internal static class SpatialSound
    {
        public static AudioSource Attach(GameObject owner, string path = null)
        {
            var source = owner.AddComponent<AudioSource>();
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
