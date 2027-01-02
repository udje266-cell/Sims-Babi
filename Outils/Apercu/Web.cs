#if UNITY_WEBGL
// Les signatures de Unity dont se sert le code réservé au navigateur : pour le compiler, pas pour le lancer.
using System;
using System.Text;

namespace UnityEngine
{
    public enum AudioType { MPEG }
    public enum RuntimeInitializeLoadType { AfterSceneLoad, BeforeSceneLoad }
    public sealed class RuntimeInitializeOnLoadMethodAttribute : Attribute { public RuntimeInitializeOnLoadMethodAttribute(RuntimeInitializeLoadType when) { } }
    public class AsyncOperation { public event Action<AsyncOperation> completed { add { } remove { } } }
    public class AssetBundle : Object
    {
        public string[] GetAllAssetNames() => null;
        public T LoadAsset<T>(string name) where T : Object => null;
        public void Unload(bool withObjects) { }
    }
}

namespace UnityEngine.Networking
{
    public class DownloadHandler { public string text => null; }
    public class DownloadHandlerBuffer : DownloadHandler { }
    public class DownloadHandlerAssetBundle : DownloadHandler { public static AssetBundle GetContent(UnityWebRequest request) => null; }
    public class DownloadHandlerAudioClip : DownloadHandler
    {
        public bool compressed { get; set; }
        public static AudioClip GetContent(UnityWebRequest request) => null;
    }
    public class UploadHandlerRaw { public UploadHandlerRaw(byte[] data) { } }
    public class UnityWebRequestAsyncOperation : AsyncOperation { }
    public class UnityWebRequest : IDisposable
    {
        public enum Result { InProgress, Success, ConnectionError, ProtocolError, DataProcessingError }
        public UnityWebRequest(string address, string method, DownloadHandler down, UploadHandlerRaw up) { }
        public UnityWebRequest(Uri address, string method, DownloadHandler down, UploadHandlerRaw up) { }
        public static UnityWebRequest Get(string address) => null;
        public int timeout { get; set; }
        public Result result => Result.Success;
        public long responseCode => 0;
        public string url => null;
        public string error => null;
        public DownloadHandler downloadHandler => null;
        public void SetRequestHeader(string name, string value) { }
        public UnityWebRequestAsyncOperation SendWebRequest() => null;
        public void Dispose() { }
    }
    public static class UnityWebRequestAssetBundle { public static UnityWebRequest GetAssetBundle(string address) => null; }
    public static class UnityWebRequestMultimedia { public static UnityWebRequest GetAudioClip(string address, AudioType type) => null; }
}
#endif
