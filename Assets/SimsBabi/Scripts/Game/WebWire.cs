#if UNITY_WEBGL && !UNITY_EDITOR
using System;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using SimsBabi.Core.Online;
using UnityEngine;
using UnityEngine.Networking;

namespace SimsBabi.Game
{
    /// <summary>Le réseau vu d'un navigateur : voir Plugins/Web/Liaison.jslib.</summary>
    public sealed class WebWire : IWire
    {
        [DllImport("__Internal")] static extern void BabiWireOpen(string address);
        [DllImport("__Internal")] static extern int BabiWireState();
        [DllImport("__Internal")] static extern void BabiWireSend(byte[] data, int length);
        [DllImport("__Internal")] static extern int BabiWireNext();
        [DllImport("__Internal")] static extern void BabiWireTake(byte[] data);
        [DllImport("__Internal")] static extern void BabiWireClose();
        [DllImport("__Internal")] static extern void BabiLeave(string address);

        [DllImport("__Internal")] static extern void BabiKeep(string key, string text);
        [DllImport("__Internal")] static extern string BabiKept(string key);

        WebWire(string address) => BabiWireOpen(address);

        public bool IsOpen => BabiWireState() == 1;
        public bool IsClosed => BabiWireState() == 2;
        public void Send(byte[] packet) => BabiWireSend(packet, packet.Length);

        public byte[] Take()
        {
            int length = BabiWireNext();
            if (length < 0) return null;
            var packet = new byte[length];
            BabiWireTake(packet);
            return packet;
        }

        public void Dispose() => BabiWireClose();

        /// <summary>Le jeu et son serveur ont la même adresse : celle de la page.</summary>
        public static string Address
        {
            get
            {
                var page = new Uri(Application.absoluteURL);
                return $"{(page.Scheme == "https" ? "wss" : "ws")}://{page.Authority}/jeu";
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Prepare()
        {
            OnlineClient.NewWire = address => new WebWire(address);
            AccountLink.Post = Post;
            // Les réglages du jeu s'écrivent en arrière-plan et pouvaient se perdre quand la page s'en va ; cette mémoire-là s'écrit tout de suite.
            AccountScreen.Keep = (key, text) => BabiKeep(key, text);
            AccountScreen.Kept = key => BabiKept(key) ?? "";
            AccountScreen.Leave = address => BabiLeave(address);
        }

        static Task<(bool, string)> Post(Uri address, string body)
        {
            var answer = new TaskCompletionSource<(bool, string)>();
            var request = new UnityWebRequest(address, "POST", new DownloadHandlerBuffer(), new UploadHandlerRaw(System.Text.Encoding.UTF8.GetBytes(body))) { timeout = 20 };
            request.SendWebRequest().completed += _ =>
            {
                bool isLost = request.result == UnityWebRequest.Result.ConnectionError;
                if (isLost) answer.SetException(new TaskCanceledException());
                else answer.SetResult((request.result == UnityWebRequest.Result.Success, request.downloadHandler.text));
                request.Dispose();
            };
            return answer.Task;
        }
    }
}
#endif
