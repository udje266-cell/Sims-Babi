using SimsBabi.Core;
using UnityEngine;

namespace SimsBabi.Game
{
    /// <summary>Permet de retrouver le meuble derrière un objet cliqué.</summary>
    public sealed class FurnitureView : MonoBehaviour
    {
        public Furniture Item { get; set; }
    }
}
