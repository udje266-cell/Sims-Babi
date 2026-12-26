using System;
using System.Collections.Generic;
using SimsBabi.Core.Online;
using UnityEngine;

namespace SimsBabi.Game
{
    /// <summary>
    /// Dessine les objets de rue qui n'ont pas de modèle importé : étals, maquis, immeubles, lieux connus.
    /// Chacun tient dans la taille donnée par StreetModels, façade vers -Z. Les enseignes sont des clins d'œil,
    /// jamais de vraies marques.
    /// </summary>
    public sealed partial class Landmarks
    {
        static readonly Paint[] Pastels = { Paint.Cream, Paint.Beige, Paint.Pink, Paint.Mint, Paint.Ochre, Paint.Stone, Paint.SkyBlue };
        static readonly Paint[] Brights = { Paint.Orange, Paint.Blue, Paint.Green, Paint.Red, Paint.Yellow, Paint.Teal, Paint.Purple };
        static readonly Paint[] Clothes = { Paint.Red, Paint.White, Paint.Yellow, Paint.Blue, Paint.Purple, Paint.Orange, Paint.Green, Paint.Pink };

        readonly Dictionary<string, Action<StreetProp>> drawings;
        readonly Sculptor s;
        int seed;

        public Landmarks(Sculptor sculptor)
        {
            s = sculptor;
            drawings = new Dictionary<string, Action<StreetProp>>
            {
                ["maquis"] = DrawMaquis, ["comptoir"] = DrawCounter, ["tablee"] = DrawTable, ["gril"] = DrawGrill, ["garbadrome"] = DrawGarbadrome,
                ["kiosque"] = DrawKiosk, ["etals_vivres"] = DrawStalls, ["etals_pagnes"] = DrawStalls, ["etals_telephones"] = DrawStalls,
                ["immeuble_balcons"] = DrawBalconies, ["cour"] = DrawCourtyard, ["cloture"] = DrawFence, ["banc"] = DrawBench,
                ["lampadaire"] = DrawLamp, ["poteau_bois"] = DrawPole, ["affiche"] = DrawBillboard, ["panneau"] = DrawPanel, ["passage_pieton"] = DrawCrossing,
                ["garde_corps"] = DrawRailing, ["bambou"] = DrawBamboo, ["arbre"] = DrawTree, ["fromager"] = DrawGiantTree, ["quai_gare"] = DrawPlatform, ["car"] = DrawCoach,
                ["centre_commercial"] = DrawMall, ["halle"] = DrawMarketHall, ["mosquee"] = DrawMosque, ["mosquee_carree"] = DrawSquareMosque,
                ["cathedrale"] = DrawCathedral, ["pyramide"] = DrawPyramid, ["tour_cuivre"] = DrawCopperTower, ["hotel"] = DrawHotel,
                ["universite"] = DrawUniversity, ["mairie"] = DrawTownHall, ["rond_point"] = DrawRoundabout, ["monument"] = DrawMonument,
                ["phare"] = DrawLighthouse, ["palais"] = DrawPalace, ["scene"] = DrawStage, ["chapelle"] = DrawChapel, ["station"] = DrawStation,
                ["gare_lagunaire"] = DrawFerryStop, ["bateau_bus"] = DrawFerry, ["pirogue"] = DrawCanoe, ["pont_haubans"] = DrawCableBridge, ["pont"] = DrawBridge,
                ["loin_immeuble"] = DrawFarBlock, ["loin_cour"] = DrawFarHouse, ["loin_arbre"] = DrawFarTree, ["loin_villa"] = DrawFarVilla, ["loin_tour"] = DrawFarTower,
            };
        }

        /// <summary>Crée un objet de rue, qu'il vienne d'un modèle importé ou d'un dessin d'ici.</summary>
        public static GameObject Create(Shapes shapes, Transform parent, StreetProp prop)
        {
            var position = new Vector3(prop.X, 0f, prop.Y);
            var builder = new MeshBuilder();
            var landmarks = new Landmarks(new Sculptor(builder, shapes));
            if (!landmarks.Knows(prop.Model)) return shapes.AddModel(parent, prop.Model, position, prop.Yaw);

            var item = new GameObject(prop.Model);
            item.transform.SetParent(parent, false);
            item.transform.localPosition = position;
            item.transform.localRotation = Quaternion.Euler(0f, prop.Yaw, 0f);
            landmarks.Draw(prop, false);
            builder.Build(item.transform);
            return item;
        }

        public bool Knows(string model) => drawings.ContainsKey(model);

        /// <summary>Ajoute l'objet au maillage en cours, à sa place si inPlace, sinon à l'origine.</summary>
        public void Draw(StreetProp prop, bool inPlace)
        {
            s.PlaceAt(inPlace ? new Vector3(prop.X, 0f, prop.Y) : Vector3.zero, inPlace ? prop.Yaw : 0f);
            // Les couleurs dépendent de l'emplacement : variées, mais les mêmes sur tous les téléphones.
            seed = Mathf.RoundToInt(prop.X * 7f + prop.Y * 13f) & 0xffff;
            drawings[prop.Model](prop);
        }

        Paint Pick(Paint[] paints, int offset = 0) => paints[(seed + offset) % paints.Length];

        // ---------------------------------------------------------------- Manger et boire

        void DrawMaquis(StreetProp prop)
        {
            Paint band = Pick(Brights);
            s.Block(Paint.Stone, 0f, 0f, 0f, 9.6f, 0.05f, 6.6f);
            foreach (float x in new[] { -4.6f, 0f, 4.6f })
                foreach (float z in new[] { -3.1f, 3.1f }) s.Block(Paint.DarkWood, x, 0f, z, 0.16f, 3f, 0.16f);
            // Toit de tôle en pente, bandeau peint à l'avant.
            for (int i = 0; i < 10; i++)
            {
                float x = -4.5f + i;
                s.Beam(i % 3 == 1 ? Paint.Rust : Paint.Tin, new Vector3(x, 3.25f, -3.5f), new Vector3(x, 2.8f, 3.5f), 1f, 0.07f);
            }
            s.Box(band, new Vector3(0f, 3.15f, -3.5f), new Vector3(10f, 0.5f, 0.1f));
            s.Block(Paint.White, 0f, 3.2f, -3.45f, 5.4f, 0.1f, 0.1f);
            s.Sign(prop.Sign, 0f, 3.25f + Sculptor.SignHeight(prop.Sign, 5f) / 2f, -3.56f, 5f);
            // Mur du fond à mi-hauteur, décoré, et guirlande.
            s.Block(band, 0f, 0f, 3.3f, 9.6f, 1.1f, 0.15f);
            s.Block(Paint.Cream, 0f, 1.1f, 3.3f, 9.6f, 0.9f, 0.12f);
            for (int i = 0; i < 12; i++) s.Box(Clothes[i % Clothes.Length], new Vector3(-4.4f + i * 0.8f, 2.65f, -3.2f), new Vector3(0.22f, 0.28f, 0.02f));
        }

        void DrawCounter(StreetProp prop)
        {
            s.Block(Paint.Wood, 0f, 0f, -0.2f, 4.6f, 1f, 0.6f);
            s.Block(Paint.DarkWood, 0f, 1f, -0.25f, 4.8f, 0.08f, 0.8f);
            s.Block(Paint.White, 1.7f, 0f, 0.4f, 0.9f, 1.6f, 0.5f);
            s.Block(Paint.LightGlass, 1.7f, 0.5f, 0.14f, 0.7f, 0.95f, 0.02f);
            for (int i = 0; i < 9; i++) Bottle(-1.9f + i * 0.28f, 1.08f, -0.2f, i % 3 == 0 ? Paint.Green : Paint.Bronze);
            foreach (float x in new[] { -1.6f, -0.9f }) s.Block(Paint.Red, x, 0f, 0.4f, 0.6f, 0.9f, 0.4f);
        }

        void Bottle(float x, float y, float z, Paint paint)
        {
            s.Column(paint, x, y, z, 0.04f, 0.04f, 0.18f, 6);
            s.Column(paint, x, y + 0.18f, z, 0.018f, 0.018f, 0.09f, 5);
        }

        /// <summary>Table et chaises en plastique ; l'assise est à la hauteur de l'animation « assis ».</summary>
        void DrawTable(StreetProp prop)
        {
            Paint chair = Pick(new[] { Paint.White, Paint.Blue, Paint.Red, Paint.Green, Paint.White });
            s.Block(Paint.White, 0f, 0.68f, 0f, 0.85f, 0.05f, 0.85f);
            s.Column(Paint.White, 0f, 0f, 0f, 0.16f, 0.06f, 0.68f, 6);
            Bottle(0.1f, 0.73f, 0.15f, Paint.Green);
            Bottle(-0.2f, 0.73f, -0.05f, Paint.Bronze);
            s.Column(Paint.Cream, 0.18f, 0.73f, -0.2f, 0.13f, 0.17f, 0.05f, 8);
            Chair(chair, 0.85f, 0f, 1f, 0f);
            Chair(chair, -0.85f, 0f, -1f, 0f);
            Chair(chair, 0f, 0.85f, 0f, 1f);
        }

        void Chair(Paint paint, float x, float z, float outX, float outZ)
        {
            s.Block(paint, x, 0.4f, z, 0.44f, 0.05f, 0.44f);
            s.Block(paint, x + outX * 0.21f, 0.42f, z + outZ * 0.21f, outX != 0f ? 0.05f : 0.44f, 0.45f, outX != 0f ? 0.44f : 0.05f);
            foreach (float dx in new[] { -0.18f, 0.18f })
                foreach (float dz in new[] { -0.18f, 0.18f }) s.Block(paint, x + dx, 0f, z + dz, 0.05f, 0.4f, 0.05f);
        }

        /// <summary>Fût coupé en deux : braises, poissons et poulets.</summary>
        void DrawGrill(StreetProp prop)
        {
            foreach (float x in new[] { -0.75f, 0.75f }) s.Block(Paint.DarkGrey, x, 0f, 0f, 0.08f, 0.65f, 0.5f);
            s.Block(Paint.Black, 0f, 0.55f, 0f, 1.7f, 0.3f, 0.75f);
            s.Block(Paint.Ember, 0f, 0.85f, 0f, 1.55f, 0.02f, 0.6f);
            for (int i = 0; i < 9; i++) s.Block(Paint.Grey, -0.72f + i * 0.18f, 0.9f, 0f, 0.02f, 0.02f, 0.7f);
            for (int i = 0; i < 5; i++) s.Block(i % 2 == 0 ? Paint.Copper : Paint.Fish, -0.6f + i * 0.3f, 0.92f, i % 2 == 0 ? 0.08f : -0.05f, 0.16f, 0.07f, 0.4f);
        }

        void DrawGarbadrome(StreetProp prop)
        {
            Paint wall = Pick(new[] { Paint.Blue, Paint.Green, Paint.Teal });
            // Cabane de planches, ouverte devant.
            s.Block(wall, 0f, 0f, 1.5f, 4.8f, 2.5f, 0.12f);
            foreach (float x in new[] { -2.4f, 2.4f })
            {
                s.Block(wall, x, 0f, 0.5f, 0.12f, 2.5f, 2f);
                s.Block(Paint.DarkWood, x, 0f, -1.5f, 0.12f, 2.5f, 0.12f);
            }
            s.Beam(Paint.Tin, new Vector3(0f, 2.75f, -1.7f), new Vector3(0f, 2.45f, 1.7f), 5f, 0.07f);
            s.Sign(prop.Sign, 0f, 2.4f + Sculptor.SignHeight(prop.Sign, 4.4f) / 2f, -1.74f, 4.4f);
            // Comptoir : bassine d'attiéké, thon frit, piment et oignon.
            s.Block(Paint.Wood, 0f, 0f, 0.5f, 4.2f, 0.9f, 0.7f);
            s.Column(Paint.LightGlass, -1.3f, 0.9f, 0.5f, 0.4f, 0.5f, 0.22f, 10);
            s.Dome(Paint.Attieke, -1.3f, 1.1f, 0.5f, 0.44f, 0.25f, 10);
            s.Block(Paint.Tin, 0.1f, 0.9f, 0.5f, 1f, 0.08f, 0.55f);
            for (int i = 0; i < 6; i++) s.Block(Paint.Copper, -0.25f + i % 3 * 0.32f, 0.98f, 0.38f + i / 3 * 0.24f, 0.26f, 0.12f, 0.18f);
            s.Dome(Paint.Green, 1.2f, 0.9f, 0.4f, 0.16f, 0.14f, 8);
            s.Dome(Paint.Red, 1.55f, 0.9f, 0.55f, 0.16f, 0.14f, 8);
            // Banc de bois devant.
            s.Block(Paint.Wood, 0f, 0.42f, -1f, 3.6f, 0.07f, 0.35f);
            foreach (float x in new[] { -1.5f, 1.5f }) s.Block(Paint.DarkWood, x, 0f, -1f, 0.1f, 0.42f, 0.3f);
        }

        void DrawKiosk(StreetProp prop)
        {
            Paint wall = prop.Sign == "vague" ? Paint.SkyBlue : prop.Sign == "coiffure" ? Paint.Purple : prop.Sign == "cafe" ? Paint.Red : prop.Sign == "journaux" ? Paint.Navy : Paint.Orange;
            s.Block(wall, 0f, 0f, 0.1f, 3.2f, 2.4f, 2f);
            s.Block(Paint.Black, 0f, 1.05f, -0.92f, 2.4f, 0.85f, 0.04f);
            s.Block(Paint.Wood, 0f, 0.95f, -1.05f, 2.6f, 0.08f, 0.35f);
            s.Block(Paint.Tin, 0f, 2.4f, 0f, 3.5f, 0.1f, 2.4f);
            s.Sign(prop.Sign, 0f, 2.18f, -0.93f, 2.1f);
            for (int i = 0; i < 6; i++)
                s.Beam(i % 2 == 0 ? wall : Paint.White, new Vector3(-1.375f + i * 0.55f, 1.8f, -1.6f), new Vector3(-1.375f + i * 0.55f, 2f, -0.9f), 0.55f, 0.04f);
        }

        // ---------------------------------------------------------------- Marché

        /// <summary>Quatre étals sous leurs bâches, servis des deux côtés.</summary>
        void DrawStalls(StreetProp prop)
        {
            for (int i = 0; i < 4; i++)
            {
                float x = -3f + i * 2f;
                Paint cover = new[] { Paint.Blue, Paint.Yellow, Paint.Stone, Paint.Orange, Paint.Green, Paint.Yellow }[(seed + i * 5) % 6];
                foreach (float px in new[] { -0.9f, 0.9f }) s.Block(Paint.DarkWood, x + px, 0f, 0f, 0.07f, 2.3f, 0.07f);
                float tilt = i % 2 == 0 ? 0.12f : -0.1f;
                s.Beam(cover, new Vector3(x, 2.35f - tilt, -1.25f), new Vector3(x, 2.35f + tilt, 1.25f), 1.96f, 0.04f);
                s.Block(Paint.Wood, x, 0f, 0f, 1.75f, 0.75f, 1.7f);
                if (prop.Model == "etals_vivres") Food(x, i);
                else if (prop.Model == "etals_pagnes") Fabrics(x, i);
                else Phones(x, i);
            }
        }

        void Food(float x, int stall)
        {
            Paint[] goods = { Paint.Red, Paint.Green, Paint.Yellow, Paint.Orange, Paint.Purple, Paint.LightLeaf, Paint.Attieke, Paint.DeepOrange };
            for (int i = 0; i < 6; i++)
            {
                float px = x - 0.55f + i % 3 * 0.55f, pz = i < 3 ? -0.42f : 0.42f;
                s.Column(Paint.LightGlass, px, 0.75f, pz, 0.2f, 0.25f, 0.1f, 8);
                s.Dome(goods[(seed + stall * 3 + i) % goods.Length], px, 0.84f, pz, 0.22f, 0.2f, 8);
            }
        }

        void Fabrics(float x, int stall)
        {
            for (int i = 0; i < 8; i++)
                s.Block(Pick(Clothes, stall * 3 + i), x - 0.62f + i % 4 * 0.42f, 0.75f, i < 4 ? -0.4f : 0.4f, 0.36f, 0.16f + (seed + i) % 3 * 0.09f, 0.55f);
            // Pagnes suspendus sous la bâche.
            for (int i = 0; i < 3; i++) s.Box(Pick(Clothes, stall + i * 2), new Vector3(x - 0.55f + i * 0.55f, 1.72f, 0f), new Vector3(0.48f, 0.95f, 0.03f));
        }

        void Phones(float x, int stall)
        {
            for (int i = 0; i < 10; i++)
                s.Block(i % 3 == 0 ? Paint.Navy : Paint.Black, x - 0.68f + i % 5 * 0.34f, 0.75f, i < 5 ? -0.5f : 0.5f, 0.16f, 0.04f, 0.3f);
            s.Block(Pick(Brights, stall), x, 0.75f, 0f, 1.5f, 0.35f, 0.3f);
            s.Block(Paint.White, x, 1.1f, 0f, 1.2f, 0.25f, 0.25f);
            s.Box(Paint.LightGlass, new Vector3(x, 1.75f, 0f), new Vector3(1.4f, 0.4f, 0.04f));
        }

        /// <summary>Le marché neuf : trois niveaux ouverts, bandeaux orange.</summary>
        void DrawMarketHall(StreetProp prop)
        {
            bool isOrange = prop.Sign == "marche_koumassi";
            Paint band = isOrange ? Paint.DeepOrange : prop.Sign == "forum" ? Paint.Teal : Paint.Ochre, wall = isOrange ? Paint.White : Paint.Cream;
            s.Block(wall, 0f, 0f, 0.4f, 21f, 10f, 10.8f);
            for (int floor = 0; floor < 3; floor++)
            {
                float y = floor * 3.3f;
                s.Block(band, 0f, y + 2.7f, 0f, 22f, 0.9f, 12f);
                for (int i = 0; i < 7; i++)
                {
                    float x = -10.4f + i * 3.47f;
                    s.Block(Paint.Concrete, x, y, -5.6f, 0.4f, 2.7f, 0.4f);
                    if (i == 6) continue;
                    // Boutiques en bas, ouvertures sombres au-dessus.
                    if (floor == 0) s.Block(i == 2 || i == 3 ? Paint.Black : Pick(Brights, i), x + 1.73f, 0f, -5.02f, 2.7f, 2.3f, 0.06f);
                    else s.Block(Paint.Glass, x + 1.73f, y + 0.9f, -5.02f, 2.4f, 1.3f, 0.06f);
                }
            }
            s.Block(band, 0f, 10f, 0f, 22f, 0.7f, 12f);
            s.Sign(prop.Sign, 0f, 6.4f, -6.05f, 11f);
        }

        // ---------------------------------------------------------------- Bâtiments du quartier

        /// <summary>L'immeuble de rapport des vieux quartiers : boutiques en bas, balcons, linge et paraboles.</summary>
        void DrawBalconies(StreetProp prop)
        {
            Paint wall = Pick(Pastels), trim = Pick(new[] { Paint.White, Paint.DeepOrange, Paint.Teal, Paint.DarkRed }, 1);
            int floors = 2 + seed % 2;
            float top = 3.4f + floors * 2.9f;
            s.Block(wall, 0f, 0f, 0.6f, 11.6f, top, 6.8f);
            for (int i = 0; i < 4; i++)
            {
                float x = -4.3f + i * 2.87f;
                s.Block(Pick(Brights, i * 3), x, 0f, -2.84f, 2.3f, 2.4f, 0.06f);
                for (int k = 1; k < 5; k++) s.Block(Paint.DarkGrey, x, k * 0.48f, -2.88f, 2.3f, 0.04f, 0.03f);
                s.Beam(Pick(Brights, i * 2 + 1), new Vector3(x, 2.45f, -3.9f), new Vector3(x, 2.75f, -2.8f), 2.5f, 0.05f);
            }
            for (int floor = 0; floor < floors; floor++)
            {
                float y = 3.2f + floor * 2.9f;
                s.Block(Paint.Concrete, 0f, y, -3.3f, 11.6f, 0.16f, 1.2f);
                s.Block(trim, 0f, y + 0.16f, -3.85f, 11.6f, 0.75f, 0.1f);
                for (int i = 0; i < 4; i++)
                {
                    float x = -4.3f + i * 2.87f;
                    s.Block(Paint.DarkWood, x - 0.5f, y + 0.16f, -2.84f, 0.9f, 2f, 0.05f);
                    s.Block(Paint.Glass, x + 0.65f, y + 0.95f, -2.84f, 0.8f, 1.1f, 0.05f);
                    if ((seed + floor * 3 + i) % 3 != 0) continue;
                    // Linge qui sèche.
                    for (int k = 0; k < 4; k++) s.Box(Pick(Clothes, i + k + floor), new Vector3(x - 0.75f + k * 0.5f, y + 1.45f, -3.8f), new Vector3(0.4f, 0.65f, 0.03f));
                }
                for (int side = -1; side <= 1; side += 2)
                    for (int i = 0; i < 3; i++) s.Block(Paint.Glass, side * 5.82f, y + 0.95f, -1.4f + i * 2f, 0.05f, 1.1f, 0.9f);
            }
            s.Block(trim, 0f, top, 0.6f, 11.8f, 0.4f, 7f);
            s.Column(Paint.Black, 3.6f, top, 1.5f, 0.7f, 0.7f, 1.2f, 8);
            s.Block(Paint.White, -3.4f, top + 0.4f, 0f, 0.1f, 0.7f, 0.1f);
            s.Column(Paint.White, -3.4f, top + 1f, 0f, 0.1f, 0.45f, 0.2f, 8);
        }

        /// <summary>Petite cour : murs peints, toit de tôle, portail. Sert aussi d'atelier quand elle a une enseigne.</summary>
        void DrawCourtyard(StreetProp prop)
        {
            Paint wall = Pick(Pastels), door = Pick(new[] { Paint.Blue, Paint.DarkGreen, Paint.DarkRed, Paint.Teal });
            s.Block(wall, 0f, 0f, 0.7f, 9.6f, 2.5f, 5.2f);
            s.Block(Paint.Rust, 0f, 0f, 0.7f, 9.65f, 0.45f, 5.25f);
            for (int i = 0; i < 5; i++)
            {
                float x = -4f + i * 2f;
                Paint tin = (seed + i) % 3 == 0 ? Paint.Rust : Paint.Tin;
                s.Beam(tin, new Vector3(x, 2.5f, -2.9f), new Vector3(x, 3.3f, 0.7f), 2f, 0.06f);
                s.Beam(tin, new Vector3(x, 3.3f, 0.7f), new Vector3(x, 2.5f, 3.5f), 2f, 0.06f);
            }
            foreach (float x in new[] { -2.9f, 2.9f })
            {
                s.Block(door, x, 0f, -1.93f, 1f, 2.05f, 0.06f);
                s.Block(Paint.Glass, x + (x < 0f ? 1.6f : -1.6f), 1f, -1.93f, 1f, 0.85f, 0.06f);
                s.Block(Paint.DarkWood, x, 0f, -2.8f, 0.12f, 2.5f, 0.12f);
            }
            if (prop.Sign != null) s.Sign(prop.Sign, 0f, 2.75f, -2.98f, 3.6f);
        }

        void DrawFence(StreetProp prop)
        {
            s.Block(Paint.White, 0f, 0f, 0f, 10f, 1.9f, 0.25f);
            s.Block(Paint.Ochre, 0f, 1.9f, 0f, 10f, 0.12f, 0.35f);
            foreach (float x in new[] { -4.9f, 0f }) s.Block(Paint.Ochre, x, 0f, 0f, 0.4f, 2.15f, 0.4f);
            // Bougainvillée qui déborde.
            for (int i = 0; i < 5; i++) s.Dome(i % 2 == 0 ? Paint.Purple : Paint.Leaf, -3.6f + i * 0.7f, 1.75f, -0.05f, 0.5f, 0.5f, 7);
            if (seed % 3 == 0) s.Block(Paint.Navy, 2.6f, 0f, -0.14f, 3f, 1.9f, 0.06f);
        }

        void DrawBench(StreetProp prop)
        {
            s.Block(Paint.Wood, 0f, 0.36f, 0f, 2f, 0.07f, 0.44f);
            foreach (float x in new[] { -0.75f, 0.75f }) s.Block(Paint.Concrete, x, 0f, 0f, 0.18f, 0.36f, 0.4f);
        }

        void DrawLamp(StreetProp prop)
        {
            s.Column(Paint.Grey, 0f, 0f, 0f, 0.1f, 0.06f, 5.8f, 6);
            s.Beam(Paint.Grey, new Vector3(0f, 5.8f, 0f), new Vector3(0f, 5.95f, -1.4f), 0.08f, 0.08f);
            s.Box(Paint.White, new Vector3(0f, 5.92f, -1.5f), new Vector3(0.25f, 0.1f, 0.6f));
        }

        /// <summary>Poteau électrique ; ses fils courent de chaque côté le long de X, vers le poteau suivant.</summary>
        void DrawPole(StreetProp prop)
        {
            s.Column(Paint.DarkWood, 0f, 0f, 0f, 0.13f, 0.09f, 7f, 6);
            s.Box(Paint.DarkWood, new Vector3(0f, 6.5f, 0f), new Vector3(0.1f, 0.12f, 1.5f));
            foreach (float z in new[] { -0.65f, 0f, 0.65f })
                foreach (float side in new[] { -1f, 1f })
                {
                    var middle = new Vector3(side * 6f, 6.05f, z);
                    s.Beam(Paint.Black, new Vector3(0f, 6.6f, z), middle, 0.035f, 0.035f);
                    s.Beam(Paint.Black, middle, new Vector3(side * 12f, 5.95f, z), 0.035f, 0.035f);
                }
        }

        void DrawBillboard(StreetProp prop)
        {
            foreach (float x in new[] { -1.8f, 1.8f }) s.Block(Paint.DarkGrey, x, 0f, 0.1f, 0.2f, 3.4f, 0.2f);
            float height = Sculptor.SignHeight(prop.Sign, 4.8f);
            s.Block(Paint.DarkGrey, 0f, 3.1f, 0.05f, 5f, height + 0.2f, 0.12f);
            s.Sign(prop.Sign, 0f, 3.2f + height / 2f, -0.03f, 4.8f);
            s.Sign(prop.Sign, 0f, 3.2f + height / 2f, 0.13f, 4.8f, 180f);
        }

        void DrawPanel(StreetProp prop)
        {
            foreach (float x in new[] { -2f, 2f }) s.Block(Paint.DarkGrey, x, 0f, 0f, 0.12f, 3f, 0.12f);
            float height = Sculptor.SignHeight(prop.Sign, 3.8f);
            s.Block(Paint.White, 0f, 1.85f, 0f, 3.9f, height + 0.1f, 0.08f);
            s.Sign(prop.Sign, 0f, 1.9f + height / 2f, -0.06f, 3.8f);
            s.Sign(prop.Sign, 0f, 1.9f + height / 2f, 0.06f, 3.8f, 180f);
        }

        void DrawCrossing(StreetProp prop)
        {
            for (int i = 0; i < 6; i++) s.Block(Paint.White, 0f, 0f, -2.6f + i * 1.04f, 2.6f, 0.015f, 0.5f);
        }

        void DrawRailing(StreetProp prop)
        {
            s.Block(Paint.Concrete, 0f, 0f, 0f, 12f, 0.25f, 0.3f);
            s.Block(Paint.White, 0f, 0.9f, 0f, 12f, 0.08f, 0.1f);
            for (int i = 0; i <= 12; i++) s.Block(Paint.White, -6f + i, 0.2f, 0f, 0.06f, 0.7f, 0.06f);
        }

        void DrawBamboo(StreetProp prop)
        {
            for (int i = 0; i < 14; i++)
            {
                float angle = i * 2.4f, radius = 0.25f + i % 4 * 0.33f;
                float x = Mathf.Cos(angle) * radius, z = Mathf.Sin(angle) * radius, height = 6f + (seed + i * 5) % 5 * 0.5f;
                var foot = new Vector3(x, 0f, z);
                var top = new Vector3(x * 2.6f, height, z * 2.6f);
                s.Beam(i % 3 == 0 ? Paint.LightLeaf : Paint.Bamboo, foot, top, 0.1f, 0.1f);
                for (int k = 0; k < 4; k++)
                {
                    Vector3 at = Vector3.Lerp(foot, top, 0.55f + k * 0.15f);
                    float turn = angle + k * 1.9f;
                    var tip = at + new Vector3(Mathf.Cos(turn) * 1.1f, 0.15f - k * 0.1f, Mathf.Sin(turn) * 1.1f);
                    s.Beam(k % 2 == 0 ? Paint.Leaf : Paint.LightLeaf, at, tip, 0.4f, 0.03f);
                }
            }
        }

        /// <summary>Amandier de rue : tronc court et couronne en étages.</summary>
        void DrawTree(StreetProp prop)
        {
            float size = 0.9f + seed % 4 * 0.08f;
            s.Column(Paint.Bark, 0f, 0f, 0f, 0.22f, 0.14f, 2.9f * size, 7);
            for (int i = 0; i < 4; i++)
            {
                float angle = i * 1.57f + seed;
                var at = new Vector3(Mathf.Cos(angle) * 1.1f, 3.2f * size, Mathf.Sin(angle) * 1.1f);
                s.Beam(Paint.Bark, new Vector3(0f, 2.3f * size, 0f), at, 0.12f, 0.12f);
                Foliage(i % 2 == 0 ? Paint.Leaf : Paint.DarkGreen, at.x, at.y - 0.4f, at.z, 1.35f * size);
            }
            Foliage(Paint.LightLeaf, 0f, 3.7f * size, 0f, 1.6f * size);
        }

        void Foliage(Paint paint, float x, float y, float z, float radius)
        {
            s.Dome(paint, x, y, z, radius, radius * 0.95f, 8);
            s.Column(paint, x, y - radius * 0.35f, z, radius * 0.6f, radius, radius * 0.35f, 8);
        }

        void DrawGiantTree(StreetProp prop)
        {
            s.Column(Paint.Bark, 0f, 0f, 0f, 1f, 0.6f, 9f, 9);
            for (int i = 0; i < 6; i++)
            {
                float angle = i * 1.05f;
                var direction = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                // Contreforts au pied, grosses branches en haut.
                s.Beam(Paint.Bark, direction * 1.45f, Vector3.up * 3.2f, 0.25f, 0.5f);
                Vector3 end = direction * 3.4f + Vector3.up * (10.5f + i % 2);
                s.Beam(Paint.Bark, Vector3.up * 8f, end, 0.35f, 0.35f);
                Foliage(i % 2 == 0 ? Paint.DarkGreen : Paint.Leaf, end.x, end.y, end.z, 2.4f);
            }
            Foliage(Paint.LightLeaf, 0f, 12.2f, 0f, 3f);
        }

        // ---------------------------------------------------------------- Transport

        void DrawPlatform(StreetProp prop)
        {
            s.Block(Paint.Stone, 0f, 0f, 0f, 13.6f, 0.06f, 4f);
            foreach (float x in new[] { -6f, -2f, 2f, 6f }) s.Block(Paint.Blue, x, 0f, 1.6f, 0.16f, 3.1f, 0.16f);
            s.Beam(Paint.Tin, new Vector3(0f, 3.4f, -2.2f), new Vector3(0f, 3.05f, 2.2f), 14f, 0.1f);
            s.Block(Paint.Orange, 0f, 3.2f, -2.25f, 14f, 0.35f, 0.1f);
            foreach (float x in new[] { -4f, 0f, 4f })
            {
                s.Block(Paint.Wood, x, 0.4f, 1.1f, 2.4f, 0.07f, 0.4f);
                foreach (float dx in new[] { -0.9f, 0.9f }) s.Block(Paint.DarkGrey, x + dx, 0f, 1.1f, 0.1f, 0.4f, 0.35f);
            }
            if (prop.Sign == null) return;
            float height = Sculptor.SignHeight(prop.Sign, 6f);
            s.Sign(prop.Sign, 0f, 3.5f + height / 2f, -2.31f, 6f);
            s.Sign(prop.Sign, 0f, 3.5f + height / 2f, -2.25f, 6f, 180f);
        }

        void DrawCoach(StreetProp prop)
        {
            foreach (float x in new[] { -1.1f, 1.1f })
                foreach (float z in new[] { -3.2f, 2.6f, 3.6f }) s.Box(Paint.Black, new Vector3(x, 0.45f, z), new Vector3(0.3f, 0.9f, 0.9f));
            s.Box(Paint.White, new Vector3(0f, 1.75f, 0f), new Vector3(2.5f, 2.6f, 9.8f));
            s.Box(Paint.Green, new Vector3(0f, 1f, 0f), new Vector3(2.54f, 0.35f, 9.84f));
            s.Box(Paint.Orange, new Vector3(0f, 0.68f, 0f), new Vector3(2.54f, 0.25f, 9.84f));
            foreach (float x in new[] { -1.26f, 1.26f }) s.Box(Paint.Glass, new Vector3(x, 2.15f, 0.3f), new Vector3(0.03f, 0.85f, 8.6f));
            s.Box(Paint.Glass, new Vector3(0f, 2f, -4.91f), new Vector3(2.2f, 1.3f, 0.03f));
            s.Box(Paint.Glass, new Vector3(0f, 2.2f, 4.91f), new Vector3(2f, 0.8f, 0.03f));
            foreach (float x in new[] { -0.9f, 0.9f }) s.Box(Paint.Lemon, new Vector3(x, 0.85f, -4.93f), new Vector3(0.4f, 0.22f, 0.03f));
            // Bagages sur le toit.
            for (int i = 0; i < 6; i++) s.Block(Pick(Clothes, i), -0.5f + i % 2, 3.05f, -2.6f + i * 0.95f, 0.9f, 0.35f + i % 3 * 0.12f, 0.8f);
            if (prop.Sign == null) return;
            s.Sign(prop.Sign, -1.28f, 1.42f, 0f, 2.6f, 90f);
            s.Sign(prop.Sign, 1.28f, 1.42f, 0f, 2.6f, -90f);
        }

        void DrawFerryStop(StreetProp prop)
        {
            s.Block(Paint.Concrete, 0f, -0.5f, 0f, 9f, 0.6f, 5f);
            foreach (float x in new[] { -4f, 4f })
                foreach (float z in new[] { -2f, 2f }) s.Block(Paint.White, x, 0.1f, z, 0.18f, 3f, 0.18f);
            s.Gable(Paint.Green, Paint.White, 0f, 3.1f, 0f, 9f, 5f, 1.2f);
            s.Block(Paint.White, 0f, 0.1f, 2.1f, 8f, 1.2f, 0.12f);
            s.Block(Paint.Orange, 0f, 2.75f, -2.45f, 9f, 0.35f, 0.08f);
            s.Sign(prop.Sign, 0f, 2.85f, -2.52f, 3f);
        }

        /// <summary>Le bateau-bus, l'étrave vers la gauche.</summary>
        void DrawFerry(StreetProp prop)
        {
            s.Box(Paint.Green, new Vector3(0.8f, 0f, 0f), new Vector3(10f, 1.2f, 3.2f));
            s.Face(Paint.Green, new Vector3(-6f, 0.6f, 0f), new Vector3(-6f, 0.6f, 0f), new Vector3(-4.2f, 0.6f, -1.6f), new Vector3(-4.2f, -0.6f, -1.6f));
            s.Face(Paint.Green, new Vector3(-4.2f, -0.6f, 1.6f), new Vector3(-4.2f, 0.6f, 1.6f), new Vector3(-6f, 0.6f, 0f), new Vector3(-6f, 0.6f, 0f));
            s.Face(Paint.White, new Vector3(-6f, 0.6f, 0f), new Vector3(-4.2f, 0.6f, 1.6f), new Vector3(-4.2f, 0.6f, 1.6f), new Vector3(-4.2f, 0.6f, -1.6f));
            s.Block(Paint.White, 1f, 0.6f, 0f, 9f, 0.8f, 3f);
            s.Block(Paint.Glass, 1f, 1.4f, 0f, 8.8f, 0.9f, 2.8f);
            s.Block(Paint.Orange, 1f, 2.3f, 0f, 9.4f, 0.2f, 3.2f);
            s.Block(Paint.White, -1.8f, 2.5f, 0f, 1.6f, 1.1f, 1.8f);
            foreach (float z in new[] { -1.51f, 1.51f }) s.Sign(prop.Sign, 1.5f, 1f, z, 2.4f, z < 0f ? 0f : 180f);
        }

        void DrawCanoe(StreetProp prop)
        {
            Paint paint = Pick(Brights);
            foreach (float side in new[] { -1f, 1f })
                for (int i = 0; i < 3; i++)
                {
                    float x0 = i == 0 ? -3.5f : i == 1 ? -1.8f : 1.8f, x1 = i == 0 ? -1.8f : i == 1 ? 1.8f : 3.5f;
                    float z0 = i == 0 ? 0.05f : 0.55f, z1 = i == 2 ? 0.05f : 0.55f, y0 = i == 0 ? 0.85f : 0.45f, y1 = i == 2 ? 0.85f : 0.45f;
                    s.Beam(paint, new Vector3(x0, y0 - 0.25f, side * z0), new Vector3(x1, y1 - 0.25f, side * z1), 0.08f, 0.5f);
                    s.Beam(Paint.White, new Vector3(x0, y0 + 0.03f, side * z0), new Vector3(x1, y1 + 0.03f, side * z1), 0.12f, 0.08f);
                }
            s.Block(Paint.DarkWood, 0f, 0.05f, 0f, 4.4f, 0.08f, 0.95f);
            foreach (float x in new[] { -1.3f, 0.2f, 1.5f }) s.Block(Paint.Wood, x, 0.32f, 0f, 0.25f, 0.06f, 1f);
        }
    }
}
