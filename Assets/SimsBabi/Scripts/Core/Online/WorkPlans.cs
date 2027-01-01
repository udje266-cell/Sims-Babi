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
            School(), Offices(), Restaurant(), Workshop(), Salon(), Supermarket(), Market(), Site(), Harbour(), Studio(), FireStation(), Depot(), Nursery()
        };

        /// <summary>L'école : la classe à gauche, le coin des petits au milieu, le bureau et la cantine à droite, la cour devant.</summary>
        static StreetMap School() => Room("ecole", 38, 26, Tiles, "universite")
            .Put("tableau_noir", 9, 21.8f, 0).Put("pupitre_prof", 14, 19, 0).Put("tables_etudiants", 8, 14.4f, 0).Put("tables_etudiants", 13, 14.4f, 0).Put("tables_etudiants", 8, 11.4f, 0).Put("tables_etudiants", 13, 11.4f, 0)
            .Put("mur_universite", 18, 21, 90).Put("mur_universite", 18, 17, 90)
            .Put("bookcase_house", 21, 22, 0).Put("globe", 23, 22, 0).Put("toy_chest", 25.4f, 22, 0).Put("kids_table", 21.6f, 17.6f, 0).Put("kids_table", 24.6f, 17.6f, 0)
            .Put("mur_universite", 28, 21, 90).Put("mur_universite", 28, 17, 90).Put("bureau_travail", 31.6f, 18.4f, 0).Put("filing_cabinet", 33.6f, 22, 0).Put("filing_cabinet", 32.8f, 22, 0)
            .Put("cantine", 31.4f, 11, 0).Put("farm_table", 27, 7.4f, 0).Put("chaises_attente", 11, 5, 180).Put("bac_plante", 17.4f, 4.4f, 0).Put("bac_plante", 24.6f, 4.4f, 0).Put("teddy_bear", 26.4f, 20.2f, 30).Put("passante", 11, 7, 30).Put("assise", 11, 5.1f, 180)
            .Place("Prise de poste", 21, 9, PlaceUse.Post)
            .Task("classe_tableau", 9, 20.2f, 0, 1).Task("classe_appel", 14, 20.4f, 0, -1).Task("classe_exercice", 10.5f, 12.9f, 0, 1).Task("classe_cahiers", 31.6f, 19.8f, 0, -1).Task("ecole_lecture", 21, 20.5f, 0, 1)
            .Task("ecole_dessin", 23, 15.9f, 0, 1).Task("ecole_recre", 14.5f, 7.5f, -1, 0).Task("ecole_cantine", 31.4f, 9.2f, 0, 1).Task("ecole_parents", 31.6f, 16.6f, 0, 1).Task("ecole_registre", 32.6f, 20.6f, 0, 1).Build();

        /// <summary>Un plateau de bureaux : les postes à gauche, la réunion au milieu, la direction et les serveurs à droite.</summary>
        static StreetMap Offices() => Room("bureaux", 42, 30, Tiles, "mairie")
            .Put("pro_desk", 6, 25.4f, 0).Put("creator_set", 10.4f, 25.4f, 0).Put("all_in_one", 14.6f, 25.4f, 0).Put("all_in_one", 6, 20.6f, 0).Put("laptop_pro", 10.4f, 20.6f, 0).Put("all_in_one", 14.6f, 20.6f, 0)
            .Put("desk", 6, 15.8f, 0).Put("all_in_one", 10.4f, 15.8f, 0).Put("printer_stand", 14.6f, 16, 0)
            .Put("mur_mairie", 18, 25, 90).Put("mur_mairie", 18, 21, 90).Put("whiteboard", 24, 26.5f, 0).Put("dining_table", 24, 21.6f, 0).Put("bac_plante", 20, 26, 0)
            .Put("mur_mairie", 30, 25, 90).Put("mur_mairie", 30, 21, 90).Put("bureau_travail", 34.4f, 23.8f, 0).Put("library", 34.4f, 26.6f, 0).Put("bac_plante", 38, 26, 0)
            .Put("baie_serveurs", 38, 10, 90).Put("baie_serveurs", 38, 11, 90).Put("baie_serveurs", 38, 12, 90).Put("baie_serveurs", 38, 14.4f, 90).Put("baie_serveurs", 38, 15.4f, 90).Put("armoire_registres", 31, 16.4f, 0).Put("armoire_registres", 34, 16.4f, 0)
            .Put("pupitre_prof", 21, 11, 0).Put("chaises_attente", 11, 5, 180).Put("chaises_attente", 15, 5, 180).Put("assis", 11, 5.1f, 180).Put("water_cooler", 5, 8, -90).Put("bac_plante", 4.6f, 4.6f, 0).Put("bac_plante", 26, 4.6f, 0).Put("chaises_attente", 30, 5, 180)
            .Place("Prise de poste", 24, 9, PlaceUse.Post)
            .Task("bureau_alerte", 6, 23.9f, 0, 1).Task("bureau_dessin", 10.4f, 23.9f, 0, 1).Task("bureau_code", 14.6f, 23.9f, 0, 1).Task("bureau_saisie", 6, 19.1f, 0, 1).Task("bureau_chiffres", 10.4f, 19.1f, 0, 1).Task("bureau_tests", 14.6f, 19.1f, 0, 1)
            .Task("bureau_telephone", 6, 14.4f, 0, 1).Task("bureau_depannage", 10.4f, 14.4f, 0, 1).Task("bureau_impression", 14.6f, 14.5f, 0, 1).Task("bureau_tableau", 24, 25, 0, 1).Task("bureau_reunion", 24, 19.6f, 0, 1).Task("bureau_direction", 34.4f, 22.2f, 0, 1)
            .Task("bureau_serveur", 36.5f, 11, 1, 0).Task("bureau_cables", 36.5f, 14.9f, 1, 0).Task("bureau_archives", 32.5f, 15, 0, 1).Task("bureau_accueil", 21, 12.5f, 0, -1).Build();

        /// <summary>Un restaurant : la cuisine au fond, le passe et la caisse au milieu, la salle devant.</summary>
        static StreetMap Restaurant() => Room("restaurant", 34, 26, Wood, "tribunal")
            .Put("pro_range", 5.6f, 21.8f, 0).Put("five_burner", 7.2f, 22, 0).Put("fitted_kitchen", 11.4f, 22, 0).Put("freezer", 15.2f, 21.9f, 0).Put("side_fridge", 16.6f, 21.9f, 0).Put("kitchen_cart", 20, 21.9f, 0).Put("spice_shelf", 20, 22.5f, 0)
            .Put("gril", 24, 21.6f, 0).Put("gril", 26.4f, 21.6f, 0).Put("charcoal_stove", 28.6f, 21.6f, 0)
            .Put("etabli", 7.4f, 17.6f, 0).Put("comptoir", 15, 16.6f, 0).Put("comptoir", 21, 16.6f, 0).Put("pupitre_prof", 28.4f, 13, 0)
            .Put("tablee", 7, 12, 0).Put("tablee", 12, 12, 0).Put("tablee", 7, 7.4f, 180).Put("tablee", 12, 7.4f, 0).Put("tablee", 22, 11, 0).Put("tablee", 22, 6.8f, 180).Put("tablee", 27.4f, 7.4f, 0).Seated(7, 12).Seated(12, 7.4f).Seated(22, 11)
            .Put("bac_plante", 4.4f, 4.4f, 0).Put("bac_plante", 29.6f, 4.4f, 0).Put("speaker", 4.4f, 15, -90)
            .Place("Prise de poste", 17, 9, PlaceUse.Post)
            .Task("cuisine_feu", 5.6f, 20.2f, 0, 1).Task("cuisine_vaisselle", 11.4f, 20.6f, 0, 1).Task("cuisine_frigo", 16, 20.5f, 0, 1).Task("cuisine_epices", 20, 20.6f, 0, 1).Task("cuisine_braise", 25, 20.2f, 0, 1).Task("cuisine_decoupe", 7.4f, 16.1f, 0, 1)
            .Task("cuisine_dressage", 18, 18.5f, 0, -1).Task("cuisine_caisse", 28.4f, 14.5f, 0, -1).Task("cuisine_commandes", 9.5f, 12.5f, -1, 0).Task("cuisine_service", 9.5f, 7.5f, 1, 0).Build();

        /// <summary>Un atelier : les voitures à gauche, les frigos et l'établi au fond, le bois, le fer et les téléphones à droite.</summary>
        static StreetMap Workshop() => Room("atelier", 38, 26, Tarmac, "interieur")
            .Put("karite", 8, 15.4f, 0).Put("woro_bande", 14, 15.4f, 0).Put("pile_pneus", 11, 9.4f, 0).Put("casier_secours", 5, 22.2f, 0).Put("casier_secours", 7.2f, 22.2f, 0)
            .Put("etabli", 12.4f, 22, 0).Put("fridge", 17.4f, 22, 0).Put("combi_fridge", 18.6f, 22, 0).Put("freezer", 20.2f, 22, 0)
            .Put("mur_interieur", 24, 21, 90).Put("mur_interieur", 24, 17, 90).Put("etabli", 28, 22, 0).Put("farm_table", 28, 17, 0).Put("etabli", 33.8f, 19, 90).Put("wardrobe", 32.4f, 22.2f, 0).Put("caisses_bois", 32, 13.4f, 0)
            .Put("all_in_one", 33.6f, 9.4f, 90).Put("pupitre_prof", 21, 11.4f, 0).Put("bureau_travail", 26.6f, 10.4f, 0).Put("top_washer", 34, 5.4f, 90).Put("tv_40", 30, 5, 180).Put("chaises_attente", 15, 5, 180).Put("assis", 15, 5.1f, 180).Put("bac_plante", 4.6f, 4.6f, 0)
            .Place("Prise de poste", 21, 7.6f, PlaceUse.Post)
            .Task("atelier_capot", 8, 12.4f, 0, 1).Task("atelier_roue", 11, 14.5f, 1, 0).Task("atelier_outils", 6, 20.6f, 0, 1).Task("atelier_etabli", 12.4f, 20.6f, 0, 1).Task("atelier_frigo", 18.6f, 20.6f, 0, 1)
            .Task("atelier_soudure", 28, 20.6f, 0, 1).Task("atelier_mesure", 28, 15.4f, 0, 1).Task("atelier_decoupe", 32.4f, 18.5f, 1, 0).Task("atelier_ecran", 32, 9.5f, 1, 0).Task("atelier_accueil", 21, 12.9f, 0, -1)
            .Task("atelier_facture", 26.6f, 11.9f, 0, -1).Task("atelier_essai", 32.5f, 5.5f, 1, 0).Build();

        /// <summary>Un salon partagé : la coiffure à gauche, la couture à droite, les cireurs devant.</summary>
        static StreetMap Salon() => Room("salon", 34, 22, Tiles, "magasin")
            .Put("fauteuil_coiffure", 5.4f, 17, 0).Put("fauteuil_coiffure", 8, 17, 0).Put("fauteuil_coiffure", 10.6f, 17, 0).Put("basin", 13.6f, 18.2f, 0).Put("lounge_chair", 13.6f, 17, 180)
            .Put("mur_magasin", 17, 17, 90).Put("table_couture", 20, 18, 0).Put("table_couture", 22, 18, 0).Put("table_pulls", 25.4f, 17.8f, 0).Put("mannequins", 29, 17.6f, 0).Put("ironing_board", 27, 12.4f, 0).Put("clothes_rack", 29.8f, 12.6f, 90)
            .Put("wing_chair", 5.4f, 9.4f, 0).Put("wing_chair", 8, 9.4f, 0).Put("wing_chair", 10.6f, 9.4f, 0).Put("sideboard", 13.6f, 9.8f, 0).Put("pupitre_prof", 21.4f, 9, 0).Put("chaises_attente", 27, 5, 180).Put("assise", 27, 5.1f, 180).Put("bac_plante", 4.4f, 4.4f, 0).Put("bac_plante", 13, 4.4f, 0)
            .Place("Prise de poste", 24.4f, 8.4f, PlaceUse.Post)
            .Task("salon_tresses", 5.4f, 15.4f, 0, 1).Task("salon_coupe", 10.6f, 15.4f, 0, 1).Task("salon_lavage", 13.5f, 15.5f, 0, 1).Task("couture_piquer", 20, 16.6f, 0, 1).Task("couture_coupe", 25.4f, 16.3f, 0, 1).Task("couture_mesures", 29, 15.9f, 0, 1)
            .Task("couture_repassage", 27, 11.2f, 0, 1).Task("cirage_brosse", 5.4f, 7.9f, 0, 1).Task("cirage_creme", 8, 7.9f, 0, 1).Task("cirage_brillance", 10.6f, 7.9f, 0, 1).Task("salon_caisse", 21.4f, 10.5f, 0, -1).Task("salon_accueil", 17, 8, 0, -1).Build();

        /// <summary>Un supermarché vu du côté des employés : les rayons, le frais au fond, les caisses devant.</summary>
        static StreetMap Supermarket() => Room("supermarche", 38, 26, Tiles, "hopital")
            .Put("frigo_mural", 9, 22.2f, 0).Put("frigo_mural", 16, 22.2f, 0).Put("frigo_mural", 23, 22.2f, 0).Put("rayon_epicerie", 9, 18, 0).Put("rayon_boissons", 17, 18, 0).Put("rayon_hygiene", 25, 18, 0).Put("rayon_epicerie", 9, 14, 0).Put("rayon_menage", 17, 14, 0).Put("etal_frais", 25, 14, 0)
            .Put("caisse", 25, 8, 0).Put("caisse", 29, 8, 0).Put("caisse_fermee", 33, 8, 0).Put("caddies", 11, 5, 0).Put("caddies", 11, 6.2f, 0).Put("bureau_travail", 32.6f, 17, 0).Put("palette_sacs", 32, 21.8f, 0).Put("caisses_bois", 32.4f, 13, 0).Put("bac_plante", 4.4f, 4.4f, 0)
            .Put("passante", 13, 16, 90).Put("passant", 21, 11.4f, 200)
            .Place("Prise de poste", 21, 9, PlaceUse.Post)
            .Task("super_scan", 27, 8.5f, -1, 0).Task("super_prix", 17, 12.4f, 0, 1).Task("super_rayon", 9, 12.4f, 0, 1).Task("super_frais", 16, 20.6f, 0, 1).Task("super_chariots", 11, 7.9f, 0, -1).Task("super_fond", 32.6f, 18.5f, 0, -1).Build();

        /// <summary>Le marché, avant l'arrivée des clientes : les étals, le poisson sur la glace et les sacs du matin.</summary>
        static StreetMap Market() => Room("halles", 38, 26, Laterite, "tole")
            .Put("palette_sacs", 6, 21.8f, 0).Put("caisses_bois", 8.6f, 21.8f, 0).Put("etals_vivres", 9, 16.8f, 0).Put("etals_vivres", 19, 16.8f, 0).Put("etals_pagnes", 9, 11, 0).Put("etal_frais", 29, 17, 0).Put("freezer", 30, 22, 0).Put("freezer", 31.2f, 22, 0).Put("freezer", 32.4f, 22, 0)
            .Put("farm_table", 29, 11.6f, 0).Put("parasol", 15, 6, 0).Put("parasol", 32.6f, 7, 40).Put("vendeuse", 6.4f, 9.2f, 0).Put("passante", 17, 12.6f, 30).Put("passant", 24.4f, 8, 250)
            .Place("Prise de poste", 21, 9, PlaceUse.Post)
            .Task("marche_livraison", 7.5f, 20.3f, 0, 1).Task("marche_etal", 19, 14.9f, 0, 1).Task("marche_negocier", 9, 14.9f, 0, 1).Task("marche_monnaie", 29, 15.5f, 0, 1).Task("marche_peser", 29, 13.1f, 0, -1).Task("marche_glace", 31, 20.5f, 0, 1).Build();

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
        static StreetMap Harbour() => new Plan("quai", 60, 40, 30, 7, Paving)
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
        static StreetMap Studio() => Room("studio", 34, 26, Wood, "magasin")
            .Put("studio_radio", 7, 21.4f, 0).Put("hifi", 11.6f, 22, 0).Put("pro_desk", 7, 16.6f, 0).Put("speaker", 4.4f, 22, 0).Put("mur_magasin", 15, 21, 90).Put("mur_magasin", 15, 17, 90)
            .Put("room_screen", 19, 22.2f, 0).Put("pouf", 19, 20.8f, 0).Put("tripod_lamp", 16.6f, 20.4f, 0).Put("tripod_lamp", 21.4f, 20.4f, 0).Put("mur_magasin", 23.6f, 21, 90)
            .Put("all_in_one", 26, 21.8f, 0).Put("laptop_pro", 29.2f, 21.8f, 0).Put("printer_stand", 29.6f, 16, 90)
            .Put("sofa_three", 7, 10, 0).Put("coffee_table", 7, 8.4f, 0).Put("assise", 6.4f, 9.9f, 0).Put("hifi", 25, 12, 0).Put("speaker", 22.8f, 12, 0).Put("speaker", 27.2f, 12, 0).Put("guitar_stand", 29, 12, 0).Put("danseuse", 27, 8.4f, 20).Put("danseur", 23, 8, 340).Put("bac_plante", 4.4f, 4.4f, 0)
            .Place("Prise de poste", 17, 9, PlaceUse.Post)
            .Task("studio_micro", 7, 19.9f, 0, 1).Task("studio_disques", 11.6f, 20.6f, 0, 1).Task("studio_son", 7, 14.9f, 0, 1).Task("studio_photo", 19, 18, 0, 1).Task("studio_lumiere", 21.5f, 19, 0, 1).Task("studio_article", 26, 20.2f, 0, 1).Task("studio_verifier", 29.2f, 20.2f, 0, 1)
            .Task("studio_tirage", 28.3f, 16, 1, 0).Task("studio_interview", 9.5f, 8.5f, -1, 0).Task("studio_danse", 25, 10.4f, 0, 1).Build();

        /// <summary>La caserne : les camions à gauche, les tenues et le sport au fond, la radio et les lits à droite.</summary>
        static StreetMap FireStation() => Room("caserne", 38, 26, Tarmac, "interieur")
            .Put("camion_pompier", 7.6f, 15, 0).Put("ambulance", 12.4f, 15.6f, 0).Put("rangement_tuyaux", 7, 22.2f, 0).Put("casier_secours", 17.4f, 22.2f, 0).Put("casier_secours", 19.6f, 22.2f, 0)
            .Put("dumbbells", 23.6f, 22, 0).Put("home_gym", 26, 21.8f, 0).Put("mur_interieur", 29, 21, 90).Put("metal_bed", 32.6f, 21.4f, 0).Put("metal_bed", 32.6f, 18, 0)
            .Put("pro_desk", 31, 12.4f, 0).Put("bureau_travail", 25, 13.4f, 0).Put("whiteboard", 25, 15.4f, 0).Put("passante", 13.4f, 7, 60).Put("vendeur", 14.8f, 6.2f, 40).Put("chaises_attente", 29, 5, 180).Put("bac_plante", 33.6f, 4.6f, 0)
            .Place("Prise de poste", 21, 9, PlaceUse.Post)
            .Task("caserne_casier", 18.5f, 20.6f, 0, 1).Task("caserne_vehicule", 7.6f, 10.6f, 0, 1).Task("caserne_materiel", 7, 20.7f, 0, 1).Task("caserne_sport", 26, 20.1f, 0, 1).Task("caserne_radio", 31, 10.9f, 0, 1).Task("caserne_rapport", 25, 11.8f, 0, 1).Task("caserne_visite", 14.5f, 8.5f, 0, -1).Build();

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
        static StreetMap Nursery() => Room("pepiniere", 34, 26, Grass, "tole")
            .Put("potager", 7.4f, 20.8f, 0).Put("potager", 7.4f, 16.4f, 0).Put("potager", 7.4f, 12, 0).Put("garden_3_tomate", 15, 21, 0).Put("garden_3_gombo", 17.2f, 21, 0).Put("garden_3_tomate", 15, 18.6f, 0).Put("garden_3_piment", 17.2f, 18.6f, 0)
            .Put("haie", 24, 21, 0).Put("haie", 28, 21, 0).Put("arbre", 29.4f, 17, 0).Put("bac_compost", 29.6f, 12.6f, 0).Put("etabli", 23, 14.4f, 0).Put("jardiniere", 21, 18, 0).Put("jardiniere", 24, 18, 0)
            .Put("etal_frais", 25, 7.6f, 0).Put("palmier_a", 5, 5.4f, 0).Put("garden_bench", 10.4f, 5, 180).Put("passante", 27, 5.4f, 180)
            .Place("Prise de poste", 17, 9, PlaceUse.Post)
            .Task("jardin_arroser", 7.4f, 18.5f, 0, -1).Task("jardin_planter", 7.4f, 14.5f, 0, 1).Task("jardin_recolter", 16, 17, 0, 1).Task("jardin_tailler", 26, 19.5f, 0, 1).Task("jardin_compost", 27.9f, 12.5f, 1, 0).Task("jardin_outils", 23, 12.9f, 0, 1).Task("jardin_vendre", 25, 9.3f, 0, -1).Build();
    }
}
