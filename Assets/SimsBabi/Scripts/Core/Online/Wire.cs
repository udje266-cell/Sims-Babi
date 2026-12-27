using System;
using System.Threading.Tasks;

namespace SimsBabi.Core.Online
{
    /// <summary>
    /// Une liaison que le jeu interroge à chaque image. Un navigateur n'a ni ClientWebSocket ni travail en arrière-plan :
    /// OnlineClient passe alors par elle.
    /// </summary>
    public interface IWire : IDisposable
    {
        bool IsOpen { get; }
        bool IsClosed { get; }
        void Send(byte[] packet);

        /// <summary>Le message suivant, ou null.</summary>
        byte[] Take();
    }

    public static class Background
    {
        /// <summary>Un long calcul, à côté de l'image. Dans un navigateur, il se fait tout de suite.</summary>
        public static Task<T> Run<T>(Func<T> work)
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            return Task.FromResult(work());
#else
            return Task.Run(work);
#endif
        }
    }
}
