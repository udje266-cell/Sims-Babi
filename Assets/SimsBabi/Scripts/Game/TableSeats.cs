using System.Collections.Generic;
using UnityEngine;

namespace SimsBabi.Game
{
    /// <summary>
    /// Les chaises et les tabourets dessinés avec chaque table, relevés sur les modèles : x et z depuis le milieu, hauteur de l'assise, et l'angle vers lequel on regarde.
    /// Le premier arrivé prend la première place, devant la table.
    /// </summary>
    public static class TableSeats
    {
        /// <summary>Hauteur d'assise pour laquelle l'animation est faite, et le petit enfoncement du coussin.</summary>
        const float ClipSeat = 0.45f, Sink = 0.02f;

        static readonly Dictionary<string, float[]> Seats = new Dictionary<string, float[]>
        {
            ["table"] = new[] { -0.71f, 0f, 0.42f, 90f, 0.71f, 0f, 0.42f, -90f },
            ["glass_table"] = new[] { -0.4f, -0.34f, 0.43f, 0f, 0.4f, -0.34f, 0.43f, 0f, -0.4f, 0.34f, 0.43f, 180f, 0.4f, 0.34f, 0.43f, 180f },
            ["round_dining"] = new[] { -0.5f, -0.49f, 0.46f, 45f, 0.49f, -0.5f, 0.46f, -45f, -0.49f, 0.5f, 0.46f, 135f, 0.5f, 0.49f, 0.46f, -135f },
            ["farm_table"] = new[] { -0.75f, -0.74f, 0.45f, 0f, 0f, -0.74f, 0.45f, 0f, 0.75f, -0.74f, 0.45f, 0f, -0.75f, 0.74f, 0.45f, 180f, 0f, 0.74f, 0.45f, 180f, 0.75f, 0.74f, 0.45f, 180f },
            ["dining_table"] = new[]
            {
                0f, -0.74f, 0.49f, 0f, -0.77f, -0.74f, 0.49f, 0f, 0.77f, -0.74f, 0.49f, 0f, 0f, 0.74f, 0.49f, 180f, -0.77f, 0.74f, 0.49f, 180f, 0.77f, 0.74f, 0.49f, 180f, -1.28f, 0f, 0.49f, 90f, 1.28f, 0f, 0.49f, -90f
            },
            ["kids_table"] = new[] { -0.42f, 0f, 0.26f, 90f, 0.42f, 0f, 0.26f, -90f },
            ["kitchen_island"] = new[] { 0f, -0.64f, 0.67f, 0f, -0.85f, -0.64f, 0.67f, 0f, 0.85f, -0.64f, 0.67f, 0f },
            ["home_bar"] = new[] { -0.45f, -0.34f, 0.75f, 0f, 0.45f, -0.34f, 0.75f, 0f },
            ["vanity"] = new[] { 0f, -0.3f, 0.51f, 0f },
            ["vanity_small"] = new[] { 0f, -0.3f, 0.46f, 0f }
        };

        public static bool Has(string model) => Seats.ContainsKey(model);

        /// <param name="rank">Rang de celui qui s'assoit parmi ceux qui s'en servent.</param>
        public static bool TryGet(string model, int rank, out Vector3 place, out float yaw)
        {
            place = Vector3.zero;
            yaw = 0f;
            if (!Seats.TryGetValue(model, out float[] all)) return false;
            int at = rank % (all.Length / 4) * 4;
            place = new Vector3(all[at], all[at + 2] - ClipSeat + Sink, all[at + 1]);
            yaw = all[at + 3];
            return true;
        }
    }
}
