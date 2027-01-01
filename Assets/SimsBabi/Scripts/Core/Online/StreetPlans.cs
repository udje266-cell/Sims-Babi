using System;
using System.Collections.Generic;
using static SimsBabi.Core.Online.Ground;

namespace SimsBabi.Core.Online
{
    /// <summary>
    /// Un plan par commune, inspiré de lieux réels (sources : Docs/RECHERCHES.md) mais resserré et rebaptisé.
    /// X va vers la droite, Y vers le fond. Yaw : 0 = façade vers le bas du plan, 90 = vers la gauche,
    /// 180 = vers le haut, -90 = vers la droite.
    /// </summary>
    static class StreetPlans
    {
        static readonly Dictionary<string, StreetMap> Maps = new Dictionary<string, StreetMap>();

        static StreetPlans()
        {
            foreach (StreetMap map in new[]
            {
                Yopougon(), Abobo(), Adjame(), Attecoube(), Cocody(), Plateau(), Treichville(), Marcory(), Koumassi(), PortBouet(), Bingerville(), Prison(), Station(), Hospital(), TownHall(), Court(), University(), GalaxieYop(), Kiabien(), HugoStagiaire(),
                Thrift("friperie_yopougon", "y", "portique_troutrounou", false), Thrift("friperie_adjame", "a", "portique_yougou", true)
            }) Maps.Add(map.CommuneId, map);
            foreach (StreetMap map in WorkPlans.All()) Maps.Add(map.CommuneId, map);
        }

        public static StreetMap Of(string communeId) => Maps[communeId];

        /// <summary>La rue des maquis : terrasses, garba, bar géant, et le centre commercial au bout.</summary>
        static StreetMap Yopougon() => new Plan("yopougon", 88, 72, 32, 17, Laterite)
            .Road(0, 11, 88, 18).Road(52, 18, 58, 72)
            .Zone(Paving, 0, 9, 88, 11).Zone(Paving, 0, 18, 52, 20).Zone(Tiles, 60, 18, 88, 26)
            // L'autoroute en contrebas, enjambée par la rue.
            .Trench(0, 50, 52, 62).Trench(58, 50, 88, 62).Zone(Paving, 0, 46, 52, 50).Zone(Paving, 58, 46, 88, 50).Zone(Paving, 0, 62, 52, 64).Zone(Paving, 58, 62, 88, 64)
            .Put("panneau", 48, 48, 0, "pont_autoroute").Below("gbaka", 12, 58.8f, 90).Below("taxi", 30, 53.2f, -90).Below("car", 40, 58.8f, 90, "utbe").Below("voiture", 66, 53.2f, -90).Below("gbaka", 80, 53.2f, -90).Below("woro_bleu", 72, 58.8f, 90)
            .Put("concession", 9, 70, 0).Entry("prison_porte", "Maison d'arrêt", PlaceUse.VisitPrison, 24, 68.5f, 0).Put("batiment_prison", 24, 86, 0).Put("concession", 40, 70, 0).Put("mairie_yopougon", 74, 69, 0).Lamps(6, 47, 18, 0, 3).Put("kiosque", 62, 47.5f, 180, "cafe").Put("passant", 50.8f, 56, 0)
            // Côté maquis.
            .Maquis(12, 28, 0, "maquis_tchin").Maquis(31, 28, 0, "bar_duchesse")
            .Put("garbadrome", 43.5f, 25, 0, "garba_50").Put("gril", 21.5f, 25, 0).Put("gril", 38.5f, 23, 0)
            .Terrace(8, 22, 3, 4f).Terrace(27, 22, 3, 4f).Put("tablee", 43, 21, 0)
            .Put("immeuble_rue", 8, 40, 0).Put("concession", 23, 39.5f, 0).Police("Yopougon", 36, 38, 0)
            .Put("affiche", 48.5f, 21.5f, 0, "pub_mandarine")
            // La friperie, derrière son portique.
            .Put("portique_troutrounou", 46.8f, 35, 0).Put("etal_friperie", 46.8f, 42, 0).Put("tas_friperie", 45.4f, 38.6f, 0).Put("balles_friperie", 49.2f, 38.8f, 0)
            // Le centre commercial.
            .Put("galaxie_yop", 74, 35, 0).Put("palmier_a", 61.5f, 20, 20).Put("palmier_b", 86, 20, 200)
            .Put("voiture", 66, 21, 0).Put("woro_bleu", 69.5f, 21, 0).Put("voiture", 80, 21, 180)
            // Trottoir d'en face.
            .Put("kiosque", 8, 6, 180, "mandarine").Put("kiosque", 14, 6, 180, "coiffure").Put("etals_vivres", 23, 6, 180)
            .Put("boutique_pharmacie", 35, 5, 180).Put("garbadrome", 45, 6, 180, "garba_choco").Put("immeuble_balcons", 56, 3, 180)
            .Put("kiosque", 67, 6, 180, "vague").Put("kiosque", 73, 6, 180, "cafe").Put("boutique_superette", 82, 5, 180)
            .Put("palmier_a", 19, 9.5f, 40).Put("palmier_b", 49.5f, 8.5f, 130)
            .Put("gbaka", 16, 16.6f, 90).Put("taxi", 49, 12.4f, -90).Put("woro_bleu", 28, 12.4f, -90).Put("gbaka", 63, 16.6f, 90).Put("taxi", 56.5f, 30, 180)
            .Put("passage_pieton", 41, 14.5f, 0).Lamps(3, 20.2f, 21, 0, 3).Poles(5, 9.4f, 24, 4)
            .Put("vendeuse", 23, 8.5f, 0).Put("passant", 40, 20.6f, 150).Put("danseuse", 29, 26, 160).Put("danseur", 31.3f, 25.5f, 200)
            .Seated(12, 22).Seated(31, 22).Put("vendeur", 43.5f, 23, 0).Put("passante", 62, 24, 120)
            .Place("Rue Duchesse", 30, 19).Place("Galaxie Yop", 74, 25, PlaceUse.EnterShop).Place("Friperie Troutrounou", 46.8f, 33.6f, PlaceUse.EnterShop).Place("Garba 50 Degrés", 41, 22).Place("Pont de l'autoroute", 55, 56).Work("Mairie", "mairie", 78, 63)
            // La station-service.
            .Put("station_borne_jaune", 49, 68, 270, "coquillage").Build();

        /// <summary>Le grand rond-point : gare des gbakas d'un côté, marché de l'autre, la mairie en face.</summary>
        static StreetMap Abobo() => new Plan("abobo", 80, 72, 27, 25, Laterite)
            .Zone(Tarmac, 0, 30, 80, 42).Road(36, 0, 44, 72).Zone(Tarmac, 28, 24, 52, 48)
            .Zone(Tarmac, 4, 8, 30, 26).Zone(Paving, 28, 22, 36, 24).Zone(Paving, 44, 48, 52, 50).Zone(Paving, 4, 42, 28, 43).Zone(Paving, 4, 43, 34, 50)
            .Put("rond_point", 40, 36, 0, "abobo_joie")
            // Le tunnel passe sous le rond-point ; une rampe en sort de chaque côté.
            .Trench(4, 34, 27, 38).Trench(53, 34, 76, 38)
            .Viaduct(DeckKind.Trench, 3.9f, null, 4, 36, 0, 26, 36, -4.9f).Viaduct(DeckKind.Trench, 3.9f, null, 76, 36, 0, 54, 36, -4.9f).Put("panneau", 31, 28.5f, 0, "tunnel")
            // Gare des gbakas.
            .Put("quai_gare", 13, 24.5f, 180, "gare_gbakas").Put("quai_gare", 13, 12, 0)
            .Put("gbaka", 8, 18, 0).Put("gbaka", 12, 18, 0).Put("gbaka", 16, 18, 180).Put("gbaka", 20, 18, 0).Put("gbaka", 25.5f, 13, 90).Put("gbaka", 25.5f, 17, 90)
            .Put("gbaka", 22, 32, -90).Put("gbaka", 58, 40, 90).Put("taxi", 42, 57, 180).Put("woro", 38, 14, 0)
            .Put("kiosque", 32.5f, 12, 90, "mandarine").Put("kiosque", 32.5f, 17, 90, "cafe")
            // Mairie.
            .Put("mairie_abobo", 17, 56, 0).Put("arbre", 8, 47, 0).Put("arbre", 26, 47, 90).Put("banc", 13, 47, 0).Put("banc", 21, 47, 0)
            .Put("immeuble_balcons", 14, 68, 0).Put("immeuble_balcons", 29, 67, 0)
            // Marché.
            .Market(58, 47, 2, 4, "etals_vivres", "etals_pagnes").Put("panneau", 53.5f, 66, 0, "marche_abobo")
            .Put("parasol", 54, 44, 0).Put("parasol", 76.5f, 49, 40).Put("parasol", 76.5f, 55, 0)
            // Quartier.
            .Put("cour", 56, 25, 0).Put("cour", 69, 25, 0).Put("boutique_quincaillerie", 58, 11, 180).Police("Abobo", 72, 10, 180)
            .Maquis(51, 17.5f, 90, "maquis_rondpoint").Put("tablee", 46.5f, 21, 0).Put("tablee", 46.5f, 12, 0).Put("garbadrome", 64, 18, 0, "garba_deluxe")
            .Put("affiche", 48.5f, 51.5f, 0, "pub_vague").Poles(3.7f, 28.6f, 24, 2).Poles(52.3f, 29.4f, 24, 2).Lamps(8, 42.5f, 60, 0, 2)
            .Put("palmier_a", 75, 29, 10).Put("palmier_b", 56, 29, 90)
            .Put("passage_pieton", 40, 21, 90).Put("passage_pieton", 40, 52, 90)
            .Put("vendeuse", 58, 48.8f, 0).Put("vendeuse", 68, 54, 180).Put("passant", 31, 23, 200).Put("passante", 46.5f, 49, 120)
            .Put("vendeur", 23, 21.5f, 90).Seated(46.5f, 21).Put("assis", 13, 47, 0)
            .Place("Gare des Gbakas", 14, 21.5f).Place("Marché de la Mairie", 63, 51).Work("Mairie", "mairie", 17, 49).Place("Tunnel", 28.5f, 31)
            // La station-service.
            .Put("station_bleue", 49, 58, 90, "totalement_vide").Build();

        /// <summary>Le grand marché et ses allées serrées, la gare routière et la grande mosquée.</summary>
        static StreetMap Adjame() => new Plan("adjame", 88, 66, 49, 24, Laterite)
            .Road(51, 0, 58, 66).Zone(Tarmac, 58, 8, 88, 36).Zone(Paving, 47, 0, 51, 66).Zone(Tiles, 60, 40, 88, 48).Zone(Paving, 0, 42, 47, 47)
            // Sous le viaduc, la rue qui mène aux quartiers.
            .Zone(Tarmac, 0, 36, 51, 42)
            .Put("halle", 23, 54, 0, "forum").Put("portique_yougou", 23, 47.2f, 0)
            .Put("mairie_adjame", 24, -4.5f, 180)
            // Quatre rangées d'étals, trois mètres entre chaque.
            .Market(7, 9, 4, 6, "etals_vivres", "etals_pagnes", "etals_telephones")
            .Put("panneau", 48.6f, 31.5f, 90, "marche_adjame")
            // Le viaduc enjambe la rue entre le marché et la mosquée.
            .Viaduct(DeckKind.Road, 6, "pont_marche", -150, 39, 0, -70, 39, 7, 0, 39, 7, 88, 39, 7, 150, 39, 7, 230, 39, 0).Put("parasol", 5, 44, 0).Put("parasol", 12, 44.5f, 30).Put("parasol", 33, 44, 60).Put("parasol", 40, 44.5f, 0)
            .Put("immeuble_balcons", 5, 58, 0).Police("Adjamé", 41, 58, 0)
            // Gare routière.
            .Put("quai_gare", 72, 33, 0, "gare_adjame").Put("quai_gare", 72, 11, 180, "utbe")
            .Put("car", 64, 22, 0, "utbe").Put("car", 69, 22, 0, "utbe").Put("car", 74, 22, 180, "utbe").Put("car", 79, 22, 0, "utbe")
            .Put("gbaka", 84, 18, 0).Put("gbaka", 84, 24, 0).Put("gbaka", 84, 30, 180)
            .Put("kiosque", 62, 5.5f, 180, "mandarine").Put("garbadrome", 70, 5, 180, "garba_choco").Put("kiosque", 78, 5.5f, 180, "vague")
            // Mosquée.
            .Put("mosquee", 74, 57, 0).Put("palmier_a", 62, 46, 0).Put("palmier_a", 86, 46, 90).Put("banc", 66, 45, 0).Put("banc", 82, 45, 0)
            .Put("gbaka", 52.5f, 12, 180).Put("taxi", 56.5f, 45, 0).Put("gbaka", 52.5f, 34, 180).Put("woro", 56.5f, 58, 0)
            .Put("affiche", 61, 50, 0, "pub_choko").Poles(49.5f, 4, 0, 3, 24)
            .Put("passage_pieton", 54.5f, 25, 90).Put("passage_pieton", 54.5f, 43, 90)
            .Put("tablee", 65.5f, 5, 0).Put("tablee", 74.5f, 5, 0)
            .Put("vendeuse", 7, 11, 0).Put("vendeur", 19, 16, 180).Put("vendeuse", 30, 21, 0).Put("vendeuse", 40, 31, 180).Put("passant", 13, 23, 90)
            .Put("passante", 25, 43.2f, 200).Put("passant", 66, 28.5f, 170).Put("passante", 76.5f, 14.5f, 20)
            .Place("Foroum des Marchés", 23, 45.6f, PlaceUse.EnterShop).Work("Mairie", "mairie", 24, 3).Place("Gare routière", 72, 30).Place("Grande mosquée", 74, 49).Place("Sous le viaduc", 66, 39)
            // La station-service.
            .Put("station_borne_jaune", 61, 58, 90, "coquillage").Build();

        /// <summary>Le village au bord de la lagune, son débarcadère, les pirogues et le pont au loin.</summary>
        static StreetMap Attecoube() => new Plan("attecoube", 74, 62, 37, 30, Laterite)
            .Zone(Water, 0, 44, 74, 62).Zone(Paving, 0, 40, 74, 44).Zone(Wood, 34, 44, 38, 56).Zone(Wood, 54, 44, 57, 53)
            .Road(0, 6, 74, 12).Zone(Paving, 33, 12, 39, 40)
            // La rue qui descend vers les quartiers.
            .Zone(Tarmac, 66.5f, 0, 73, 6)
            .Put("gare_lagunaire", 31, 48.8f, 90, "sotraki").Put("bateau_bus", 45.5f, 52, 0, "sotraki").Put("panneau", 43, 41.5f, 0, "gare_lagunaire")
            .Put("pirogue", 60.8f, 47, 8).Put("pirogue", 61.5f, 50, -6).Put("pirogue", 50, 46.5f, 170).Put("pirogue", 12, 47, 4).Put("pirogue", 18, 51, -12).Put("pirogue", 5, 53, 20)
            // Le quatrième pont, et la bretelle qui descend derrière les maisons.
            .Viaduct(DeckKind.Road, 14, "pont_4", -160, 88, 9, -40, 88, 9, 80, 88, 9, 220, 88, 9)
            .Viaduct(DeckKind.Road, 6, null, 30, 82, 9, 64, 78, 9, 88, 58, 8, 95, 20, 5, 96, -20, 1, 96, -40, 0)
            // Le village.
            .Put("chapelle", 23, 31, 0).Put("cour", 8, 34, 0).Put("cour", 7, 22, 0).Put("concession", 18, 19.5f, 0).Put("concession", 10, 0.5f, 180)
            .Put("cour", 50, 20, 0).Put("cour", 66, 19, 0).Put("cour", 67, 31, 90).Police("Attécoubé", 26, 1.5f, 180).Put("mairie_attecoube", 43.5f, 0.5f, 180).Put("concession", 60, 0.5f, 180)
            .Maquis(52, 35, 180, "maquis_lagune").Put("tablee", 45, 38, 0).Put("tablee", 60, 36.5f, 0).Put("gril", 45, 34, -90)
            .Put("etals_vivres", 11, 41.5f, 0).Put("etals_vivres", 23, 41.5f, 0).Put("garbadrome", 42.3f, 15.5f, 0, "garba_50").Put("kiosque", 31, 15, 0, "mandarine").Put("kiosque", 57.5f, 15.5f, 0, "coiffure")
            // La forêt gagne sur les cours.
            .Put("arbre", 15, 27, 0).Put("arbre", 31, 24, 80).Put("fromager", 58, 27, 0).Put("arbre", 43, 27, 200).Put("arbre", 2, 28, 0).Put("arbre", 72, 25, 50)
            .Put("palmier_a", 3, 41, 0).Put("palmier_b", 29.5f, 38, 70).Put("palmier_a", 66, 40, 140).Put("palmier_b", 71, 42, 220)
            .Put("woro", 20, 7.4f, -90).Put("gbaka", 52, 10.6f, 90).Put("passage_pieton", 36, 9, 0).Poles(3, 13, 24, 3).Lamps(40, 42.6f, 16, 0, 2)
            .Put("vendeuse", 11, 39.5f, 180).Put("passante", 35, 36, 0).Put("passant", 36, 54, 180).Put("passant", 55.5f, 51, 160).Seated(45, 38).Put("vendeuse", 23, 39.6f, 160)
            .Place("Gare lagunaire", 36, 46).Place("Village", 25, 23).Work("Mairie", "mairie", 43.5f, 8).Place("Maquis Vue sur Lagune", 52, 39.5f)
            // La station-service.
            .Put("station_borne", 8, 15, 0, "petroleo").Build();

        /// <summary>Le boulevard planté, le grand hôtel et son bassin, l'allocodrome, les villas derrière leurs murs.</summary>
        static StreetMap Cocody() => new Plan("cocody", 200, 66, 32, 24, Grass)
            .Road(0, 6, 200, 12).Road(0, 14, 200, 20).Zone(Grass, 0, 12, 200, 14).Zone(Paving, 0, 20, 200, 23).Zone(Paving, 0, 4, 200, 6)
            .Road(52, 20, 58, 66).Zone(Tarmac, 52, 12, 58, 14)
            // La rue qui part vers les quartiers.
            .Zone(Tarmac, 117, 0, 123, 6).Zone(Paving, 50, 23, 52, 66).Zone(Paving, 58, 23, 60, 66)
            // Les galeries de la Riviera et la mairie.
            .Zone(Tarmac, 154, 23, 196, 34).Zone(Tiles, 152, 34, 198, 37).Put("babi_mall", 175, 45, 0).Put("voiture", 160, 31, 0).Put("voiture", 164, 31, 0).Put("woro", 168, 31, 0).Put("voiture", 183, 31, 0).Put("voiture", 187, 31, 180)
            .Zone(Tiles, 148, 1, 200, 4).Put("cap_perdu", 160, -5, 180).Put("mairie_cocody", 187, -4, 180).Put("palmier_a", 174.5f, 2.6f, 0).Put("palmier_b", 152.5f, 26, 0).Put("palmier_a", 198, 26, 60)
            .Put("passante", 178, 35.5f, 190).Put("passant", 166, 2.5f, 20).Put("taxi", 172, 18.6f, 90).Put("voiture", 182, 7.4f, -90).Put("passage_pieton", 176, 9, 0).Put("passage_pieton", 176, 17, 0)
            // Le grand hôtel.
            .Zone(Tiles, 6, 23, 48, 44).Zone(Pool, 15, 28, 39, 36).Zone(Water, 0, 60, 50, 66)
            .Put("hotel", 27, 52, 0, "hotel_ivoiro").Put("pont_haubans", 10, 92, 12)
            .Put("palmier_a", 9, 26, 0).Put("palmier_a", 9, 33, 60).Put("palmier_a", 9, 40, 100).Put("palmier_a", 45, 26, 20).Put("palmier_a", 45, 33, 160).Put("palmier_a", 45, 40, 80)
            .Put("parasol", 13, 30, 0).Put("parasol", 13, 34, 20).Put("parasol", 41, 30, 50).Put("parasol", 41, 34, 0)
            // L'allocodrome.
            .Zone(Tiles, 60, 23, 92, 42).Put("panneau", 63.5f, 24, 0, "allocodrome")
            .Put("etals_vivres", 68, 40, 0).Put("etals_vivres", 78, 40, 0).Put("gril", 88, 38, 0).Put("gril", 88, 34, 0).Put("gril", 88, 30, 0)
            .Terrace(66, 34, 4, 5f).Terrace(68.5f, 28, 3, 5f).Put("parasol", 73, 24.5f, 0).Put("parasol", 83, 24.8f, 40)
            // La route du troisième pont et son péage.
            .Zone(Tarmac, 106, 20, 134, 66).Zone(Paving, 103, 23, 106, 66).Zone(Paving, 134, 23, 137, 66).Put("peage", 120, 46, 0, "peage")
            .Put("voiture", 112.6f, 39, 0).Put("taxi", 117.6f, 41, 0).Put("gbaka", 122.4f, 51, 180).Put("voiture", 127.4f, 53, 180).Put("woro", 122.4f, 58, 180).Put("portique", 120, 27, 0, "pont_3")
            // L'échangeur en chantier au-dessus du boulevard.
            .Viaduct(DeckKind.Closed, 6.5f, null, 92, 13, 7, 104, 13, 7, 116, 13, 7).Viaduct(DeckKind.Closed, 6.5f, null, 136, 13, 7, 147, 13, 7)
            .Put("grue", 126, 1.8f, 0).Put("panneau", 109, 21.6f, 0, "travaux")
            .Put("maison_etage", 96.6f, 32, -90).Put("maison_n", 98, 48, -90).Put("maison_etage", 144.2f, 32, 90).Put("villa_close", 147.15f, 48, 90).Put("arbre", 97, 58, 0).Put("arbre", 143, 60, 40).Put("vendeuse", 109.5f, 36, 90).Put("passant", 104.5f, 30, 180)
            // Université et villas.
            .Put("universite", 76, 58, 0, "universite").Put("arbre", 64, 47, 0).Put("arbre", 88, 47, 80).Put("banc", 70, 48, 0).Put("banc", 82, 48, 0)
            .Put("villa_close", 13, -6.7f, 180).Put("villa_close", 32, -6.7f, 180).Put("villa_close", 64, -6.9f, 180).Police("Cocody", 82, -4, 180)
            .Fence(2, 2.6f, 5).Fence(61, 2.6f, 3).Put("affiche", 53.5f, 1.8f, 180, "pub_mandarine")
            .Put("palmier_b", 8, 13, 0).Put("palmier_a", 20, 13, 90).Put("palmier_b", 32, 13, 180).Put("palmier_a", 44, 13, 30).Put("palmier_b", 66, 13, 0).Put("palmier_a", 78, 13, 70).Put("palmier_b", 88, 13, 140)
            .Put("voiture", 14, 18.6f, 90).Put("woro", 70, 18.6f, 90).Put("taxi", 40, 7.4f, -90).Put("voiture", 80, 7.4f, -90).Put("voiture", 56.5f, 50, 180).Put("woro", 53.5f, 36, 0)
            .Put("passage_pieton", 48, 9, 0).Put("passage_pieton", 48, 17, 0).Put("passage_pieton", 55, 25, 90).Lamps(14, 21.5f, 24, 0, 2).Lamps(70, 21.5f, 14, 0, 2)
            .Put("vendeuse", 68, 38, 0).Put("vendeuse", 78, 38, 0).Put("vendeur", 86.3f, 34, 90).Seated(71, 34).Seated(76, 34).Seated(73.5f, 28).Put("passante", 24, 25, 200).Put("passant", 74, 50, 160)
            .Place("Hôtel Ivoiro", 27, 42).Place("Allokodrome", 74, 31).Work("Université", "universite", 76, 51).Place("Babi Mall", 175, 36, PlaceUse.EnterShop).Place("Cap Perdu", 160, 2.5f, PlaceUse.EnterShop).Work("Mairie", "mairie", 187, 2.5f).Put("hopital", 137.4f, -5.2f, 180).Work("Hôpital", "hopital", 137.4f, 1.4f).Place("Péage du 3e pont", 104.5f, 44)
            // La station-service.
            .Put("station_borne_jaune", 97, 23, 0, "coquillage").Build();

        /// <summary>Les affaires : deux avenues, la pyramide, la cathédrale, les tours et leurs parvis.</summary>
        static StreetMap Plateau() => new Plan("plateau", 96, 100, 39, 24, Paving)
            .Road(0, 28, 96, 36).Road(43, 0, 51, 90).Road(0, 77, 96, 84).Zone(Water, 0, 90, 96, 100).Zone(Grass, 54, 40, 92, 48).Zone(Tiles, 4, 39, 40, 44).Zone(Tiles, 4, 14, 40, 25).Zone(Tiles, 66, 40, 72, 52)
            .Put("pyramide", 21, 57, 0, "piramyde").Put("cathedrale", 70, 57, 0).Put("mairie_plateau", 66, 71, 180).Police("Plateau", 89.9f, 70, 180)
            // Le premier pont, route en haut et train en bas ; les voies sur berge enjambent son entrée.
            .Viaduct(DeckKind.Rail, 9, "pont_1", 47, 90, 0, 47, 130, 7.5f, 47, 200, 7.5f, 47, 290, 7.5f)
            .Viaduct(DeckKind.Road, 7, "pont_2", -150, 93.5f, 8, -40, 93.5f, 8, 30, 93.5f, 8, 74, 95, 8, 104, 116, 8, 112, 170, 8, 112, 290, 8)
            .Put("palmier_a", 8, 87, 0).Put("palmier_a", 24, 87, 60).Put("palmier_a", 60, 87, 120).Put("palmier_a", 84, 87, 30).Put("banc", 16, 87.5f, 180).Put("banc", 34, 87.5f, 180).Put("banc", 72, 87.5f, 180).Put("taxi", 20, 78.6f, -90).Put("voiture", 70, 82.4f, 90).Put("passante", 38, 86, 10).Lamps(12, 85, 24, 0, 2).Put("passage_pieton", 40, 80.5f, 0)
            .Put("tour_postel", 11.5f, 5, 180).Put("tour_quadrillee", 31, 6, 180).Put("tour_nervures", 64, 14, 180).Put("siege_banque", 84, 13, 180).Put("tour_miroir", 90.5f, 53, 90)
            // La cité administrative et la tour géante ferment l'avenue.
            .Put("tour_f", 47, -44, 180).Put("cite_jaune", 14, -26, 180).Put("cite_jaune", -6, -30, 180).Put("cite_brique", 76, -24, 180).Put("cite_montants", 22, -56, 180).Put("cite_montants", 98, -34, 180)
            .Put("arbre", 7, 41, 0).Put("arbre", 57, 44, 0).Put("arbre", 83, 45, 120).Put("arbre", 62, 41.5f, 40).Put("arbre", 80, 41.5f, 60)
            .Put("arbre", 8, 26, 0).Put("arbre", 24, 26, 45).Put("arbre", 56, 26, 0).Put("arbre", 74, 26, 10).Put("arbre", 91, 26, 99)
            .Put("banc", 13, 41.5f, 0).Put("banc", 29, 41.5f, 0).Put("banc", 12, 21, 0).Put("banc", 28, 22, 0).Put("banc", 55, 50, 90)
            .Put("kiosque", 54.5f, 38.5f, 0, "cafe").Put("garbadrome", 39, 40.5f, 90, "garba_deluxe").Put("kiosque", 34, 18, 0, "journaux").Put("panneau", 76, 41, 0, "cathedrale")
            .Put("tablee", 33, 42, 0).Put("tablee", 25, 42, 0)
            .Put("affiche", 54.5f, 24, 0, "pub_vague").Put("monument", 20, 19, 0)
            .Put("taxi", 14, 29.4f, -90).Put("voiture", 27, 34.6f, 90).Put("taxi", 64, 34.6f, 90).Put("voiture", 80, 29.4f, -90).Put("taxi", 44.5f, 58, 180).Put("voiture", 49.5f, 12, 0).Put("voiture", 44.5f, 66, 180)
            .Put("passage_pieton", 40.5f, 32, 0).Put("passage_pieton", 53.5f, 32, 0).Put("passage_pieton", 47, 25.5f, 90).Put("passage_pieton", 47, 38.5f, 90)
            .Lamps(5, 37.5f, 15, 0, 3).Lamps(60, 37.5f, 15, 0, 3).Lamps(5, 26.8f, 15, 0, 3)
            // Les plantations : jardinières le long des trottoirs, vasques aux entrées, haies devant la pelouse.
            .Put("jardiniere", 12.5f, 36.9f, 0).Put("jardiniere", 27.5f, 36.9f, 0).Put("jardiniere", 67.5f, 36.9f, 0).Put("jardiniere", 82.5f, 36.9f, 0)
            .Put("jardiniere", 14.5f, 27.1f, 0).Put("jardiniere", 30, 27.1f, 0).Put("jardiniere", 65, 27.1f, 0).Put("jardiniere", 82.5f, 27.1f, 0)
            .Put("vasque", 9.5f, 43.2f, 0).Put("vasque", 17.5f, 43.2f, 0).Put("vasque", 15.8f, 17, 0).Put("vasque", 24.2f, 17, 0).Put("vasque", 65.2f, 40.8f, 0).Put("vasque", 72.8f, 40.8f, 0)
            .Put("haie", 59.4f, 40.6f, 0).Put("haie", 84, 40.6f, 0).Put("haie", 88.4f, 40.6f, 0).Put("haie", 56.4f, 47.4f, 0).Put("haie", 86, 47.4f, 0).Put("haie", 90, 47.4f, 0)
            .Put("passant", 34, 38, 90).Put("passante", 56, 40.5f, 210).Put("passant", 20, 24, 170).Put("assis", 13, 41.5f, 0).Put("vendeur", 35.5f, 40.5f, 90).Put("passante", 69, 47, 180)
            .Place("La Piramyde", 21, 42).Place("Cathédrale", 67, 46).Place("Parvis des tours", 26, 21).Work("Mairie", "mairie", 66, 76.4f).Put("tribunal", -5.2f, 48, -90).Work("Tribunal", "tribunal", 1.4f, 48).Place("Les deux ponts", 38, 87)
            // La station-service.
            .Put("station_borne", 54, 58, 90, "petroleo").Build();

        /// <summary>Le damier des rues numérotées, le marché couvert, la Rue 12 et la scène au bord de l'eau.</summary>
        static StreetMap Treichville() => new Plan("treichville", 144, 76, 28, 17, Paving)
            .Zone(Water, 0, 64, 144, 76)
            .Road(18, 0, 24, 64).Road(60, 0, 66, 64).Road(0, 18, 144, 24).Road(0, 48, 144, 54)
            // Les deux ponts vers le Plateau.
            .Viaduct(DeckKind.Rail, 8, "pont_1", 21, 64, 0, 21, 104, 7.5f, 21, 180, 7.5f, 21, 270, 7.5f)
            .Viaduct(DeckKind.Road, 8, "pont_2", 63, 64, 0, 63, 104, 6.5f, 63, 180, 6.5f, 63, 270, 6.5f)
            // L'échangeur de l'Amitié : deux boulevards, deux étages de viaducs au-dessus.
            .Road(106, 0, 113, 64).Road(123, 0, 130, 64).Zone(Grass, 113, 0, 123, 18).Zone(Grass, 113, 24, 123, 48).Zone(Tarmac, 113, 54, 123, 58).Zone(Grass, 113, 58, 123, 64)
            .Viaduct(DeckKind.Road, 7, "amitie", 118, -130, 0, 118, -50, 7, 118, 10, 7, 118, 44, 7, 114, 80, 7, 104, 130, 7, 104, 270, 7)
            .Viaduct(DeckKind.Road, 6, null, 250, 34, 0, 180, 34, 8, 146, 33, 13.5f, 120, 28, 13.5f, 102, 10, 13, 97, -20, 9, 97, -90, 0)
            .Put("portique", 109.5f, 40, 0, "pont_2").Put("kiosque", 134, 28, 0, "vague").Put("garbadrome", 101.4f, 41.6f, -90, "garba_50").Put("taxi", 111, 34, 180).Put("gbaka", 125, 40, 0).Put("voiture", 128, 12, 0).Put("gbaka", 96, 19.6f, -90).Put("taxi", 138, 22.4f, 90)
            .Put("immeuble_rue", 138, 39, 90).Put("immeuble_balcons", 136, 9, 90).Put("palmier_a", 118, 61, 0).Put("passant", 118, 38, 180).Put("passante", 93, 42, 90).Put("passage_pieton", 109.5f, 26.5f, 90).Put("passage_pieton", 126.5f, 26.5f, 90)
            // Le marché, au milieu du damier.
            .Put("halle", 42, 41, 0, "marche_treich").Put("etals_pagnes", 31, 28, 0).Put("etals_vivres", 42, 28, 0).Put("etals_pagnes", 53, 28, 0)
            .Put("parasol", 28, 33, 0).Put("parasol", 34, 32.6f, 20).Put("parasol", 39, 33, 50).Put("parasol", 48, 32.6f, 0).Put("parasol", 56, 33, 30)
            // Vieux immeubles à balcons.
            .Put("immeuble_balcons", 8, 30, 0).Put("immeuble_balcons", 8, 42, 180).Put("immeuble_balcons", 9, 11, 180).Put("mairie_treichville", 40, 3.5f, 180).Put("boutique_boulangerie", 55, 4.5f, 180)
            .Police("Treichville", 78, 30, 0).Put("immeuble_balcons", 78, 8, 180).Put("king_cache", 91.5f, 6, 180)
            .Put("mosquee_carree", 80, 41, 0)
            // Rue 12.
            .Maquis(37, 13, 180, "le_12_bar").Put("tablee", 45, 15, 0).Put("tablee", 49, 13.5f, 0).Put("gril", 55, 15.5f, 0).Put("garbadrome", 69, 13, 180, "garba_choco")
            .Put("kiosque", 28, 13, 180, "coiffure").Put("panneau", 26, 9, 0, "rue_12")
            // Le palais et sa scène.
            .Zone(Tiles, 68, 54, 90, 64).Put("scene", 79, 70, 0, "palais_kulture").Put("banc", 73, 58, 180).Put("banc", 79, 58, 180).Put("banc", 85, 58, 180)
            .Put("palmier_a", 70, 62, 0).Put("palmier_a", 88.5f, 62, 90).Put("palmier_b", 5, 60, 0).Put("palmier_a", 15, 61, 60).Put("palmier_b", 30, 60, 100).Put("palmier_a", 46, 61, 0)
            .Put("pirogue", 34, 69, 6).Put("pirogue", 48, 71, -14).Put("banc", 22, 60, 180).Put("banc", 38, 60, 180)
            .Put("taxi", 19.5f, 36, 180).Put("taxi", 64.5f, 34, 0).Put("gbaka", 50, 19.6f, -90).Put("taxi", 34, 52.4f, 90).Put("woro", 74, 49.6f, -90).Put("voiture", 61.5f, 8, 180)
            .Put("passage_pieton", 26, 21, 0).Put("passage_pieton", 21, 26, 90).Put("passage_pieton", 58, 51, 0).Put("passage_pieton", 63, 46, 90)
            .Lamps(27, 25.5f, 15, 0, 3).Lamps(8, 56, 20, 0, 3).Poles(16.5f, 8, 0, 2, 24)
            .Put("vendeuse", 31, 30, 180).Put("vendeuse", 42, 30, 180).Put("vendeuse", 53, 30, 180).Put("passant", 37, 34.2f, 90).Put("passante", 25.5f, 31, 180).Seated(45, 15)
            .Put("danseuse", 36, 16.6f, 180).Put("assis", 79, 58, 180).Put("passante", 40, 57, 0)
            .Place("Marché de Treichville", 42, 33, PlaceUse.EnterShop).Place("Rue 12", 41, 17).Work("Mairie", "mairie", 48, 9.3f).Put("hopital", 94.4f, 29, 180).Work("Hôpital", "hopital", 94.4f, 35.4f).Place("Palais de la Kulture", 79, 60).Place("Échangeur de l'Amitié", 118, 36)
            // La station-service.
            .Put("station_bleue", 99, 59, 0, "totalement_vide").Build();

        /// <summary>Le grand boulevard et ses galeries marchandes, puis la rue des restos de la Zone 4.</summary>
        static StreetMap Marcory() => new Plan("marcory", 156, 62, 46, 23, Paving)
            .Road(0, 4, 156, 10).Road(0, 12, 156, 18).Zone(Grass, 0, 10, 156, 12).Road(50, 18, 56, 62).Zone(Tarmac, 50, 10, 56, 12)
            // La rue qui part vers les quartiers.
            .Zone(Tarmac, 117, 0, 123.5f, 4)
            // Cap Sous et son parking.
            .Zone(Tarmac, 6, 22, 44, 34).Zone(Tiles, 4, 34, 48, 38)
            .Put("cap_sous", 26, 46.5f, 0).Put("affiche", 4, 20.5f, 0, "pub_choko")
            .Put("voiture", 10, 30.5f, 0).Put("voiture", 14, 30.5f, 0).Put("woro", 22, 30.5f, 0).Put("voiture", 26, 30.5f, 0).Put("voiture", 34, 30.5f, 180).Put("voiture", 38, 30.5f, 0)
            .Put("voiture", 12, 24.5f, 180).Put("voiture", 20, 24.5f, 180).Put("voiture", 36, 24.5f, 180)
            .Put("palmier_a", 6, 36, 0).Put("palmier_a", 46, 36, 90).Put("palmier_b", 12, 20.2f, 0).Put("palmier_b", 45, 20.2f, 60)
            // Zone 4.
            .Zone(Tiles, 56, 24, 62, 58)
            .Put("immeuble_e", 67, 29, 90, "resto_cedre").Put("immeuble_c", 67, 40, 90, "bao_bar").Put("immeuble_e", 67, 52, 90, "boulangerie")
            .Terrace(58.5f, 27, 1, 4f).Put("tablee", 58.5f, 31, 0).Put("tablee", 58.5f, 38, 0).Put("tablee", 58.5f, 42, 0).Put("tablee", 58.5f, 50, 0).Put("tablee", 58.5f, 54, 0)
            .Put("parasol", 61.5f, 34.5f, 0).Put("parasol", 61.5f, 46, 40)
            .Put("station", 82, 27, 0, "petroleo").Put("la_plasse", 89, 46, 0).Put("taxi", 98, 36, 90)
            // L'échangeur à trois niveaux : le boulevard au sol, les bretelles du pont, et la grande boucle tout en haut.
            .Zone(Grass, 104, 20, 156, 56).Zone(Water, 104, 56, 156, 62).Zone(Paving, 104, 28, 156, 32).Zone(Paving, 126, 32, 130, 56)
            .Viaduct(DeckKind.Road, 13, "pont_3", 128, 52, 7.5f, 128, 90, 7.5f, 128, 180, 7.5f, 128, 290, 7.5f)
            .Viaduct(DeckKind.Road, 6, null, 124, 52, 7.5f, 121, 38, 6.5f, 113, 26, 3.5f, 100, 20.5f, 0)
            .Viaduct(DeckKind.Road, 6, null, 132, 52, 7.5f, 136, 38, 7, 150, 26, 5, 180, 22, 1.5f, 200, 22, 0)
            .Viaduct(DeckKind.Road, 6, null, 128, 52, 7.5f, 127, 24, 7.5f, 129, 0, 7.5f, 140, -20, 6.5f, 170, -28, 3, 210, -28, 0)
            .Viaduct(DeckKind.Road, 6, "echangeur", 20, -30, 0, 70, -30, 6, 104, -26, 12, 136, -8, 14, 149, 14, 14, 146, 38, 13, 134, 62, 9.5f, 131, 90, 7.6f)
            .Put("portique", 90, 15, 90, "pont_3").Put("garbadrome", 150.5f, 37, 0, "garba_deluxe").Put("kiosque", 121.5f, 34, 0, "mandarine").Put("tablee", 141, 34.5f, 0).Put("banc", 110, 33, 0).Put("palmier_a", 108, 44, 0).Put("palmier_a", 114, 50, 80).Put("arbre", 152, 48, 0).Put("palmier_b", 142, 52, 30)
            .Put("gbaka", 118, 5.4f, -90).Put("taxi", 134, 16.6f, 90).Put("voiture", 148, 5.4f, -90).Put("passant", 122, 30, 90).Put("vendeur", 144, 33.8f, 0).Put("passante", 126.8f, 41, 180).Seated(141, 34.5f)
            // En face, Marcory populaire.
            .Put("immeuble_rue", 6.5f, -5, 180).Put("mairie_marcory", 26, -3, 180).Put("immeuble_rue", 45.5f, -5, 180).Put("immeuble_balcons", 66, -3, 180).Put("primo_center", 106, -3.5f, 180).Police("Marcory", 84, -3, 180)
            .Put("kiosque", 75, 1.4f, 180, "mandarine").Put("kiosque", 58, 1.4f, 180, "vague")
            .Put("palmier_a", 10, 11, 0).Put("palmier_a", 24, 11, 50).Put("palmier_a", 38, 11, 90).Put("palmier_a", 66, 11, 10).Put("palmier_a", 80, 11, 160)
            .Put("voiture", 18, 16.6f, 90).Put("taxi", 74, 16.6f, 90).Put("gbaka", 32, 5.4f, -90).Put("voiture", 86, 5.4f, -90).Put("voiture", 54.5f, 34, 0).Put("taxi", 51.5f, 50, 180)
            .Put("passage_pieton", 47, 15, 0).Put("passage_pieton", 47, 7, 0).Put("passage_pieton", 53, 21.5f, 90).Lamps(8, 19.2f, 18, 0, 3).Lamps(62, 19.2f, 18, 0, 2)
            .Put("passante", 24, 36, 190).Put("passant", 31, 35.5f, 150).Seated(58.5f, 31).Seated(58.5f, 42).Put("vendeur", 78, 33, 200).Put("danseuse", 61, 40, 60).Put("passante", 48, 28, 200)
            .Place("Cap Sous", 25, 36, PlaceUse.EnterShop).Place("La Plasse", 82, 37, PlaceUse.EnterShop).Place("Primo Center", 106, 2.8f, PlaceUse.EnterShop).Work("Mairie", "mairie", 26, 2.8f).Place("Zone 4", 60, 36).Place("Station Pétroléo", 80, 33).Place("L'échangeur", 109, 31.5f).Build();

        /// <summary>Le Grand Carrefour : place, marché neuf aux bandeaux orange, Djassa et ateliers d'artisans.</summary>
        static StreetMap Koumassi() => new Plan("koumassi", 92, 72, 33, 29, Laterite)
            .Road(0, 32, 92, 41).Road(37, 0, 46, 72).Zone(Paving, 0, 30, 37, 32).Zone(Paving, 46, 41, 92, 44).Zone(Paving, 46, 30, 92, 32)
            // Le viaduc du Grand Carrefour, posé sur le terre-plein.
            .Zone(Paving, 0, 36, 33, 37).Zone(Paving, 86, 36, 92, 37)
            // La chaussée s'écarte pour passer la pile du viaduc, vers Allomaman et Divo.
            .Zone(Tarmac, 72, 30, 92, 32).Zone(Tarmac, 46, 41, 92, 43)
            .Viaduct(DeckKind.Road, 8.6f, "grand_carrefour", -150, 36.5f, 0, -70, 36.5f, 7, 46, 36.5f, 7, 162, 36.5f, 7, 242, 36.5f, 0)
            // La place.
            .Zone(Tiles, 6, 43, 34, 66).Zone(Grass, 9, 46, 16, 63).Zone(Grass, 24, 46, 31, 63).Put("monument", 20, 55, 0, "place_espoir")
            .Put("banc", 20, 47, 0).Put("banc", 17.5f, 62, 180).Put("banc", 22.5f, 62, 180).Put("arbre", 12, 50, 0).Put("arbre", 12, 59, 70).Put("arbre", 28, 50, 120).Put("arbre", 28, 59, 30)
            // Le grand marché.
            .Put("cite_deja", 53, 65.5f, 90).Put("halle", 69, 55, 0, "marche_koumassi").Put("etals_vivres", 54, 46.5f, 0).Put("etals_vivres", 84, 46.5f, 0).Put("parasol", 62, 46, 0).Put("parasol", 75, 46, 30).Put("parasol", 51, 53, 0).Put("parasol", 51, 57, 40)
            // Le Djassa.
            .Put("panneau", 53, 28.5f, 0, "djassa").Market(53, 9, 3, 3, "etals_telephones").Put("kiosque", 83, 25, 0, "mandarine").Put("kiosque", 88, 25, 0, "vague").Put("garbadrome", 86, 12, 90, "garba_50").Put("tablee", 82, 10, 0).Put("tablee", 82, 14, 0)
            // Les ateliers : on expose dehors.
            .Put("cour", 8, 21, 0, "menuiserie").Put("cour", 22, 21, 0, "tapisserie").Put("bigbed", 5, 14.5f, 0).Put("bigbed", 8.5f, 14.5f, 0).Put("bigbed", 12, 14.5f, 0).Put("table", 5, 11, 0)
            .Put("sofa", 19, 15, 0).Put("sofa", 22, 15, 0).Put("sofa", 25, 15, 0).Put("sofa", 20.5f, 12.5f, 0).Put("sofa", 23.5f, 12.5f, 0)
            .Police("Koumassi", 10, 4, 180).Put("mairie_koumassi", 26.5f, 3, 180).Put("arbre", 32, 20, 0).Put("arbre", 15, 11, 90)
            .Put("affiche", 33, 27, 0, "pub_mandarine").Put("gbaka", 16, 33.6f, -90).Put("gbaka", 24, 39.4f, 90).Put("taxi", 44.4f, 52, 0).Put("gbaka", 65, 43.4f, 90).Put("woro_vert", 38.6f, 14, 180).Put("taxi", 44.4f, 60, 0)
            .Put("passage_pieton", 35, 36.5f, 0).Put("passage_pieton", 48, 36.5f, 0).Put("passage_pieton", 41.5f, 29.5f, 90).Put("passage_pieton", 41.5f, 43.5f, 90)
            .Lamps(8, 42.2f, 12, 0, 3).Poles(5, 29.4f, 24, 4)
            .Put("vendeur", 63, 12, 180).Put("vendeur", 53, 17.4f, 0).Put("vendeuse", 54, 44.6f, 0).Put("vendeuse", 84, 44.6f, 0).Put("passant", 28, 15, 90).Put("assise", 20, 47, 0).Put("passante", 70, 43, 180).Put("passant", 35, 27.8f, 160)
            .Place("Place de l'Espoir", 20, 50).Place("Grand Marché de Koumassi", 69, 47.6f, PlaceUse.EnterShop).Place("Le Djassa", 58, 26).Place("Ateliers", 15, 17).Work("Mairie", "mairie", 28, 9.5f).Place("Grand Carrefour", 41, 30)
            // La station-service.
            .Put("station_verte", 65, 27, 180, "oryxygene").Build();

        /// <summary>Le front de mer : la route du phare, le sable, les maquis les pieds dans l'eau.</summary>
        static StreetMap PortBouet() => new Plan("port-bouet", 150, 58, 40, 26, Laterite)
            .Zone(Water, 0, 48, 150, 58).Zone(Sand, 0, 24, 150, 48).Road(0, 12, 150, 19).Zone(Paving, 0, 19, 150, 22).Zone(Paving, 0, 10, 150, 12).Zone(Paving, 66, 22, 80, 34)
            // Le carrefour de l'aéroport, sa bretelle et son rond-point.
            .Road(114, 0, 122, 12).Zone(Tarmac, 108, 7, 128, 24).Put("rond_point", 118, 15.5f, 0, "akwabaa")
            .Viaduct(DeckKind.Road, 7, "akwabaa", 132, -150, 0, 132, -70, 7, 132, -14, 7, 137, 4, 7, 152, 14, 7, 176, 15.5f, 6.5f, 250, 15.5f, 0)
            .Put("palmier_a", 104, 27, 0).Put("palmier_a", 128, 28, 60).Put("palmier_b", 142, 30, 20).Put("parasol", 112, 40, 0).Put("parasol", 122, 42, 30).Put("pirogue", 136, 42, 20).Put("cour", 103, 5, 180).Put("kiosque", 144, 7, 180, "vague").Put("taxi", 108.5f, 13, -90).Put("gbaka", 132, 17.4f, 90).Put("woro", 110.5f, 3.6f, 0).Put("passant", 110, 25.5f, 30).Put("banc", 118, 26.5f, 180)
            .Put("phare", 73, 30, 0).Put("panneau", 67, 23, 0, "phare")
            .Maquis(17, 33, 180, "poisson_braise").Maquis(45, 33, 180, "pieds_eau").Terrace(10, 39, 4, 4.5f).Terrace(38, 39, 4, 4.5f)
            .Put("gril", 25, 33, 0).Put("gril", 53, 33, 0).Put("parasol", 30, 41, 0).Put("parasol", 34, 43, 40).Put("parasol", 61, 42, 0).Put("parasol", 66, 44, 60).Put("parasol", 71, 42, 10)
            .Put("pirogue", 82, 43, 30).Put("pirogue", 88, 41, 40).Put("pirogue", 86, 46, 15).Put("pirogue", 4, 45, -20)
            .Put("palmier_a", 4, 28, 0).Put("palmier_b", 9, 26, 40).Put("palmier_a", 28, 27, 100).Put("palmier_b", 34, 30, 200).Put("palmier_a", 56, 27, 10).Put("palmier_b", 61, 31, 160).Put("palmier_a", 84, 28, 70).Put("palmier_b", 90, 32, 0).Put("palmier_a", 78, 38, 120).Put("palmier_b", 62, 37, 50).Put("palmier_a", 31, 36, 20)
            .Put("kiosque", 24, 7.5f, 180, "mandarine").Put("cour", 10, 5, 180).Put("mairie_port_bouet", 38, 4.5f, 180).Put("garbadrome", 51, 7, 180, "garba_50").Police("Port-Bouët", 64, 4, 180).Put("boutique_superette", 80, 6, 180).Put("kiosque", 90, 7.5f, 180, "cafe")
            .Put("affiche", 45, 23, 0, "pub_avion").Put("etals_vivres", 90, 25.5f, 0)
            .Put("taxi", 14, 13.4f, -90).Put("gbaka", 34, 17.5f, 90).Put("taxi", 60, 17.5f, 90).Put("woro", 78, 13.4f, -90).Put("passage_pieton", 42, 15.5f, 0).Lamps(12, 21, 22, 0, 4).Poles(6, 10.6f, 24, 4)
            .Seated(14.5f, 39).Seated(42.5f, 39).Seated(47, 39).Put("passante", 58, 45.5f, 20).Put("passant", 70, 46, 340).Put("vendeuse", 90, 27.6f, 180).Put("danseuse", 27, 44, 30).Put("vendeur", 25, 34.8f, 180)
            .Place("Le phare", 73, 24).Place("Plage", 50, 45).Work("Mairie", "mairie", 38, 11).Place("Les Pieds dans l'Eau", 45, 37.5f).Place("Carrefour Akwabaa", 118, 25.5f)
            // La station-service.
            .Put("station_verte", 19, 24, 0, "oryxygene").Build();

        /// <summary>L'ancienne capitale : l'allée du palais, le jardin botanique et ses bambous, le petit bourg.</summary>
        static StreetMap Bingerville() => new Plan("bingerville", 88, 70, 42, 16, Grass)
            .Road(0, 6, 88, 12).Zone(Paving, 0, 12, 88, 14).Road(66, 12, 72, 70)
            .Zone(Laterite, 39, 14, 45, 48).Zone(Laterite, 28, 42, 56, 49).Zone(Laterite, 72, 14, 88, 70).Zone(Laterite, 63, 14, 66, 70)
            .Put("palais", 42, 56, 0, "palais_gouv").Put("palmier_a", 37, 18, 0).Put("palmier_a", 47, 18, 0).Put("palmier_a", 37, 25, 0).Put("palmier_a", 47, 25, 0).Put("palmier_a", 37, 32, 0).Put("palmier_a", 47, 32, 0).Put("palmier_a", 37, 39, 0).Put("palmier_a", 47, 39, 0)
            .Put("fromager", 55, 34, 0).Put("arbre", 54, 21, 0).Put("arbre", 60, 27, 80).Put("banc", 50, 28, 0).Put("banc", 34, 45, 0).Put("banc", 50, 45, 0)
            // Le jardin botanique.
            .Put("panneau", 28, 16, 0, "jardin").Zone(Laterite, 14, 14, 18, 58).Zone(Laterite, 18, 28, 39, 31).Zone(Water, 22, 34, 32, 40)
            .Put("bambou", 12, 21, 0).Put("bambou", 12, 26, 40).Put("bambou", 12, 31, 80).Put("bambou", 12, 36, 20).Put("bambou", 12, 41, 60).Put("bambou", 12, 46, 0)
            .Put("bambou", 20, 21, 10).Put("bambou", 20, 25.5f, 70).Put("bambou", 20, 43, 30).Put("bambou", 20, 48, 90)
            .Put("arbre", 27, 23, 0).Put("arbre", 32, 20, 40).Put("arbre", 4, 24, 0).Put("arbre", 4, 40, 90).Put("fromager", 26, 53, 0).Put("arbre", 5, 55, 10).Put("arbre", 12, 58, 150).Put("banc", 27, 32.5f, 0)
            .Put("buisson", 24, 26, 0).Put("buisson", 30, 26.5f, 30).Put("buisson", 34, 24, 60).Put("buisson", 35, 36, 0).Put("buisson", 20.5f, 37, 0)
            // Le bourg.
            .Put("maison_etage", 83.4f, 22, 90).Put("boutique_boulangerie", 82, 34, 90).Put("maison_h", 82, 46, 90).Put("cour", 82, 58, 90).Put("kiosque", 75.5f, 28, 90, "mandarine").Put("garbadrome", 75.5f, 40, 90, "garba_choco").Put("tablee", 74, 52, 0)
            .Put("villa_close", 8.5f, -3.2f, 180).Put("mairie_bingerville", 28, 0, 180).Put("villa_close", 50, -3.15f, 180).Police("Bingerville", 74, -1, 180)
            .Put("woro", 20, 7.4f, -90).Put("taxi", 70.5f, 38, 0).Put("voiture", 54, 10.6f, 90).Put("passage_pieton", 42, 9, 0).Poles(8, 13, 24, 4)
            .Put("passante", 41, 28, 180).Put("passant", 16, 34, 0).Put("assis", 50, 28, 0).Put("vendeur", 73.7f, 40, 90).Put("passante", 33, 47, 120).Put("assise", 27, 32.5f, 0)
            .Place("Palais du Gouverneur", 42, 47).Place("Jardin botanique", 16, 30).Place("Le bourg", 74, 44).Work("Mairie", "mairie", 28, 9)
            // La station-service.
            .Put("station", 61, 43, 270, "petroleo").Build();

        /// <summary>
        /// L'intérieur d'un commissariat : l'accueil où l'on porte plainte, les bureaux, l'attente et les cellules de garde à vue.
        /// Sans toit, pour que la caméra y voie. Disposition plausible : aucune description fiable d'un vrai bâtiment.
        /// </summary>
        static StreetMap Station() => new Plan(StreetMap.StationId, 30, 22, 15, 6, Laterite)
            .Zone(Paving, 0, 0, 30, 3).Zone(Tiles, 3, 3, 27, 19)
            .Row("mur_interieur", 5, 19, 4, 0, 6, 0).Row("mur_interieur", 3, 5, 0, 4, 4, 90).Row("mur_interieur", 27, 5, 0, 4, 4, 90)
            .Put("mur_interieur", 5, 3, 0).Put("mur_interieur", 9, 3, 0).Put("mur_interieur", 21, 3, 0).Put("mur_interieur", 25, 3, 0)
            .Put("guichet", 11, 14, 0).Put("bureau_plaintes", 5.5f, 16.5f, 0).Put("bureau_plaintes", 16.5f, 16.5f, 0)
            .Put("banc", 4.2f, 7, -90).Put("banc", 4.2f, 10, -90).Put("assise", 4.3f, 7, -90).Put("assis", 4.3f, 10.3f, -90)
            .Put("cellule", 25, 15.5f, 90).Put("cellule", 25, 11, 90).Put("cellule", 25, 6.5f, 90).Put("passant", 25, 15.5f, 90).Put("passant", 25.2f, 11.4f, 60)
            .Place("Accueil", 11, 12.4f, PlaceUse.Complain).Place("Sortie", 15, 4, PlaceUse.LeaveStation).Place("Prise de poste", 20, 12.5f, PlaceUse.Post)
            .Task("plainte", 5.5f, 17.9f, 0, -1).Task("rapport", 16.5f, 17.9f, 0, -1).Task("main_courante", 13.6f, 15.8f, 0, -1).Task("cellules", 21.8f, 11, 1, 0).Build();

        /// <summary>Quatre murs bas et une porte au milieu. Sans toit, pour que la caméra y voie. La largeur et la profondeur sont des multiples de 4, plus 6.</summary>
        /// <param name="walls">Le modèle de mur, « mur_… » ; celui du lieu par défaut.</param>
        internal static Plan Room(string id, int width, int depth, Ground floor = Tiles, string walls = null)
        {
            string wall = "mur_" + (walls ?? id);
            int columns = (width - 6) / 4, rows = (depth - 6) / 4, door = columns / 2;
            float exit = 5f + 4f * door;
            var plan = new Plan(id, width, depth, exit, 6f, Paving).Zone(floor, 3, 3, width - 3, depth - 3).Row(wall, 5, depth - 3, 4, 0, columns, 0)
                .Row(wall, 3, 5, 0, 4, rows, 90).Row(wall, width - 3, 5, 0, 4, rows, 90);
            for (int i = 0; i < columns; i++)
                if (i != door) plan.Put(wall, 5f + 4f * i, 3, 0);
            return plan.Place("Sortie", exit, 4, PlaceUse.LeaveWork);
        }

        /// <summary>
        /// Un hôpital : l'accueil et l'attente devant, les urgences et leurs lits à gauche, les soins au milieu, le laboratoire et la pharmacie à droite.
        /// Les services viennent de ceux du CHU de Treichville (Docs/LIEUX_TRAVAIL.md) ; la disposition est inventée.
        /// </summary>
        static StreetMap Hospital() => Room("hopital", 42, 30)
            // Accueil et attente : la porte est à x = 21.
            .Put("accueil_hopital", 21, 11, 0).Put("chaises_attente", 11, 5, 180).Put("chaises_attente", 15, 5, 180).Put("chaises_attente", 28, 5, 180).Put("assise", 11, 5.1f, 180).Put("assis", 28.6f, 5.1f, 180).Put("bac_plante", 17.6f, 4.4f, 0).Put("bac_plante", 24.6f, 4.4f, 0)
            // Urgences et chambres.
            .Put("lit_hopital", 5.2f, 12, -90).Put("lit_hopital", 5.2f, 16, -90).Put("lit_hopital", 5.2f, 20, -90).Put("lit_hopital", 5.2f, 24, -90).Put("paravent", 5, 14, 0).Put("paravent", 5, 18, 0).Put("paravent", 5, 22, 0).Put("moniteur", 4, 13.2f, 90).Put("moniteur", 4, 21.2f, 90)
            .Put("chariot_soins", 10.6f, 14, 90).Put("lit_hopital", 14.6f, 25, 0).Put("lit_hopital", 18, 25, 0).Put("paravent", 16.3f, 25.4f, 90).Put("moniteur", 19.6f, 26.2f, 0)
            // Consultation, radio, laboratoire, pharmacie.
            .Put("mur_hopital", 23, 25, 90).Put("mur_hopital", 23, 21, 90).Put("bureau_medecin", 27, 23.6f, 0).Put("negatoscope", 31, 26.4f, 0)
            .Put("paillasse", 37.8f, 21, 90).Put("paillasse", 37.8f, 24.6f, 90)
            .Put("armoire_pharmacie", 38.2f, 8, 90).Put("armoire_pharmacie", 38.2f, 11, 90).Put("comptoir_pharmacie", 34, 9.5f, 90)
            .Put("brancard", 10, 8.6f, 0).Put("chaises_attente", 29, 17, 0).Put("bac_plante", 25, 17, 0).Put("chariot_soins", 17, 19, 0).Put("bureau_medecin", 13, 17.6f, 0).Put("rayon_livres", 25.6f, 26.2f, 0).Put("bac_plante", 38, 15.4f, 0).Put("casier_secours", 4, 8, 90)
            .Place("Prise de poste", 21, 14, PlaceUse.Post)
            .Task("accueil_malade", 19.8f, 12.6f, 0, -1).Task("tension", 7.6f, 12, -1, 0).Task("pansement", 7.6f, 20, -1, 0).Task("perfusion", 14.6f, 22.9f, 0, 1).Task("transmission", 22.4f, 12.6f, 0, -1)
            .Task("consultation", 27, 25, 0, -1).Task("radio", 31, 24.9f, 0, 1).Task("labo", 36, 21, 1, 0).Task("ordonnance", 35.4f, 9.5f, -1, 0).Task("reserve", 36.7f, 12, 1, 0)
            .Task("installer", 7.6f, 24, -1, 0).Task("materiel", 5.4f, 8, -1, 0).Build();

        /// <summary>Une mairie : la file des guichets d'état civil, les registres, et la salle des mariages au fond.</summary>
        static StreetMap TownHall() => Room("mairie", 34, 26)
            .Put("guichet_mairie", 9, 11, 0).Put("guichet_mairie", 14, 11, 0).Put("borne", 23.6f, 5.4f, 180)
            .Put("chaises_attente", 7, 5, 180).Put("chaises_attente", 11, 5, 180).Put("assise", 7, 5.1f, 180).Put("passant", 9, 8.6f, 0).Put("passante", 14.3f, 8.4f, 0).Put("bac_plante", 28.4f, 4.6f, 0).Put("bac_plante", 19, 22, 0).Put("bac_plante", 29, 22, 0).Put("chaises_attente", 29.4f, 10, 90)
            .Put("armoire_registres", 5, 21.8f, 0).Put("armoire_registres", 8, 21.8f, 0).Put("armoire_registres", 11, 21.8f, 0).Put("bureau_travail", 7, 16.6f, 0).Put("bureau_travail", 12, 16.6f, 0)
            .Put("mur_mairie", 16, 21, 90).Put("mur_mairie", 16, 17, 90)
            .Put("table_mariage", 24, 20.4f, 0).Put("drapeau_salle", 20.6f, 21.6f, 0).Put("drapeau_salle", 27.4f, 21.6f, 0)
            .Put("chaises_salle", 21.4f, 15.6f, 0).Put("chaises_salle", 26.6f, 15.6f, 0).Put("chaises_salle", 21.4f, 13.6f, 0).Put("chaises_salle", 26.6f, 13.6f, 0)
            .Place("Prise de poste", 11.5f, 13.6f, PlaceUse.Post).Place("La vie de la commune", 23.6f, 7.2f, PlaceUse.CivicDesk)
            .Task("extrait", 9, 12.4f, 0, -1).Task("signature", 14, 12.4f, 0, -1).Task("registre", 8, 20.4f, 0, 1).Task("guichet", 22, 6, 1, 0).Task("salle_mariage", 24, 18.8f, 0, 1).Build();

        /// <summary>Un tribunal : la salle d'audience au milieu, les bureaux des avocats à gauche, le greffe à droite.</summary>
        static StreetMap Court() => Room("tribunal", 38, 30, Ground.Wood)
            .Put("estrade_juge", 19, 23.6f, 0).Put("drapeau_salle", 12.6f, 26, 0).Put("drapeau_salle", 25.4f, 26, 0).Put("barre_tribunal", 19, 20, 0).Put("table_avocat", 14.4f, 19.4f, 0).Put("table_avocat", 23.6f, 19.4f, 0)
            .Put("banc_public", 15.4f, 15.6f, 0).Put("banc_public", 22.6f, 15.6f, 0).Put("banc_public", 15.4f, 13.6f, 0).Put("banc_public", 22.6f, 13.6f, 0).Put("banc_public", 15.4f, 11.6f, 0).Put("banc_public", 22.6f, 11.6f, 0)
            .Put("mur_tribunal", 11, 25, 90).Put("mur_tribunal", 11, 21, 90).Put("mur_tribunal", 27, 25, 90).Put("mur_tribunal", 27, 21, 90)
            .Put("bureau_travail", 6.6f, 23, 0).Put("bureau_travail", 6.6f, 17, 0).Put("armoire_registres", 34, 14, 90).Put("armoire_registres", 34, 17, 90).Put("armoire_registres", 34, 20, 90).Put("bureau_travail", 30.4f, 23.6f, 0)
            .Put("chaises_attente", 7, 5, 180).Put("assis", 7, 5.1f, 180).Put("chaises_attente", 11, 5, 180).Put("portique_securite", 26, 6.4f, 0).Put("bac_plante", 31.6f, 4.6f, 0).Put("chaises_attente", 33.8f, 9, 90).Put("bac_plante", 4.6f, 9, 0)
            .Place("Prise de poste", 19, 8.4f, PlaceUse.Post)
            .Task("plaider", 19, 18.4f, 0, 1).Task("client", 6.6f, 18.5f, 0, -1).Task("audience", 19, 25.4f, 0, -1).Task("jugement", 30.4f, 25.1f, 0, -1).Task("dossier", 6.6f, 24.5f, 0, -1)
            .Task("archives", 32.6f, 17, 1, 0).Task("acte", 32.6f, 14, 1, 0).Task("ronde", 9.4f, 12, -1, 0).Task("entree", 23.6f, 6.4f, 1, 0).Task("sieges", 26, 13.6f, -1, 0).Build();

        /// <summary>L'université : l'amphithéâtre, la bibliothèque et une salle d'ordinateurs.</summary>
        static StreetMap University() => Room("universite", 38, 26)
            .Put("tableau_noir", 12, 21.8f, 0).Put("pupitre_prof", 12, 19, 0).Put("tables_etudiants", 8, 14.4f, 0).Put("tables_etudiants", 13, 14.4f, 0).Put("tables_etudiants", 8, 11.4f, 0).Put("tables_etudiants", 13, 11.4f, 0).Put("tables_etudiants", 8, 8.4f, 0).Put("tables_etudiants", 13, 8.4f, 0)
            .Put("mur_universite", 21, 21, 90).Put("mur_universite", 21, 17, 90)
            .Put("rayon_livres", 25, 21.8f, 0).Put("rayon_livres", 28, 21.8f, 0).Put("rayon_livres", 31, 21.8f, 0).Put("bureau_travail", 27, 16.4f, 0)
            .Put("poste_ordinateur", 33.8f, 8, 90).Put("poste_ordinateur", 33.8f, 11, 90).Put("poste_ordinateur", 33.8f, 14, 90).Put("bac_plante", 25, 4.6f, 0).Put("chaises_attente", 29, 5, 180).Put("passant", 26.6f, 8, 150)
            .Place("Prise de poste", 21, 9, PlaceUse.Post)
            .Task("cours", 12, 20.2f, 0, -1).Task("tableau", 15, 20.4f, 0, 1).Task("copies", 27, 17.9f, 0, -1).Task("bibliotheque", 28, 20.4f, 0, 1).Task("programme", 32.4f, 11, 1, 0).Build();

        /// <summary>
        /// L'intérieur de Galaxie Yop : une galerie, le supermarché Tombola au fond, Kiabien et Hugo Stagiaire. Les autres boutiques ont leur rideau baissé.
        /// Sans toit ni bandeau au-dessus de l'entrée, pour que la caméra y voie.
        /// </summary>
        static StreetMap GalaxieYop() => new Plan("galaxie_yop", 52, MallInteriors.Depth + MallInteriors.Step, 22, 6.5f + MallInteriors.UpstairsShift, Paving) { LevelDepth = MallInteriors.Step }
            .Zone(Tiles, 2, 2, 50, 34)
            .Row("mur_magasin", 4, 2, 4, 0, 4, 180).Row("mur_magasin", 28, 2, 4, 0, 6, 180).Put("porte_galerie", 22, 2, 0)
            .Row("mur_magasin", 2, 4, 0, 4, 8, -90).Row("mur_magasin", 50, 4, 0, 4, 8, 90).Row("mur_magasin", 4, 34, 4, 0, 12, 0)
            .Store("boutique_kiabien", "Kiabien", 6, 16.5f, 0).Store("boutique_hugo", "Hugo Stagiaire", 38, 16.5f, 0).Put("mur_magasin", 42, 16.9f, 0)
            .Put("banc", 30, 10, 0).Put("bac_plante", 27, 10, 0).Put("bac_plante", 33, 10, 0).Put("banc", 40, 10, 0).Put("bac_plante", 43, 10, 0)
            .Put("assise", 30.4f, 10, 0).Put("passant", 34.5f, 7, 60)
            // Le supermarché.
            .Put("totem_tombola", 10.2f, 16, 0).Put("totem_tombola", 33.8f, 16, 0).Put("caddies", 28, 17.5f, 0)
            .Till("caisse", 13, 19.5f).Till("caisse", 18, 19.5f).Put("caisse_fermee", 31, 19.5f, 0)
            .Shelf("rayon_epicerie", "epicerie", 8, 24).Shelf("rayon_epicerie", "epicerie", 17, 24).Shelf("rayon_hygiene", "hygiene", 27, 24).Shelf("rayon_menage", "menage", 36, 24).Shelf("rayon_hygiene", "hygiene", 45, 24)
            .Shelf("etal_frais", "frais", 8, 28.3f).Shelf("etal_frais", "frais", 17, 28.3f).Shelf("rayon_boissons", "boissons", 27, 28.3f).Shelf("rayon_boissons", "boissons", 36, 28.3f).Shelf("rayon_epicerie", "epicerie", 45, 28.3f)
            .Shelf("frigo_mural", "frais", 8, 33.1f).Shelf("frigo_mural", "frais", 15, 33.1f).Shelf("frigo_mural", "boissons", 29, 33.1f).Shelf("frigo_mural", "boissons", 36, 33.1f).Shelf("frigo_mural", "frais", 45, 33.1f)
            .Put("enseigne_tombola", 22, 33.6f, 0).Put("passante", 23.6f, 28.6f, 100).Put("passant", 32, 26.3f, 0)
            .Place("Sortie", 22, 3.6f, PlaceUse.LeaveShop)
            // Les comptoirs de la galerie, puis l'étage.
            .Counter("burger", 3, 6.2f, -90).Counter("kebab", 3, 12.6f, -90).Counter("cinema", 49, 6.2f, 90).Counter("pizza", 49, 12.6f, 90).Counter("soins", 45.6f, 16.9f, 0)
            .Shift(MallInteriors.UpstairsShift).Upstairs(MallInteriors.GalaxieYop).Build();

        /// <summary>La mode de tous les jours : portants au milieu, murs pleins, cabines au fond.</summary>
        internal static StreetMap Kiabien(string id = "kiabien") => new Plan(id, 28, 20, 14, 5.5f, Paving)
            .Zone(Tiles, 2, 2, 26, 18)
            .Row("mur_magasin", 4, 2, 4, 0, 2, 180).Row("mur_magasin", 20, 2, 4, 0, 2, 180).Put("porte_galerie", 14, 2, 0)
            .Row("mur_magasin", 2, 4, 0, 4, 4, -90).Row("mur_magasin", 26, 4, 0, 4, 4, 90).Row("mur_magasin", 4, 18, 4, 0, 6, 0)
            .Shelf("mur_hauts", "k_hauts", 5, 17.4f).Shelf("mur_hauts", "k_hauts", 9.2f, 17.4f).Shelf("mur_bas", "k_bas", 13.4f, 17.4f).Shelf("mur_bas", "k_bas", 17.6f, 17.4f).Put("cabines", 23, 17.1f, 0)
            .Shelf("mur_chaussures", "k_chaussures", 2.6f, 7, -90).Shelf("mur_chaussures", "k_chaussures", 2.6f, 11.2f, -90).Shelf("mur_bas", "k_bas", 25.4f, 12, 90)
            .Shelf("portant_hauts", "k_hauts", 8, 12.4f).Shelf("portant_hauts", "k_hauts", 8, 8.6f).Shelf("portant_bas", "k_bas", 19.6f, 12.4f).Shelf("table_pulls", "k_hauts", 14, 12.4f)
            .Put("mannequins", 14, 8.6f, 0).Till("comptoir_kiabien", 21.5f, 6)
            .Put("passante", 11.4f, 14.6f, 0).Put("bac_plante", 3.4f, 3.4f, 0).Put("bac_plante", 24.6f, 3.4f, 0)
            .Place("Sortie", 14, 3.6f, PlaceUse.LeaveShop).Build();

        /// <summary>Le luxe : peu de pièces, du bois sombre, des fauteuils pour attendre.</summary>
        internal static StreetMap HugoStagiaire(string id = "hugo_stagiaire") => new Plan(id, 20, 16, 10, 5, Paving)
            .Zone(Wood, 2, 2, 18, 14)
            .Put("mur_magasin", 4, 2, 180).Put("mur_magasin", 16, 2, 180).Put("porte_galerie", 10, 2, 0)
            .Row("mur_magasin", 2, 4, 0, 4, 3, -90).Row("mur_magasin", 18, 4, 0, 4, 3, 90).Row("mur_magasin", 4, 14, 4, 0, 4, 0)
            .Shelf("luxe_costumes", "h_hauts", 4.6f, 13.4f).Shelf("luxe_costumes", "h_hauts", 8.8f, 13.4f).Put("luxe_cabines", 14, 13.1f, 0)
            .Shelf("luxe_chaussures", "h_chaussures", 2.6f, 7.5f, -90).Shelf("luxe_pantalons", "h_bas", 17.4f, 9.4f, 90)
            .Put("luxe_mannequins", 10, 9.4f, 0).Put("table_luxe", 6, 9.4f, 0).Put("fauteuil_luxe", 13.4f, 10, 90).Put("fauteuil_luxe", 13.4f, 8.6f, 90)
            .Till("comptoir_hugo", 15.1f, 5.4f).Put("bac_plante", 3.4f, 3.4f, 0)
            .Place("Sortie", 10, 3.6f, PlaceUse.LeaveShop).Build();

        /// <summary>
        /// Une friperie : clôture de tôle, terre battue, balles ouvertes et tas où l'on fouille. Adjamé et Yopougon ont le même marché, en miroir.
        /// Sources dans Docs/RECHERCHES.md.
        /// </summary>
        internal static StreetMap Thrift(string id, string aisle, string gate, bool isMirrored)
        {
            const float width = 26f;
            float At(float x) => isMirrored ? width - x : x;
            return new Plan(id, (int)width, 20, 13, 5, Laterite)
                .Zone(Paving, 10, 0, 16, 2)
                .Put("mur_tole", 4, 2, 180).Put("mur_tole", 8, 2, 180).Put("mur_tole", 18, 2, 180).Put("mur_tole", 22, 2, 180).Put(gate, 13, 2, 0)
                .Row("mur_tole", 2, 4, 0, 4, 4, -90).Row("mur_tole", 24, 4, 0, 4, 4, 90).Row("mur_tole", 4, 18, 4, 0, 5, 0)
                .Shelf("etal_friperie", aisle + "_hauts", At(5.2f), 17).Shelf("etal_friperie", aisle + "_hauts", At(10.6f), 17).Shelf("etal_friperie", aisle + "_bas", At(16), 17)
                .Put("balles_friperie", At(21.3f), 16.6f, 0)
                .Shelf("tas_friperie", aisle + "_hauts", At(6.5f), 11.6f).Shelf("tas_friperie", aisle + "_bas", At(13), 11.6f).Shelf("chaussures_friperie", aisle + "_chaussures", At(19.8f), 11.4f)
                .Till("table_friperie", At(isMirrored ? 7 : 6.5f), 6)
                .Put("parasol", At(4.2f), 8.4f, 0).Put("vendeur", At(9.8f), 12.6f, 0).Put("passante", At(8.6f), 14.6f, 0).Put("passant", At(16.4f), 9, 120)
                .Place("Sortie", 13, 3.4f, PlaceUse.LeaveShop).Build();
        }

        /// <summary>
        /// La prison : deux blocs de cellules autour d'une cour. Jardin, couture, cuisine et gilets orange viennent d'articles
        /// (Docs/RECHERCHES.md) ; la menuiserie, le terrain de football et les cours sont plausibles. On n'y habite pas.
        /// </summary>
        static StreetMap Prison() => new Plan(StreetMap.PrisonId, 64, 44, 32, 10, Laterite)
            .Zone(Paving, 2, 2, 62, 42).Zone(Laterite, 6, 7, 26, 28).Zone(Tiles, 42, 6, 61, 16).Zone(Grass, 42, 18, 61, 30)
            .Row("mur_prison", 7, 2, 10, 0, 2, 0).Put("mur_prison", 21, 2, 0).Put("mur_prison", 43, 2, 0).Row("mur_prison", 47, 2, 10, 0, 2, 0)
            .Row("mur_prison", 7, 42, 10, 0, 6, 180).Row("mur_prison", 2, 7, 0, 10, 4, 90).Row("mur_prison", 62, 7, 0, 10, 4, -90)
            .Put("prison_porte", 32, 1, 0).Put("mirador", 5, 5, 180).Put("mirador", 59, 5, 180)
            .Put("bloc_cellules", 17, 37, 0).Put("bloc_cellules", 47, 37, 0).Put("batiment_prison", 32, 52, 0)
            .Put("but", 16, 8, 180).Put("but", 16, 27, 0).Put("douches", 32, 40, 0)
            .Put("etabli", 46, 12, 0).Put("etabli", 50, 12, 0).Put("table_couture", 54.5f, 12, 0).Put("table_couture", 58, 12, 0)
            .Put("potager", 47, 21, 0).Put("potager", 55, 21, 0).Put("potager", 47, 26, 0).Put("potager", 55, 26, 0)
            .Put("cantine", 34, 29, 0).Put("table", 31, 22, 0).Put("banc", 31, 20.4f, 180).Put("banc", 31, 23.6f, 0).Put("table", 37, 22, 0).Put("banc", 37, 20.4f, 180).Put("banc", 37, 23.6f, 0)
            .Put("arbre", 36, 15, 0).Put("banc", 33, 15.5f, 0).Put("banc", 39, 15.5f, 0)
            .Lamps(28, 8, 12, 0, 2).Lamps(8, 31, 48, 0, 2)
            .Activity("menuiserie", 46, 10.8f, 0, 1).Activity("menuiserie", 50, 10.8f, 0, 1).Activity("couture", 54.5f, 10.9f, 0, 1).Activity("couture", 58, 10.9f, 0, 1)
            .Activity("potager", 47, 23.5f, 0, 1).Activity("potager", 55, 23.5f, 0, -1).Activity("football", 16, 15, 0, 1).Activity("football", 13, 20, 1, 0)
            .Activity("cantine", 34, 27.2f, 0, 1).Activity("douche", 32, 38.5f, 0, 1).Activity("lecture", 33, 14, 1, 0).Activity("causerie", 39, 14, -1, 0).Build();

        /// <summary>Petit vocabulaire pour écrire un plan à la suite.</summary>
        internal sealed class Plan
        {
            readonly string communeId;
            readonly int width, depth;
            MapPoint spawn;
            readonly Ground ground;
            readonly List<StreetZone> zones = new List<StreetZone>();
            readonly List<StreetProp> props = new List<StreetProp>();
            readonly List<StreetPlace> places = new List<StreetPlace>();

            /// <summary>Voir StreetMap.LevelDepth.</summary>
            public int LevelDepth;

            public Plan(string communeId, int width, int depth, float spawnX, float spawnY, Ground ground)
            {
                this.communeId = communeId;
                this.width = width;
                this.depth = depth;
                this.ground = ground;
                spawn = new MapPoint(spawnX, spawnY);
            }

            public Plan Zone(Ground kind, float minX, float minY, float maxX, float maxY, bool hasLine = false)
            {
                zones.Add(new StreetZone { Ground = kind, MinX = minX, MinY = minY, MaxX = maxX, MaxY = maxY, HasLine = hasLine });
                return this;
            }

            public Plan Road(float minX, float minY, float maxX, float maxY) => Zone(Tarmac, minX, minY, maxX, maxY, true);

            public Plan Put(string model, float x, float y, float yaw, string sign = null)
            {
                props.Add(new StreetProp { Model = model, X = x, Y = y, Yaw = yaw, Sign = sign });
                return this;
            }

            /// <summary>Un véhicule au fond d'une tranchée.</summary>
            public Plan Below(string model, float x, float y, float yaw, string sign = null)
            {
                Put(model, x, y, yaw, sign);
                props[props.Count - 1].Z = -StreetMap.TrenchDepth;
                return this;
            }

            public Plan Trench(float minX, float minY, float maxX, float maxY) => Zone(Ground.Trench, minX, minY, maxX, maxY, true);

            /// <summary>Un pont ou un viaduc le long d'une courbe : x, y, hauteur de la chaussée, et ainsi de suite.</summary>
            public Plan Viaduct(DeckKind kind, float width, string sign, params float[] points)
            {
                props.AddRange(StreetDeck.Along(kind, width, sign, points));
                return this;
            }

            /// <summary>Un hangar ouvert, avec son comptoir au fond.</summary>
            public Plan Maquis(float x, float y, float yaw, string sign)
            {
                double angle = yaw * Math.PI / 180;
                return Put("maquis", x, y, yaw, sign).Put("comptoir", x + 2.4f * (float)Math.Sin(angle), y + 2.4f * (float)Math.Cos(angle), yaw);
            }

            /// <summary>Une rangée de tables avec leurs chaises en plastique.</summary>
            public Plan Terrace(float x, float y, int count, float step)
            {
                for (int i = 0; i < count; i++) Put("tablee", x + i * step, y, i % 2 * 180);
                return this;
            }

            /// <summary>Deux clients assis à une table posée à cet endroit.</summary>
            public Plan Seated(float x, float y) => Put("assise", x - 0.85f, y, -90).Put("assis", x + 0.85f, y, 90);

            /// <summary>Des rangées d'étals, avec des allées de 3 m et plus.</summary>
            public Plan Market(float x, float y, int columns, int rows, params string[] stalls)
            {
                for (int row = 0; row < rows; row++)
                    for (int column = 0; column < columns; column++)
                        Put(stalls[(row + column) % stalls.Length], x + column * 11, y + row * 5, 0);
                return this;
            }

            public Plan Fence(float x, float y, int count)
            {
                for (int i = 0; i < count; i++) Put("muret", x + 5 + i * 10, y, 180);
                return this;
            }

            public Plan Lamps(float x, float y, float stepX, float stepY, int count) => Line("lampadaire", x, y, stepX, stepY, count);
            public Plan Poles(float x, float y, float stepX, int count) => Line("poteau_bois", x, y, stepX, 0f, count);
            public Plan Poles(float x, float y, float stepX, int count, float stepY) => Line("poteau_bois", x, y, stepX, stepY, count);

            Plan Line(string model, float x, float y, float stepX, float stepY, int count)
            {
                for (int i = 0; i < count; i++) Put(model, x + i * stepX, y + i * stepY, stepY > stepX ? 90 : 0);
                return this;
            }

            public Plan Place(string name, float x, float y)
            {
                places.Add(new StreetPlace { Name = name, Entrance = new MapPoint(x, y) });
                return this;
            }

            public Plan Place(string name, float x, float y, PlaceUse use)
            {
                Place(name, x, y);
                places[places.Count - 1].Use = use;
                return this;
            }

            /// <summary>La porte d'un lieu de travail où l'on entre (Workplace.Id).</summary>
            public Plan Work(string name, string workplace, float x, float y)
            {
                Place(name, x, y, PlaceUse.EnterWork);
                places[places.Count - 1].Work = Workplace.Find(workplace);
                return this;
            }

            /// <summary>L'endroit d'une tâche (WorkTask.Id), tourné vers (faceX, faceY).</summary>
            public Plan Task(string id, float x, float y, float faceX, float faceY)
            {
                WorkTask task = WorkTask.Find(id);
                Place(task.Name, x, y, PlaceUse.WorkTask);
                places[places.Count - 1].Task = task;
                places[places.Count - 1].Facing = new MapPoint(faceX, faceY);
                return this;
            }

            /// <summary>Un endroit de la prison où l'on s'occupe, tourné vers (faceX, faceY).</summary>
            public Plan Activity(string id, float x, float y, float faceX, float faceY)
            {
                PrisonActivity activity = PrisonActivity.Find(id);
                Place(activity.Name, x, y, PlaceUse.PrisonActivity);
                places[places.Count - 1].Activity = activity;
                places[places.Count - 1].Facing = new MapPoint(faceX, faceY);
                return this;
            }

            /// <summary>Un bâtiment dans lequel on entre, et sa porte au milieu de la façade.</summary>
            public Plan Entry(string model, string name, PlaceUse use, float x, float y, float yaw)
            {
                double angle = yaw * Math.PI / 180;
                const float step = 5.2f;
                return Put(model, x, y, yaw).Place(name, x - step * (float)Math.Sin(angle), y - step * (float)Math.Cos(angle), use);
            }

            /// <summary>Une boutique au rideau baissé, qui dit qu'elle ouvrira plus tard.</summary>
            public Plan Shut(string model, string name, float x, float y, float yaw)
            {
                double angle = yaw * Math.PI / 180;
                const float step = 1.6f;
                return Put(model, x, y, yaw).Place(name, x - step * (float)Math.Sin(angle), y - step * (float)Math.Cos(angle), PlaceUse.Closed);
            }

            /// <summary>Une boutique de la galerie, dans laquelle on entre.</summary>
            public Plan Store(string model, string name, float x, float y, float yaw)
            {
                Shut(model, name, x, y, yaw);
                places[places.Count - 1].Use = PlaceUse.EnterShop;
                return this;
            }

            /// <summary>Un rayon, servi par devant.</summary>
            public Plan Shelf(string model, string aisle, float x, float y, float yaw = 0f)
            {
                double angle = yaw * Math.PI / 180;
                const float step = 1.7f;
                Put(model, x, y, yaw).Place("Rayon", x - step * (float)Math.Sin(angle), y - step * (float)Math.Cos(angle), PlaceUse.Shelf);
                places[places.Count - 1].AisleId = aisle;
                return this;
            }

            /// <summary>Une vitrine de galerie et sa porte.</summary>
            public Plan Front(string model, string sign, string name, float x, float y, float yaw, PlaceUse use)
            {
                double angle = yaw * Math.PI / 180;
                const float step = 1.8f;
                return Put(model, x, y, yaw, sign).Place(name, x - step * (float)Math.Sin(angle), y - step * (float)Math.Cos(angle), use);
            }

            /// <summary>Un comptoir de galerie : on choisit à gauche, on paie à droite, et la vendeuse attend derrière.</summary>
            public Plan Counter(Counter counter, float x, float y, float yaw)
            {
                double angle = yaw * Math.PI / 180;
                float sin = (float)Math.Sin(angle), cos = (float)Math.Cos(angle);
                const float step = 1.8f, side = 1.6f;
                Put(counter.Model, x, y, yaw, counter.Sign);
                // Entre les étagères et le comptoir, tourné vers les clients.
                const float tillX = .9f, tillZ = .14f;
                Put((int)(x + y) % 3 == 0 ? "vendeur" : "vendeuse", x + tillX * cos + tillZ * sin, y - tillX * sin + tillZ * cos, yaw);
                Place(counter.Name, x - side * cos - step * sin, y + side * sin - step * cos, PlaceUse.Shelf);
                places[places.Count - 1].AisleId = counter.Aisle;
                return Place(counter.Name + ", caisse", x + side * cos - step * sin, y - side * sin - step * cos, PlaceUse.Checkout);
            }

            public Plan Counter(string id, float x, float y, float yaw) => Counter(Shop.FindCounter(id), x, y, yaw);

            /// <summary>Recule tout ce qui est déjà posé, pour que l'étage tombe juste au-dessus. Le point d'arrivée, lui, ne bouge pas.</summary>
            public Plan Shift(float y)
            {
                foreach (StreetZone zone in zones)
                {
                    zone.MinY += y;
                    zone.MaxY += y;
                }
                foreach (StreetProp prop in props) prop.Y += y;
                foreach (StreetPlace place in places) place.Entrance = new MapPoint(place.Entrance.X, place.Entrance.Y + y);
                return this;
            }

            public Plan Upstairs(Mall mall)
            {
                MallInteriors.AddUpstairs(this, mall);
                return this;
            }

            /// <summary>Un objet du niveau du dessous, aperçu par le vide d'un étage.</summary>
            public Plan Under(string model, float x, float y, float yaw)
            {
                Put(model, x, y, yaw);
                props[props.Count - 1].Z = -StreetMap.LevelHeight;
                return this;
            }

            /// <summary>Le pied d'un escalator ou la porte d'un ascenseur.</summary>
            public Plan Lift(LiftKind kind, string name, float x, float y, MapPoint target)
            {
                Place(name, x, y, PlaceUse.Lift);
                places[places.Count - 1].Lift = kind;
                places[places.Count - 1].Target = target;
                return this;
            }

            /// <summary>Une caisse : le client à gauche du tapis, le vendeur à droite.</summary>
            public Plan Till(string model, float x, float y) => Put(model, x, y, 0).Place("Caisse", x - 1.6f, y, PlaceUse.Checkout);

            public Plan Police(string commune, float x, float y, float yaw) =>
                Entry("commissariat", StreetMap.StationName(commune), PlaceUse.EnterStation, x, y, yaw);

            public Plan Row(string model, float x, float y, float stepX, float stepY, int count, float yaw)
            {
                for (int i = 0; i < count; i++) Put(model, x + i * stepX, y + i * stepY, yaw);
                return this;
            }

            /// <summary>Remplace des modèles par d'autres, à la même place.</summary>
            public void Swap(Dictionary<string, string> models)
            {
                foreach (StreetProp prop in props)
                    if (models.TryGetValue(prop.Model, out string other)) prop.Model = other;
            }

            public void SwapFloors(Ground one, Ground other)
            {
                foreach (StreetZone zone in zones) zone.Ground = zone.Ground == one ? other : zone.Ground == other ? one : zone.Ground;
            }

            /// <summary>La gauche à droite. Seulement pour un intérieur sans tâche ni ascenseur à prendre.</summary>
            public void Mirror()
            {
                foreach (StreetProp prop in props) (prop.X, prop.Yaw) = (width - prop.X, -prop.Yaw);
                foreach (StreetZone zone in zones) (zone.MinX, zone.MaxX) = (width - zone.MaxX, width - zone.MinX);
                foreach (StreetPlace place in places) place.Entrance = new MapPoint(width - place.Entrance.X, place.Entrance.Y);
                spawn = new MapPoint(width - spawn.X, spawn.Y);
            }

            public StreetMap Build()
            {
                foreach (StreetProp prop in props) prop.Model = WoroWoro.Repaint(communeId, prop.Model);
                return new StreetMap(communeId, width, depth, spawn, ground, zones, Kiosk.Complete(communeId, props), places) { LevelDepth = LevelDepth };
            }
        }
    }
}
