using System;
using System.Collections.Generic;
using SimsBabi.Core.Online;
using UnityEngine;

namespace SimsBabi.Game
{
    /// <summary>
    /// Pose les objets de rue : modèles préparés dans Blender avec leur enseigne, ponts et silhouettes dessinés par code.
    /// Chacun tient dans la taille donnée par StreetModels, façade vers -Z. Les enseignes sont des clins d'œil,
    /// jamais de vraies marques.
    /// </summary>
    public sealed partial class Landmarks
    {
        static readonly Paint[] Pastels = { Paint.Cream, Paint.Beige, Paint.Pink, Paint.Mint, Paint.Ochre, Paint.Stone, Paint.SkyBlue };

        readonly Dictionary<string, Action<StreetProp>> drawings;
        readonly Sculptor s;
        int seed;

        public Landmarks(Sculptor sculptor)
        {
            s = sculptor;
            drawings = new Dictionary<string, Action<StreetProp>>
            {
                ["gbaka"] = prop => Model(seed % 2 == 0 ? "gbaka" : "gbaka_b"),
                ["maquis"] = DrawMaquis, ["comptoir"] = DrawCounter, ["tablee"] = DrawTable, ["gril"] = DrawGrill, ["garbadrome"] = DrawGarbadrome,
                ["kiosque"] = DrawKiosk, ["distributeur"] = DrawCashMachine, ["etals_vivres"] = DrawStalls, ["etals_pagnes"] = DrawStalls, ["etals_telephones"] = DrawStalls,
                ["immeuble_balcons"] = DrawBalconies, ["cour"] = DrawCourtyard, ["cloture"] = DrawFence, ["muret"] = DrawLowWall, ["banc"] = DrawBench,
                ["lampadaire"] = DrawLamp, ["poteau_bois"] = DrawPole, ["affiche"] = DrawBillboard, ["panneau"] = DrawPanel, ["passage_pieton"] = DrawCrossing,
                ["garde_corps"] = DrawRailing, ["bambou"] = DrawBamboo, ["haie"] = DrawGreenery, ["jardiniere"] = DrawGreenery, ["vasque"] = DrawGreenery, ["arbre"] = DrawTree, ["fromager"] = DrawGiantTree, ["quai_gare"] = DrawPlatform, ["car"] = DrawCoach,
                ["halle"] = DrawMarketHall, ["mosquee"] = DrawMosque, ["mosquee_carree"] = DrawSquareMosque,
                ["cathedrale"] = DrawCathedral, ["tour_cuivre"] = DrawCopperTower, ["hotel"] = DrawHotel,
                ["universite"] = DrawUniversity, ["rond_point"] = DrawRoundabout, ["monument"] = DrawMonument,
                ["phare"] = DrawLighthouse, ["palais"] = DrawPalace, ["scene"] = DrawStage, ["chapelle"] = DrawChapel, ["station"] = DrawStation, ["station_bleue"] = DrawStation, ["station_verte"] = DrawStation, ["station_borne"] = DrawKerbStation, ["station_borne_jaune"] = DrawKerbStation,
                ["gare_lagunaire"] = DrawFerryStop, ["bateau_bus"] = DrawFerry, ["pirogue"] = DrawCanoe, ["pont_haubans"] = DrawCableBridge,
                ["tablier"] = DrawDeck, ["portique"] = DrawGantry, ["peage"] = DrawToll, ["grue"] = DrawCrane,
                ["bande_rouge"] = DrawStalls, ["pente_maisons"] = DrawStalls, ["pente_haute"] = DrawStalls, ["baraque"] = prop => Model($"baraque_{seed % 3}"),
                ["concession"] = prop => Model($"concession_{seed % 4}"), ["maison_etage"] = prop => Model($"maison_etage_{seed % 3}"), ["immeuble_rue"] = prop => Model($"immeuble_rue_{seed % 5}"),
                ["villa_close"] = prop => Model($"villa_close_{seed % 3}"), ["residence"] = DrawStalls, ["bureaux"] = DrawStalls,
                ["mur_enseigne"] = DrawStoreWall, ["porte_enseigne"] = DrawStoreDoor, ["bandeau_enseigne"] = DrawStoreSign,
                ["loin_immeuble"] = DrawFarBlock, ["loin_cour"] = DrawFarHouse, ["loin_arbre"] = DrawFarTree, ["loin_villa"] = DrawFarVilla, ["loin_tour"] = DrawFarTower,
            };
            foreach (string front in StreetModels.Fronts) drawings.Add("facade_" + front, DrawFront);
        }

        /// <summary>Crée un objet de rue, qu'il vienne d'un modèle importé ou d'un dessin d'ici.</summary>
        public static GameObject Create(Shapes shapes, Transform parent, StreetProp prop)
        {
            var position = new Vector3(prop.X, prop.Z, prop.Y);
            var builder = new MeshBuilder();
            var landmarks = new Landmarks(new Sculptor(builder, shapes));
            if (!landmarks.Knows(prop.Model)) return shapes.AddModel(parent, prop.Model, position, prop.Yaw);

            var item = new GameObject(prop.Model);
            item.transform.SetParent(parent, false);
            item.transform.localPosition = position;
            item.transform.localRotation = Quaternion.Euler(0f, prop.Yaw, 0f);
            landmarks.Draw(prop, false);
            builder.Build(item.transform);
            landmarks.PlaceRiders(shapes, item.transform);
            return item;
        }

        public void PlaceRiders(Shapes shapes, Transform parent)
        {
            foreach (Rider rider in Riders) shapes.AddModel(parent, rider.Model, rider.Position).transform.localRotation = rider.Rotation;
            Riders.Clear();
        }

        public bool Knows(string model) => drawings.ContainsKey(model);

        /// <summary>Ajoute l'objet au maillage en cours, à sa place si inPlace, sinon à l'origine.</summary>
        public void Draw(StreetProp prop, bool inPlace)
        {
            s.PlaceAt(inPlace ? new Vector3(prop.X, prop.Z, prop.Y) : Vector3.zero, inPlace ? prop.Yaw : 0f);
            // Les couleurs dépendent de l'emplacement : variées, mais les mêmes sur tous les téléphones.
            seed = Mathf.RoundToInt(prop.X * 7f + prop.Y * 13f) & 0xffff;
            drawings[prop.Model](prop);
        }

        /// <summary>Modèle préparé dans Blender (Outils/blender), posé à la place de l'objet. Seule l'enseigne reste dessinée ici.</summary>
        void Model(string file) => Riders.Add(new Rider { Model = file, Position = s.PointOf(Vector3.zero), Rotation = s.Turn });

        Paint Pick(Paint[] paints, int offset = 0) => paints[(seed + offset) % paints.Length];

        // ---------------------------------------------------------------- Intérieurs des magasins et des centres

        /// <summary>Le mur, la bande de couleur et la peinture des poteaux de chaque enseigne ; blanc et gris pour les autres.</summary>
        static readonly Dictionary<string, (Paint Wall, Paint Band)> Stores = new Dictionary<string, (Paint, Paint)>
        {
            ["super_eux"] = (Paint.White, Paint.Blue), ["hyper_eux"] = (Paint.White, Paint.Blue), ["cash_eux"] = (Paint.White, Paint.Teal), ["oh_champ"] = (Paint.White, Paint.Red),
            ["mon_oh_champ"] = (Paint.Cream, Paint.Red), ["rond_point_hyper"] = (Paint.White, Paint.Navy), ["rond_point_marche"] = (Paint.Cream, Paint.Red), ["super_echo"] = (Paint.White, Paint.Yellow),
            ["casse_noix"] = (Paint.Cream, Paint.DarkGreen), ["sokosse"] = (Paint.White, Paint.DeepOrange), ["cash_sans_coeur"] = (Paint.White, Paint.Red), ["leader_prise"] = (Paint.White, Paint.Red),
            ["cite_deja"] = (Paint.Cream, Paint.Purple), ["cest_dici"] = (Paint.Cream, Paint.Green), ["king_cache"] = (Paint.Lemon, Paint.Black), ["bon_pris"] = (Paint.White, Paint.Orange),
            ["hyper_hate"] = (Paint.White, Paint.Green), ["hyper_hate_plateau"] = (Paint.White, Paint.Green),
            ["la_plasse"] = (Paint.White, Paint.Black), ["cap_sous"] = (Paint.Cream, Paint.DarkWood), ["babi_mall"] = (Paint.White, Paint.Teal), ["cap_perdu"] = (Paint.Cream, Paint.Green),
            ["ivoire_troc_center"] = (Paint.White, Paint.Copper), ["foroum"] = (Paint.Cream, Paint.Teal), ["marche_treichville"] = (Paint.Cream, Paint.Ochre), ["marche_koumassi"] = (Paint.Cream, Paint.DeepOrange), ["marche_kokody"] = (Paint.Cream, Paint.Ochre),
            ["galaxie_yop"] = (Paint.White, Paint.Teal), ["sauce_au_coco"] = (Paint.Cream, Paint.DarkWood), ["primo_center"] = (Paint.White, Paint.Red), ["cocorico_mall"] = (Paint.Cream, Paint.Copper), ["la_plasse_palmeraie"] = (Paint.White, Paint.Leaf), ["la_djembe"] = (Paint.Cream, Paint.Ochre)
        };

        static (Paint Wall, Paint Band) StoreOf(string brand) => brand != null && Stores.TryGetValue(brand, out (Paint, Paint) paints) ? paints : (Paint.White, Paint.Grey);

        void DrawStoreWall(StreetProp prop)
        {
            (Paint wall, Paint band) = StoreOf(prop.Sign);
            s.Block(wall, 0f, 0f, 0f, 4f, 3.5f, 0.2f);
            s.Block(band, 0f, 0f, 0f, 4.01f, 0.3f, 0.26f);
            s.Block(band, 0f, 3.05f, 0f, 4.01f, 0.22f, 0.24f);
        }

        void DrawStoreDoor(StreetProp prop)
        {
            Paint band = StoreOf(prop.Sign).Band;
            for (int side = -1; side <= 1; side += 2)
            {
                s.Block(band, side * 3.9f, 0f, 0f, 0.2f, 3.4f, 0.4f);
                s.Block(Paint.LightGlass, side * 3.1f, 0.05f, 0.1f, 1.3f, 2.5f, 0.05f);
                s.Block(Paint.Tin, side * 3.1f, 2.55f, 0.1f, 1.35f, 0.08f, 0.08f);
            }
            s.Block(band, 0f, 3f, 0f, 8f, 0.45f, 0.4f);
        }

        /// <summary>Le nom du magasin, pendu au-dessus des caisses.</summary>
        void DrawStoreSign(StreetProp prop)
        {
            const float width = 5f, bottom = 3.1f;
            float height = Sculptor.SignHeight(prop.Sign, width);
            for (int side = -1; side <= 1; side += 2) s.Block(Paint.Tin, side * 3.7f, 0f, 0f, 0.14f, bottom + height, 0.14f);
            s.Block(Paint.Tin, 0f, bottom - 0.12f, 0f, 7.5f, 0.12f, 0.14f);
            s.Block(Paint.White, 0f, bottom, 0f, width + 0.2f, height + 0.1f, 0.12f);
            s.Sign(prop.Sign, 0f, bottom + 0.05f + height / 2f, -0.08f, width);
        }

        /// <summary>Une boutique de galerie : le modèle, et l'enseigne sur son bandeau.</summary>
        void DrawFront(StreetProp prop)
        {
            const float width = 5.1f, middle = 3.53f;
            Model(prop.Model);
            if (prop.Sign != null) s.Sign(prop.Sign, 0f, middle, -0.5f, width);
        }

        // ---------------------------------------------------------------- Manger et boire

        void DrawMaquis(StreetProp prop)
        {
            Model($"maquis_{seed % 3}");
            s.Block(Paint.White, 0f, 3.2f, -3.45f, 5.4f, 0.1f, 0.1f);
            s.Sign(prop.Sign, 0f, 3.25f + Sculptor.SignHeight(prop.Sign, 5f) / 2f, -3.6f, 5f);
        }

        void DrawCounter(StreetProp prop) => Model("comptoir");

        /// <summary>Table et chaises en plastique ; l'assise est à la hauteur de l'animation « assis ».</summary>
        void DrawTable(StreetProp prop) => Model(s.IsChic ? "tablee_chic" : $"tablee_{seed % 4}");

        /// <summary>Fût coupé en deux : braises, poissons et poulets.</summary>
        void DrawGrill(StreetProp prop) => Model("gril");

        void DrawGarbadrome(StreetProp prop)
        {
            Model($"garbadrome_{seed % 3}");
            s.Sign(prop.Sign, 0f, 2.5f + Sculptor.SignHeight(prop.Sign, 4.4f) / 2f, -1.86f, 4.4f);
        }

        void DrawKiosk(StreetProp prop)
        {
            Model("kiosque_" + prop.Sign);
            s.Sign(prop.Sign, 0f, 2.5f + Sculptor.SignHeight(prop.Sign, 2.6f) / 2f, -1.28f, 2.6f);
        }

        void DrawCashMachine(StreetProp prop)
        {
            Model(prop.Model);
            s.Sign(prop.Sign, 0f, 2.31f, -0.57f, 1.1f);
        }

        // ---------------------------------------------------------------- Marché

        /// <summary>Quatre étals sous leurs bâches, servis des deux côtés.</summary>
        void DrawStalls(StreetProp prop) => Model($"{prop.Model}_{seed % 2}");

        /// <summary>Le marché neuf : trois niveaux ouverts, bandeaux orange.</summary>
        void DrawMarketHall(StreetProp prop)
        {
            Model(prop.Sign == "marche_koumassi" ? "halle_orange" : prop.Sign == "forum" ? "halle_verte" : "halle_ocre");
            s.Sign(prop.Sign, 0f, 6.4f, -6.05f, 11f);
        }

        // ---------------------------------------------------------------- Bâtiments du quartier

        /// <summary>L'immeuble de rapport des vieux quartiers : boutiques en bas, balcons, linge et paraboles.</summary>
        void DrawBalconies(StreetProp prop) => Model($"immeuble_balcons_{seed % 4}");

        /// <summary>Petite cour : murs peints, toit de tôle, portail. Sert aussi d'atelier quand elle a une enseigne.</summary>
        void DrawCourtyard(StreetProp prop)
        {
            Model($"cour_{seed % 4}");
            if (prop.Sign != null) s.Sign(prop.Sign, 0f, 2.75f, -3.12f, 3.6f);
        }

        void DrawFence(StreetProp prop) => Model("cloture");

        /// <summary>Un muret bas et sa haie : il borde les villas sans cacher leur façade.</summary>
        void DrawLowWall(StreetProp prop)
        {
            s.Block(Paint.White, 0f, 0f, 0f, 10f, 0.5f, 0.24f);
            s.Block(Paint.Grey, 0f, 0.5f, 0f, 10f, 0.06f, 0.34f);
            for (int i = 0; i < 9; i++) s.Dome(Paint.Green, -4.4f + i * 1.1f, 0.3f, 0.32f, 0.5f + (i + seed) % 3 * 0.06f, 0.55f, 7);
        }

        void DrawBench(StreetProp prop) => Model(s.IsChic ? "banc_chic" : "banc");

        void DrawLamp(StreetProp prop)
        {
            if (s.IsChic)
            {
                Model("lampadaire_chic");
                return;
            }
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

        void DrawBamboo(StreetProp prop) => Model("bambou");

        /// <summary>Amandier de rue : tronc court et couronne en étages.</summary>
        void DrawTree(StreetProp prop) => Model(s.IsPremium ? $"{Shapes.Greenery}arbre_{seed % 2}" : $"arbre_{seed % 2}");

        /// <summary>Haies, jardinières et vasques (Outils/vegetation.py), dessinées avec la même matière que les arbres.</summary>
        void DrawGreenery(StreetProp prop) => Model(Shapes.Greenery + prop.Model);

        void DrawGiantTree(StreetProp prop) => Model("fromager");

        // ---------------------------------------------------------------- Transport

        void DrawPlatform(StreetProp prop)
        {
            Model("quai_gare");
            if (prop.Sign == null) return;
            float height = Sculptor.SignHeight(prop.Sign, 6f);
            s.Sign(prop.Sign, 0f, 3.5f + height / 2f, -2.31f, 6f);
            s.Sign(prop.Sign, 0f, 3.5f + height / 2f, -2.25f, 6f, 180f);
        }

        void DrawCoach(StreetProp prop)
        {
            Model("car");
            if (prop.Sign == null) return;
            s.Sign(prop.Sign, -1.28f, 1.42f, 1f, 2.6f, 90f);
            s.Sign(prop.Sign, 1.28f, 1.42f, 1f, 2.6f, -90f);
        }

        void DrawFerryStop(StreetProp prop)
        {
            Model("gare_lagunaire");
            s.Sign(prop.Sign, 0f, 2.92f, -2.78f, 3f);
        }

        /// <summary>Le bateau-bus, l'étrave vers la gauche.</summary>
        void DrawFerry(StreetProp prop)
        {
            Model("bateau_bus");
            foreach (float z in new[] { -1.51f, 1.51f }) s.Sign(prop.Sign, 1.5f, 1f, z, 2.4f, z < 0f ? 0f : 180f);
        }

        void DrawCanoe(StreetProp prop) => Model($"pirogue_{seed % 3}");

    }
}
