using System;
using System.Collections.Generic;

namespace SimsBabi.Core
{
    /// <summary>
    /// Les quartiers d'Abidjan, sous leur vrai nom, et des cités au nom parodié : jamais le vrai nom d'une cité, d'une société ou d'une personne.
    /// Sources et noms d'origine : Docs/QUARTIERS.md.
    /// </summary>
    static class Quarters
    {
        // Sept maisons et trois terrains par tranche ; au Plateau, dix appartements.
        static readonly HousingType?[] Estate =
        {
            HousingType.Villa, HousingType.Villa, null, HousingType.ThreeRooms, HousingType.Villa, null, HousingType.ThreeRooms, HousingType.Villa, null, HousingType.ThreeRooms
        };
        static readonly HousingType?[] Flats =
        {
            HousingType.ThreeRooms, HousingType.TwoRooms, HousingType.ThreeRooms, HousingType.Studio, HousingType.ThreeRooms, HousingType.TwoRooms, HousingType.ThreeRooms, HousingType.Studio,
            HousingType.TwoRooms, HousingType.Studio
        };
        static readonly HousingType?[] Lands = { null, null, null, null };

        // Commune, nom court, nom, description. Une majuscule en tête du nom court : une cité.
        static readonly string[] Rows =
        {
            "abobo|pk18|PK 18|Au bout de la route, là où la ville continue de pousser.",
            "abobo|avocatier|Avocatier|Des cours serrées, des ateliers et de bons coins à alloco.",
            "abobo|anador|Anador|Des immeubles, des boutiques et du monde à toute heure.",
            "abobo|ndotre|N'Dotré|Un carrefour qui grandit, entouré de chantiers.",
            "abobo|Grace|Cité Grâce-Matinée|Ici, le réveil sonne à onze heures.",
            "abobo|Habitude|Cité L'Habitude|On s'y fait vite, puis on ne part plus.",
            "adjame|williamsville|Williamsville|Sur la hauteur, entre cours familiales et petits immeubles.",
            "adjame|bracodi|Bracodi|Garages, pièces détachées et maquis d'ouvriers.",
            "adjame|bromakote|Bromakoté|Un vieux quartier vivant, à deux pas du grand marché.",
            "adjame|saint-michel|Saint-Michel|Autour de l'église, les étals ne ferment presque jamais.",
            "adjame|Logements|Cité des 221 Logements|On en avait prévu 220, il en restait un.",
            "adjame|Extensible|Cité Habitat Extensible|Une pièce de plus à chaque naissance.",
            "attecoube|locodjro|Locodjro|Un village au bord de la lagune, face au Plateau.",
            "attecoube|boribana|Boribana|« La fin de la course », tout près de l'eau.",
            "attecoube|mossikro|Mossikro|Sur la pente, avec une vue que l'on ne paie pas.",
            "attecoube|sante|Santé|Un quartier populaire où tout le monde se salue.",
            "attecoube|FaitMonter|Cité Fait-Monter|Tout en haut de la côte. Les mollets suivent.",
            "bingerville|feh-kesse|Feh Kessé|Des villas neuves et des rues qui sentent la peinture.",
            "bingerville|akandje|Akandjé|Un village tranquille, sous les grands arbres.",
            "bingerville|gbagba|Gbagba|Le vieux quartier, autour des cours familiales.",
            "bingerville|ana|Ana|De la verdure, du calme et quelques belles maisons.",
            "bingerville|Marinade|Cité Marinade|Le poisson y prend son temps, les habitants aussi.",
            "bingerville|Elastique|Cité Élastique|Au milieu des hévéas. Le budget doit s'étirer aussi.",
            "cocody|angre|Angré|Des tranches, des terrasses et beaucoup de voitures.",
            "cocody|deux-plateaux|Deux-Plateaux|Bureaux, restaurants et résidences bien gardées.",
            "cocody|riviera|Riviera|De grandes villas et des palmiers alignés.",
            "cocody|blockhaus|Blockhaus|Un village ébrié au bord de la lagune, au pied des villas.",
            "cocody|Papayes|Cité Les Papayés|Le gardien vérifie toujours si le loyer est passé.",
            "cocody|Zarts|Cité des Zarts|Chaque façade se prend pour un tableau.",
            "cocody|Superstar|Cité Superstar|Personne n'y est connu, mais tout le monde pose.",
            "koumassi|remblais|Remblais|Des rues droites et des immeubles sur l'ancienne lagune.",
            "koumassi|divo|Divo|Des cours, des boutiques et la lagune au bout de la rue.",
            "koumassi|prodomo|Prodomo|Menuisiers, soudeurs et marchandes toute la journée.",
            "koumassi|campement|Campement|Serré et bruyant, mais on y connaît tout le monde.",
            "koumassi|EtDemi|Cité des 147 et Demi|Le demi, c'est l'appartement du gardien.",
            "koumassi|AlloMaman|Résidences Allô-Maman|Elle appelle tous les soirs à dix-neuf heures.",
            "marcory|zone-4|Zone 4|Restaurants, boutiques et soirées qui finissent tard.",
            "marcory|bietry|Biétry|Des villas les pieds dans la lagune.",
            "marcory|anoumabo|Anoumabo|Un village au milieu de la ville, qui vit en musique.",
            "marcory|champroux|Champroux|Des immeubles autour des terrains de sport.",
            "marcory|Bissap|Cité Bissap|Le portail est rouge. Les murs aussi, depuis la dernière fête.",
            "marcory|SiJolie|Cité Si-Jolie|C'est écrit sur le portail, donc c'est vrai.",
            "plateau|commerce|Commerce|Les bureaux, les banques et les vendeurs de cravates.",
            "plateau|indenie|Indénié|Un coin plus vert, au bord de la commune.",
            "plateau|plateau-nord|Plateau Nord|Des tours et des cours où l'on se gare en double file.",
            "plateau|plateau-sud|Plateau Sud|Du côté de la gare et du pont, face à la lagune.",
            "plateau|Escalope|Cité Escalope|Des appartements bien découpés.",
            "plateau|EnRang|Cité En-Rang|Tous les immeubles se tiennent droits, comme à l'école.",
            "port-bouet|vridi|Vridi|Entre le canal et la mer, le bruit des bateaux.",
            "port-bouet|gonzagueville|Gonzagueville|Le long de la plage, sur la route de Bassam.",
            "port-bouet|adjouffou|Adjouffou|Un marché dans chaque rue, et les avions au-dessus.",
            "port-bouet|phare|Phare|Il guide les bateaux, et les livreurs perdus.",
            "port-bouet|Declarer|Cité Rien-à-Déclarer|Les voisins ont tout vu, mais ne diront rien.",
            "port-bouet|SiReine|Cité Si-Reine|Chacune la sienne, au bord de l'eau.",
            "treichville|biafra|Biafra|Un vieux quartier de cours et d'ateliers.",
            "treichville|belleville|Belleville|Près de la gare de Bassam, ça monte et ça descend.",
            "treichville|apollo|Apollo|Des immeubles, des grillades et de la musique.",
            "treichville|france-amerique|France-Amérique|Le carrefour où personne ne se couche tôt.",
            "treichville|Haras|Cité Les Haras|Pas un cheval, mais ça court partout.",
            "treichville|BonPort|Cité du Bon-Port|On y arrive toujours, même en retard.",
            "yopougon|siporex|Siporex|Le grand carrefour : gbakas, étals et bousculade.",
            "yopougon|niangon|Niangon|Des maisons rangées et des enfants qui jouent au ballon.",
            "yopougon|maroc|Maroc|Des maquis, des voisins et des histoires.",
            "yopougon|toits-rouges|Toits Rouges|On les voit de loin, et on se perd entre les deux.",
            "yopougon|Cafeines|Cité Les Caféinés|Les lumières sont allumées toute la nuit.",
            "yopougon|An3000|Cité An 3000|Le futur y est arrivé en retard, comme tout le monde.",
        };

        // Les blocs des centres commerciaux : commune, nom court (Outils/quartiers_centres.py), nom, description.
        static readonly string[] Centers =
        {
            "marcory|cap-sous|Cap Sous|La grande galerie du boulevard, et Le Pentagone juste à côté.",
            "marcory|primo|Primo Center|Primo Center d'un côté, Cercle Center de l'autre.",
            "marcory|cash-sans-coeur|Cash Sans Cœur|Des cartons jusqu'au plafond et des prix de gros.",
            "koumassi|mon-oh-champ|Mon Oh Champ|La supérette du coin, ouverte tard.",
            "yopougon|cite-malle|Cité Malle|Une galerie de quartier, avec tout ce qu'on oublie d'acheter.",
            "marcory|gros-bazar|Gros Bazar|On y entre pour une ampoule, on en sort avec un salon.",
            "cocody|babi-mall|Babi Mall|Trois niveaux, des escalators et des manèges tout en haut.",
            "cocody|cap-perdu|Cap Perdu|Des piliers verts, un hypermarché et le boulevard devant.",
            "cocody|riviera-3|Riviera 3|La galerie du quartier, au milieu des villas.",
            "cocody|jardin-place|Jardin Placé|Deux centres voisins, sur la route d'Angré.",
            "cocody|dokui|Dokui|La petite galerie du plateau, entre marché et gbakas.",
            "cocody|cocorico|Cocorico Mall|Tout neuf, et déjà un grand toit.",
            "cocody|djembe|La Djembé|Un hall, un hypermarché et des bureaux au-dessus.",
            "cocody|plasse-palmeraie|La Plasse Palmeraie|Une longue galerie de plain-pied, au bout de la Palmeraie.",
            "cocody|socorico|Sauce Au Coco|Le vieux centre des Deux-Plateaux et sa fontaine.",
            "cocody|marche|Marché de Kokody|Quatre niveaux d'étals, des masques, des pagnes et des prix à discuter.",
            "cocody|ivoire-troc|Ivoire Troc Center|Quatre immeubles de bureaux, des restaurants en bas et un bar sur le toit.",
            "plateau|parking|Galerie du Parking|Quatre niveaux de boutiques entre deux bureaux.",
            "yopougon|wakoubouee|Galerie Wakoubouée|Des téléphones, des tresses et du monde."
        };

        internal static List<Area> Of(City city)
        {
            var areas = new List<Area>();
            foreach (string row in Rows)
            {
                string[] parts = row.Split('|');
                Commune parent = city.Find(parts[0]);
                if (parent == null) continue;
                bool isEstate = char.IsUpper(parts[1][0]);
                areas.Add(new Area
                {
                    Id = $"{parent.Id}/{parts[1].ToLowerInvariant()}", Name = parts[2], Description = parts[3], Parent = parent, IsEstate = isEstate,
                    Lots = !isEstate ? Lands : parent.Offers(HousingType.Villa) ? Estate : Flats,
                    Rents = parent.Rents, FloodRisk = parent.FloodRisk, PowerCuts = parent.PowerCuts, X = parent.X, Y = parent.Y,
                    // Une cité est plus calme que la rue d'à côté.
                    Crowd = Math.Max(2, isEstate ? parent.Crowd / 3 : parent.Crowd * 2 / 3), NightLife = isEstate ? parent.NightLife / 3f : parent.NightLife
                });
            }
            foreach (string row in Centers)
            {
                string[] parts = row.Split('|');
                Commune parent = city.Find(parts[0]);
                if (parent == null) continue;
                areas.Add(new Area
                {
                    Id = $"{parent.Id}/{parts[1]}", Name = parts[2], Description = parts[3], Parent = parent, IsCenter = true, Lots = Array.Empty<HousingType?>(),
                    Rents = parent.Rents, FloodRisk = parent.FloodRisk, PowerCuts = parent.PowerCuts, X = parent.X, Y = parent.Y, Crowd = parent.Crowd, NightLife = parent.NightLife
                });
            }
            return areas;
        }
    }
}
