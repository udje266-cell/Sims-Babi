using System;
using System.Collections.Generic;
using SimsBabi.Core;
using SimsBabi.Core.Online;
using UnityEngine;

namespace SimsBabi.Game
{
    /// <summary>
    /// Le décor d'un événement, dans la rue où il a lieu, le temps qu'il dure : scène et enceintes, tables et grillades, petits buts, arche fleurie, et des guirlandes.
    /// Rien n'arrête personne, car le serveur n'en sait rien ; et chaque objet cherche une place hors de la chaussée, loin des portes. Sans place, il manque.
    /// Une scène ou une arche est un seul maillage : une dizaine d'appels de dessin en tout, ombres comprises.
    /// </summary>
    public sealed class FestivalDecor
    {
        const float FirstRing = 3f, LastRing = 13f, DoorMeters = 2f, Sample = 0.8f, PostHeight = 5.4f, StringSag = 0.4f, HearMeters = 30f;
        const int Posts = 6, TurnSteps = 16;
        static readonly Paint[] Bulbs = { Paint.Yellow, Paint.Red, Paint.White, Paint.Green, Paint.Orange, Paint.SkyBlue };
        static readonly Paint[] Flowers = { Paint.White, Paint.Pink, Paint.Salmon, Paint.LightLeaf, Paint.Leaf };

        readonly StreetView street;
        readonly Shapes shapes;
        readonly Transform parent;

        /// <summary>Ce qui est déjà pris par le décor : le centre de chaque objet, et son rayon.</summary>
        readonly List<(MapPoint Place, float Radius)> taken = new List<(MapPoint, float)>();
        GameObject built;
        StreetMap map;
        MapPoint center;
        string shown = "";

        public FestivalDecor(StreetView street, Shapes shapes, Transform parent)
        {
            this.street = street;
            this.shapes = shapes;
            this.parent = parent;
        }

        public void Tick(OnlineClient client)
        {
            Festival now = null;
            foreach (Festival one in client.Festivals)
                if (one.CommuneId == street.CommuneId && one.Kind != null && one.IsOn(client.Now)) now = one;
            string key = now == null ? "" : $"{now.Id} {now.Place.X} {now.Place.Y}";
            if (key != shown)
            {
                shown = key;
                MeshBuilder.Clear(built);
                built = null;
                if (now != null) Build(now);
            }
            if (now == null || client.Me == null) return;
            client.Me.Walk.At(client.Now, out MapPoint here, out _);
            float near = 1f - StreetMap.Distance(here, now.Place) / HearMeters;
            // La rumeur d'une foule, déjà dans le jeu pour les marchés.
            if (near > 0f) Sounds.Hear("ambiance_marche", 0.8f * near);
        }

        void Build(Festival festival)
        {
            map = StreetMap.Of(street.CommuneId);
            center = festival.Place;
            taken.Clear();
            built = new GameObject("Événement");
            built.transform.SetParent(parent, false);
            bool wasPremium = shapes.IsPremium;
            shapes.IsPremium = PremiumLight.Covers(street.CommuneId);
            switch (festival.KindId)
            {
                case "concert":
                    // Dans une petite rue, une scène plus petite vaut mieux que pas de scène.
                    if (!Sculpt(BuildStage, 0f, 6.8f, 3.6f, 1f) && !Sculpt(BuildStage, 0f, 6.8f, 3.6f, 0.75f)) Sculpt(BuildStage, 0f, 6.8f, 3.6f, 0.55f);
                    break;
                case "match":
                    Model("but_quartier", 0f, 3f, 1.2f, 5f);
                    Model("but_quartier", 180f, 3f, 1.2f, 5f);
                    Model("banc", 90f, 2f, 0.6f, 4f);
                    Model("banc", 270f, 2f, 0.6f, 4f);
                    break;
                case "mariage":
                    Sculpt(BuildArch, 0f, 3.2f, 1f, 1f);
                    Model("table_mariage", 60f, 3.6f, 1.2f, FirstRing);
                    Model("chaises_salle", 160f, 3.6f, 0.8f, FirstRing);
                    Model("chaises_salle", 200f, 3.6f, 0.8f, FirstRing);
                    break;
                default:
                    Model("gril", 0f, 2f, 1f, FirstRing);
                    Model("tablee_0", 90f, 2.2f, 2.2f, FirstRing);
                    Model("tablee_0", 210f, 2.2f, 2.2f, FirstRing);
                    break;
            }
            BuildStrings();
            shapes.IsPremium = wasPremium;
        }

        // ---------------------------------------------------------------- Trouver une place

        /// <summary>La place libre la plus proche de cette direction, tournée vers le milieu de la fête.</summary>
        bool TryPlace(float wantedTurn, float wide, float deep, float nearest, out MapPoint place, out float yaw)
        {
            float radius = Mathf.Max(wide, deep) / 2f;
            for (float ring = nearest + deep / 2f; ring <= LastRing; ring += 1f)
                for (int i = 0; i < TurnSteps; i++)
                {
                    // De part et d'autre de la direction voulue, de plus en plus loin.
                    float turn = wantedTurn + (i % 2 == 0 ? 1f : -1f) * ((i + 1) / 2) * (360f / TurnSteps), angle = turn * Mathf.Deg2Rad;
                    place = new MapPoint(center.X + Mathf.Sin(angle) * ring, center.Y + Mathf.Cos(angle) * ring);
                    yaw = turn;
                    if (HasRoom(place, yaw, wide, deep, radius)) return true;
                }
            place = default;
            yaw = 0f;
            return false;
        }

        bool HasRoom(MapPoint place, float yaw, float wide, float deep, float radius)
        {
            foreach ((MapPoint other, float reach) in taken)
                if (StreetMap.Distance(place, other) < radius + reach) return false;
            foreach (StreetPlace door in map.Places)
                if (StreetMap.Distance(place, door.Entrance) < radius + DoorMeters) return false;
            Quaternion rotation = Quaternion.Euler(0f, yaw, 0f);
            int across = Mathf.Max(1, Mathf.CeilToInt(wide / Sample)), along = Mathf.Max(1, Mathf.CeilToInt(deep / Sample));
            for (int i = 0; i <= across; i++)
                for (int k = 0; k <= along; k++)
                {
                    Vector3 corner = rotation * new Vector3((i / (float)across - 0.5f) * wide, 0f, (k / (float)along - 0.5f) * deep);
                    if (!IsOpenGround(place.X + corner.x, place.Y + corner.z)) return false;
                }
            return true;
        }

        /// <summary>Libre à pied, et jamais sur la chaussée : aucune voiture ne traverse le décor.</summary>
        bool IsOpenGround(float x, float y)
        {
            Ground ground = map.GroundAt(x, y);
            return ground != Ground.Tarmac && !StreetMap.IsSunken(ground) && map.IsFree(new MapPoint(x, y));
        }

        bool Model(string model, float turn, float wide, float deep, float nearest)
        {
            if (!TryPlace(turn, wide, deep, nearest, out MapPoint place, out float yaw)) return false;
            taken.Add((place, Mathf.Max(wide, deep) / 2f));
            shapes.AddModel(built.transform, model, new Vector3(place.X, 0f, place.Y), yaw);
            return true;
        }

        /// <summary>Un objet dessiné ici, façade vers -Z, posé à sa taille.</summary>
        bool Sculpt(Action<Sculptor> draw, float turn, float wide, float deep, float scale)
        {
            if (!TryPlace(turn, wide * scale, deep * scale, FirstRing, out MapPoint place, out float yaw)) return false;
            taken.Add((place, Mathf.Max(wide, deep) * scale / 2f));
            var item = new GameObject("Décor de fête");
            item.transform.SetParent(built.transform, false);
            item.transform.localPosition = new Vector3(place.X, 0f, place.Y);
            item.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            item.transform.localScale = Vector3.one * scale;
            var builder = new MeshBuilder();
            draw(new Sculptor(builder, shapes));
            builder.Build(item.transform);
            return true;
        }

        // ---------------------------------------------------------------- La scène

        static void BuildStage(Sculptor pen)
        {
            const float side = 3f, back = 1.5f, front = -1.5f, deck = 0.7f, top = 4.2f;
            pen.Block(Paint.DarkGrey, 0f, 0f, 0f, 2f * side, deck, 3f);
            pen.Block(Paint.Wood, 0f, deck, 0f, 2f * side + 0.1f, 0.06f, 3.1f);
            pen.Block(Paint.Grey, 2.2f, 0f, front - 0.2f, 1f, deck / 2f, 0.4f);
            foreach (float x in new[] { -side, side })
                foreach (float z in new[] { front, back }) pen.Block(Paint.Tin, x, 0f, z, 0.16f, top, 0.16f);
            foreach (float z in new[] { front, back }) pen.Beam(Paint.Tin, new Vector3(-side, top, z), new Vector3(side, top, z), 0.18f, 0.18f);
            foreach (float x in new[] { -side, side }) pen.Beam(Paint.Tin, new Vector3(x, top, front), new Vector3(x, top, back), 0.18f, 0.18f);
            // Le fond : trois bandes de couleur.
            var bands = new[] { Paint.Purple, Paint.DeepOrange, Paint.Purple };
            for (int i = 0; i < bands.Length; i++) pen.Box(bands[i], new Vector3((i - 1) * 2f, (deck + top) / 2f, back - 0.05f), new Vector3(2f, top - deck, 0.06f));
            pen.Block(Paint.Black, 0f, top + 0.05f, 0f, 2f * side + 0.4f, 0.1f, 3.4f);
            for (int i = 0; i < 5; i++)
            {
                float x = (i - 2) * 1.2f;
                pen.Box(Paint.Black, new Vector3(x, top - 0.28f, front), new Vector3(0.24f, 0.3f, 0.3f));
                pen.Box(Bulbs[i], new Vector3(x, top - 0.45f, front), new Vector3(0.18f, 0.05f, 0.22f));
            }
            // Deux piles d'enceintes.
            foreach (float x in new[] { -2.4f, 2.4f })
                for (int level = 0; level < 2; level++)
                {
                    float bottom = deck + 0.06f + level * 0.82f;
                    pen.Block(Paint.Black, x, bottom, front + 0.4f, 0.72f, 0.8f, 0.6f);
                    pen.Box(Paint.DarkGrey, new Vector3(x, bottom + 0.3f, front + 0.08f), new Vector3(0.46f, 0.46f, 0.04f));
                    pen.Box(Paint.Grey, new Vector3(x, bottom + 0.66f, front + 0.08f), new Vector3(0.3f, 0.14f, 0.04f));
                }
            // Le micro.
            pen.Column(Paint.Black, 0f, deck + 0.06f, front + 0.7f, 0.2f, 0.2f, 0.04f);
            pen.Column(Paint.Tin, 0f, deck + 0.06f, front + 0.7f, 0.025f, 0.025f, 1.4f, 6);
            pen.Box(Paint.Black, new Vector3(0f, deck + 1.5f, front + 0.66f), new Vector3(0.09f, 0.09f, 0.16f));
        }

        // ---------------------------------------------------------------- L'arche

        static void BuildArch(Sculptor pen)
        {
            const float half = 1.3f, straight = 1.9f;
            const int steps = 12;
            foreach (float x in new[] { -half, half })
            {
                pen.Block(Paint.White, x, 0f, 0f, 0.34f, 0.3f, 0.34f);
                pen.Block(Paint.White, x, 0f, 0f, 0.1f, straight, 0.1f);
            }
            var spots = new List<Vector3>();
            for (float y = 0.5f; y < straight; y += 0.34f)
                foreach (float x in new[] { -half, half }) spots.Add(new Vector3(x, y, 0f));
            Vector3 last = new Vector3(half, straight, 0f);
            for (int i = 1; i <= steps; i++)
            {
                float angle = Mathf.PI * i / steps;
                var next = new Vector3(Mathf.Cos(angle) * half, straight + Mathf.Sin(angle) * half * 0.8f, 0f);
                pen.Beam(Paint.White, last, next, 0.1f, 0.1f);
                spots.Add(last);
                spots.Add((last + next) / 2f);
                last = next;
            }
            for (int i = 0; i < spots.Count; i++)
            {
                float size = 0.2f + i * 7 % 5 * 0.03f, aside = (i * 5 % 7 - 3) * 0.03f;
                pen.Dome(Flowers[i % Flowers.Length], spots[i].x + aside, spots[i].y - size / 2f, spots[i].z - 0.06f, size / 2f, size, 6);
                pen.Dome(Flowers[(i + 3) % Flowers.Length], spots[i].x - aside, spots[i].y - size / 2f, spots[i].z + 0.08f, size / 2f, size, 6);
            }
            // Un tapis clair jusqu'aux invités.
            pen.Block(Paint.Cream, 0f, 0f, 0f, 1.5f, 0.02f, 1f);
        }

        // ---------------------------------------------------------------- Les guirlandes

        void BuildStrings()
        {
            var posts = new List<MapPoint>();
            for (int i = 0; i < Posts; i++)
                if (TryPlace(i * 360f / Posts + 30f, 0.3f, 0.3f, 5f, out MapPoint post, out _))
                {
                    taken.Add((post, 0.3f));
                    posts.Add(post);
                }
            // Dans l'ordre autour du milieu, pour que les fils ne se croisent pas.
            posts.Sort((a, b) => Mathf.Atan2(a.Y - center.Y, a.X - center.X).CompareTo(Mathf.Atan2(b.Y - center.Y, b.X - center.X)));
            if (posts.Count < 2) return;
            var builder = new MeshBuilder();
            var pen = new Sculptor(builder, shapes);
            foreach (MapPoint post in posts)
            {
                pen.Column(Paint.DarkWood, post.X, 0f, post.Y, 0.07f, 0.05f, PostHeight, 6);
                pen.Block(Paint.Grey, post.X, 0f, post.Y, 0.4f, 0.12f, 0.4f);
            }
            for (int i = 0; i < (posts.Count == 2 ? 1 : posts.Count); i++) Hang(pen, posts[i], posts[(i + 1) % posts.Count]);
            builder.Build(built.transform);
        }

        /// <summary>Un fil et ses ampoules, plus haut que la vue du joueur, sauf au-dessus de la chaussée : un gbaka passerait dedans.</summary>
        void Hang(Sculptor pen, MapPoint from, MapPoint to)
        {
            float length = StreetMap.Distance(from, to);
            int steps = Mathf.Clamp(Mathf.RoundToInt(length / 0.8f), 2, 20);
            var line = new Vector3[steps + 1];
            for (int i = 0; i <= steps; i++)
            {
                float part = i / (float)steps;
                line[i] = new Vector3(Mathf.Lerp(from.X, to.X, part), PostHeight - 0.05f - StringSag * 4f * part * (1f - part), Mathf.Lerp(from.Y, to.Y, part));
                if (map.GroundAt(line[i].x, line[i].z) == Ground.Tarmac) return;
            }
            for (int i = 0; i < steps; i++)
            {
                pen.Beam(Paint.Black, line[i], line[i + 1], 0.02f, 0.02f);
                if (i > 0) pen.Box(Bulbs[i % Bulbs.Length], line[i] + Vector3.down * 0.06f, new Vector3(0.08f, 0.1f, 0.08f));
            }
        }
    }
}
