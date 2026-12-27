using System;

namespace SimsBabi.Core.Online
{
    /// <summary>Les bords de lagune et de mer où l'on peut pêcher.</summary>
    public static class Shore
    {
        const float Reach = 3.5f;
        const string SeaCommune = "port-bouet";

        public static bool IsSea(string communeId) => Area.ParentId(communeId) == SeaCommune;

        public static bool IsNear(StreetMap street, MapPoint point)
        {
            for (int step = 0; step < 8; step++)
            {
                double angle = step * Math.PI / 4;
                float x = point.X + Reach * (float)Math.Cos(angle), y = point.Y + Reach * (float)Math.Sin(angle);
                if (x >= 0f && y >= 0f && x < street.Width && y < street.Depth && street.GroundAt(x, y) == Ground.Water) return true;
            }
            return false;
        }
    }
}
