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

    /// <summary>Une partie pleine d'un objet ouvert, vue depuis son milieu : un poteau, un banc, une cabine.</summary>
    public readonly struct PropPart
    {
        public readonly float X, Y, Width, Depth;

        public PropPart(float x, float y, float width, float depth)
        {
            X = x;
            Y = y;
            Width = width;
            Depth = depth;
        }
    }

    /// <summary>Tailles des objets de rue. Le téléphone les dessine à ces dimensions, le serveur bloque le passage.</summary>
    public static class StreetModels
    {
        /// <summary>Les façades de galerie (modèles « facade_… » de Outils/blender/galeries.py).</summary>
        public static readonly string[] Fronts =
        { "resto", "douceurs", "beaute", "livres", "jouets", "telephones", "bijoux", "pharmacie", "sport", "maison", "cinema", "jeux", "mode", "super", "service", "fermee",
          "marche_vivres", "marche_epices", "marche_viande", "marche_poisson", "marche_pagnes", "marche_ustensiles", "marche_beaute", "marche_perles", "marche_masques" };

        static readonly Dictionary<string, PropSize> Sizes = new Dictionary<string, PropSize>();

        static readonly PropPart[] Forecourt = { new PropPart(0f, 3.05f, 11.4f, 2.9f), new PropPart(-3.4f, -1.8f, 1.4f, 3.7f), new PropPart(3.4f, -1.8f, 1.4f, 3.7f), new PropPart(5.3f, -3.4f, 0.4f, 0.4f) };
        static readonly PropPart[] Kerb = { new PropPart(0f, -0.9f, 5.2f, 1.1f), new PropPart(1.4f, 1.75f, 4.8f, 1.5f), new PropPart(-2.4f, 1.65f, 2.2f, 0.6f), new PropPart(-2.9f, -0.5f, 0.3f, 0.3f), new PropPart(2.9f, -0.5f, 0.3f, 0.3f) };

        /// <summary>Ce qui gêne sous un toit ouvert, relevé sur les modèles entre le genou et l'épaule.</summary>
        static readonly Dictionary<string, PropPart[]> Parts = new Dictionary<string, PropPart[]>
        {
            ["maquis"] = new[] { new PropPart(0f, 2.9f, 10f, 1.2f), new PropPart(-2.5f, 2f, 3.6f, 1f), new PropPart(-4.8f, -3.1f, 0.3f, 0.3f), new PropPart(0f, -3.1f, 0.3f, 0.3f), new PropPart(4.8f, -3.1f, 0.3f, 0.3f) },
            ["quai_gare"] = new[] { new PropPart(-4f, 0.9f, 2.8f, 1.2f), new PropPart(0.1f, 0.9f, 2.8f, 1.2f), new PropPart(3.9f, 0.9f, 2.8f, 1.2f), new PropPart(-6.1f, 1.6f, 0.3f, 0.3f), new PropPart(6.1f, 1.6f, 0.3f, 0.3f) },
            ["peage"] = new[] { new PropPart(-12f, 0.2f, 1.5f, 2f), new PropPart(-7.1f, 0.2f, 1.3f, 2f), new PropPart(-2.4f, 0.2f, 1.3f, 2f), new PropPart(2.4f, 0.2f, 1.3f, 2f), new PropPart(7.1f, 0.2f, 1.5f, 2f), new PropPart(12f, 0.2f, 1.5f, 2f) },
            // On roule sous l'auvent : seuls les îlots des pompes et la boutique arrêtent.
            ["station"] = Forecourt, ["station_bleue"] = Forecourt, ["station_verte"] = Forecourt, ["station_borne"] = Kerb, ["station_borne_jaune"] = Kerb,
            // Les plantes et les sacs posés derrière le muret.
            ["muret"] = new[] { new PropPart(0f, 0.45f, 10f, 0.6f) },
            ["parking_24"] = new[] { new PropPart(11.75f, -3.6f, 0.5f, 0.3f) },
            ["portique"] = new[] { new PropPart(-4.8f, 0f, 0.5f, 0.5f), new PropPart(4.8f, 0f, 0.5f, 0.5f) },
            ["marche_quartier"] = new[] { new PropPart(-9.6f, 0f, 0.3f, 6.5f), new PropPart(9.6f, 0f, 0.3f, 6.5f), new PropPart(-9.4f, -5.3f, 0.6f, 0.7f), new PropPart(-3.2f, -5.3f, 0.6f, 0.7f), new PropPart(3.2f, -5.3f, 0.6f, 0.7f),
                new PropPart(9.4f, -5.3f, 0.6f, 0.7f), new PropPart(-9.4f, 5.3f, 0.6f, 0.7f), new PropPart(-3.2f, 5.3f, 0.6f, 0.7f), new PropPart(3.2f, 5.3f, 0.6f, 0.7f), new PropPart(9.4f, 5.3f, 0.6f, 0.7f) },
            ["passerelle"] = new[] { new PropPart(13f, 8.6f, 2.5f, 2.8f), new PropPart(-13f, -8.6f, 2.5f, 2.8f), new PropPart(12.9f, 0f, 1.6f, 1.9f), new PropPart(-12.6f, 0f, 1.5f, 1.9f), new PropPart(13f, 5.5f, 1.8f, 0.8f), new PropPart(-12.9f, -5.5f, 1.8f, 0.6f) },
            ["apatam"] = new[] { new PropPart(0f, 0f, 1.5f, 1.6f), new PropPart(-2.1f, 0f, 0.8f, 0.9f), new PropPart(2.1f, 0f, 0.8f, 0.9f), new PropPart(-1.1f, 1.9f, 1f, 0.8f), new PropPart(1.1f, 1.9f, 0.8f, 0.8f),
                new PropPart(-1.1f, -1.9f, 1f, 0.8f), new PropPart(1.1f, -1.9f, 0.8f, 0.8f), new PropPart(-3.1f, 1.2f, 0.3f, 0.3f), new PropPart(3.1f, 1.2f, 0.3f, 0.3f), new PropPart(-3.1f, -1.2f, 0.3f, 0.3f), new PropPart(3.1f, -1.2f, 0.3f, 0.3f) }
        };
        /// <summary>Les habitants immobiles du décor.</summary>
        static readonly string[] People = { "passante", "passant", "vendeuse", "vendeur", "assis", "assise", "assis_poste", "assise_poste", "danseur", "danseuse" };

        public static bool IsWoman(string model) => model == "passante" || model == "vendeuse" || model == "assise" || model == "assise_poste" || model == "danseuse";

        public static bool IsPerson(string model) => System.Array.IndexOf(People, model) >= 0;

        static readonly PropPart[] NoParts = new PropPart[0];

        static StreetModels()
        {
            // Modèles de Resources/Modeles.
            Solid("gbaka", 2.3f, 5.5f, 3f);
            foreach (string car in new[] { "taxi", "woro", "woro_bleu", "woro_vert", "woro_beige", "woro_bande", "woro_orange" }) Solid(car, 2f, 4.3f, 1.7f);
            Solid("voiture", 2.2f, 4.5f, 2f);
            Solid("karite", 2f, 4.6f, 1.5f);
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
            Solid("distributeur", 1.5f, 1.1f, 2.5f);
            Solid("etals_vivres", 8f, 2.2f, 2.6f);
            Solid("etals_pagnes", 8f, 2.2f, 2.6f);
            Solid("etals_telephones", 8f, 2.2f, 2.6f);
            Solid("immeuble_balcons", 12f, 8f, 11.5f);
            Solid("cour", 10f, 7f, 3.4f);
            Solid("cloture", 10f, 0.4f, 2.2f);
            Solid("muret", 10f, 0.4f, 0.9f);
            Solid("banc", 2f, 0.6f, 0.5f);
            Solid("haie", 4f, 0.8f, 0.7f);
            Solid("jardiniere", 2.2f, 0.8f, 1f);
            Solid("vasque", 1.2f, 1.2f, 1.5f);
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
            Solid("galaxie_yop", 28.4f, 15.6f, 11.5f);
            Solid("la_plasse", 30f, 15.6f, 12.6f);
            Solid("cap_sous", 42f, 16f, 11.8f);
            Solid("babi_mall", 35f, 15.8f, 15f);
            Solid("cap_perdu", 26.4f, 11.6f, 10f);
            Solid("primo_center", 20.4f, 11f, 14f);
            foreach (string town in new[] { "abobo", "attecoube", "plateau", "treichville", "marcory", "koumassi", "port_bouet", "bingerville" }) Solid("mairie_" + town, 20.6f, 9f, 8.5f);
            Solid("mairie_cocody", 22.4f, 9.4f, 8.5f);
            Solid("mairie_yopougon", 22f, 9.4f, 7.1f);
            Solid("mairie_adjame", 22f, 9f, 9f);
            foreach (string trade in new[] { "pharmacie", "boulangerie", "superette", "quincaillerie" }) Solid("boutique_" + trade, 8.4f, 6.2f, 5.8f);
            Solid("halle", 22f, 12f, 11f);
            Solid("ivoire_troc_center", 38f, 37f, 18f);
            Solid("halle_kokody", 26f, 16f, 14.4f);
            Solid("mosquee", 16f, 14f, 24f);
            Solid("mosquee_carree", 16f, 14f, 26f);
            Solid("cathedrale", 26f, 16f, 30f);
            Solid("pyramide", 25.5f, 26f, 38f);
            Solid("tour_cuivre", 13f, 13f, 46f);
            Solid("tour_postel", 16.4f, 18f, 60f);
            Solid("tour_quadrillee", 18.6f, 9.6f, 45f);
            Solid("tour_nervures", 18f, 14f, 50f);
            Solid("tour_miroir", 17f, 9.2f, 53f);
            Solid("siege_banque", 19.6f, 13.2f, 39f);
            Solid("tour_f", 26f, 26f, 138f);
            Solid("cite_jaune", 15f, 12f, 32f);
            Solid("cite_brique", 18f, 13f, 41f);
            Solid("cite_montants", 13f, 13f, 49f);
            Solid("hotel", 34f, 14f, 48f);
            Solid("universite", 26f, 9f, 11f);
            Solid("rond_point", 10f, 10f, 9f);
            Solid("monument", 6f, 6f, 8f);
            Solid("phare", 6.8f, 6.8f, 25f);
            Solid("palais", 24f, 11f, 13f);
            Solid("scene", 18f, 12f, 11f);
            Solid("chapelle", 8f, 13f, 12f);
            foreach (string station in new[] { "station", "station_bleue", "station_verte" }) Open(station, 12f, 9f, 5.2f);
            foreach (string station in new[] { "station_borne", "station_borne_jaune" }) Open(station, 8f, 5f, 4f);
            Solid("gare_lagunaire", 9f, 5f, 4.6f);
            Solid("bateau_bus", 12f, 3.4f, 3.8f);
            Solid("pirogue", 7f, 1.2f, 1f);
            Solid("pont_haubans", 110f, 9f, 42f);
            Open("portique", 10f, 1f, 7f);
            Open("peage", 26f, 7f, 8f);
            Solid("grue", 3f, 3f, 26f);

            // Supermarchés et centres (Outils/blender/supermarches.py et centres.py), trottoir compris ; le parking se pose devant, à part.
            Solid("super_eux", 24f, 16f, 12.4f);
            Solid("oh_champ", 24f, 16f, 9.6f);
            Solid("rond_point_marche", 24f, 16f, 8.4f);
            Solid("super_echo", 24f, 16f, 7.9f);
            Solid("casse_noix", 24f, 16f, 8.2f);
            Solid("cash_sans_coeur", 24f, 16f, 10.6f);
            Solid("sokosse", 24f, 16f, 8.4f);
            Solid("cash_eux", 24f, 16f, 8f);
            Solid("leader_prise", 24f, 16f, 8f);
            Solid("baleine_deco", 24f, 16f, 8f);
            Solid("hyper_eux", 38f, 22f, 9.4f);
            Solid("rond_point_hyper", 38f, 22f, 10.9f);
            Solid("hyper_hate", 38f, 22f, 11.9f);
            Solid("mon_oh_champ", 12f, 10f, 6.1f);
            Solid("king_cache", 12f, 10f, 12.4f);
            Solid("bon_pris", 12f, 10f, 9.9f);
            Solid("cest_dici", 12f, 10f, 7.2f);
            Solid("cite_deja", 12f, 10f, 9.4f);
            Solid("la_plasse_palmeraie", 40f, 22f, 9.9f);
            Solid("jardin_place", 32f, 20f, 9.2f);
            Solid("la_djembe", 32f, 20f, 10.7f);
            Solid("cocorico_mall", 34f, 22f, 24.7f);
            Solid("le_pentagone", 30f, 30f, 17.6f);
            Solid("cercle_center", 26f, 22f, 16.4f);
            Solid("mall_z_presque_5", 26f, 20f, 13.7f);
            Solid("hyper_hate_plateau", 24f, 16f, 27.6f);
            Solid("galerie_du_parking", 28f, 20f, 14f);
            Solid("galerie_marchande", 24f, 15f, 8.7f);
            Open("parking_24", 24f, 8f, 2.8f);
            Open("parking_40", 40f, 8f, 2.8f);

            // Commissariat et prison.
            Solid("commissariat", 12f, 8f, 7f);
            Solid("prison_porte", 12f, 8f, 6.4f);
            Solid("mur_prison", 10f, 0.6f, 4.6f);
            Solid("mirador", 3.6f, 3.6f, 8.1f);
            Solid("bloc_cellules", 20f, 7.6f, 7.1f);
            Solid("mur_interieur", 4f, 0.25f, 2.6f);
            foreach (string place in new[] { "hopital", "mairie", "tribunal", "universite" }) Solid("mur_" + place, 4f, 0.25f, 2.6f);
            Solid("batiment_prison", 40.4f, 13.4f, 13.7f);
            Solid("cellule", 4f, 3f, 2.6f);
            Solid("guichet", 4.2f, 1f, 2.55f);
            Solid("bureau_plaintes", 1.8f, 0.9f, 1.2f);
            Solid("etabli", 2.4f, 0.9f, 1.3f);
            Solid("table_couture", 1.3f, 0.7f, 1.1f);
            Solid("but", 3.2f, 1f, 2f);
            Solid("potager", 6f, 2.6f, 0.8f);
            Solid("cantine", 4.4f, 2f, 2.6f);
            Solid("douches", 4f, 1.1f, 3f);

            // Hôpital, mairie, tribunal, université : le mobilier (Outils/blender/travail.py) et les deux bâtiments neufs.
            Solid("hopital", 20f, 10f, 10.6f);
            Solid("tribunal", 20f, 10f, 9.6f);
            foreach (string desk in new[] { "guichet_mairie", "accueil_hopital" }) Solid(desk, 4.2f, 1.1f, 2.5f);
            Solid("chaises_attente", 3f, 0.7f, 0.9f);
            Solid("lit_hopital", 1.1f, 2.2f, 1.3f);
            Solid("paravent", 2f, 0.5f, 1.8f);
            Solid("brancard", 0.8f, 2.1f, 1f);
            Solid("moniteur", 0.6f, 0.6f, 1.6f);
            Solid("chariot_soins", 0.9f, 0.6f, 1.1f);
            Solid("bureau_medecin", 1.8f, 0.9f, 1.3f);
            Solid("bureau_travail", 1.8f, 0.9f, 1.3f);
            Solid("negatoscope", 2.4f, 0.5f, 2f);
            Solid("paillasse", 3.2f, 0.8f, 1.5f);
            Solid("armoire_pharmacie", 2.6f, 0.6f, 2.1f);
            Solid("comptoir_pharmacie", 3.4f, 0.8f, 1.4f);
            Solid("casier_secours", 2f, 0.6f, 1.9f);
            Solid("armoire_registres", 2.6f, 0.6f, 2.1f);
            Solid("borne", 0.8f, 0.7f, 1.7f);
            Solid("table_mariage", 3.6f, 1.1f, 1.3f);
            Solid("drapeau_salle", 0.6f, 0.6f, 2.5f);
            Solid("chaises_salle", 3.8f, 0.7f, 1f);
            Solid("estrade_juge", 6f, 1.6f, 1.6f);
            Solid("barre_tribunal", 2f, 0.5f, 1.1f);
            Solid("table_avocat", 2.4f, 0.9f, 1.1f);
            Solid("banc_public", 5f, 0.7f, 1f);
            Solid("portique_securite", 1.6f, 0.7f, 2.3f);
            Solid("tableau_noir", 5f, 0.5f, 2.3f);
            Solid("pupitre_prof", 1.8f, 0.8f, 1.2f);
            Solid("tables_etudiants", 4f, 1.2f, 0.9f);
            Solid("rayon_livres", 2.6f, 0.6f, 2.1f);
            Solid("poste_ordinateur", 1.6f, 0.9f, 1.4f);

            // Lieux de travail du 1er janvier 2027 : des meubles de maison, et le matériel de Outils/metiers/materiel.py.
            Solid("bookcase_house", 1f, 0.8f, 1.5f);
            Solid("globe", 0.7f, 0.7f, 1.3f);
            Solid("toy_chest", 0.9f, 0.8f, 0.9f);
            Solid("kids_table", 1f, 0.7f, 0.5f);
            Solid("filing_cabinet", 0.5f, 0.8f, 1.5f);
            Solid("farm_table", 2.6f, 1.9f, 1.2f);
            Solid("teddy_bear", 0.9f, 0.8f, 1.2f);
            Solid("pro_desk", 2f, 1.6f, 1.4f);
            Solid("creator_set", 2f, 1.3f, 1.4f);
            Solid("all_in_one", 1.1f, 1.2f, 1.3f);
            Solid("laptop_pro", 1f, 1f, 1.1f);
            Solid("desk", 1.4f, 1.1f, 1f);
            Solid("printer_stand", 0.6f, 0.7f, 1f);
            Solid("whiteboard", 1f, 0.3f, 1.8f);
            Solid("dining_table", 3.1f, 2f, 1f);
            Solid("library", 2f, 0.7f, 2.2f);
            Solid("baie_serveurs", 0.8f, 1f, 2.1f);
            Solid("water_cooler", 0.4f, 0.5f, 1.4f);
            Solid("pro_range", 1f, 1.3f, 2.3f);
            Solid("five_burner", 0.9f, 0.8f, 1.3f);
            Solid("fitted_kitchen", 3f, 1f, 2.2f);
            Solid("freezer", 1f, 0.8f, 1f);
            Solid("side_fridge", 1f, 0.9f, 1.8f);
            Solid("kitchen_cart", 0.9f, 0.6f, 1.1f);
            Solid("spice_shelf", 0.9f, 0.3f, 2f);
            Solid("charcoal_stove", 0.6f, 0.6f, 0.7f);
            Solid("speaker", 0.5f, 0.4f, 1f);
            Solid("pile_pneus", 2.3f, 1f, 0.9f);
            Solid("fridge", 0.9f, 0.6f, 1.8f);
            Solid("combi_fridge", 0.7f, 0.9f, 1.9f);
            Solid("wardrobe", 1.7f, 0.9f, 2f);
            Solid("caisses_bois", 2.6f, 0.8f, 1f);
            Solid("top_washer", 0.6f, 0.8f, 1.1f);
            Solid("tv_40", 1f, 0.8f, 1.1f);
            Solid("fauteuil_coiffure", 1.3f, 1.9f, 2.1f);
            Solid("basin", 0.6f, 0.9f, 1.8f);
            Solid("lounge_chair", 0.9f, 0.9f, 0.9f);
            Solid("ironing_board", 1f, 0.4f, 1f);
            Solid("clothes_rack", 0.9f, 0.8f, 1.7f);
            Solid("wing_chair", 0.8f, 0.9f, 1.2f);
            Solid("sideboard", 1.8f, 0.8f, 1.3f);
            Solid("palette_sacs", 1.3f, 1.1f, 1f);
            Solid("tableau_electrique", 0.8f, 0.3f, 1.9f);
            Solid("basin_unit", 1f, 0.9f, 2f);
            Solid("shower", 1f, 1f, 1.8f);
            Solid("lamp", 0.3f, 0.4f, 1.7f);
            Solid("betonniere", 1.2f, 1.3f, 1.7f);
            Solid("tas_sable", 3.8f, 2.5f, 1.4f);
            Solid("conteneur", 2.6f, 6.2f, 2.6f);
            Solid("chariot_elevateur", 1.3f, 3.6f, 2.2f);
            Solid("filet_peche", 3.2f, 1.4f, 1.7f);
            Solid("studio_radio", 1.9f, 0.9f, 2.1f);
            Solid("hifi", 1.9f, 0.7f, 1.3f);
            Solid("room_screen", 1.8f, 0.5f, 1.8f);
            Solid("pouf", 0.8f, 0.8f, 0.5f);
            Solid("tripod_lamp", 0.6f, 0.7f, 1.6f);
            Solid("sofa_three", 2.7f, 1.1f, 0.8f);
            Solid("coffee_table", 1f, 0.6f, 0.5f);
            Solid("guitar_stand", 0.5f, 0.6f, 1.4f);
            // Scène, studio, tournage et cinéma (Outils/blender/celebrite.py).
            Solid("scene_concert", 9.6f, 1.2f, 4.9f);
            Open("plancher_scene", 9f, 4.4f, 0.1f);
            Open("micro_pied", 0.4f, 0.6f, 1.6f);
            Open("podium_mode", 2.4f, 9f, 0.1f);
            Solid("table_mixage", 2.5f, 1f, 1.6f);
            Solid("mur_mousse", 3.2f, 0.4f, 2.4f);
            Solid("vitre_studio", 4f, 0.2f, 2.4f);
            Solid("camera_cine", 0.9f, 3f, 1.8f);
            Solid("projecteur_cine", 0.7f, 0.7f, 2.4f);
            Solid("chaise_realisateur", 0.6f, 0.6f, 1.1f);
            Solid("decor_salon", 5f, 1.2f, 2.7f);
            Solid("plateau_direct", 5.3f, 1.9f, 2.7f);
            Solid("grand_ecran", 9.4f, 0.5f, 4.8f);
            Open("fauteuil_cine", 0.8f, 0.7f, 1.1f);
            Solid("comptoir_popcorn", 2.7f, 0.9f, 2f);
            Solid("affiche_cine", 0.9f, 0.5f, 2.1f);
            Solid("tribune_pleine", 8f, 2.6f, 2.6f);
            Solid("home_studio", 1.6f, 0.8f, 1.4f);
            Solid("ring_light", 0.6f, 0.6f, 1.8f);
            Solid("gamer_set", 1.9f, 1.1f, 1.4f);
            Solid("camion_pompier", 2.4f, 7f, 2.9f);
            Solid("ambulance", 2.4f, 5.4f, 2.3f);
            Solid("rangement_tuyaux", 2.8f, 0.9f, 1.8f);
            Solid("dumbbells", 0.9f, 0.7f, 0.8f);
            Solid("home_gym", 2.1f, 1f, 2.2f);
            Solid("metal_bed", 1.8f, 2f, 1.2f);
            // Chambres et salons d'hôtel (HotelPlans).
            foreach (string bed in new[] { "platform_bed", "tufted_bed" }) Solid(bed, 2f, 2f, 1.2f);
            foreach (string bed in new[] { "king_bed", "canopy_bed", "carved_bed" }) Solid(bed, 3f, 2f, 1.4f);
            foreach (string sofa in new[] { "scandi_sofa", "palette_sofa" }) Solid(sofa, 1.8f, 0.8f, 0.8f);
            Solid("egg_chair", 0.9f, 0.9f, 1.9f);
            Solid("rattan_chair", 0.9f, 0.8f, 1.3f);
            Solid("plan_rues", 2.4f, 0.2f, 2.2f);
            Solid("moto_livraison", 0.7f, 1.9f, 1.4f);
            Solid("camion_benne", 2.4f, 6.8f, 2.9f);
            Solid("poubelles", 1.6f, 0.9f, 1.1f);
            Solid("garden_3_tomate", 1.9f, 0.9f, 1f);
            Solid("garden_3_gombo", 1.9f, 0.9f, 1f);
            Solid("garden_3_piment", 1.9f, 0.9f, 1f);
            Solid("bac_compost", 2f, 1.5f, 1.6f);
            Solid("garden_bench", 1.6f, 0.6f, 1f);

            // Galerie marchande et supermarché.
            Wall("mur_magasin");
            Open("porte_galerie", 8f, 0.6f, 3.6f);
            foreach (string store in new[] { "burger", "kebab", "cinema", "jeux", "mode", "clinique" }) Solid("vitrine_" + store, 6f, 1f, 4.2f);
            Solid("bac_plante", 1f, 1f, 1.7f);
            Solid("totem_tombola", 1f, 0.5f, 3f);
            Solid("caddies", 2.8f, 0.8f, 1.1f);
            Solid("caisse", 2f, 3f, 1.8f);
            Solid("caisse_fermee", 2f, 3f, 1.8f);
            foreach (string aisle in new[] { "epicerie", "hygiene", "menage", "boissons" }) Solid("rayon_" + aisle, 6f, 1.1f, 1.9f);
            Solid("etal_frais", 6f, 1.5f, 1.3f);
            Solid("frigo_mural", 6f, 0.9f, 2.3f);
            Solid("enseigne_tombola", 7f, 0.4f, 4.4f);

            // Murs aux couleurs d'une enseigne, son nom au fond du magasin, et le comptoir du boulanger.
            Wall("mur_enseigne");
            Open("porte_enseigne", 8f, 0.6f, 3.6f);
            Open("bandeau_enseigne", 8f, 0.4f, 4.6f);
            Solid("etal_pains", 6f, 1.5f, 1.7f);

            // Pour changer de niveau (Outils/blender/galeries.py) : on monte par devant et l'on descend par derrière.
            Solid("escalator", 3.2f, 11f, 6.2f);
            Solid("escalier_marche", 3.2f, 11f, 6.2f);
            Solid("ascenseur", 3f, 3f, 5f);
            // Les façades d'une galerie, larges de 6 m ; leur enseigne est posée par Landmarks.
            foreach (string front in Fronts) Solid("facade_" + front, 6f, 1.2f, 4.2f);
            Solid("fontaine_galerie", 5f, 5f, 2.6f);
            Solid("palmier_galerie", 2.4f, 2.4f, 5f);
            // Posés au plafond par ShopCeiling.
            Open("verriere_galerie", 8f, 5f, 0.4f);
            Open("suspension_galerie", 3f, 3f, 1.6f);

            // Magasins de vêtements et friperies.
            foreach (string store in new[] { "kiabien", "hugo" }) Solid("boutique_" + store, 6f, 1f, 4f);
            foreach (string wall in new[] { "mur_hauts", "mur_bas", "mur_chaussures", "luxe_costumes", "luxe_pantalons", "luxe_chaussures" }) Solid(wall, 4f, 0.7f, 2.9f);
            foreach (string rack in new[] { "portant_hauts", "portant_bas" }) Solid(rack, 4f, 1.1f, 1.9f);
            foreach (string cabin in new[] { "cabines", "luxe_cabines" }) Solid(cabin, 4f, 1.2f, 2.8f);
            foreach (string desk in new[] { "comptoir_kiabien", "comptoir_hugo" }) Solid(desk, 2f, 2.7f, 1.4f);
            foreach (string dolls in new[] { "mannequins", "luxe_mannequins" }) Solid(dolls, 2.6f, 1.3f, 2.1f);
            Solid("table_pulls", 2.4f, 1.2f, 1.1f);
            Solid("table_luxe", 2.2f, 1.1f, 1f);
            Solid("fauteuil_luxe", 0.9f, 0.9f, 0.9f);
            Solid("tas_friperie", 3f, 1.9f, 0.7f);
            Solid("balles_friperie", 3.3f, 1.4f, 1.5f);
            Solid("etal_friperie", 5f, 0.8f, 2.5f);
            Solid("chaussures_friperie", 3.4f, 1.7f, 1f);
            Solid("table_friperie", 1.2f, 1.8f, 0.9f);
            // Trop fine pour tomber sur le milieu d'une case : elle barre un mètre, comme un mur.
            Sizes.Add("mur_tole", new PropSize(4f, 0.2f, 2.5f, 4f, 1f));
            Open("portique_troutrounou", 5.4f, 0.2f, 3.4f);
            Open("portique_yougou", 5.4f, 0.2f, 3.4f);

            // Repères des quartiers et des cités (Outils/blender/quartiers.py).
            Solid("chateau_eau", 11f, 11f, 24f);
            Solid("grand_bloc", 30f, 10f, 17.5f);
            Solid("bande_rouge", 24f, 8.5f, 5.2f);
            Open("marche_quartier", 20f, 12f, 6.6f);
            Solid("eglise_quartier", 12f, 18f, 17f);
            foreach (string mosque in new[] { "mosquee_quartier", "mosquee_coupoles", "mosquee_minarets" }) Solid(mosque, 13f, 12f, 15.6f);
            Solid("tribune", 19.6f, 5.8f, 7f);
            Open("passerelle", 28f, 2.4f, 6.6f);
            Open("terrain_nu", 13.4f, 11.4f, 0.4f);
            Open("terrain_herbe", 17.4f, 15.4f, 0.4f);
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
            for (int i = 0; i < 3; i++) Solid("maison_basse_" + i, 7f, 6f, 4.7f);
            Solid("cargo", 44f, 9f, 17f);

            // Maisons et immeubles à leur vraie taille (Outils/blender/logis.py).
            Solid("concession", 12f, 10f, 4.2f);
            Solid("maison_etage", 11f, 10f, 8.4f);
            Solid("immeuble_rue", 18f, 12f, 15.5f);
            // La même maison dans une couleur choisie : chaque quartier a sa palette (Outils/quartiers_osm.py).
            for (int i = 0; i < 4; i++) Solid("concession_" + i, 12f, 10f, 4.2f);
            for (int i = 0; i < 3; i++) Solid("maison_etage_" + i, 11f, 10f, 8.4f);
            for (int i = 0; i < 5; i++) Solid("immeuble_rue_" + i, 18f, 12f, 15.5f);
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
            foreach (string person in People)
                Trunk(person, 0.8f, 1.8f);
        }

        static void Solid(string model, float x, float y, float height) => Sizes.Add(model, new PropSize(x, y, height, x, y));
        static void Open(string model, float x, float y, float height) => Sizes.Add(model, new PropSize(x, y, height, 0f, 0f));

        /// <summary>Large en l'air, mais seul le pied gêne le passage.</summary>
        static void Trunk(string model, float width, float height) => Sizes.Add(model, new PropSize(width, width, height, 0.5f, 0.5f));

        /// <summary>Un panneau de mur, posé entre deux cases : il ferme celles des deux côtés, sinon on le traverserait.</summary>
        static void Wall(string model) => Sizes.Add(model, new PropSize(4f, 0.3f, 3.6f, 4f, 1f));

        public static PropSize SizeOf(string model) => Sizes[model];

        /// <summary>Les parties pleines d'un objet que l'on traverse par ailleurs ; vide pour les autres.</summary>
        public static PropPart[] PartsOf(string model) => model != null && Parts.TryGetValue(model, out PropPart[] parts) ? parts : NoParts;
    }
}
