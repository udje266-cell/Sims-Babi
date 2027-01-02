using SimsBabi.Core;
using UnityEngine;

namespace SimsBabi.Game
{
    /// <summary>Joue en boucle le rythme d'une instru (Core/Groove.cs). Les quatre sons sont calculés ici : aucun fichier, aucun droit à demander.</summary>
    public sealed class GroovePlayer : MonoBehaviour
    {
        const int Rate = 22050, Bars = 2;

        /// <summary>La petite mélodie de la cloche, en demi-tons, une par genre.</summary>
        static readonly int[][] Tunes =
        {
            new[] { 0, 4, 7, 12, 7, 4, 9, 7 }, new[] { 0, 7, 5, 4, 0, 4, 7, 9 }, new[] { 0, 3, 7, 10, 7, 3, 5, 3 }, new[] { 0, 5, 9, 12, 9, 5, 7, 4 },
            new[] { 0, 4, 7, 4, 9, 7, 4, 2 }, new[] { 0, 4, 7, 11, 12, 11, 7, 4 }, new[] { 0, 3, 7, 12, 10, 7, 3, 5 }, new[] { 0, 12, 7, 12, 3, 12, 10, 7 }
        };

        AudioSource source;
        AudioClip clip;

        public bool IsOn => source != null && source.isPlaying;

        public void Play(int style, int groove, float volume = 0.7f)
        {
            if (source == null)
            {
                source = gameObject.AddComponent<AudioSource>();
                source.playOnAwake = false;
                source.loop = true;
                source.spatialBlend = 0f;
            }
            Stop();
            clip = Make(style, groove);
            source.clip = clip;
            source.volume = volume;
            source.Play();
        }

        public void Stop()
        {
            if (source != null) source.Stop();
            if (clip != null) Destroy(clip);
            clip = null;
        }

        void OnDisable() => Stop();

        static AudioClip Make(int style, int groove)
        {
            int step = Rate * Groove.BeatOf(style) / 1000, length = step * Groove.Steps * Bars;
            var samples = new float[length];
            int[] tune = Tunes[Mathf.Clamp(style, 0, Tunes.Length - 1)];
            uint noise = 22222;
            for (int at = 0; at < Groove.Steps * Bars; at++)
                for (int track = 0; track < Groove.Tracks; track++)
                {
                    int beat = at % Groove.Steps;
                    if (!Groove.IsOn(groove, track, beat)) continue;
                    float seconds = track == Groove.Kick ? 0.24f : track == Groove.Clap ? 0.16f : track == Groove.Hat ? 0.05f : 0.38f;
                    float hertz = 330f * Mathf.Exp(tune[(beat + at / Groove.Steps * 3) % tune.Length] * 0.05776227f);
                    int count = (int)(seconds * Rate);
                    float before = 0f;
                    for (int i = 0; i < count; i++)
                    {
                        float time = i / (float)Rate, fall = 1f - i / (float)count, sound;
                        noise = noise * 1664525u + 1013904223u;
                        float hiss = noise / (float)uint.MaxValue * 2f - 1f;
                        if (track == Groove.Kick) sound = Mathf.Sin(2f * Mathf.PI * (48f * time + 9f * (1f - Mathf.Exp(-time * 26f)))) * fall * fall * 0.85f;
                        else if (track == Groove.Clap) sound = (hiss - before * 0.5f) * fall * fall * fall * 0.38f;
                        else if (track == Groove.Hat) sound = (hiss - before) * fall * fall * 0.16f;
                        else sound = (Mathf.Sin(2f * Mathf.PI * hertz * time) + 0.35f * Mathf.Sin(4f * Mathf.PI * hertz * time)) * fall * fall * 0.2f * Mathf.Min(1f, i / 60f);
                        before = hiss;
                        int place = (at * step + i) % length;
                        samples[place] = Mathf.Clamp(samples[place] + sound, -1f, 1f);
                    }
                }
            AudioClip made = AudioClip.Create("Instru", length, 1, Rate, false);
            made.SetData(samples, 0);
            return made;
        }
    }
}
