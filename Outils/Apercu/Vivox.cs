// Les signatures de Vivox et de Services.Core dont le jeu se sert, d'après la documentation d'Unity (com.unity.services.vivox 16). Rien ne se connecte.
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Threading.Tasks;

namespace UnityEngine
{
    public static class Awaitable { public static Task WaitForSecondsAsync(float seconds) => Task.Delay(TimeSpan.FromSeconds(seconds)); }
}

namespace Unity.Services.Core
{
    public class InitializationOptions { }
    public static class UnityServices { public static Task InitializeAsync(InitializationOptions options) => Task.CompletedTask; }
}

namespace Unity.Services.Vivox
{
    using Core;
    public enum ChatCapability { TextOnly, AudioOnly, TextAndAudio }
    public class ChannelOptions { }
    public class LoginOptions { public string PlayerId, DisplayName; }
    public interface IVivoxTokenProvider
    {
        Task<string> GetTokenAsync(string issuer = null, TimeSpan? expiration = null, string targetUserUri = null, string action = null, string channelUri = null, string fromUserUri = null, string realm = null);
    }
    public class VivoxParticipant
    {
        public string PlayerId => ""; public string ChannelName => ""; public bool IsSelf => false; public bool SpeechDetected => false;
        public void MutePlayerLocally() { }
        public void UnmutePlayerLocally() { }
        public void SetLocalVolume(int volume) { }
    }
    public interface IVivoxService
    {
        bool IsLoggedIn { get; }
        string SignedInPlayerId { get; }
        event Action<string> ChannelJoined, ChannelLeft;
        event Action<VivoxParticipant> ParticipantAddedToChannel, ParticipantRemovedFromChannel;
        event Action ConnectionFailedToRecover, LoggedOut;
        Task InitializeAsync(object options = null);
        Task LoginAsync(LoginOptions options = null);
        Task LogoutAsync();
        Task JoinGroupChannelAsync(string channelName, ChatCapability chatCapability, ChannelOptions channelOptions = null);
        Task LeaveAllChannelsAsync();
        void MuteInputDevice();
        void UnmuteInputDevice();
        void SetTokenProvider(IVivoxTokenProvider provider);
    }
    public static class VivoxService { public static IVivoxService Instance => null; }
    public static class VivoxOptions { public static InitializationOptions SetVivoxCredentials(this InitializationOptions options, string server, string domain, string issuer, string token = "") => options; }
}
