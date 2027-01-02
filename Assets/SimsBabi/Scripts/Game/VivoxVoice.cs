#if VOIX_VIVOX
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using SimsBabi.Core.Online;
using Unity.Services.Core;
using Unity.Services.Vivox;
using UnityEngine;

namespace SimsBabi.Game
{
    /// <summary>
    /// Le son, transporté par Vivox. On n'est que dans un salon à la fois : l'appel, ou les gens autour.
    /// Chaque entrée demande un laissez-passer à notre serveur ; la clé n'est jamais sur le téléphone.
    /// </summary>
    public sealed class VivoxVoice : IVivoxTokenProvider
    {
        const int PassMilliseconds = 8000;

        /// <summary>À moins d'un mètre, la voix a toute sa force.</summary>
        const int FullMeters = 1;

        static bool isStarted;

        readonly OnlineClient client;
        readonly Dictionary<int, TaskCompletionSource<string>> waiting = new Dictionary<int, TaskCompletionSource<string>>();
        readonly Dictionary<string, VivoxParticipant> people = new Dictionary<string, VivoxParticipant>();
        readonly HashSet<string> silent = new HashSet<string>();
        int lastTicket;
        bool isListening, isAround;

        /// <summary>Salon où l'on est vraiment, ou vide.</summary>
        public string Room { get; private set; } = "";

        /// <summary>Vrai si le jeu a été construit avec la voix.</summary>
        public static bool IsBuilt => true;

        /// <summary>Ce qui est en cours, ou ce qui vient d'échouer.</summary>
        public VoiceStep Step { get; private set; }

        public IEnumerable<string> People => people.Keys;

        public VivoxVoice(OnlineClient client)
        {
            this.client = client;
            client.VoicePassReceived += ReceivePass;
        }

        public async Task Enter(string room, int meters)
        {
            await Start();
            await Leave();
            // Le micro s'ouvre ensuite, si le joueur le veut.
            VivoxService.Instance.MuteInputDevice();
            isAround = meters > 0;
            Step = VoiceStep.Room;
            if (isAround) await VivoxService.Instance.JoinPositionalChannelAsync(room, ChatCapability.AudioOnly, new Channel3DProperties(meters, FullMeters, 1f, AudioFadeModel.LinearByDistance));
            else await VivoxService.Instance.JoinGroupChannelAsync(room, ChatCapability.AudioOnly);
            Room = room;
        }

        public async Task Leave()
        {
            people.Clear();
            silent.Clear();
            Room = "";
            if (isStarted && VivoxService.Instance.IsLoggedIn) await VivoxService.Instance.LeaveAllChannelsAsync();
        }

        /// <summary>Se déconnecte de Vivox, qui se paie au nombre de joueurs connectés en même temps.</summary>
        public async Task Stop()
        {
            await Leave();
            if (isStarted && VivoxService.Instance.IsLoggedIn) await VivoxService.Instance.LogoutAsync();
        }

        async Task Start()
        {
            Step = VoiceStep.Start;
            if (!isStarted)
            {
                var options = new InitializationOptions();
                options.SetVivoxCredentials(client.VoiceServer, client.VoiceDomain, client.VoiceIssuer);
                await UnityServices.InitializeAsync(options);
                VivoxService.Instance.SetTokenProvider(this);
                await VivoxService.Instance.InitializeAsync();
                isStarted = true;
            }
            if (!isListening)
            {
                isListening = true;
                VivoxService.Instance.SetTokenProvider(this);
                VivoxService.Instance.ParticipantAddedToChannel += Meet;
                VivoxService.Instance.ParticipantRemovedFromChannel += Lose;
                VivoxService.Instance.ConnectionFailedToRecover += Forget;
            }
            Step = VoiceStep.Login;
            // Le compte a changé sur ce téléphone.
            if (VivoxService.Instance.IsLoggedIn && VivoxService.Instance.SignedInPlayerId != client.PlayerId) await VivoxService.Instance.LogoutAsync();
            if (VivoxService.Instance.IsLoggedIn) return;
            // Vivox ne reçoit que l'identifiant du joueur, jamais son prénom.
            await VivoxService.Instance.LoginAsync(new LoginOptions { PlayerId = client.PlayerId, DisplayName = client.PlayerId });
            // Le paquet écrit certaines erreurs dans son journal au lieu de les lever. Son état, lui, peut suivre de peu.
            for (int i = 0; i < 30 && !VivoxService.Instance.IsLoggedIn; i++) await UnityEngine.Awaitable.WaitForSecondsAsync(0.1f);
            if (!VivoxService.Instance.IsLoggedIn) throw new InvalidOperationException("La connexion n'a pas abouti.");
        }

        public void OpenMic(bool isOpen)
        {
            if (!isStarted || !VivoxService.Instance.IsLoggedIn) return;
            if (isOpen) VivoxService.Instance.UnmuteInputDevice();
            else VivoxService.Instance.MuteInputDevice();
        }

        /// <summary>À appeler quelques fois par seconde : d'où l'on parle et d'où l'on entend.</summary>
        public void Place(Vector3 head, Vector3 forward)
        {
            if (isAround && Room.Length > 0) VivoxService.Instance.Set3DPosition(head, head, forward, Vector3.up, Room);
        }

        public bool IsTalking(string playerId) => people.TryGetValue(playerId, out VivoxParticipant person) && person.SpeechDetected && !silent.Contains(playerId);

        /// <summary>Ne plus entendre quelqu'un, ou l'entendre à nouveau, sur ce téléphone seulement.</summary>
        public void SetSilent(string playerId, bool isSilent)
        {
            if (!people.TryGetValue(playerId, out VivoxParticipant person) || silent.Contains(playerId) == isSilent) return;
            if (isSilent)
            {
                silent.Add(playerId);
                person.MutePlayerLocally();
            }
            else
            {
                silent.Remove(playerId);
                person.UnmutePlayerLocally();
            }
        }

        public void Dispose()
        {
            client.VoicePassReceived -= ReceivePass;
            if (isListening)
            {
                VivoxService.Instance.ParticipantAddedToChannel -= Meet;
                VivoxService.Instance.ParticipantRemovedFromChannel -= Lose;
                VivoxService.Instance.ConnectionFailedToRecover -= Forget;
            }
            _ = Quit();
        }

        async Task Quit()
        {
            try { await Stop(); }
            catch (Exception error) { Debug.LogWarning($"Voix : {error.Message}"); }
        }

        void Meet(VivoxParticipant person)
        {
            if (!person.IsSelf) people[person.PlayerId] = person;
        }

        void Lose(VivoxParticipant person)
        {
            people.Remove(person.PlayerId);
            silent.Remove(person.PlayerId);
        }

        void Forget()
        {
            people.Clear();
            silent.Clear();
            Room = "";
        }

        // ---------------------------------------------------------------- Laissez-passer

        /// <summary>Un navigateur n'a pas de minuterie en arrière-plan : Task.Delay n'y finirait jamais.</summary>
        static async Task Pause() => await UnityEngine.Awaitable.WaitForSecondsAsync(PassMilliseconds / 1000f);

        public async Task<string> GetTokenAsync(string issuer = null, TimeSpan? expiration = null, string targetUserUri = null, string action = null,
            string channelUri = null, string fromUserUri = null, string realm = null)
        {
            int ticket = ++lastTicket;
            var answer = new TaskCompletionSource<string>();
            waiting[ticket] = answer;
            client.Do(ActionKind.AskVoice, $"{action} {fromUserUri} {channelUri}", ticket);
            await Task.WhenAny(answer.Task, Pause());
            waiting.Remove(ticket);
            if (answer.Task.IsCompleted && answer.Task.Result.Length > 0) return answer.Task.Result;
            throw new InvalidOperationException("Le serveur n'a pas donné de laissez-passer.");
        }

        void ReceivePass(int ticket, string pass)
        {
            if (waiting.TryGetValue(ticket, out TaskCompletionSource<string> answer)) answer.TrySetResult(pass);
        }
    }
}
#else
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using SimsBabi.Core.Online;
using UnityEngine;

namespace SimsBabi.Game
{
    /// <summary>Sans le paquet Vivox, le jeu marche : on ne fait qu'écrire.</summary>
    public sealed class VivoxVoice
    {
        public string Room => "";
        public static bool IsBuilt => false;
        public VoiceStep Step => VoiceStep.Start;
        public IEnumerable<string> People => Array.Empty<string>();

        public VivoxVoice(OnlineClient client) { }

        public Task Enter(string room, int meters) => Task.CompletedTask;
        public Task Leave() => Task.CompletedTask;
        public Task Stop() => Task.CompletedTask;
        public void OpenMic(bool isOpen) { }
        public void Place(Vector3 head, Vector3 forward) { }
        public bool IsTalking(string playerId) => false;
        public void SetSilent(string playerId, bool isSilent) { }
        public void Dispose() { }
    }
}
#endif
