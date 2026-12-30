using UnityEngine;

namespace SimsBabi.Game
{
    /// <summary>Posé sur l'heure et la barre de menus : elles s'effacent quand le téléphone est sorti par-dessus, pour ne pas dépasser à ses coins.</summary>
    [RequireComponent(typeof(CanvasGroup))]
    public sealed class UnderPhone : MonoBehaviour
    {
        CanvasGroup group;

        void Awake() => group = GetComponent<CanvasGroup>();

        void LateUpdate()
        {
            group.alpha = PhoneScreen.IsOut ? 0f : 1f;
            group.blocksRaycasts = !PhoneScreen.IsOut;
        }
    }
}
