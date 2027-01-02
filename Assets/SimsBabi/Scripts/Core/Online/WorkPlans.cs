using static SimsBabi.Core.Online.Ground;
using static SimsBabi.Core.Online.StreetPlans;

namespace SimsBabi.Core.Online
{
    /// <summary>
    /// Les intérieurs des lieux de travail ajoutés le 1er janvier 2027. Chaque tâche citée par une mission (WorkMission) y a son endroit, un seul.
    /// Comme les autres lieux : sans toit, pour que la caméra y voie. Dispositions inventées.
    /// </summary>
    static class WorkPlans
    {
        public static StreetMap[] All() => new[]
        {
            School(), Offices(), Restaurant(), Workshop(), Salon(), Supermarket(), Market(), Site(), Harbour(), Studio(), FireStation(), Depot(), Nursery(),
            Stage(), Stadium(), Records(), FilmSet(), Cinema()
        };

        /// <summary>L'école : la classe à gauche, le coin des petits au milieu, le bureau et la cantine à droite, la cour devant.</summary>
        static StreetMap School() => Room("ecole", 34, 22, Tiles, "universite")
            .Put("tableau_noir", 8.7f, 17.8f, 0).Put("pupitre_prof", 12.8f, 15, 0).Put("tables_etudiants", 7.8f, 12, 0).Put("tables_etudiants", 12, 12, 0).Put("tables_etudiants", 7.8f, 10, 0).Put("tables_etudiants", 12, 10, 0)
            .Put("mur_universite", 16, 17, 90).Put("mur_universite", 16, 13, 90)
            .Put("bookcase_house", 18.6f, 18, 0).Put("globe", 20.2f, 18, 0).Put("toy_chest", 22.2f, 18, 0).Put("kids_table", 19.1f, 14.1f, 0).Put("kids_table", 21.5f, 14.1f, 0)
            .Put("mur_universite", 24, 17, 90).Put("mur_universite", 24, 13, 90).Put("bureau_travail", 27.6f, 14.6f, 0).Put("filing_cabinet", 29.6f, 18, 0).Put("filing_cabinet", 28.8f, 18, 0)
            .Put("cantine", 28, 7.4f, 0).Put("farm_table", 22.4f, 7.6f, 0).Put("chaises_attente", 10.3f, 5, 180).Put("bac_plante", 15.6f, 4.4f, 0).Put("bac_plante", 21.5f, 4.4f, 0).Put("teddy_bear", 23, 16.2f, 30).Put("passante", 10.3f, 7, 30).Put("assise", 10.3f, 5.1f, 180)
            .Place("Prise de poste", 18.6f, 8.5f, PlaceUse.Post)
            .Task("classe_tableau", 8.7f, 16.2f, 0, 1).Task("classe_appel", 12.8f, 16.4f, 0, -1).Task("classe_exercice", 9.5f, 8.5f, 0, 1).Task("classe_cahiers", 27.6f, 15.8f, 0, -1).Task("ecole_lecture", 18.6f, 16.5f, 0, 1)
            .Task("ecole_dessin", 20.2f, 13, 0, 1).Task("ecole_recre", 13.2f, 7.5f, -1, 0).Task("ecole_cantine", 28, 5.5f, 0, 1).Task("ecole_parents", 27.6f, 13.4f, 0, 1).Task("ecole_registre", 28.6f, 16.6f, 0, 1).Build();

        /// <summary>Un plateau de bureaux : les postes à gauche, la réunion au milieu, la direction et les serveurs à droite.</summary>
        static StreetMap Offices() => Room("bureaux", 34, 26, Tiles, "mairie")
            .Put("pro_desk", 6, 21.4f, 0).Put("creator_set", 9.4f, 21.4f, 0).Put("all_in_one", 12.3f, 21.4f, 0).Put("all_in_one", 6, 17.2f, 0).Put("laptop_pro", 9.4f, 17.2f, 0).Put("all_in_one", 12.3f, 17.2f, 0)
            .Put("desk", 6, 13.7f, 0).Put("all_in_one", 9.4f, 13.7f, 0).Put("printer_stand", 12.3f, 13.8f, 0)
            // Les collègues : trois à leur poste devant, deux parmi les autres, trois en réunion et la direction à son bureau.
            .Put("all_in_one", 6.6f, 9.9f, 0).Put("laptop_pro", 9.7f, 9.9f, 0).Put("all_in_one", 12.8f, 9.9f, 0).Put("assise_poste", 6.6f, 9.82f, 180).Put("assis_poste", 9.7f, 9.9f, 180).Put("assise_poste", 12.8f, 9.82f, 180)
            .Put("assis_poste", 12.3f, 17.12f, 180).Put("assise_poste", 9.4f, 13.62f, 180).Put("assise", 18.23f, 18.74f, 0).Put("assis", 19.77f, 18.74f, 0).Put("assis", 17.72f, 18, -90)
            .Put("wing_chair", 26.4f, 20.75f, 0).Put("assise_poste", 26.4f, 20.65f, 0)
            .Put("mur_mairie", 15, 21, 90).Put("mur_mairie", 15, 17, 90).Put("whiteboard", 19, 22.5f, 0).Put("dining_table", 19, 18, 0).Put("bac_plante", 16.1f, 22, 0)
            .Put("mur_mairie", 23, 21, 90).Put("mur_mairie", 23, 17, 90).Put("bureau_travail", 26.4f, 19.8f, 0).Put("library", 26.4f, 22.6f, 0).Put("bac_plante", 30, 22, 0)
            .Put("baie_serveurs", 30, 9.4f, 90).Put("baie_serveurs", 30, 10.1f, 90).Put("baie_serveurs", 30, 10.8f, 90).Put("baie_serveurs", 30, 12.6f, 90).Put("baie_serveurs", 30, 13.4f, 90).Put("armoire_registres", 23.9f, 14.1f, 0).Put("armoire_registres", 26, 14.1f, 0)
            .Put("pupitre_prof", 16.9f, 10.1f, 0).Put("chaises_attente", 9.8f, 5, 180).Put("chaises_attente", 12.6f, 5, 180).Put("assis", 9.8f, 5.1f, 180).Put("water_cooler", 5, 7.9f, -90).Put("bac_plante", 4.6f, 4.6f, 0).Put("bac_plante", 20.4f, 4.6f, 0).Put("chaises_attente", 23.2f, 5, 180)
            .Place("Prise de poste", 19, 8.6f, PlaceUse.Post)
            .Task("bureau_alerte", 6, 19.9f, 0, 1).Task("bureau_dessin", 9.4f, 19.9f, 0, 1).Task("bureau_code", 12.3f, 19.9f, 0, 1).Task("bureau_saisie", 6.5f, 15.5f, 0, 1).Task("bureau_chiffres", 9.5f, 15.5f, 0, 1).Task("bureau_tests", 12.5f, 15.5f, 0, 1)
            .Task("bureau_telephone", 6, 12.6f, 0, 1).Task("bureau_depannage", 9.4f, 12.6f, 0, 1).Task("bureau_impression", 12.3f, 12.7f, 0, 1).Task("bureau_tableau", 19, 21, 0, 1).Task("bureau_reunion", 19, 16.5f, 0, 1).Task("bureau_direction", 26.4f, 18.4f, 0, 1)
            .Task("bureau_serveur", 28.5f, 10.1f, 1, 0).Task("bureau_cables", 28.5f, 13, 1, 0).Task("bureau_archives", 24.9f, 12.5f, 0, 1).Task("bureau_accueil", 16.9f, 11.2f, 0, -1).Build();

        /// <summary>Un restaurant : la cuisine au fond, le passe et la caisse au milieu, la salle devant.</summary>
        static StreetMap Restaurant() => Room("restaurant", 30, 22, Wood, "tribunal")
            .Put("pro_range", 5.6f, 17.8f, 0).Put("five_burner", 7.2f, 18, 0).Put("fitted_kitchen", 10.5f, 18, 0).Put("freezer", 13.5f, 17.9f, 0).Put("side_fridge", 14.6f, 17.9f, 0).Put("kitchen_cart", 17.3f, 17.9f, 0).Put("spice_shelf", 17.3f, 18.5f, 0)
            .Put("gril", 20.4f, 17.6f, 0).Put("gril", 22.4f, 17.6f, 0).Put("charcoal_stove", 24.6f, 17.6f, 0)
            .Put("etabli", 7.3f, 14.1f, 0).Put("comptoir", 13.3f, 13.4f, 0).Put("comptoir", 18.1f, 13.4f, 0).Put("pupitre_prof", 24.4f, 11.1f, 0)
            .Put("tablee", 7, 10.4f, 0).Put("tablee", 11.1f, 10.4f, 0).Put("tablee", 7, 7.4f, 180).Put("tablee", 11.1f, 7.4f, 0).Put("tablee", 20.4f, 9.8f, 0).Put("tablee", 20.4f, 6.4f, 180).Put("tablee", 24, 7.4f, 0).Seated(7, 10.4f).Seated(11.1f, 7.4f).Seated(20.4f, 9.8f)
            .Put("bac_plante", 4.4f, 4.4f, 0).Put("bac_plante", 25.6f, 4.4f, 0).Put("speaker", 4.4f, 12.4f, -90)
            .Place("Prise de poste", 14.9f, 8.5f, PlaceUse.Post)
            .Task("cuisine_feu", 5.6f, 16.2f, 0, 1).Task("cuisine_vaisselle", 10.5f, 16.6f, 0, 1).Task("cuisine_frigo", 14.1f, 16.5f, 0, 1).Task("cuisine_epices", 17.3f, 16.6f, 0, 1).Task("cuisine_braise", 21.2f, 16.2f, 0, 1).Task("cuisine_decoupe", 7.5f, 12.5f, 0, 1)
            .Task("cuisine_dressage", 15.7f, 14.7f, 0, -1).Task("cuisine_caisse", 24.4f, 12.1f, 0, -1).Task("cuisine_commandes", 9, 10.8f, -1, 0).Task("cuisine_service", 9, 7.5f, 1, 0).Build();

        /// <summary>Un atelier : les voitures à gauche, les frigos et l'établi au fond, le bois, le fer et les téléphones à droite.</summary>
        static StreetMap Workshop() => Room("atelier", 34, 22, Tarmac, "interieur")
            .Put("karite", 7.8f, 12.7f, 0).Put("woro_bande", 12.8f, 12.7f, 0).Put("pile_pneus", 10.3f, 8.7f, 0).Put("casier_secours", 5, 18.2f, 0).Put("casier_secours", 7.2f, 18.2f, 0)
            .Put("etabli", 11.5f, 18, 0).Put("fridge", 15.6f, 18, 0).Put("combi_fridge", 16.6f, 18, 0).Put("freezer", 17.9f, 18, 0)
            .Put("mur_interieur", 21, 17, 90).Put("mur_interieur", 21, 13, 90).Put("etabli", 24.3f, 18, 0).Put("farm_table", 24.3f, 13.7f, 0).Put("etabli", 29.8f, 15, 90).Put("wardrobe", 28.4f, 18.2f, 0).Put("caisses_bois", 28, 11.3f, 0)
            .Put("all_in_one", 29.6f, 8.7f, 90).Put("pupitre_prof", 18.6f, 10, 0).Put("bureau_travail", 23.2f, 9.4f, 0).Put("top_washer", 30, 5.4f, 90).Put("tv_40", 26, 5, 180).Put("chaises_attente", 13.6f, 5, 180).Put("assis", 13.6f, 5.1f, 180).Put("bac_plante", 4.6f, 4.6f, 0)
            .Place("Prise de poste", 18.6f, 7.6f, PlaceUse.Post)
            .Task("atelier_capot", 7.5f, 9.5f, 0, 1).Task("atelier_roue", 10.3f, 12.1f, 1, 0).Task("atelier_outils", 6, 16.6f, 0, 1).Task("atelier_etabli", 11.5f, 16.6f, 0, 1).Task("atelier_frigo", 16.6f, 16.6f, 0, 1)
            .Task("atelier_soudure", 24.3f, 16.6f, 0, 1).Task("atelier_mesure", 24.5f, 11.5f, 0, 1).Task("atelier_decoupe", 28.4f, 14.7f, 1, 0).Task("atelier_ecran", 28, 8.8f, 1, 0).Task("atelier_accueil", 18.6f, 11, 0, -1)
            .Task("atelier_facture", 23.2f, 10.4f, 0, -1).Task("atelier_essai", 28.5f, 5.5f, 1, 0).Build();

        /// <summary>Un salon partagé : la coiffure à gauche, la couture à droite, les cireurs devant.</summary>
        static StreetMap Salon() => Room("salon", 26, 18, Tiles, "magasin")
            .Put("fauteuil_coiffure", 5.4f, 13.6f, 0).Put("fauteuil_coiffure", 7.3f, 13.6f, 0).Put("fauteuil_coiffure", 9.1f, 13.6f, 0).Put("basin", 10.8f, 14.2f, 0).Put("lounge_chair", 10.8f, 13, 180)
            .Put("mur_magasin", 13, 13, 90).Put("table_couture", 14.5f, 14, 0).Put("table_couture", 15.7f, 14, 0).Put("table_pulls", 17.7f, 13.8f, 0).Put("mannequins", 21, 13.6f, 0).Put("ironing_board", 19, 9.8f, 0).Put("clothes_rack", 21.8f, 9.9f, 90)
            .Put("wing_chair", 5.4f, 8.4f, 0).Put("wing_chair", 7.6f, 8.4f, 0).Put("wing_chair", 9.1f, 8.4f, 0).Put("sideboard", 10.8f, 8.6f, 0).Put("pupitre_prof", 15.3f, 8.2f, 0).Put("chaises_attente", 19, 5, 180).Put("assise", 19, 5.1f, 180).Put("bac_plante", 4.4f, 4.4f, 0).Put("bac_plante", 10.5f, 4.4f, 0)
            .Place("Prise de poste", 17.5f, 7.5f, PlaceUse.Post)
            .Task("salon_tresses", 5.4f, 11.4f, 0, 1).Task("salon_coupe", 9.1f, 11.4f, 0, 1).Task("salon_lavage", 10.8f, 11.5f, 0, 1).Task("couture_piquer", 14.5f, 12.6f, 0, 1).Task("couture_coupe", 17.7f, 12.3f, 0, 1).Task("couture_mesures", 21, 11.9f, 0, 1)
            .Task("couture_repassage", 19.5f, 8.5f, 0, 1).Task("cirage_brosse", 5.4f, 7.7f, 0, 1).Task("cirage_creme", 7.6f, 7.7f, 0, 1).Task("cirage_brillance", 9.1f, 7.7f, 0, 1).Task("salon_caisse", 15.5f, 9.5f, 0, -1).Task("salon_accueil", 12.8f, 7.7f, 0, -1).Build();

        /// <summary>Un supermarché vu du côté des employés : les rayons, le frais au fond, les caisses devant.</summary>
        static StreetMap Supermarket() => Room("supermarche", 38, 22, Tiles, "hopital")
            .Put("frigo_mural", 9, 18.2f, 0).Put("frigo_mural", 16, 18.2f, 0).Put("frigo_mural", 23, 18.2f, 0).Put("rayon_epicerie", 9, 14.3f, 0).Put("rayon_boissons", 17, 14.3f, 0).Put("rayon_hygiene", 25, 14.3f, 0).Put("rayon_epicerie", 9, 11.7f, 0).Put("rayon_menage", 17, 11.7f, 0).Put("etal_frais", 25, 11.7f, 0)
            .Put("caisse", 25, 7.8f, 0).Put("caisse", 29, 7.8f, 0).Put("caisse_fermee", 33, 7.8f, 0).Put("caddies", 11, 5, 0).Put("caddies", 11, 6.2f, 0).Put("bureau_travail", 32.6f, 13.7f, 0).Put("palette_sacs", 32, 17.8f, 0).Put("caisses_bois", 32.4f, 11.1f, 0).Put("bac_plante", 4.4f, 4.4f, 0)
            .Put("passante", 13, 13, 90).Put("passant", 21, 10, 200)
            .Place("Prise de poste", 21, 8.5f, PlaceUse.Post)
            .Task("super_scan", 27, 8.2f, -1, 0).Task("super_prix", 17, 10.7f, 0, 1).Task("super_rayon", 9, 10.7f, 0, 1).Task("super_frais", 16, 16.6f, 0, 1).Task("super_chariots", 11, 7.8f, 0, -1).Task("super_fond", 32.6f, 14.7f, 0, -1).Build();

        /// <summary>Le marché, avant l'arrivée des clientes : les étals, le poisson sur la glace et les sacs du matin.</summary>
        static StreetMap Market() => Room("halles", 34, 22, Laterite, "tole")
            .Put("palette_sacs", 6, 17.8f, 0).Put("caisses_bois", 8.3f, 17.8f, 0).Put("etals_vivres", 8.7f, 13.6f, 0).Put("etals_vivres", 16.9f, 13.6f, 0).Put("etals_pagnes", 8.7f, 9.8f, 0).Put("etal_frais", 25.2f, 13.7f, 0).Put("freezer", 26, 18, 0).Put("freezer", 27.2f, 18, 0).Put("freezer", 28.4f, 18, 0)
            .Put("farm_table", 25.2f, 10.2f, 0).Put("parasol", 13.6f, 6, 0).Put("parasol", 28.6f, 7, 40).Put("vendeuse", 6.4f, 8.6f, 0).Put("passante", 15.3f, 10.8f, 30).Put("passant", 21.4f, 7.8f, 250)
            .Place("Prise de poste", 18.6f, 8.5f, PlaceUse.Post)
            .Task("marche_livraison", 7.4f, 16.3f, 0, 1).Task("marche_etal", 16.5f, 11.5f, 0, 1).Task("marche_negocier", 8.5f, 11.5f, 0, 1).Task("marche_monnaie", 25.2f, 12.7f, 0, 1).Task("marche_peser", 25.2f, 11.2f, 0, -1).Task("marche_glace", 27, 16.5f, 0, 1).Build();

        /// <summary>Un chantier : le bureau en tôle, une maison sans toit à équiper, le béton et la grue.</summary>
        static StreetMap Site() => Room("chantier", 42, 30, Laterite, "tole")
            .Zone(Paving, 16, 16, 32, 26)
            .Put("baraque", 8, 23, 0).Put("bureau_plaintes", 8, 17, 0).Put("casier_secours", 4.2f, 11, -90)
            .Row("mur_interieur", 18, 26, 4, 0, 4, 0).Row("mur_interieur", 16, 24, 0, -4, 2, 90).Row("mur_interieur", 32, 24, 0, -4, 2, 90).Put("mur_interieur", 24, 24, 90).Put("mur_interieur", 18, 17, 0).Put("mur_interieur", 30, 17, 0)
            .Put("tableau_electrique", 21.6f, 25.5f, 0).Put("basin_unit", 26.4f, 25.3f, 0).Put("shower", 30.4f, 24.8f, 0).Put("lamp", 17.4f, 19, 0)
            .Put("grue", 36.6f, 23, 0).Put("betonniere", 35, 13, 0).Put("tas_sable", 36.6f, 16.4f, 0).Put("palette_sacs", 32.6f, 12.6f, 0).Put("caisses_bois", 13, 9, 0).Put("palette_sacs", 11, 12.6f, 0).Put("passant", 29, 9, 30)
            .Place("Prise de poste", 21, 9, PlaceUse.Post)
            .Task("chantier_plan", 8, 15.5f, 0, 1).Task("chantier_casque", 5.9f, 11, -1, 0).Task("chantier_mur", 18, 15.5f, 0, 1).Task("chantier_fils", 18.5f, 24.4f, 0, 1).Task("chantier_tableau", 21.6f, 24.1f, 0, 1).Task("chantier_tuyau", 26.4f, 23.7f, 0, 1)
            .Task("chantier_fuite", 30.4f, 22.9f, 0, 1).Task("chantier_essai", 28, 19.9f, 0, 1).Task("chantier_beton", 35, 11.5f, 0, 1).Task("chantier_grue", 36.5f, 20, 0, 1).Build();

        /// <summary>Le port : le cargo à quai, les conteneurs, l'entrepôt, la douane, et le ponton des pêcheurs.</summary>
        static StreetMap Harbour() => new StreetPlans.Plan("quai", 60, 40, 30, 7, Paving)
            .Zone(Water, 0, 26, 60, 40).Zone(Wood, 5, 26, 8, 35)
            .Put("cargo", 36, 32, 0).Put("entrepot", 47, 14, 0).Put("conteneur", 42, 23, 90).Put("conteneur", 50, 23, 90).Put("conteneur", 23.6f, 21, 0)
            .Put("palette_sacs", 28, 22.6f, 0).Put("palette_sacs", 30.4f, 22.6f, 0).Put("caisses_bois", 33.6f, 22.6f, 0).Put("chariot_elevateur", 35.4f, 8, 90)
            .Put("bureau_plaintes", 30, 15.4f, 0).Put("guichet", 20, 13.4f, 0).Put("bureau_travail", 14.6f, 13.6f, 0)
            .Put("filet_peche", 5.4f, 18, 0).Put("etal_frais", 13, 21.4f, 0).Put("pirogue", 11.4f, 29.8f, 90).Put("pirogue", 2.4f, 30, 88).Put("vendeuse", 15.4f, 23, 0).Put("passante", 11, 18.6f, 10)
            .Put("palmier_a", 3, 9, 0).Put("palmier_a", 18, 6, 60).Put("banc", 22, 6, 180).Put("panneau", 40, 4, 180)
            .Place("Sortie", 30, 3.6f, PlaceUse.LeaveWork).Place("Prise de poste", 30, 10, PlaceUse.Post)
            .Task("quai_compter", 30, 16.9f, 0, -1).Task("quai_decharger", 31.5f, 25.2f, 0, 1).Task("quai_palette", 29, 21, 0, 1).Task("quai_chariot", 44, 6, 0, 1).Task("quai_douane", 20, 11.9f, 0, 1).Task("quai_tampon", 14.6f, 12.1f, 0, 1)
            .Task("quai_filet", 5.4f, 16.5f, 0, 1).Task("quai_pirogue", 7.5f, 29.5f, 1, 0).Task("quai_peche", 6.5f, 33.5f, 0, 1).Task("quai_vente", 13, 19.7f, 0, 1).Build();

        /// <summary>Le studio : la radio à gauche, la photo au milieu, la presse à droite, le canapé et la piste devant.</summary>
        static StreetMap Studio() => Room("studio", 30, 22, Wood, "magasin")
            .Put("studio_radio", 7, 17.4f, 0).Put("hifi", 10.6f, 18, 0).Put("pro_desk", 7, 13.4f, 0).Put("speaker", 4.4f, 18, 0).Put("mur_magasin", 13, 17, 90).Put("mur_magasin", 13, 13, 90)
            .Put("room_screen", 16.5f, 18.2f, 0).Put("pouf", 16.5f, 16.8f, 0).Put("tripod_lamp", 14.6f, 16.4f, 0).Put("tripod_lamp", 18.4f, 16.4f, 0).Put("mur_magasin", 20, 17, 90)
            .Put("all_in_one", 22, 17.8f, 0).Put("laptop_pro", 25.2f, 17.8f, 0).Put("printer_stand", 25.6f, 13, 90)
            .Put("sofa_three", 7, 9.1f, 0).Put("coffee_table", 7, 8.1f, 0).Put("assise", 6.4f, 9.1f, 0).Put("hifi", 21.2f, 10.4f, 0).Put("speaker", 19.5f, 10.4f, 0).Put("speaker", 23.2f, 10.4f, 0).Put("guitar_stand", 25, 10.4f, 0).Put("danseuse", 23, 8.1f, 20).Put("danseur", 19.6f, 7.8f, 340).Put("bac_plante", 4.4f, 4.4f, 0)
            .Place("Prise de poste", 14.9f, 8.5f, PlaceUse.Post)
            .Task("studio_micro", 7, 15.9f, 0, 1).Task("studio_disques", 10.6f, 16.6f, 0, 1).Task("studio_son", 7.5f, 11.5f, 0, 1).Task("studio_photo", 16.5f, 14.3f, 0, 1).Task("studio_lumiere", 18.4f, 15, 0, 1).Task("studio_article", 22, 16.2f, 0, 1).Task("studio_verifier", 25.2f, 16.2f, 0, 1)
            .Task("studio_tirage", 24.3f, 13, 1, 0).Task("studio_interview", 9, 8.2f, -1, 0).Task("studio_danse", 21.2f, 9.4f, 0, 1).Build();

        /// <summary>La caserne : les camions à gauche, les tenues et le sport au fond, la radio et les lits à droite.</summary>
        static StreetMap FireStation() => Room("caserne", 34, 22, Tarmac, "interieur")
            .Put("camion_pompier", 7.5f, 12.4f, 0).Put("ambulance", 11.5f, 12.8f, 0).Put("rangement_tuyaux", 7, 18.2f, 0).Put("casier_secours", 15.6f, 18.2f, 0).Put("casier_secours", 17.4f, 18.2f, 0)
            .Put("dumbbells", 20.7f, 18, 0).Put("home_gym", 22.7f, 17.8f, 0).Put("mur_interieur", 25, 17, 90).Put("metal_bed", 28.6f, 17.4f, 0).Put("metal_bed", 28.6f, 14.3f, 0)
            .Put("pro_desk", 27, 10.7f, 0).Put("bureau_travail", 21.9f, 11.3f, 0).Put("whiteboard", 21.9f, 12.7f, 0).Put("passante", 12.3f, 7, 60).Put("vendeur", 13.4f, 6.2f, 40).Put("chaises_attente", 25.2f, 5, 180).Put("bac_plante", 29.6f, 4.6f, 0)
            .Place("Prise de poste", 18.6f, 8.5f, PlaceUse.Post)
            .Task("caserne_casier", 16.5f, 16.6f, 0, 1).Task("caserne_vehicule", 7.5f, 8.5f, 0, 1).Task("caserne_materiel", 7, 16.7f, 0, 1).Task("caserne_sport", 22.7f, 16.1f, 0, 1).Task("caserne_radio", 27, 9.7f, 0, 1).Task("caserne_rapport", 21.9f, 10.3f, 0, 1).Task("caserne_visite", 13.2f, 8.2f, 0, -1).Build();

        /// <summary>Le dépôt : les gbakas à gauche, les livreurs au fond, l'auto-école à droite, la benne devant.</summary>
        static StreetMap Depot() => Room("depot", 46, 30, Tarmac, "tole")
            .Put("quai_gare", 11.4f, 24, 0, "gare_gbakas").Put("gbaka", 7.4f, 16, 0).Put("gbaka", 11.6f, 16, 0).Put("gbaka", 15.8f, 16, 0).Put("plan_rues", 21.4f, 26.4f, 0)
            .Put("pupitre_prof", 27, 25.6f, 0).Put("caisses_bois", 29.6f, 26, 0).Put("plan_rues", 33, 26.4f, 0).Put("moto_livraison", 26, 20.4f, 0).Put("moto_livraison", 27.6f, 20.4f, 0).Put("moto_livraison", 29.2f, 20.4f, 0).Put("passante", 31.6f, 18, 200)
            .Put("tableau_noir", 39, 26, 0).Put("chaises_salle", 39, 22.6f, 0).Put("karite", 37.6f, 15.4f, 0).Put("parasol", 41.6f, 18.4f, 0).Put("karite", 41.6f, 10.6f, 90).Put("karite", 33, 10.6f, 90)
            .Put("camion_benne", 7.6f, 8, 90).Put("poubelles", 14, 6, 180).Put("poubelles", 16.4f, 6, 180).Put("caisses_bois", 20, 5.4f, 180).Put("tas_friperie", 20, 11, 0).Put("passant", 10, 21.2f, 180).Put("passante", 13, 21.4f, 170)
            .Place("Prise de poste", 25, 9.4f, PlaceUse.Post)
            .Task("gare_appel", 11.6f, 12.2f, 0, -1).Task("gare_encaisser", 9.5f, 16.5f, 1, 0).Task("gare_bagages", 13.7f, 16.5f, 1, 0).Task("gare_depart", 15.8f, 12.2f, 0, 1).Task("gare_file", 11.5f, 20, 0, 1).Task("gare_tableau", 21.4f, 24.9f, 0, 1)
            .Task("livre_colis", 27, 24.1f, 0, 1).Task("livre_adresse", 33, 24.9f, 0, 1).Task("livre_moto", 27.6f, 18.5f, 0, 1).Task("livre_client", 31.6f, 16.4f, 0, 1).Task("ecole_code", 39, 24.4f, 0, 1).Task("ecole_voiture", 35.8f, 15.5f, 1, 0).Task("ecole_creneau", 37.5f, 9.5f, 1, 0)
            .Task("dechets_bacs", 15.2f, 7.5f, 0, -1).Task("dechets_tri", 20.5f, 7, 0, -1).Task("dechets_balai", 20, 9.2f, 0, 1).Task("dechets_camion", 7.6f, 10.2f, 0, -1).Build();

        /// <summary>La pépinière : les planches de légumes à gauche, les tomates et la haie, le compost, et l'étal à l'entrée.</summary>
        static StreetMap Nursery() => Room("pepiniere", 30, 22, Grass, "tole")
            .Put("potager", 7.4f, 17, 0).Put("potager", 7.4f, 12.6f, 0).Put("potager", 7.4f, 8.2f, 0).Put("garden_3_tomate", 13.3f, 17, 0).Put("garden_3_gombo", 15.1f, 17, 0).Put("garden_3_tomate", 13.3f, 14.7f, 0).Put("garden_3_piment", 15.1f, 14.7f, 0)
            .Put("haie", 20.4f, 17, 0).Put("haie", 24, 17, 0).Put("arbre", 25.4f, 13.7f, 0).Put("bac_compost", 25.6f, 10.8f, 0).Put("etabli", 19.6f, 12, 0).Put("jardiniere", 18.1f, 14.3f, 0).Put("jardiniere", 20.4f, 14.3f, 0)
            .Put("etal_frais", 21.2f, 7.6f, 0).Put("palmier_a", 4.6f, 4.8f, 0).Put("garden_bench", 12.6f, 4.6f, 180).Put("passante", 23, 5.4f, 180)
            .Place("Prise de poste", 14.9f, 8.5f, PlaceUse.Post)
            .Task("jardin_arroser", 7.5f, 14.5f, 0, 1).Task("jardin_planter", 7.5f, 10.5f, 0, 1).Task("jardin_recolter", 14.1f, 13.7f, 0, 1).Task("jardin_tailler", 22, 15.5f, 0, 1).Task("jardin_compost", 23.9f, 10.8f, 1, 0).Task("jardin_outils", 19.5f, 10.5f, 0, 1).Task("jardin_vendre", 21.5f, 9.5f, 0, -1).Build();

        // ---------------------------------------------------------------- Lieux de spectacle du 2 janvier 2027 (Workplace.IsVenue)

        /// <summary>La salle de spectacle : la scène au fond et son public, la piste de danse à gauche, le podium de défilé à droite.</summary>
        static StreetMap Stage()
        {
            StreetPlans.Plan plan = Room("scene", 42, 30, Wood, "magasin")
                .Put("scene_concert", 20, 25.9f, 0).Put("plancher_scene", 20, 22.9f, 0).Put("micro_pied", 18.6f, 21.4f, 0).Put("micro_pied", 21.4f, 21.4f, 0)
                .Put("speaker", 5, 18, -90).Put("speaker", 5, 10, -90).Put("danseuse", 7, 16, 60).Put("danseur", 10.6f, 15.4f, 300).Put("danseur", 7.4f, 11, 120)
                .Put("podium_mode", 34, 17, 0).Put("chaises_salle", 30.2f, 19.4f, -90).Put("chaises_salle", 30.2f, 14.6f, -90).Put("chaises_salle", 37.8f, 19.4f, 90).Put("chaises_salle", 37.8f, 14.6f, 90)
                .Put("bac_plante", 4.6f, 4.6f, 0).Put("bac_plante", 37.4f, 4.6f, 0).Put("comptoir", 9, 5.4f, 180);
            // Le public, debout, tourné vers la scène.
            for (int i = 0; i < 9; i++) plan.Put(i % 2 == 0 ? "passante" : "passant", 15.2f + i % 5 * 2.4f + i / 5 * 1.1f, 17.6f - i / 5 * 2.2f, 180 + (i * 7 % 5 - 2) * 8);
            return plan.Task("act_chant", 18.6f, 22.2f, 0, -1).Task("act_chant", 16.2f, 23, 0, -1).Task("act_rire", 21.4f, 22.2f, 0, -1).Task("act_rire", 23.8f, 23, 0, -1)
                .Task("act_podium", 34, 14, 0, -1).Task("act_podium", 34, 18, 0, -1).Task("act_danse", 9, 13, 0, -1).Task("act_danse", 11.6f, 11.4f, 0, -1).Build();
        }

        /// <summary>Le grand stade : la pelouse et ses deux buts, les tribunes, et la scène des très grands soirs.</summary>
        static StreetMap Stadium()
        {
            StreetPlans.Plan plan = new StreetPlans.Plan("stade", 60, 44, 30, 7, Paving).Zone(Grass, 8, 9, 52, 30)
                .Put("but", 10, 19, -90).Put("but", 50, 19, 90).Put("tribune_pleine", 10, 39, 0).Put("tribune_pleine", 50, 39, 0).Put("scene_concert", 30, 39.6f, 0).Put("plancher_scene", 30, 36.6f, 0).Put("micro_pied", 28.6f, 35, 0).Put("micro_pied", 31.4f, 35, 0)
                .Put("banc", 16, 7, 180).Put("banc", 44, 7, 180).Put("parasol", 52, 6, 0).Put("vendeuse", 51, 7.4f, 0)
                .Put("passant", 20, 22, 120).Put("passant", 41, 15, 250).Put("passant", 37, 25, 200).Put("passant", 17, 14, 80);
            for (int i = 0; i < 8; i++) plan.Put(i % 2 == 0 ? "passant" : "passante", 24.6f + i * 1.55f, 32f + i % 2 * 1f, 180 + (i * 5 % 3 - 1) * 10);
            return plan.Place("Sortie", 30, 3.6f, PlaceUse.LeaveWork)
                .Task("act_ballon", 30, 17, 0, -1).Task("act_ballon", 25, 20, 1, 0).Task("act_ballon", 35, 20, -1, 0).Task("act_ballon", 30, 24, 0, -1).Task("act_chant", 28.6f, 35.8f, 0, -1).Task("act_rire", 31.4f, 35.8f, 0, -1).Build();
        }

        /// <summary>Le studio d'enregistrement : deux cabines au fond, la régie derrière la vitre, et le coin où l'on attend son tour.</summary>
        static StreetMap Records() => Room("disques", 30, 22, Wood, "magasin")
            .Put("mur_mousse", 7.4f, 17.9f, 0).Put("mur_mousse", 15, 17.9f, 0).Put("mur_magasin", 11.2f, 17, 90).Put("vitre_studio", 6.4f, 13.2f, 0).Put("vitre_studio", 15.8f, 13.2f, 0)
            .Put("table_mixage", 7, 10.4f, 180).Put("assise_poste", 7, 9.2f, 180).Put("speaker", 4.6f, 9, -90).Put("hifi", 15.4f, 10.6f, 0).Put("mur_magasin", 20, 17, 90)
            .Put("home_studio", 23.6f, 17.6f, 0).Put("guitar_stand", 26, 17.6f, 0).Put("sofa_three", 23.4f, 12.4f, 0).Put("coffee_table", 23.4f, 11.2f, 0).Put("assis", 24, 12.3f, 0).Put("bac_plante", 4.4f, 4.4f, 0).Put("bac_plante", 25.6f, 4.4f, 0).Put("passante", 19, 8, 60)
            .Put("micro_pied", 7.4f, 15.2f, 0).Put("micro_pied", 15, 15.2f, 0)
            .Task("act_cabine", 7.4f, 15.9f, 0, -1).Task("act_cabine", 15, 15.9f, 0, -1).Build();

        /// <summary>Le plateau : le faux salon et sa caméra à gauche, l'émission à droite, la finale de jeux vidéo devant.</summary>
        static StreetMap FilmSet() => Room("plateau_tv", 42, 30, Tarmac, "interieur")
            .Put("decor_salon", 11, 25, 0).Put("sofa_three", 11.4f, 23.2f, 0).Put("projecteur_cine", 6, 19.6f, 150).Put("projecteur_cine", 16.6f, 19.6f, 210).Put("camera_cine", 11, 15, 180).Put("chaise_realisateur", 14, 14.6f, 180).Put("passante", 7.6f, 14.6f, 190)
            .Put("plateau_direct", 31, 24, 0).Put("camera_cine", 31, 16.4f, 180).Put("projecteur_cine", 26.4f, 19, 150).Put("projecteur_cine", 35.8f, 19, 210).Put("passant", 34, 16, 170)
            .Put("gamer_set", 25, 9.4f, 0).Put("gamer_set", 32, 9.4f, 0).Put("room_screen", 4.8f, 9, -90).Put("clothes_rack", 7.4f, 9.4f, 0).Put("bac_plante", 37.6f, 4.6f, 0)
            .Task("act_jouer", 9.4f, 20.6f, 0, -1).Task("act_jouer", 12.6f, 20.6f, 0, -1).Task("act_jouer", 11, 19.4f, 0, -1).Task("act_jouer", 8.4f, 18.8f, 0, -1).Task("act_jouer", 13.6f, 18.8f, 0, -1)
            .Task("act_realiser", 12.8f, 12.4f, 0, 1).Task("act_realiser", 9.2f, 12.4f, 0, 1).Task("act_direct", 30.2f, 21.4f, 0, -1).Task("act_direct", 32.6f, 21.4f, 0, -1).Task("act_manette", 25, 7.8f, 0, 1).Task("act_manette", 32, 7.8f, 0, 1).Build();

        /// <summary>Le cinéma : le grand écran au fond, les fauteuils rouges, et le pop-corn à l'entrée.</summary>
        static StreetMap Cinema()
        {
            StreetPlans.Plan plan = Room("cinema", 30, 30, Wood, "magasin").Put("grand_ecran", 15, 25.9f, 0);
            for (int row = 0; row < 3; row++)
                for (int i = 0; i < 9; i++)
                {
                    float x = 8.2f + i * 1.7f, y = 20 - row * 2.4f;
                    plan.Put("fauteuil_cine", x, y, 180);
                    if ((i * 3 + row * 5) % 7 == 2) plan.Put(i % 2 == 0 ? "assis" : "assise", x, y + 0.1f, 180);
                }
            plan.Put("comptoir_popcorn", 23.4f, 7.4f, 0).Put("vendeuse", 23.4f, 8.7f, 0).Put("affiche_cine", 6, 9.6f, 0).Put("affiche_cine", 8.6f, 9.6f, 0).Put("bac_plante", 4.4f, 4.4f, 0).Put("bac_plante", 25.6f, 4.4f, 0).Put("passante", 20.4f, 5.6f, 200);
            // Quatre fauteuils libres, entre les spectateurs.
            foreach ((int i, float y) in new[] { (4, 17.6f), (5, 20f), (3, 17.6f), (4, 20f) }) plan.Task("act_fauteuil", 8.2f + i * 1.7f, y, 0, 1);
            return plan.Build();
        }
    }
}
