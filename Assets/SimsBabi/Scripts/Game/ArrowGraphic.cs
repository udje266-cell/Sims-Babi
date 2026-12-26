using UnityEngine;
using UnityEngine.UI;

namespace SimsBabi.Game
{
    /// <summary>La flèche de la voiture sur la carte ; sans rotation, elle pointe vers le haut.</summary>
    public sealed class ArrowGraphic : FlatGraphic
    {
        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            Rect area = rectTransform.rect;
            Vector2 At(float x, float y) => area.center + new Vector2(x * area.width / 2f, y * area.height / 2f);
            // Deux moitiés, l'une plus sombre : on voit tout de suite où est l'avant.
            AddShape(mesh, new[] { At(0f, 0.95f), At(-0.72f, -0.8f), At(0f, -0.4f) }, color);
            AddShape(mesh, new[] { At(0f, 0.95f), At(0f, -0.4f), At(0.72f, -0.8f) }, color * new Color(0.72f, 0.72f, 0.72f, 1f));
        }
    }
}
