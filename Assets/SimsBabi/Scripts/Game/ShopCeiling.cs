using System.Collections.Generic;
using SimsBabi.Core.Online;
using UnityEngine;

namespace SimsBabi.Game
{
    /// <summary>
    /// Le plafond et le haut des murs d'un magasin ou d'un centre commercial, percé là où l'étage a son vide.
    /// Il s'efface dès que la caméra passe au-dessus.
    /// </summary>
    public sealed class ShopCeiling
    {
        /// <summary>Le bas du mur est déjà là (mur_enseigne, mur_magasin) : on part un peu sous son sommet.</summary>
        const float WallTop = 3.4f, Gap = 0.12f, LightStep = 6f;

        static readonly Color Plaster = new Color(0.95f, 0.94f, 0.9f), Beam = new Color(0.8f, 0.78f, 0.73f), Light = new Color(1.5f, 1.48f, 1.4f);

        readonly GameObject[] ceilings;

        public ShopCeiling(StreetMap map, Shapes shapes, GameObject[] levels)
        {
            ceilings = new GameObject[levels.Length];
            for (int level = 0; level < levels.Length; level++)
            {
                ceilings[level] = new GameObject("Plafond");
                ceilings[level].transform.SetParent(levels[level].transform, false);
                if (!FindRoom(map, level, out Rect room)) continue;
                var holes = new List<Rect>();
                foreach (StreetZone zone in map.Zones)
                    if (zone.Ground == Ground.Atrium && map.LevelOf((zone.MinY + zone.MaxY) / 2f) == level + 1)
                        holes.Add(Rect.MinMaxRect(zone.MinX, zone.MinY - map.LevelDepth, zone.MaxX, zone.MaxY - map.LevelDepth));
                var builder = new MeshBuilder();
                Cover(builder, shapes, room, holes, StreetMap.LevelHeight - Gap);
                // Par le vide, on aperçoit le plafond de l'étage.
                if (holes.Count > 0) Cover(builder, shapes, room, new List<Rect>(), StreetMap.LevelHeight * 2f - Gap);
                builder.Build(ceilings[level].transform);
                foreach (MeshRenderer part in ceilings[level].GetComponentsInChildren<MeshRenderer>()) part.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                // Dans Outils/blender/galeries.py, le plafond est à 1 m du pied de la verrière et à 2 m de celui du lustre.
                float top = StreetMap.LevelHeight * (holes.Count > 0 ? 2f : 1f) - Gap;
                shapes.AddModel(ceilings[level].transform, "verriere_galerie", new Vector3(room.center.x, top - 1f, room.center.y));
                for (int side = -1; side <= 1; side += 2)
                    if (room.width > 40f) shapes.AddModel(ceilings[level].transform, "suspension_galerie", new Vector3(room.center.x + side * room.width * 0.4f, StreetMap.LevelHeight - Gap - 2f, room.center.y));
            }
        }

        public void Tick(Vector3 camera)
        {
            foreach (GameObject ceiling in ceilings)
                if (ceiling.activeSelf != camera.y < StreetMap.LevelHeight - 0.5f) ceiling.SetActive(!ceiling.activeSelf);
        }

        /// <summary>Le sol carrelé d'un niveau, d'un mur à l'autre.</summary>
        public static bool FindRoom(StreetMap map, int level, out Rect room)
        {
            room = default;
            bool isFound = false;
            foreach (StreetZone zone in map.Zones)
            {
                if (zone.Ground != Ground.Tiles || map.LevelOf((zone.MinY + zone.MaxY) / 2f) != level) continue;
                Rect area = Rect.MinMaxRect(zone.MinX, zone.MinY, zone.MaxX, zone.MaxY);
                room = isFound ? Rect.MinMaxRect(Mathf.Min(room.xMin, area.xMin), Mathf.Min(room.yMin, area.yMin), Mathf.Max(room.xMax, area.xMax), Mathf.Max(room.yMax, area.yMax)) : area;
                isFound = true;
            }
            return isFound;
        }

        static void Cover(MeshBuilder builder, Shapes shapes, Rect room, List<Rect> holes, float height)
        {
            Material plaster = shapes.GetMaterial(Plaster, "crepi"), beam = shapes.GetMaterial(Beam), light = shapes.GetMaterial(Light);
            // Le haut des murs, tourné vers la salle : de dehors, la caméra voit à travers.
            float middle = (WallTop + height) / 2f;
            Vector3 up = Vector3.up * (height - WallTop) / 2f, along = Vector3.right * room.width / 2f, across = Vector3.forward * room.height / 2f;
            builder.Quad(plaster, new Vector3(room.center.x, middle, room.yMax), along, up);
            builder.Quad(plaster, new Vector3(room.center.x, middle, room.yMin), -along, up);
            builder.Quad(plaster, new Vector3(room.xMax, middle, room.center.y), -across, up);
            builder.Quad(plaster, new Vector3(room.xMin, middle, room.center.y), across, up);

            List<float> xs = Cuts(room.xMin, room.xMax, holes, true), ys = Cuts(room.yMin, room.yMax, holes, false);
            for (int i = 0; i + 1 < xs.Count; i++)
                for (int j = 0; j + 1 < ys.Count; j++)
                    if (!IsOpen(holes, (xs[i] + xs[i + 1]) / 2f, (ys[j] + ys[j + 1]) / 2f)) Under(builder, plaster, xs[i], ys[j], xs[i + 1], ys[j + 1], height);

            // Des poutres dans la largeur et, entre elles, trois lignes de lumière.
            int bays = Mathf.Max(1, Mathf.RoundToInt(room.width / LightStep));
            float step = room.width / bays;
            for (int i = 0; i < bays; i++)
            {
                float x = room.xMin + i * step;
                if (i > 0 && !Crosses(holes, x, room)) Girder(builder, beam, x, room, height);
                foreach (float part in new[] { 0.2f, 0.5f, 0.8f })
                {
                    float y = room.yMin + room.height * part;
                    if (IsOpen(holes, x + step / 2f, y) || IsOpen(holes, x + step / 2f - 1.4f, y) || IsOpen(holes, x + step / 2f + 1.4f, y)) continue;
                    Under(builder, light, x + step / 2f - 1.4f, y - 0.16f, x + step / 2f + 1.4f, y + 0.16f, height - 0.03f);
                }
            }
        }

        static void Girder(MeshBuilder builder, Material material, float x, Rect room, float height)
        {
            const float half = 0.14f, drop = 0.24f;
            Vector3 along = Vector3.forward * room.height / 2f, up = Vector3.up * drop / 2f;
            builder.Quad(material, new Vector3(x + half, height - drop / 2f, room.center.y), along, up);
            builder.Quad(material, new Vector3(x - half, height - drop / 2f, room.center.y), -along, up);
            Under(builder, material, x - half, room.yMin, x + half, room.yMax, height - drop);
        }

        /// <summary>Une surface vue d'en dessous.</summary>
        static void Under(MeshBuilder builder, Material material, float minX, float minZ, float maxX, float maxZ, float y) =>
            builder.Quad(material, new Vector3((minX + maxX) / 2f, y, (minZ + maxZ) / 2f), Vector3.left * (maxX - minX) / 2f, Vector3.forward * (maxZ - minZ) / 2f, 0.25f);

        static bool IsOpen(List<Rect> holes, float x, float y) => holes.Exists(hole => hole.Contains(new Vector2(x, y)));
        static bool Crosses(List<Rect> holes, float x, Rect room) => holes.Exists(hole => x > hole.xMin - 0.2f && x < hole.xMax + 0.2f);

        static List<float> Cuts(float from, float to, List<Rect> holes, bool alongX)
        {
            var cuts = new List<float> { from, to };
            foreach (Rect hole in holes)
            {
                cuts.Add(Mathf.Clamp(alongX ? hole.xMin : hole.yMin, from, to));
                cuts.Add(Mathf.Clamp(alongX ? hole.xMax : hole.yMax, from, to));
            }
            cuts.Sort();
            return cuts;
        }
    }
}
