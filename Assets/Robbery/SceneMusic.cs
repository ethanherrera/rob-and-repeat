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
            var source = CreateLoop(owner, cue);
            if (source.clip) source.Play();
            return source;
        }

        static AudioSource CreateLoop(GameObject owner, Cue cue)
        {
            if (cue.Route() != AudioRoute.Music || !cue.Loops()) throw new System.ArgumentException(nameof(cue));
            var source = owner.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.loop = true;
            source.spatialBlend = 0f;
            source.volume = SavedLevel * Gain;
            source.clip = cue.Clip();
            return source;
        }

        [System.Serializable]
        internal sealed class AlternatingLoops
        {
            const float Interval = 120f, Fade = 4f;
            AudioSource current, next;
            float elapsed, level;
            bool fading;

            internal AlternatingLoops(AudioSource first, Cue alternate)
            {
                current = first;
                next = CreateLoop(first.gameObject, alternate);
                Level = SavedLevel;
            }

            // The slider controls the overall gain, independent of which track is audible.
            internal float Level
            {
                get => level;
                set { level = Mathf.Clamp01(value); Mix(); }
            }

            internal void Stop()
            {
                current.Stop();
                next.Stop();
            }

            internal void Advance(float seconds)
            {
                elapsed += seconds;
                if (elapsed < Interval || !next.clip) return;
                if (!fading)
                {
                    next.Play();
                    fading = true;
                }
                if (elapsed >= Interval + Fade)
                {
                    current.Stop();
                    (current, next) = (next, current);
                    elapsed -= Interval;
                    fading = false;
                }
                Mix();
            }

            void Mix()
            {
                float t = Mathf.Clamp01((elapsed - Interval) / Fade);
                // Equal-power transition between unrelated guitar recordings.
                current.volume = level * Gain * Mathf.Cos(t * Mathf.PI * .5f);
                next.volume = level * Gain * Mathf.Sin(t * Mathf.PI * .5f);
            }
        }
    }
}
