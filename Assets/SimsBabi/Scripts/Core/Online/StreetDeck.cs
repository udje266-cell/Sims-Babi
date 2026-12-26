using System;
using System.Collections.Generic;

namespace SimsBabi.Core.Online
{
    /// <summary>
    /// Un tronçon de viaduc ou de pont, le long de l'axe x de son objet. Les hauteurs sont celles de la chaussée.
    /// On marche dessous, jamais dessus.
    /// </summary>
    public sealed class StreetDeck
    {
        /// <summary>Épaisseur du tablier sous la chaussée.</summary>
        public const float Thickness = 1.3f;
        const float StepLength = 12f, HeadRoom = 2.6f;

        public float Length, Width, FromZ, ToZ;

        /// <summary>Virage à chaque bout, en radians vers la gauche : les tronçons voisins se coupent en biais.</summary>
        public float FromTurn, ToTurn;

        public DeckKind Kind;

        /// <summary>Une pile au milieu du tronçon.</summary>
        public bool HasPier;

        public float LowestZ => Math.Min(FromZ, ToZ);

        /// <summary>Trop bas pour passer dessous : la rampe est pleine.</summary>
        public bool IsSolid => LowestZ < HeadRoom + Thickness;

        internal PropSize Size => IsSolid ? new PropSize(Length + 1f, Width, Math.Max(FromZ, ToZ) + 1f, Length, Width)
            : new PropSize(Length + 1f, Width, Math.Max(FromZ, ToZ) + 1f, HasPier ? 1.8f : 0f, HasPier ? Math.Max(1.8f, Width - 5f) : 0f);

        /// <summary>Découpe une courbe passant par des points (x, y, hauteur) en tronçons de même longueur.</summary>
        internal static IEnumerable<StreetProp> Along(DeckKind kind, float width, string sign, float[] points)
        {
            var line = new List<(float x, float y, float z)>();
            int count = points.Length / 3;
            float At(int point, int axis)
            {
                // Au-delà des bouts, on prolonge tout droit.
                if (point < 0) return 2f * points[axis] - points[3 + axis];
                if (point >= count) return 2f * points[(count - 1) * 3 + axis] - points[(count - 2) * 3 + axis];
                return points[point * 3 + axis];
            }
            for (int i = 0; i + 1 < count; i++)
                for (int k = 0; k < 40; k++)
                {
                    float t = k / 40f;
                    float Curve(int axis)
                    {
                        float a = At(i - 1, axis), b = At(i, axis), c = At(i + 1, axis), d = At(i + 2, axis);
                        return b + 0.5f * t * (c - a + t * (2f * a - 5f * b + 4f * c - d + t * (3f * (b - c) + d - a)));
                    }
                    // Hauteur en ligne droite adoucie, pour qu'une rampe ne plonge jamais sous son point le plus bas.
                    float ease = t * t * (3f - 2f * t);
                    line.Add((Curve(0), Curve(1), At(i, 2) + (At(i + 1, 2) - At(i, 2)) * ease));
                }
            line.Add((At(count - 1, 0), At(count - 1, 1), At(count - 1, 2)));

            var travelled = new float[line.Count];
            for (int i = 1; i < line.Count; i++) travelled[i] = travelled[i - 1] + Distance(line[i - 1], line[i]);
            int pieces = Math.Max(1, (int)Math.Round(travelled[line.Count - 1] / StepLength));
            var joints = new List<(float x, float y, float z)>();
            for (int piece = 0, i = 0; piece <= pieces; piece++)
            {
                float wanted = travelled[line.Count - 1] * piece / pieces;
                while (i < line.Count - 2 && travelled[i + 1] < wanted) i++;
                float t = (wanted - travelled[i]) / Math.Max(0.0001f, travelled[i + 1] - travelled[i]);
                joints.Add((line[i].x + (line[i + 1].x - line[i].x) * t, line[i].y + (line[i + 1].y - line[i].y) * t, line[i].z + (line[i + 1].z - line[i].z) * t));
            }

            double Heading(int piece) => Math.Atan2(joints[piece + 1].y - joints[piece].y, joints[piece + 1].x - joints[piece].x);
            for (int piece = 0; piece < pieces; piece++)
            {
                (float x, float y, float z) from = joints[piece], to = joints[piece + 1];
                yield return new StreetProp
                {
                    Model = "tablier", X = (from.x + to.x) / 2f, Y = (from.y + to.y) / 2f, Yaw = (float)(-Heading(piece) * 180 / Math.PI),
                    Sign = piece == pieces / 2 ? sign : null,
                    Deck = new StreetDeck
                    {
                        Length = Distance(from, to), Width = width, FromZ = from.z, ToZ = to.z, Kind = kind,
                        FromTurn = piece == 0 ? 0f : Turn(Heading(piece - 1), Heading(piece)),
                        ToTurn = piece == pieces - 1 ? 0f : Turn(Heading(piece), Heading(piece + 1))
                    }
                };
            }
        }

        static float Distance((float x, float y, float z) a, (float x, float y, float z) b) =>
            (float)Math.Sqrt((a.x - b.x) * (a.x - b.x) + (a.y - b.y) * (a.y - b.y));

        static float Turn(double from, double to) => (float)Math.IEEERemainder(to - from, 2 * Math.PI);
    }

    /// <summary>Rail : le train passe à l'étage du dessous. Closed : en chantier, sans voitures. Trench : rampe au fond d'une tranchée.</summary>
    public enum DeckKind : byte { Road, Rail, Closed, Trench }
}
