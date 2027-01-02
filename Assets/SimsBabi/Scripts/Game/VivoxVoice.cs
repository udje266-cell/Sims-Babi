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
        const float PassSeconds = 8f;

        /// <summary>Au-delà, l'étape a échoué : sans limite, une réponse perdue laissait « Connexion de la voix… » à l'écran pour toujours.</summary>
        const float StartSeconds = 15f, LoginSeconds = 20f, JoinSeconds = 15f, LeaveSeconds = 6f, SoundSeconds = 8f;

        /// <summary>Un navigateur de téléphone est bien plus lent : il finissait souvent par entrer, mais après la limite, et le jeu l'en faisait ressortir.</summary>
        static float Patience => BrowserMic.IsUsed ? 2.5f : 1f;

        static bool isStarted;

        readonly OnlineClient client;
        readonly Dictionary<int, TaskCompletionSource<string>> waiting = new Dictionary<int, TaskCompletionSource<string>>();
        readonly Dictionary<string, VivoxParticipant> people = new Dictionary<string, VivoxParticipant>();
        readonly HashSet<string> silent = new HashSet<string>();
        readonly Dictionary<string, int> volumes = new Dictionary<string, int>();
        VivoxParticipant self;
        string joined = "";
        int lastTicket;
        bool isListening;

        /// <summary>Salon où l'on est vraiment, ou vide.</summary>
        public string Room { get; private set; } = "";

        /// <summary>Vrai si le jeu a été construit avec la voix.</summary>
        public static bool IsBuilt => true;

        /// <summary>Ce qui est en cours, ou ce qui vient d'échouer.</summary>
        public VoiceStep Step { get; private set; }

        public IEnumerable<string> People => people.Keys;

        /// <summary>Le micro entend le joueur, en ce moment.</summary>
        public bool IsHeard => self != null && self.SpeechDetected;

        public VivoxVoice(OnlineClient client)
        {
            this.client = client;
            client.VoicePassReceived += ReceivePass;
        }

        public async Task Enter(string room)
        {
            await Start();
            Step = VoiceStep.Room;
            await Leave();
            // Le micro s'ouvre ensuite, si le joueur le veut.
            OpenMic(false);
            for (float waited = 0f; !BrowserMic.IsHeld && waited < SoundSeconds; waited += 0.2f) await Wait(0.2f);
            // Un salon simple, le seul que connaissent les navigateurs : au téléphone et dans la rue, l'application et la page s'entendent.
            Task entry = VivoxService.Instance.JoinGroupChannelAsync(room, ChatCapability.AudioOnly);
            // La réponse peut se perdre alors qu'on y est : se voir soi-même dans le salon suffit.
            for (float waited = 0f; !entry.IsCompleted && joined != room && waited < JoinSeconds * Patience; waited += 0.1f) await Wait(0.1f);
            if (entry.IsCompleted) await entry;
            else if (joined != room) throw new TimeoutException("Le salon ne répond pas.");
            // La demande est partie ; le son arrive un peu après. Sans nouvelle, on entre quand même : un navigateur peut ne rien en dire.
            for (float waited = 0f; joined != room && waited < SoundSeconds; waited += 0.1f) await Wait(0.1f);
            Room = room;
        }

        public async Task Leave()
        {
            Forget();
            if (!isStarted || !VivoxService.Instance.IsLoggedIn) return;
            await End(VivoxService.Instance.LeaveAllChannelsAsync(), false);
        }

        /// <summary>Quitte un salon ou se déconnecte. Une page qui ne répond pas est remise à zéro : sinon, plus aucun salon ne s'ouvre.</summary>
        static async Task End(Task work, bool isLogin)
        {
            try { await Within(work, LeaveSeconds); }
            catch (TimeoutException) when (BrowserMic.IsUsed)
            {
                BrowserMic.Drop(isLogin);
                await Within(work, LeaveSeconds);
            }
        }

        /// <summary>Se déconnecte de Vivox, qui se paie au nombre de joueurs connectés en même temps.</summary>
        public async Task Stop()
        {
            await Leave();
            if (isStarted && VivoxService.Instance.IsLoggedIn) await End(VivoxService.Instance.LogoutAsync(), true);
        }

        async Task Start()
        {
            Step = VoiceStep.Start;
            if (!isStarted)
            {
                var options = new InitializationOptions();
                options.SetVivoxCredentials(client.VoiceServer, client.VoiceDomain, client.VoiceIssuer);
                await Within(UnityServices.InitializeAsync(options), StartSeconds);
                VivoxService.Instance.SetTokenProvider(this);
                await Within(VivoxService.Instance.InitializeAsync(), StartSeconds);
                BrowserMic.Mend();
                isStarted = true;
            }
            if (!isListening)
            {
                isListening = true;
                VivoxService.Instance.SetTokenProvider(this);
                VivoxService.Instance.ParticipantAddedToChannel += Meet;
                VivoxService.Instance.ParticipantRemovedFromChannel += Lose;
                VivoxService.Instance.ConnectionFailedToRecover += Forget;
                VivoxService.Instance.LoggedOut += Forget;
                VivoxService.Instance.ChannelLeft += Part;
                // Un navigateur dit « entré » dès qu'il le demande : là, seul se voir dans le salon compte.
                if (!BrowserMic.IsUsed) VivoxService.Instance.ChannelJoined += Join;
            }
            Step = VoiceStep.Login;
            // Le compte a changé sur ce téléphone.
            if (VivoxService.Instance.IsLoggedIn && VivoxService.Instance.SignedInPlayerId != client.PlayerId) await End(VivoxService.Instance.LogoutAsync(), true);
            if (VivoxService.Instance.IsLoggedIn) return;
            // Vivox ne reçoit que l'identifiant du joueur, jamais son prénom.
            Task login = VivoxService.Instance.LoginAsync(new LoginOptions { PlayerId = client.PlayerId, DisplayName = client.PlayerId });
            // Dans un navigateur, cette demande ne se termine jamais, même une fois connecté : on regarde l'état. Il dit la vérité.
            for (float waited = 0f; !login.IsCompleted && !(BrowserMic.IsUsed && VivoxService.Instance.IsLoggedIn); waited += 0.1f)
            {
                if (waited >= LoginSeconds * Patience)
                {
                    // Une page restée à moitié connectée refuserait toutes les demandes suivantes.
                    BrowserMic.Drop(true);
                    throw new TimeoutException($"Pas de réponse en {LoginSeconds * Patience:0} secondes.");
                }
                await Wait(0.1f);
            }
            if (login.IsCompleted)
            {
                // Dans un navigateur, un réglage que Vivox n'y a pas encore écrit peut échouer après la connexion.
                try { await login; }
                catch (NotImplementedException) { }
            }
            // Le paquet écrit certaines erreurs dans son journal au lieu de les lever. Son état, lui, peut suivre de peu.
            for (int i = 0; i < 30 && !VivoxService.Instance.IsLoggedIn; i++) await Wait(0.1f);
            if (!VivoxService.Instance.IsLoggedIn) throw new InvalidOperationException("La connexion n'a pas abouti.");
        }

        public void OpenMic(bool isOpen)
        {
            // Dans un navigateur, couper le micro par Vivox ne coupe pas toujours le son : la page le coupe elle-même, à la source.
            BrowserMic.Open(isOpen);
            if (!isStarted || !VivoxService.Instance.IsLoggedIn) return;
            Quietly(() =>
            {
                if (isOpen || BrowserMic.IsUsed) VivoxService.Instance.UnmuteInputDevice();
                else VivoxService.Instance.MuteInputDevice();
            });
        }

        /// <summary>Plus la personne est loin, plus sa voix est basse.</summary>
        /// <param name="part">1 tout près, 0 à la limite.</param>
        public void SetVolume(string playerId, float part)
        {
            // Une voix à -30 s'entend encore à peine.
            int volume = Mathf.RoundToInt(Mathf.Lerp(-30f, 0f, part) / 3f) * 3;
            if (!people.TryGetValue(playerId, out VivoxParticipant person) || volumes.TryGetValue(playerId, out int last) && last == volume) return;
            volumes[playerId] = volume;
            Quietly(() => person.SetLocalVolume(volume));
        }

        /// <summary>Ce qu'un navigateur ne sait pas faire ne doit pas arrêter le reste.</summary>
        static void Quietly(Action act)
        {
            try { act(); }
            catch (Exception error) { Debug.LogWarning($"Voix : {error.Message}"); }
        }

        static async Task Wait(float seconds) => await UnityEngine.Awaitable.WaitForSecondsAsync(seconds);

        /// <summary>Un navigateur n'a pas de minuterie en arrière-plan : Task.Delay n'y finirait jamais.</summary>
        static async Task Within(Task work, float seconds)
        {
            if (await Task.WhenAny(work, Wait(seconds)) != work) throw new TimeoutException($"Pas de réponse en {seconds:0} secondes.");
            await work;
        }

        public bool IsTalking(string playerId) => people.TryGetValue(playerId, out VivoxParticipant person) && person.SpeechDetected && !silent.Contains(playerId);

        /// <summary>Ne plus entendre quelqu'un, ou l'entendre à nouveau, sur ce téléphone seulement.</summary>
        public void SetSilent(string playerId, bool isSilent)
        {
            if (!people.TryGetValue(playerId, out VivoxParticipant person) || silent.Contains(playerId) == isSilent) return;
            if (isSilent)
            {
                silent.Add(playerId);
                Quietly(person.MutePlayerLocally);
            }
            else
            {
                silent.Remove(playerId);
                Quietly(person.UnmutePlayerLocally);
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
                VivoxService.Instance.LoggedOut -= Forget;
                VivoxService.Instance.ChannelLeft -= Part;
                VivoxService.Instance.ChannelJoined -= Join;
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
            if (person.IsSelf)
            {
                self = person;
                joined = person.ChannelName;
            }
            else people[person.PlayerId] = person;
        }

        void Join(string room) => joined = room;

        /// <summary>Le salon s'est fermé sans qu'on le demande, réseau coupé ou jeu resté derrière : VoiceLine y retourne.</summary>
        void Part(string room)
        {
            if (room == Room || room == joined) Forget();
        }

        void Lose(VivoxParticipant person)
        {
            people.Remove(person.PlayerId);
            silent.Remove(person.PlayerId);
            volumes.Remove(person.PlayerId);
        }

        void Forget()
        {
            people.Clear();
            silent.Clear();
            volumes.Clear();
            self = null;
            joined = "";
            Room = "";
        }

        // ---------------------------------------------------------------- Laissez-passer

        public async Task<string> GetTokenAsync(string issuer = null, TimeSpan? expiration = null, string targetUserUri = null, string action = null,
            string channelUri = null, string fromUserUri = null, string realm = null)
        {
            int ticket = ++lastTicket;
            var answer = new TaskCompletionSource<string>();
            waiting[ticket] = answer;
            client.Do(ActionKind.AskVoice, $"{action} {fromUserUri} {channelUri}", ticket);
            await Task.WhenAny(answer.Task, Wait(PassSeconds));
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

        public Task Enter(string room) => Task.CompletedTask;
        public Task Leave() => Task.CompletedTask;
        public Task Stop() => Task.CompletedTask;
        public void OpenMic(bool isOpen) { }
        public bool IsHeard => false;
        public void SetVolume(string playerId, float part) { }
        public bool IsTalking(string playerId) => false;
        public void SetSilent(string playerId, bool isSilent) { }
        public void Dispose() { }
    }
}
#endif
