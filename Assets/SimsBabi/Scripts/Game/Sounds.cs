using System.Collections.Generic;
using SimsBabi.Core;
using SimsBabi.Core.Online;
using UnityEngine;
#if UNITY_WEBGL && !UNITY_EDITOR
using UnityEngine.Networking;
#endif

namespace SimsBabi.Game
{
    /// <summary>
    /// La musique, l'ambiance de la ville et les petits bruits de l'interface. Les fichiers viennent de sources libres : voir Docs/CREDITS.md.
    /// Deux réglages : la musique, et tout le reste (moteurs et portières compris).
    /// </summary>
    public sealed class Sounds : MonoBehaviour
    {
        const string MusicKey = "volume_musique", EffectsKey = "volume_sons";
        const float QuickFade = 0.35f, FadeSeconds = 2.5f, SilenceSeconds = 35f, WaterMeters = 22f, LookSeconds = 0.7f, StepMeters = 0.78f, Sudden = 4f;
        const float MenuGain = 0.6f, LifeGain = 0.38f, DrivingGain = 0.26f;

        static readonly string[] Day = { "jour_1", "jour_2", "jour_3", "jour_4" }, Night = { "nuit_1", "nuit_2", "nuit_3" };
        /// <summary>Là où le marché déborde sur la rue.</summary>
        static readonly HashSet<string> Markets = new HashSet<string> { "adjame", "treichville", "abobo", "koumassi" };

        static Sounds current;
        static float music = -1f, effects = -1f;

        /// <summary>De 0 à 1, gardé sur le téléphone.</summary>
        public static float Music
        {
            get => music < 0f ? music = PlayerPrefs.GetFloat(MusicKey, 0.7f) : music;
            set => PlayerPrefs.SetFloat(MusicKey, music = Mathf.Clamp01(value));
        }

        public static float Effects
        {
            get => effects < 0f ? effects = PlayerPrefs.GetFloat(EffectsKey, 0.8f) : effects;
            set
            {
                PlayerPrefs.SetFloat(EffectsKey, effects = Mathf.Clamp01(value));
                AudioListener.volume = effects;
            }
        }

        sealed class Layer
        {
            public AudioSource Source;
            public float Wanted, Fade = FadeSeconds;
        }

        readonly Dictionary<string, Layer> layers = new Dictionary<string, Layer>();
        readonly Dictionary<string, float> heard = new Dictionary<string, float>();
        AudioSource song, once, voice;
        float nextPhrase;
        int lastPhrase;

        /// <summary>Trois voix par sexe, six phrases chacune.</summary>
        const int Voices = 3, Phrases = 6;
        string track = "", list = "";
        int rank;
        float loud, nextSong, nextLook, water, walked;
        bool isLoading;
        long cash = -1, wave = -1;
        Vector3 lastStep;
        int foot;

        void Awake()
        {
            current = this;
            AudioListener.volume = Effects;
            song = gameObject.AddComponent<AudioSource>();
            song.playOnAwake = false;
            song.ignoreListenerVolume = true;
            song.volume = 0f;
            once = gameObject.AddComponent<AudioSource>();
            once.playOnAwake = false;
            voice = gameObject.AddComponent<AudioSource>();
            voice.playOnAwake = false;
            rank = Random.Range(0, 12);
        }

        /// <summary>Un bruit qui dure tant qu'on le redemande à chaque image : la douche, la cuisson.</summary>
        public static void Hear(string clip, float volume)
        {
            if (current == null || Effects <= 0f) return;
            current.heard.TryGetValue(clip, out float before);
            current.heard[clip] = Mathf.Max(before, volume);
        }

        /// <summary>Une vraie voix, sans mots que l'on reconnaisse (Outils/voix.py), à redemander à chaque image tant qu'il parle : une phrase, puis il reprend son souffle.</summary>
        public static void Murmur(PlayerLook look, float volume)
        {
            if (current == null || Effects <= 0f || Time.unscaledTime < current.nextPhrase) return;
            bool isWoman = look.Sex % 2 == 0;
            // Chacun a sa voix, toujours la même : le timbre, puis la hauteur.
            int seed = look.Skin * 7 + look.Hair * 13 + look.Shape[0] + look.Height;
            string kind = (isWoman ? "f" : "h") + (1 + seed % Voices);
            // À peine plus grave ou plus aiguë : trop changée, une vraie voix sonne faux.
            float pitch = 0.96f + seed / Voices % 5 * 0.02f;
            // Jamais deux fois la même phrase de suite.
            int phrase = 1 + (current.lastPhrase + Random.Range(0, Phrases - 1)) % Phrases;
            current.lastPhrase = phrase;
            AudioClip clip = CarSound.Clip($"parle_{kind}_{phrase}");
            if (clip == null) return;
            current.voice.pitch = pitch;
            current.voice.PlayOneShot(clip, 0.8f * volume);
            // Il reprend son souffle entre deux phrases, plus ou moins longtemps.
            current.nextPhrase = Time.unscaledTime + clip.length / pitch + Random.Range(0.25f, 0.9f);
        }

        /// <summary>Un bruit court, partout à la même force : bouton, message, argent.</summary>
        public static void Play(string clip, float volume = 1f)
        {
            if (current != null && Effects > 0f) current.once.PlayOneShot(CarSound.Clip(clip), volume);
        }

        // ---------------------------------------------------------------- Musique

        public void TickMenu()
        {
            foreach (Layer layer in layers.Values) layer.Wanted = 0f;
            Want("ambiance_ville", 0.35f);
            Listen("menu", MenuGain);
            Mix();
        }

        /// <param name="ear">Où se tient le joueur, ou null chez quelqu'un.</param>
        public void TickLife(OnlineClient client, float hour, Vector3? ear, bool isDriving)
        {
            Listen(hour >= 6f && hour < 19f ? "jour" : "nuit", isDriving ? DrivingGain : LifeGain);
            foreach (Layer layer in layers.Values) layer.Wanted = 0f;
            bool isOutside = ear.HasValue && Shop.InPlan(client.StreetCommuneId) == null;
            Surround(client, hour, ear, isOutside, isOutside ? isDriving ? 0.45f : 1f : 0.22f);
            Mix();
            HearMoney(client.World);
            if (ear.HasValue && !isDriving) Step(ear.Value);
            else lastStep = Vector3.one * 10000f;
        }

        /// <summary>Hors de la partie, le compte à venir n'est pas un gain.</summary>
        public void Forget() => cash = wave = -1;

        void Listen(string wanted, float gain)
        {
            bool isOther = wanted != list;
            float target = isOther ? 0f : gain * Music;
            loud = Mathf.MoveTowards(loud, target, Time.unscaledDeltaTime / FadeSeconds);
            song.volume = loud;
            if (isOther && (loud <= 0f || !song.isPlaying))
            {
                song.Stop();
                list = wanted;
                nextSong = 0f;
                track = "";
            }
            // Musique coupée : rien à lire ni à télécharger.
            if (Music <= 0f || isOther || isLoading) return;
            if (song.isPlaying)
            {
                nextSong = Time.unscaledTime + (list == "menu" ? 1f : SilenceSeconds);
                return;
            }
            if (Time.unscaledTime < nextSong || !Application.isFocused) return;
            string[] songs = list == "jour" ? Day : list == "nuit" ? Night : null;
            track = songs == null ? list : songs[++rank % songs.Length];
            loud = 0f;
            Load(track);
        }

#if UNITY_WEBGL && !UNITY_EDITOR
        /// <summary>Dans le navigateur, chaque morceau se télécharge quand vient son tour.</summary>
        void Load(string name)
        {
            isLoading = true;
            UnityWebRequest request = UnityWebRequestMultimedia.GetAudioClip(Application.streamingAssetsPath + "/../musique/" + name + ".mp3", AudioType.MPEG);
            // Lu au fil de l'eau : un morceau défait d'un coup prendrait soixante mégaoctets au téléphone.
            ((DownloadHandlerAudioClip)request.downloadHandler).compressed = true;
            request.SendWebRequest().completed += _ =>
            {
                isLoading = false;
                if (request.result == UnityWebRequest.Result.Success)
                {
                    AudioClip old = song.clip;
                    Begin(DownloadHandlerAudioClip.GetContent(request));
                    if (old != null) Destroy(old);
                }
                else nextSong = Time.unscaledTime + SilenceSeconds;
                request.Dispose();
            };
        }
#else
        void Load(string name)
        {
            AudioClip old = song.clip;
            Begin(Resources.Load<AudioClip>("Sons/Musique/" + name));
            if (old != null && old != song.clip) Resources.UnloadAsset(old);
        }
#endif

        void Begin(AudioClip clip)
        {
            song.clip = clip;
            song.Play();
            // Un morceau qui ne se lance pas n'est pas redemandé à chaque image.
            nextSong = Time.unscaledTime + SilenceSeconds;
        }

        // ---------------------------------------------------------------- La ville

        void Surround(OnlineClient client, float hour, Vector3? ear, bool isOutside, float gain)
        {
            string place = client.IsInStreet ? Area.ParentId(client.StreetCommuneId) : "";
            bool isDark = hour < 5.5f || hour >= 19f, isMorning = hour >= 5.5f && hour < 8f, isMarket = Markets.Contains(place) && hour >= 8f && hour < 18f;
            Want(isDark ? "ambiance_grillons" : isMorning ? "ambiance_matin" : isMarket ? "ambiance_marche" : "ambiance_ville", (isDark ? 0.45f : 0.75f) * gain);
            if (isDark) Want("ambiance_rue", (hour >= 19f && hour < 23f ? 0.45f : 0.12f) * gain);
            else if (!isMarket) Want("ambiance_oiseaux", (PremiumLight.IsChic(place) ? 0.5f : 0.2f) * gain);
            if (!isOutside) water = 0f;
            else if (Time.unscaledTime >= nextLook)
            {
                nextLook = Time.unscaledTime + LookSeconds;
                water = WaterAround(StreetMap.Of(client.StreetCommuneId), ear.Value);
            }
            if (water > 0f) Want("ambiance_vagues", 0.7f * water * gain);
        }

        /// <summary>De 0, pas d'eau à moins de vingt mètres, à 1, au bord.</summary>
        static float WaterAround(StreetMap street, Vector3 ear)
        {
            for (float reach = 3f; reach <= WaterMeters; reach += 4f)
                for (int i = 0; i < 8; i++)
                {
                    float angle = i * Mathf.PI / 4f, x = ear.x + Mathf.Cos(angle) * reach, y = ear.z + Mathf.Sin(angle) * reach;
                    if (x >= 0f && y >= 0f && x < street.Width && y < street.Depth && street.GroundAt(x, y) == Ground.Water) return 1f - reach / (WaterMeters + 4f);
                }
            return 0f;
        }

        void Want(string clip, float volume)
        {
            if (!layers.TryGetValue(clip, out Layer layer))
            {
                if (volume <= 0f) return;
                layer = new Layer { Source = gameObject.AddComponent<AudioSource>() };
                layer.Source.playOnAwake = false;
                layer.Source.loop = true;
                layer.Source.volume = 0f;
                layer.Source.clip = CarSound.Clip(clip);
                layers.Add(clip, layer);
            }
            layer.Wanted = volume;
        }

        void Mix()
        {
            foreach (KeyValuePair<string, float> each in heard)
            {
                Want(each.Key, each.Value);
                if (layers.TryGetValue(each.Key, out Layer near)) near.Fade = QuickFade;
            }
            heard.Clear();
            foreach (Layer layer in layers.Values)
            {
                float volume = Mathf.MoveTowards(layer.Source.volume, layer.Wanted, Time.unscaledDeltaTime / layer.Fade);
                layer.Source.volume = volume;
                if (volume > 0f && !layer.Source.isPlaying) layer.Source.Play();
                else if (volume <= 0f && layer.Source.isPlaying) layer.Source.Stop();
            }
        }

        // ---------------------------------------------------------------- Le joueur

        void Step(Vector3 place)
        {
            float way = Vector3.Distance(place, lastStep);
            lastStep = place;
            // Un voyage n'est pas une marche.
            if (way > Sudden) return;
            walked += way;
            if (walked < StepMeters) return;
            walked = 0f;
            foot = (foot + Random.Range(1, 4)) % 4;
            Play("pas_" + (foot + 1), Random.Range(0.32f, 0.45f));
        }

        void HearMoney(World world)
        {
            long now = world.Money, account = world.Wave.Total;
            if (cash >= 0 && (now != cash || account != wave) && now + account != cash + wave) Play("argent", now + account > cash + wave ? 0.55f : 0.3f);
            cash = now;
            wave = account;
        }
    }
}
