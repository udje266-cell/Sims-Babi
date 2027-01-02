using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using SimsBabi.Core;
using SimsBabi.Core.Online;
using UnityEngine;
#if UNITY_ANDROID && !UNITY_EDITOR
using UnityEngine.Android;
#endif

namespace SimsBabi.Game
{
    public enum VoiceState { Off, Connecting, On, Failed, NoMicrophone, Asking }

    /// <summary>Les étapes pour se parler. Leur numéro s'affiche quand la voix échoue.</summary>
    public enum VoiceStep { Ready, Start, Login, Room, Microphone }

    /// <summary>
    /// Se parler de vive voix : au téléphone, de n'importe où, ou face à face, à quelques mètres.
    /// Autour de soi, rien ne démarre sans l'accord du joueur, et le micro se coupe à chaque nouvelle rue.
    /// </summary>
    public sealed class VoiceLine
    {
        const string AroundKey = "voix";
        const float CompanyMeters = 7.5f, CompanySeconds = 20f, IdleSeconds = 60f, RetrySeconds = 15f, LostSeconds = 2f, PlaceSeconds = 0.3f, CheckSeconds = 8f, AnswerSeconds = 30f;

        /// <summary>Tout près, la voix a toute sa force ; un peu après la portée, elle se tait.</summary>
        const float FullMeters = 1.2f, SilentMeters = Protocol.VoiceMeters + 1f;

        readonly OnlineClient client;
        readonly VivoxVoice service;
        readonly Action<string> say;
        readonly HashSet<string> silenced = new HashSet<string>();
        readonly List<string> people = new List<string>();
        string wanted = "", place = "";
        bool isBusy, isMicOpen, isConnected, wasHeard;
        float retryAt, nextPlace, companyUntil, idleSince, checkAt;
        string reported = "";

        public VoiceState State { get; private set; }

        /// <summary>Le jeu et le serveur permettent de se parler ici.</summary>
        public bool IsAvailable => VivoxVoice.IsBuilt && client.MaySpeak && client.VoiceRoom.Length > 0;
        public bool IsCall => IsAvailable && client.VoiceMeters == 0;

        /// <summary>Le joueur a accepté d'entendre les gens autour de lui.</summary>
        public bool HearsAround { get; private set; } = PlayerPrefs.GetInt(AroundKey, 0) == 1;
        public bool IsMicOpen => isMicOpen && State == VoiceState.On;

        /// <summary>Le micro entend le joueur : de quoi savoir d'où vient un silence.</summary>
        public bool IsHeard => IsMicOpen && service.IsHeard;

        /// <summary>Combien de personnes peuvent l'entendre.</summary>
        public int Listeners { get; private set; }

        /// <summary>Quelqu'un qui parle en ce moment, ou vide.</summary>
        public string Speaker { get; private set; } = "";

        /// <summary>« (étape 2) » : ce qui a échoué, pour qu'une capture d'écran suffise à le savoir.</summary>
        public string FailedStep => $"(étape {(int)service.Step})";

        /// <param name="say">Affiche un mot en haut de l'écran.</param>
        public VoiceLine(OnlineClient client, Action<string> say)
        {
            this.client = client;
            this.say = say;
            service = new VivoxVoice(client);
        }

        public void Tick()
        {
            float now = Time.unscaledTime;
            string room = Choose(now);
            if (room != wanted)
            {
                // Au téléphone, on parle tout de suite. Dans la rue, il faut le vouloir : un nouveau lieu, la fin d'un appel ou plus personne, et le micro se coupe. Un cercle qui s'agrandit, non.
                if (Here != place || room.Length == 0) isMicOpen = IsCall;
                place = Here;
                wanted = room;
                retryAt = 0f;
            }
            if (service.Room.Length > 0) idleSince = now;
            else if (!isBusy && State == VoiceState.On && wanted.Length > 0)
            {
                // Le salon s'est fermé tout seul : on y retourne, sans s'acharner.
                State = VoiceState.Connecting;
                retryAt = now + LostSeconds;
            }
            if (!isBusy && now >= retryAt && (service.Room != wanted || isConnected && wanted.Length == 0 && now - idleSince > IdleSeconds)) _ = Change();
            if (State != VoiceState.On || now < nextPlace) return;
            nextPlace = now + PlaceSeconds;
            people.Clear();
            people.AddRange(service.People);
            Speaker = "";
            Listeners = 0;
            foreach (string id in people)
            {
                float meters = MetersTo(id);
                bool isSilent = IsSilenced(id) || meters > SilentMeters;
                service.SetSilent(id, isSilent);
                if (isSilent) continue;
                Listeners++;
                service.SetVolume(id, 1f - Mathf.InverseLerp(FullMeters, SilentMeters, meters));
                if (service.IsTalking(id)) Speaker = id;
            }
            wasHeard |= IsHeard;
            if (checkAt == 0f || now < checkAt) return;
            // Connecté ne suffit pas : le journal dit aussi s'il y a quelqu'un, et si le micro entend.
            checkAt = 0f;
            Report(VoiceStep.Ready, $"{Kind}, {people.Count} autre(s), micro {(!isMicOpen ? "coupé" : wasHeard ? "entendu" : "muet")}");
        }

        string Here => IsCall ? "appel" : client.IsInStreet ? client.InstanceName + client.StreetBlock : "maison" + client.HostId;

        /// <summary>Le salon où l'on devrait être. Seul dans la rue, on ne se connecte à rien.</summary>
        string Choose(float now)
        {
            if (!IsAvailable) return "";
            if (IsCall) return client.VoiceRoom;
            if (!HearsAround) return "";
            if (HasCompany()) companyUntil = now + CompanySeconds;
            return now < companyUntil ? client.VoiceRoom : "";
        }

        bool HasCompany()
        {
            if (!client.IsInStreet) return true;
            foreach (RemotePlayer other in client.Players.Values)
                if (other != client.Me && !other.IsNpc && MetersTo(other.Id) < CompanyMeters) return true;
            return false;
        }

        string Kind => IsCall ? "appel" : client.IsInStreet ? "de près" : "maison";

        /// <summary>À quelle distance est cette personne. Au téléphone, dans une maison et dans la même voiture, tout près.</summary>
        float MetersTo(string id)
        {
            if (IsCall || !client.IsInStreet) return 0f;
            RemotePlayer me = client.Me;
            if (me == null || !client.Players.TryGetValue(id, out RemotePlayer other)) return float.MaxValue;
            if (me.IsInCar && me.CarId == other.CarId) return 0f;
            return StreetMap.Distance(PlaceOf(me), PlaceOf(other));
        }

        MapPoint PlaceOf(RemotePlayer player)
        {
            if (player.IsInCar && client.Cars.TryGetValue(player.CarId, out RemoteCar car)) return car.At(client.Now).Place;
            player.Walk.At(client.Now, out MapPoint at, out _);
            return at;
        }

        async Task Change()
        {
            isBusy = true;
            string room = wanted;
            try
            {
                if (room.Length == 0)
                {
                    State = VoiceState.Off;
                    // On garde la connexion un moment : le voisin revient peut-être.
                    if (service.Room.Length > 0)
                    {
                        await service.Leave();
                        return;
                    }
                    isConnected = false;
                    await service.Stop();
                    return;
                }
                State = VoiceState.Asking;
                if (!await AskMicrophone())
                {
                    State = VoiceState.NoMicrophone;
                    retryAt = float.PositiveInfinity;
                    Report(VoiceStep.Microphone, "");
                    return;
                }
                State = VoiceState.Connecting;
                isConnected = true;
                await service.Enter(room);
                State = VoiceState.On;
                service.OpenMic(isMicOpen);
                wasHeard = false;
                checkAt = Time.unscaledTime + CheckSeconds;
                Report(VoiceStep.Ready, Kind);
            }
            catch (Exception error)
            {
                Debug.LogWarning($"Voix : {error.Message}");
                State = VoiceState.Failed;
                Report(service.Step, $"{Kind} {error.GetType().Name} {error.Message}");
                retryAt = Time.unscaledTime + RetrySeconds;
            }
            finally { isBusy = false; }
        }

        /// <summary>Dit au serveur si la voix marche, une fois par changement : sans cela, une panne ne se voit que sur le téléphone du joueur.</summary>
        void Report(VoiceStep step, string error)
        {
            string text = $"{Application.platform} {Application.version} {error}";
            if (text.Length > Protocol.MaxVoiceReport) text = text.Substring(0, Protocol.MaxVoiceReport);
            if (reported == step + text) return;
            reported = step + text;
            client.Do(ActionKind.ReportVoice, text, (int)step);
        }

        /// <summary>Le bouton du micro : accepte la voix la première fois, puis ouvre ou coupe le micro.</summary>
        public void TapMic()
        {
            if (!IsCall && !HearsAround)
            {
                SetAround(true);
                // Il vient de demander à parler : si quelqu'un est là, son micro s'ouvre avec la connexion.
                isMicOpen = HasCompany();
                place = Here;
                say($"On s'entend à moins de {Protocol.VoiceMeters} mètres. L'autre doit aussi toucher « Activer la voix ».");
                _ = Prepare();
                return;
            }
            if (State == VoiceState.NoMicrophone)
            {
                retryAt = 0f;
                say(BrowserMic.IsUsed ? "Autorise le micro pour cette page, dans la fenêtre du navigateur ou ses réglages." : "Autorise le micro pour le jeu dans les réglages du téléphone.");
                return;
            }
            isMicOpen = !isMicOpen;
            if (State == VoiceState.On) service.OpenMic(isMicOpen);
        }

        /// <summary>Demande le micro au moment où le joueur accepte la voix, et pas en pleine rue plus tard.</summary>
        async Task Prepare()
        {
            if (isBusy) return;
            isBusy = true;
            try { await AskMicrophone(); }
            finally { isBusy = false; }
        }

        /// <summary>Entendre ou non les gens autour de soi.</summary>
        public void SetAround(bool hears)
        {
            HearsAround = hears;
            retryAt = 0f;
            PlayerPrefs.SetInt(AroundKey, hears ? 1 : 0);
        }

        /// <summary>Le jeu passe derrière, ou l'on fait autre chose : personne ne doit être entendu sans le savoir.</summary>
        public void CloseMic()
        {
            if (!isMicOpen) return;
            isMicOpen = false;
            service.OpenMic(false);
        }

        // ---------------------------------------------------------------- Les autres

        /// <summary>Le serveur ne montre pas un joueur bloqué, dans un sens comme dans l'autre : on ne l'entend pas non plus.</summary>
        bool IsSilenced(string id)
        {
            if (silenced.Contains(id)) return true;
            foreach (Friend blocked in client.BlockedPlayers)
                if (blocked.Id == id) return true;
            return !IsCall && client.IsInStreet && !client.Players.ContainsKey(id);
        }

        public bool IsMuted(string id) => silenced.Contains(id);

        /// <summary>Ne plus entendre un joueur, ou l'entendre à nouveau, jusqu'à la fermeture du jeu.</summary>
        public void Toggle(string id)
        {
            if (!silenced.Remove(id)) silenced.Add(id);
        }

        public bool IsTalking(string id) => State == VoiceState.On && service.IsTalking(id);

        public string NameOf(string id)
        {
            if (client.Players.TryGetValue(id, out RemotePlayer player)) return player.Name;
            World house = client.HostHome ?? client.World;
            if (id == client.HostId) return house.Player.Name;
            SimAgent visitor = house.FindVisitor(id);
            return visitor != null ? visitor.Name : client.CallName;
        }

        public void Dispose() => service.Dispose();

        // ---------------------------------------------------------------- Autorisation du micro

#if UNITY_ANDROID && !UNITY_EDITOR
        /// <summary>Android ne répond pas toujours : une fenêtre fermée d'un geste, ou un refus déjà donné. On regarde donc l'autorisation elle-même, sans attendre pour toujours.</summary>
        static async Task<bool> AskMicrophone()
        {
            if (Permission.HasUserAuthorizedPermission(Permission.Microphone)) return true;
            bool isDenied = false;
            var callbacks = new PermissionCallbacks();
            callbacks.PermissionDenied += _ => isDenied = true;
            Permission.RequestUserPermission(Permission.Microphone, callbacks);
            // Le jeu est en pause tant que la fenêtre est ouverte : ce temps-là ne compte que sans elle.
            const float step = 0.25f, longest = 6f;
            for (float waited = 0f; !isDenied && waited < longest && !Permission.HasUserAuthorizedPermission(Permission.Microphone); waited += Application.isFocused ? step : 0f)
                await UnityEngine.Awaitable.WaitForSecondsAsync(step);
            return Permission.HasUserAuthorizedPermission(Permission.Microphone);
        }
#else
        static Task<bool> AskMicrophone() => BrowserMic.Ask(AnswerSeconds);
#endif
    }
}
