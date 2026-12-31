using SimsBabi.Core;
using SimsBabi.Core.Online;
using UnityEngine;

namespace SimsBabi.Game
{
    /// <summary>Les panneaux des quartiers au bord des routes, et les barrières des rues qui ne mènent nulle part.</summary>
    public sealed class TurningsView : MonoBehaviour
    {
        const float BoardWidth = 2.4f, BoardFoot = 2.05f;

        public void Initialize(string communeId, Shapes shapes)
        {
            if (Abidjan.City.FindPlace(communeId) == null) return;
            Roads roads = Roads.Of(communeId);
            var builder = new MeshBuilder();
            var sculptor = new Sculptor(builder, shapes);
            foreach (Signpost post in roads.Signposts())
            {
                sculptor.PlaceAt(new Vector3(post.Place.X, 0f, post.Place.Y), post.Yaw);
                string sign = Area.IsArea(post.To) ? "lieu_" + post.To.Replace('/', '_') : "bienvenue_" + post.To;
                float height = Sculptor.SignHeight(sign, BoardWidth);
                sculptor.Block(Paint.DarkGrey, 0f, 0f, 0f, 0.12f, BoardFoot + height, 0.12f);
                sculptor.Block(Paint.White, 0f, BoardFoot, 0f, BoardWidth + 0.1f, height + 0.1f, 0.14f);
                sculptor.Sign(sign, 0f, BoardFoot + 0.05f + height / 2f, -0.08f, BoardWidth);
            }
            foreach (RoadExit end in roads.Closed)
            {
                const float plank = 1.2f;
                sculptor.PlaceAt(new Vector3(end.Place.X, 0f, end.Place.Y), end.Heading);
                for (float x = -end.Width / 2f + plank / 2f; x < end.Width / 2f; x += plank)
                {
                    sculptor.Block(Paint.DarkGrey, x, 0f, -0.5f, 0.1f, 1f, 0.1f);
                    for (int row = 0; row < 2; row++)
                        for (int half = 0; half < 2; half++)
                            sculptor.Block((half + row) % 2 == 0 ? Paint.Red : Paint.White, x + (half - 0.5f) * plank / 2f, 0.4f + row * 0.35f, -0.5f, plank / 2f, 0.24f, 0.06f);
                }
            }
            builder.Build(transform);
        }
    }
}
