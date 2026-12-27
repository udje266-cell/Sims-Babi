using System.Collections.Generic;

namespace SimsBabi.Core.Online
{
    /// <summary>Encombrement d'un objet à 0°, en mètres : volume dessiné, et partie où l'on ne passe pas.</summary>
    public readonly struct PropSize
    {
        public readonly float X, Y, Height;

        /// <summary>0 = on passe au travers (toit sur poteaux, marquage au sol…).</summary>
        public readonly float BlockX, BlockY;

        public PropSize(float x, float y, float height, float blockX, float blockY)
        {
            X = x;
            Y = y;
            Height = height;
            BlockX = blockX;
            BlockY = blockY;
        }
    }

    /// <summary>Tailles des objets de rue. Le téléphone les dessine à ces dimensions, le serveur bloque le passage.</summary>
    public static class StreetModels
    {
        static readonly Dictionary<string, PropSize> Sizes = new Dictionary<string, PropSize>();

        static StreetModels()
        {
            // Modèles de Resources/Modeles.
            Solid("gbaka", 2.3f, 5.5f, 3f);
            foreach (string car in new[] { "taxi", "woro", "woro_bleu", "woro_vert", "woro_beige", "woro_bande", "woro_orange" }) Solid(car, 2f, 4.3f, 1.7f);
            Solid("voiture", 2.2f, 4.5f, 2f);
            foreach (string palm in new[] { "palmier_a", "palmier_b" }) Trunk(palm, 5f, 6f);
            Trunk("arbre", 5f, 7f);
            Trunk("poteau_bois", 1f, 7f);
            Solid("parasol", 1.7f, 2f, 2.3f);
            Solid("buisson", 1f, 0.9f, 0.6f);
            Solid("table", 1.8f, 0.8f, 0.8f);
            Solid("radio", 0.7f, 0.4f, 1.1f);
            Solid("sofa", 1.8f, 0.7f, 0.8f);
            Solid("bigbed", 1.7f, 2f, 0.7f);
            Solid("maison_a", 9.1f, 7.2f, 5.8f);
            Solid("maison_e", 8.4f, 6.7f, 7.4f);
            Solid("maison_h", 8.4f, 6f, 4.8f);
            Solid("maison_k", 6f, 6.6f, 7.5f);
            Solid("maison_n", 12.5f, 9.6f, 8f);
            Solid("maison_s", 9.8f, 7.6f, 8f);
            Solid("immeuble_a", 6.2f, 6.6f, 9.1f);
            Solid("immeuble_c", 6.2f, 7.6f, 6.3f);
            Solid("immeuble_e", 11.5f, 7.1f, 6.3f);
            Solid("immeuble_h", 6.2f, 7.1f, 9.1f);
            Solid("tour_a", 16.3f, 16.3f, 34.6f);
            Solid("tour_c", 15.4f, 16.7f, 49f);

            // Vie de quartier, dessinée par le téléphone (Landmarks).
            Open("maquis", 10f, 7f, 3.8f);
            Solid("comptoir", 4.6f, 1.2f, 1.6f);
            Solid("tablee", 2.2f, 2.2f, 1f);
            Solid("gril", 2f, 1f, 1.5f);
            Solid("garbadrome", 5f, 3.4f, 3.2f);
            Solid("kiosque", 3.4f, 2.4f, 2.7f);
            Solid("etals_vivres", 8f, 2.2f, 2.6f);
            Solid("etals_pagnes", 8f, 2.2f, 2.6f);
            Solid("etals_telephones", 8f, 2.2f, 2.6f);
            Solid("immeuble_balcons", 12f, 8f, 11.5f);
            Solid("cour", 10f, 7f, 3.4f);
            Solid("cloture", 10f, 0.4f, 2.2f);
            Solid("banc", 2f, 0.6f, 0.5f);
            Trunk("lampadaire", 1f, 6f);
            Solid("affiche", 5f, 0.5f, 6f);
            Solid("panneau", 4f, 0.4f, 3f);
            Open("passage_pieton", 3f, 7f, 0f);
            Solid("garde_corps", 10f, 0.3f, 1f);
            Solid("bambou", 3f, 3f, 8f);
            Solid("fromager", 3f, 3f, 16f);
            Open("quai_gare", 14f, 4.5f, 4f);
            Solid("car", 2.6f, 10f, 3.4f);

            // Lieux connus.
            Solid("centre_commercial", 28f, 14f, 11f);
            Solid("halle", 22f, 12f, 11f);
            Solid("mosquee", 16f, 14f, 24f);
            Solid("mosquee_carree", 16f, 14f, 26f);
            Solid("cathedrale", 26f, 16f, 30f);
            Solid("pyramide", 26f, 26f, 30f);
            Solid("tour_cuivre", 13f, 13f, 46f);
            Solid("hotel", 34f, 14f, 48f);
            Solid("universite", 26f, 9f, 11f);
            Solid("mairie", 22f, 9f, 9f);
            Solid("rond_point", 10f, 10f, 9f);
            Solid("monument", 6f, 6f, 8f);
            Solid("phare", 6.8f, 6.8f, 25f);
            Solid("palais", 24f, 11f, 13f);
            Solid("scene", 18f, 12f, 11f);
            Solid("chapelle", 8f, 13f, 12f);
            Solid("station", 12f, 9f, 5.2f);
            Solid("gare_lagunaire", 9f, 5f, 4.6f);
            Solid("bateau_bus", 12f, 3.4f, 3.8f);
            Solid("pirogue", 7f, 1.2f, 1f);
            Solid("pont_haubans", 110f, 9f, 42f);
            Open("portique", 10f, 1f, 7f);
            Open("peage", 26f, 7f, 8f);
            Solid("grue", 3f, 3f, 26f);

            // Repères des quartiers et des cités (Outils/blender/quartiers.py).
            Solid("chateau_eau", 11f, 11f, 24f);
            Solid("grand_bloc", 30f, 10f, 17.5f);
            Solid("bande_rouge", 24f, 8.5f, 5.2f);
            Open("marche_quartier", 20f, 12f, 6.6f);
            Solid("eglise_quartier", 12f, 18f, 17f);
            Solid("mosquee_quartier", 13f, 12f, 15.6f);
            Solid("ecole", 24f, 8.5f, 5.6f);
            Solid("pharmacie", 8f, 7f, 5.6f);
            Solid("gare_taxis", 12f, 4f, 3.8f);
            Solid("giratoire", 10f, 10f, 11f);
            Solid("pente_maisons", 16f, 14f, 10.2f);
            Solid("escalier_pente", 4f, 14f, 6.8f);
            Solid("pente_haute", 16f, 14f, 15.8f);
            Solid("escalier_haut", 4f, 14f, 12.4f);
            Open("apatam", 8f, 8f, 5.3f);
            Solid("entrepot", 22f, 13f, 8.7f);
            Solid("but_quartier", 5.4f, 1.6f, 2.1f);
            Solid("baraque", 7f, 6f, 3f);
            Solid("cargo", 44f, 9f, 17f);

            // Maisons et immeubles à leur vraie taille (Outils/blender/logis.py).
            Solid("concession", 12f, 10f, 4.2f);
            Solid("maison_etage", 11f, 10f, 8.4f);
            Solid("immeuble_rue", 18f, 12f, 15.5f);
            Solid("villa_close", 18f, 15f, 9.2f);
            Solid("residence", 20f, 12f, 19f);
            Solid("bureaux", 20f, 14f, 36f);
            Solid("tour_logis", 24f, 13f, 43f);

            // Silhouettes simplifiées pour l'horizon.
            Solid("loin_immeuble", 12f, 8f, 14f);
            Solid("loin_cour", 10f, 7f, 3.6f);
            Solid("loin_arbre", 7f, 7f, 10f);
            Solid("loin_villa", 10f, 8f, 7f);
            Solid("loin_tour", 14f, 14f, 50f);

            // Habitants du décor.
            foreach (string person in new[] { "passante", "passant", "vendeuse", "vendeur", "assis", "assise", "danseur", "danseuse" })
                Trunk(person, 0.8f, 1.8f);
        }

        static void Solid(string model, float x, float y, float height) => Sizes.Add(model, new PropSize(x, y, height, x, y));
        static void Open(string model, float x, float y, float height) => Sizes.Add(model, new PropSize(x, y, height, 0f, 0f));

        /// <summary>Large en l'air, mais seul le pied gêne le passage.</summary>
        static void Trunk(string model, float width, float height) => Sizes.Add(model, new PropSize(width, width, height, 0.5f, 0.5f));

        public static PropSize SizeOf(string model) => Sizes[model];
    }
}
