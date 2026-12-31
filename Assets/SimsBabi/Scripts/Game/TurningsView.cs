using SimsBabi.Core;
using SimsBabi.Core.Online;
using UnityEngine;

namespace SimsBabi.Game
{
    /// <summary>Les panneaux des quartiers, au bord des rues de la commune : là où l'on tourne au volant.</summary>
    public sealed class TurningsView : MonoBehaviour
    {
        const float BoardWidth = 2.6f, BoardFoot = 2.05f;

        public void Initialize(string communeId, Shapes shapes)
        {
            var builder = new MeshBuilder();
            var sculptor = new Sculptor(builder, shapes);
            foreach (Turning turning in Turnings.Of(Abidjan.City, communeId))
            {
                sculptor.PlaceAt(new Vector3(turning.Post.X, 0f, turning.Post.Y), turning.Yaw);
                string sign = "lieu_" + turning.Area.Id.Replace('/', '_');
                float height = Sculptor.SignHeight(sign, BoardWidth);
                sculptor.Block(Paint.DarkGrey, 0f, 0f, 0f, 0.12f, BoardFoot + height, 0.12f);
                sculptor.Block(Paint.White, 0f, BoardFoot, 0f, BoardWidth + 0.1f, height + 0.1f, 0.14f);
                sculptor.Sign(sign, 0f, BoardFoot + 0.05f + height / 2f, -0.08f, BoardWidth);
                sculptor.Sign(sign, 0f, BoardFoot + 0.05f + height / 2f, 0.08f, BoardWidth, 180f);
            }
            builder.Build(transform);
        }
    }
}
