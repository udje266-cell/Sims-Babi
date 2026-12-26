using System;
using UnityEngine;

namespace SimsBabi.Game
{
    /// <summary>Prévient quand un panneau disparaît, même si c'est tout l'écran autour qui se ferme.</summary>
    public sealed class PanelLife : MonoBehaviour
    {
        public Action Gone;

        void OnDisable() => Gone?.Invoke();
    }
}
