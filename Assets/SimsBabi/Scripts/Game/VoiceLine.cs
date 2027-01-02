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
    public enum VoiceState { Off, Connecting, On, Failed, NoMicrophone }

    /// <summary>Les étapes pour se parler. Leur numéro s'affiche quand la voix échoue.</summary>
    public enum VoiceStep { Ready, Start, Login, Room, Microphone }

    /// <summary>
    /// Se parler de vive voix : au téléphone, de n'importe où, ou face à face, à quelques mètres.
    /// Autour de soi, rien ne démarre sans l'accord du joueur, et le micro se coupe à chaque nouvelle rue.
    /// </summary>
    public sealed class VoiceLine
    {
        const string AroundKey = "voix";
        const float CompanyMeters = 15f, CompanySeconds = 20f, IdleSeconds = 60f, RetrySeconds = 15f, PlaceSeconds = 0.3f;

        readonly OnlineClient client;
        readonly VivoxVoice service;
        readonly Action<string> say;
        readonly HashSet<string> silenced = new HashSet<string>();
        readonly List<string> people = new List<string>();
        string wanted = "";
        bool isBusy, isMicOpen, isConnected;
        float retryAt, nextPlace, companyUntil, idleSince;
        string reported = "";

        public VoiceState State { get; private set; }

        /// <summary>Le jeu et le serveur permettent de se parler ici.</summary>
        public bool IsAvailable => VivoxVoice.IsBuilt && client.MaySpeak && client.VoiceRoom.Length > 0;
        public bool IsCall => IsAvailable && client.VoiceMeters == 0;

        /// <summary>Le joueur a accepté d'entendre les gens autour de lui.</summary>
        public bool HearsAround { get; private set; } = PlayerPrefs.GetInt(AroundKey, 0) == 1;
        public bool IsMicOpen => isMicOpen && State == VoiceState.On;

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

        /// <param name="head">Où se trouve la tête du joueur.</param>
        /// <param name="forward">Vers où l'on regarde.</param>
        public void Tick(Vector3 head, Vector3 forward)
        {
            float now = Time.unscaledTime;
            string room = Choose(now);
            if (room != wanted)
            {
                wanted = room;
                retryAt = 0f;
                // Au téléphone, on parle tout de suite. Dans la rue, il faut le vouloir.
                isMicOpen = IsCall;
            }
            if (service.Room.Length > 0) idleSince = now;
            if (!isBusy && now >= retryAt && (service.Room != wanted || isConnected && wanted.Length == 0 && now - idleSince > IdleSeconds)) _ = Change();
            if (State != VoiceState.On || now < nextPlace) return;
            nextPlace = now + PlaceSeconds;
            service.Place(head, forward);
            people.Clear();
            people.AddRange(service.People);
            Speaker = "";
            foreach (string id in people)
            {
                service.SetSilent(id, IsSilenced(id));
                if (service.IsTalking(id)) Speaker = id;
            }
        }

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
            RemotePlayer me = client.Me;
            if (me == null) return false;
            me.Walk.At(client.Now, out MapPoint here, out _);
            foreach (RemotePlayer other in client.Players.Values)
            {
                if (other == me || other.IsNpc) continue;
                other.Walk.At(client.Now, out MapPoint place, out _);
                if (StreetMap.Distance(here, place) < CompanyMeters) return true;
            }
            return false;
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
                State = VoiceState.Connecting;
                if (!await AskMicrophone())
                {
                    State = VoiceState.NoMicrophone;
                    retryAt = float.PositiveInfinity;
                    Report(VoiceStep.Microphone, "");
                    return;
                }
                isConnected = true;
                await service.Enter(room, client.VoiceMeters);
                State = VoiceState.On;
                service.OpenMic(isMicOpen);
                Report(VoiceStep.Ready, "");
            }
            catch (Exception error)
            {
                Debug.LogWarning($"Voix : {error.Message}");
                State = VoiceState.Failed;
                Report(service.Step, $"{error.GetType().Name} {error.Message}");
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
                say($"Tu entends les joueurs à moins de {Protocol.VoiceMeters} mètres. Touche le micro pour leur parler.");
                _ = Prepare();
                return;
            }
            if (State == VoiceState.NoMicrophone)
            {
                retryAt = 0f;
                say("Autorise le micro pour le jeu dans les réglages du téléphone.");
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
        static Task<bool> AskMicrophone()
        {
            if (Permission.HasUserAuthorizedPermission(Permission.Microphone)) return Task.FromResult(true);
            var answer = new TaskCompletionSource<bool>();
            var callbacks = new PermissionCallbacks();
            callbacks.PermissionGranted += _ => answer.TrySetResult(true);
            callbacks.PermissionDenied += _ => answer.TrySetResult(false);
            Permission.RequestUserPermission(Permission.Microphone, callbacks);
            return answer.Task;
        }
#else
        static Task<bool> AskMicrophone() => Task.FromResult(true);
#endif
    }
}
