using System.Collections.Generic;
using SimsBabi.Core;
using SimsBabi.Core.Online;
using UnityEngine;

namespace SimsBabi.Game
{
    /// <summary>Ce que l'on entend d'une voiture : le moteur qui monte et change de rapport, les roues sur le sol, les pneus qui crient, les chocs et les portières.</summary>
    public sealed class CarSound : MonoBehaviour
    {
        /// <summary>Au-delà, une voiture se tait : un téléphone ne mélange que quelques sons à la fois.</summary>
        const float HearMeters = 34f, NearMeters = 4f;
        const float LowBase = 0.62f, LowRange = 1.5f, HighBase = 0.5f, HighRange = 1.25f;
        const float SoftShock = 1.2f, StrongShock = 8f, StarterGain = 0.5f, InsideCut = 0.7f;

        static readonly Dictionary<string, AudioClip> Clips = new Dictionary<string, AudioClip>();

        AudioSource low, high, ground, tyres, once, pump;
        Ground shownGround = Ground.Tarmac;

        public static AudioClip Clip(string name) => Clips.TryGetValue(name, out AudioClip clip) && clip != null ? clip : Clips[name] = Resources.Load<AudioClip>("Sons/" + name);

        AudioSource Add(string clip)
        {
            var source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 1f;
            source.dopplerLevel = 0.4f;
            source.rolloffMode = AudioRolloffMode.Linear;
            source.minDistance = NearMeters;
            source.maxDistance = HearMeters;
            source.volume = 0f;
            source.loop = clip != null;
            source.clip = clip != null ? Clip(clip) : null;
            return source;
        }

        void Awake()
        {
            low = Add("moteur_bas");
            high = Add("moteur_haut");
            ground = Add("roulement");
            tyres = Add("pneus");
            once = Add(null);
            once.volume = 1f;
        }

        /// <summary>Un son bref : portière, démarreur, choc.</summary>
        public void Play(string clip, float volume = 1f) => once.PlayOneShot(Clip(clip), volume);

        public void Ignite() => Play("demarreur", StarterGain);

        /// <summary>Une moto chante haut, un gbaka gronde, une voiture de luxe ronronne.</summary>
        static float ToneOf(CarModel model) => model.IsMoto ? 1.55f : model.IsPrestige ? 0.9f : model.HalfLength > 2.7f ? 0.72f : 1.08f;

        /// <param name="isOn">Quelqu'un est au volant et le moteur tourne.</param>
        /// <param name="load">Ce que l'on demande aux pneus : ils crient à partir de 1.</param>
        public void Tick(CarModel model, Gearbox gears, CarState state, bool isOn, float push, float load, Ground under, bool isInside, Vector3 ear)
        {
            bool isNear = (ear - transform.position).sqrMagnitude < HearMeters * HearMeters;
            if (!isOn || !isNear)
            {
                Hush(low);
                Hush(high);
            }
            else
            {
                float tone = ToneOf(model);
                float revs = gears.Revs, effort = gears.IsShifting ? 0.35f : 0.55f + 0.45f * Mathf.Clamp01(push), mix = Mathf.InverseLerp(0.3f, 0.75f, revs), loud = isInside ? InsideCut : 1f;
                Run(low, (1f - mix * 0.8f) * effort * 0.5f * loud, tone * (LowBase + LowRange * revs));
                Run(high, mix * effort * 0.42f * loud, tone * (HighBase + HighRange * revs));
            }
            float speed = Mathf.Abs(state.Speed), rolling = Mathf.Clamp01(speed / 16f);
            if (!isNear || rolling < 0.03f)
            {
                Hush(ground);
                Hush(tyres);
                return;
            }
            bool isSoft = under != Ground.Tarmac && under != Ground.Paving, wasSoft = shownGround != Ground.Tarmac && shownGround != Ground.Paving;
            if (isSoft != wasSoft) ground.clip = Clip(isSoft ? "terre" : "roulement");
            shownGround = under;
            Run(ground, rolling * (isSoft ? 0.5f : 0.3f), 0.75f + 0.5f * rolling);
            float cry = isSoft ? 0f : Mathf.InverseLerp(1f, 1.5f, load);
            if (cry <= 0f) Hush(tyres);
            else Run(tyres, cry * 0.35f, 0.9f + 0.15f * rolling);
        }

        /// <summary>La pompe qui tourne et le carburant qui coule.</summary>
        public void Pump(bool isOn)
        {
            if (pump == null)
            {
                if (!isOn) return;
                pump = Add("pompe");
            }
            if (isOn) Run(pump, 0.35f, 1f);
            else Hush(pump);
        }

        public void Hit(float shock)
        {
            if (shock > SoftShock) Play("choc", Mathf.Lerp(0.25f, 1f, Mathf.InverseLerp(SoftShock, StrongShock, shock)));
        }

        static void Run(AudioSource source, float volume, float pitch)
        {
            source.volume = Mathf.Lerp(source.volume, volume, 1f - Mathf.Exp(-12f * Time.deltaTime));
            source.pitch = pitch;
            if (!source.isPlaying) source.Play();
        }

        static void Hush(AudioSource source)
        {
            if (!source.isPlaying) return;
            source.volume = Mathf.Lerp(source.volume, 0f, 1f - Mathf.Exp(-10f * Time.deltaTime));
            if (source.volume < 0.01f) source.Stop();
        }
    }
}
