using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Globalization;
using static SimsBabi.Core.Online.Ground;

namespace SimsBabi.Core.Online
{
    /// <summary>
    /// Les rues des quartiers et des cités, lues dans quartiers.txt (Outils/quartiers_osm.py, d'après OpenStreetMap).
    /// Un lieu absent du fichier est monté à partir de deux trames et des objets de rue existants.
    /// Toutes les tranches d'une cité ont le même plan. Les parcelles à vendre sont dans l'ordre de Area.Lots.
    /// </summary>
    static class AreaPlans
    {
        sealed class Built
        {
            public StreetMap Map;
            public List<Plot> Lots;
        }

        /// <summary>
        /// L'allure d'un quartier : les huit places du bord de la route, puis les douze du second rang. Une lettre par bâtiment (voir Put).
        /// Edge : ce qui borde le quartier au sud.
        /// </summary>
        sealed class Look
        {
            public string Front, Back;
            public Ground Base = Laterite, Edge = Laterite;

            /// <summary>Enseigne de la cité, et ce qu'on trouve au bout de l'allée.</summary>
            public string End = "";
        }

        static readonly Dictionary<string, Look> Looks = new Dictionary<string, Look>
        {
            ["abobo/pk18"] = new Look { Front = "GcVKciPc", Back = "cchc.ccicc.c" },
            ["abobo/avocatier"] = new Look { Front = "cGcVcKcc", Back = "cchccccc.cch" },
            ["abobo/anador"] = new Look { Front = "iKiPiGiV", Back = "iciiciiciici" },
            ["abobo/ndotre"] = new Look { Front = "V.cKGc.i", Back = ".c..h.c..c.." },
            ["adjame/williamsville"] = new Look { Front = "ciKcGiVc", Back = "ccicccicccci" },
            ["adjame/bracodi"] = new Look { Front = "TcMTKcVc", Back = "ccicccccicch" },
            ["adjame/bromakote"] = new Look { Front = "cVcPKcGc", Back = "cccchccccccc" },
            ["adjame/saint-michel"] = new Look { Front = "OVPKiVPc", Back = "cicccicciccc" },
            ["attecoube/locodjro"] = new Look { Front = "cMcKcVcc", Back = "cc.hcc.cch.c", Edge = Water },
            ["attecoube/boribana"] = new Look { Front = "GccVcKcc", Back = "ccccccchcccc", Edge = Water },
            ["attecoube/mossikro"] = new Look { Front = "cKcccGVc", Back = "c.cc.ccc.cc." },
            ["attecoube/sante"] = new Look { Front = "KcVcGcic", Back = "cccicccchccc" },
            ["bingerville/feh-kesse"] = new Look { Front = "naKsenas", Back = "ean.sna.esna", Base = Grass },
            ["bingerville/akandje"] = new Look { Front = "cJcGcJKc", Back = ".c.J.c.c.J.c", Base = Grass },
            ["bingerville/gbagba"] = new Look { Front = "cVcKcGca", Back = "cchcc.ccacc." },
            ["bingerville/ana"] = new Look { Front = "aJsKJeGa", Back = ".a.J.s..J.e.", Base = Grass },
            ["cocody/angre"] = new Look { Front = "CnMKECsG", Back = "nsaenCsnaesn", Base = Grass },
            ["cocody/deux-plateaux"] = new Look { Front = "ECSKCAEC", Back = "nCsnEansCnea", Base = Paving },
            ["cocody/riviera"] = new Look { Front = "nsJKnane", Back = "sennasnJsnea", Base = Grass },
            ["cocody/blockhaus"] = new Look { Front = "cMcKVcGc", Back = "cc.acc.cc.ac", Edge = Water },
            ["koumassi/remblais"] = new Look { Front = "iKiViGiC", Back = "iiciiiciiici" },
            ["koumassi/divo"] = new Look { Front = "cGVcKccP", Back = "ccccicccccch", Edge = Water },
            ["koumassi/prodomo"] = new Look { Front = "TcTKVcGc", Back = "ccicchcccicc" },
            ["koumassi/campement"] = new Look { Front = "cVcKcPcG", Back = "cccccccccccc" },
            ["marcory/zone-4"] = new Look { Front = "MECKMCGE", Back = "CAEHCEACHECA", Base = Paving },
            ["marcory/bietry"] = new Look { Front = "nsKeMnan", Back = "naesnnseanse", Base = Grass, Edge = Water },
            ["marcory/anoumabo"] = new Look { Front = "MccGKcMV", Back = "cchcccciccch" },
            ["marcory/champroux"] = new Look { Front = "iJiKiGiJ", Back = "iiJiiciiJici", Base = Paving },
            ["plateau/commerce"] = new Look { Front = "HCAKHECA", Back = "HAHCHAEHCAHH", Base = Paving },
            ["plateau/indenie"] = new Look { Front = "CJHKiAJC", Back = "iCJiHiCiJiAi", Base = Paving },
            ["plateau/plateau-nord"] = new Look { Front = "AHCKEAHC", Back = "HHAHCHHAHCHA", Base = Paving },
            ["plateau/plateau-sud"] = new Look { Front = "HKAGCHEA", Back = "AHCHAHEHCHAH", Base = Paving, Edge = Water },
            ["port-bouet/vridi"] = new Look { Front = "GhKcVchS", Back = "ch.cchc.hcch", Edge = Sand },
            ["port-bouet/gonzagueville"] = new Look { Front = "chMKcVch", Back = "c.hc.cch.c.c", Base = Sand, Edge = Sand },
            ["port-bouet/adjouffou"] = new Look { Front = "VPcGKVcP", Back = "cccchccicccc" },
            ["port-bouet/phare"] = new Look { Front = "BchKcGhc", Back = "chcich.ccihc", Edge = Sand },
            ["treichville/biafra"] = new Look { Front = "cTcKGcVc", Back = "ccicccccicci" },
            ["treichville/belleville"] = new Look { Front = "iVKcPiGi", Back = "iciccicciici" },
            ["treichville/apollo"] = new Look { Front = "iMiKiGiV", Back = "iiiCiiiiCiii", Base = Paving },
            ["treichville/france-amerique"] = new Look { Front = "MiKGiCMi", Back = "icCiiciiCici", Base = Paving },
            ["yopougon/siporex"] = new Look { Front = "VKPiVGTi", Back = "iciccicichci" },
            ["yopougon/niangon"] = new Look { Front = "hKhaGhVh", Back = "hahhcahhahhh" },
            ["yopougon/maroc"] = new Look { Front = "McGKcMVc", Back = "ccicchccciccc" },
            ["yopougon/toits-rouges"] = new Look { Front = "aaKaGaVa", Back = "aaaaaaaaaaaa" },

            ["abobo/grace"] = new Look { End = "J" },
            ["abobo/habitude"] = new Look { End = "G" },
            ["adjame/logements"] = new Look { End = "V" },
            ["adjame/extensible"] = new Look { End = "J", Base = Paving },
            ["attecoube/faitmonter"] = new Look { End = "J" },
            ["bingerville/marinade"] = new Look { End = "W", Base = Grass },
            ["bingerville/elastique"] = new Look { End = "F", Base = Grass },
            ["cocody/papayes"] = new Look { End = "J", Base = Grass },
            ["cocody/zarts"] = new Look { End = "Y", Base = Grass },
            ["cocody/superstar"] = new Look { End = "Z", Base = Paving },
            ["koumassi/etdemi"] = new Look { End = "J" },
            ["koumassi/allomaman"] = new Look { End = "W", Base = Paving },
            ["marcory/bissap"] = new Look { End = "J", Base = Paving },
            ["marcory/sijolie"] = new Look { End = "Y", Base = Grass },
            ["plateau/escalope"] = new Look { End = "J", Base = Paving },
            ["plateau/enrang"] = new Look { End = "F", Base = Paving },
            ["port-bouet/declarer"] = new Look { End = "J", Base = Sand },
            ["port-bouet/sireine"] = new Look { End = "W", Base = Sand },
            ["treichville/haras"] = new Look { End = "J", Base = Paving },
            ["treichville/bonport"] = new Look { End = "W" },
            ["yopougon/cafeines"] = new Look { End = "G" },
            ["yopougon/an3000"] = new Look { End = "Y" },
        };

        static readonly ConcurrentDictionary<string, Built> Known = new ConcurrentDictionary<string, Built>();

        public static StreetMap Of(string areaId) => Build(areaId).Map;

        /// <summary>Les parcelles à vendre, dans l'ordre des numéros. Largeur nulle : un appartement, sans maison à montrer.</summary>
        public static IReadOnlyList<Plot> LotsOf(string areaId) => Build(areaId).Lots;

        static Built Build(string areaId) => Known.GetOrAdd(areaId, id =>
        {
            var area = (Area)Abidjan.City.FindPlace(id);
            if (AreaFile.TryFind(id, out List<string[]> lines)) return Read(new AreaPlan(area, Laterite), lines);
            var plan = new AreaPlan(area, Looks[id].Base);
            return area.IsEstate ? Estate(plan, Looks[id]) : Quarter(plan, Looks[id]);
        });

        /// <summary>Un lieu du fichier. Chaque ligne commence par son genre : lieu, sol, rond, pont, objet, terrain, magasin ou endroit.</summary>
        static Built Read(AreaPlan plan, List<string[]> lines)
        {
            int width = 0, depth = 0;
            float spawnX = 0f, spawnY = 0f;
            float Number(string[] words, int at) => float.Parse(words[at], NumberStyles.Float, CultureInfo.InvariantCulture);
            T Kind<T>(string word) where T : struct => (T)Enum.Parse(typeof(T), word);
            string Sign(string word) => word == "-" ? null : word;
            var stores = new List<string[]>();
            foreach (string[] words in lines)
                switch (words[0])
                {
                    case "lieu":
                        width = (int)Number(words, 2);
                        depth = (int)Number(words, 3);
                        spawnX = Number(words, 4);
                        spawnY = Number(words, 5);
                        plan.Ground = Kind<Ground>(words[6]);
                        break;
                    case "sol": plan.Zone(Kind<Ground>(words[1]), Number(words, 2), Number(words, 3), Number(words, 4), Number(words, 5), words[6] == "1"); break;
                    case "rond": plan.Round(Kind<Ground>(words[1]), Number(words, 2), Number(words, 3), Number(words, 4)); break;
                    case "objet": plan.Put(words[1], Number(words, 2), Number(words, 3), Number(words, 4), Sign(words[5])); break;
                    case "terrain": plan.Lot(Number(words, 1), Number(words, 2), Number(words, 3), Number(words, 4), Number(words, 5), new MapPoint(Number(words, 6), Number(words, 7))); break;
                    // « magasin clé modèle x y lacet » : la clé est celle de StoreLooks (Resources/grandes_surfaces.txt).
                    case "magasin":
                        plan.Put(words[2], Number(words, 3), Number(words, 4), Number(words, 5));
                        stores.Add(words);
                        break;
                    case "endroit": plan.Place(string.Join(" ", words, 3, words.Length - 3), Number(words, 1), Number(words, 2)); break;
                    case "pont":
                        var points = new float[words.Length - 4];
                        for (int i = 0; i < points.Length; i++) points[i] = Number(words, i + 4);
                        plan.Viaduct(Kind<DeckKind>(words[1]), Number(words, 2), Sign(words[3]), points);
                        break;
                    default: throw new FormatException(words[0]);
                }
            foreach (string[] words in stores)
            {
                StoreLook look = StoreLooks.Of(words[1]);
                // L'enseigne n'ouvre qu'une fois par quartier.
                if (Shop.At(plan.Area.Id, look?.Name) == null) continue;
                const float step = 1.1f;
                double angle = Number(words, 5) * Math.PI / 180;
                float front = StreetModels.SizeOf(words[2]).Y / 2f + step, cos = (float)Math.Cos(angle), sin = (float)Math.Sin(angle);
                plan.Door(look.Name, Number(words, 3) + look.Door * cos - front * sin, Number(words, 4) - front * cos - look.Door * sin);
            }
            return plan.Build(width, depth, spawnX, spawnY);
        }

        // ---------------------------------------------------------------- Une tranche de cité

        /// <summary>Une allée derrière un portail, cinq adresses de chaque côté, et une petite place au bout.</summary>
        static Built Estate(AreaPlan plan, Look look)
        {
            const int width = 54, depth = 104;
            const float left = 21f, right = 33f, middle = 27f, first = 19f, step = 14f;
            plan.Zone(Tarmac, 24, 0, 30, 88, true).Zone(Paving, left, 0, 24, 88).Zone(Paving, 30, 0, right, 88).Zone(Paving, 14, 88, 40, 91);
            // Demi-tour au bout.
            plan.Zone(Tarmac, 19, 82, 35, 88);
            bool isFlats = plan.Area.Lots[0] != HousingType.Villa;
            for (int i = 0; i < plan.Area.Lots.Count; i++)
            {
                bool isLeft = i % 2 == 0;
                float y = first + i / 2 * step;
                if (isFlats) y = first + 1f + i / 4 * 26f + (i / 2 % 2 == 0 ? -3f : 3f);
                float x = isLeft ? left - 7f : right + 7f;
                plan.Lot(x, y, isLeft ? -90f : 90f, isFlats ? 0f : 12.4f, isFlats ? 0f : 11.6f, new MapPoint(isLeft ? left + 1.5f : right - 1.5f, y));
                if (plan.Area.Lots[i] == null) plan.Zone(Laterite, isLeft ? left - 13f : right + 1f, y - 6.4f, isLeft ? left - 1f : right + 13f, y + 6.4f);
            }
            if (isFlats)
                for (int i = 0; i < 5; i++) plan.Put("immeuble_balcons", i % 2 == 0 ? left - 5f : right + 5f, first + 1f + i / 2 * 26f, i % 2 == 0 ? -90f : 90f);
            else
                for (int i = 0; i < 4; i++)
                    foreach (float x in new[] { left - 0.7f, right + 0.7f }) plan.Put(i % 2 == 0 ? "palmier_a" : "arbre", x, first + 7f + i * step, i * 70f);
            // Le mur d'enceinte et le portail.
            for (int i = 0; i < 9; i++)
            {
                plan.Put("cloture", 1.4f, 15f + i * 10f, 90f);
                plan.Put("cloture", width - 1.4f, 15f + i * 10f, 90f);
            }
            foreach (float x in new[] { 7f, 17f, 37f, 47f }) plan.Put("cloture", x, 10f, 180f);
            plan.Put("portique", middle, 10f, 0f, SignOf(plan.Area)).Put("vendeur", 21.8f, 8.4f, 0f).Put("banc", 20f, 7f, 0f);
            plan.Put("garbadrome", 42f, 3.4f, 90f, Pick(plan, Snacks, 0)).Put("tablee", 37.5f, 2.2f, 0f).Put("tablee", 37.5f, 5.6f, 0f).Put("kiosque", 12f, 3f, -90f, "vague");
            for (int i = 0; i < 5; i++) plan.Put("lampadaire", i % 2 == 0 ? 21.4f : 32.6f, 26f + i * 13f, i % 2 == 0 ? -90f : 90f);
            End(plan, look.End, middle, depth);
            plan.Place("Le portail", middle - 4.5f, 5.5f).Place("La petite place", middle, 89.5f);
            return plan.Build(width, depth, 22.5f, 5.5f);
        }

        static void End(AreaPlan plan, string kind, float x, int depth)
        {
            switch (kind)
            {
                case "W":
                    plan.Zone(Water, 0, 97, 54, depth).Put("pirogue", x - 9f, 99.4f, 8f).Put("pirogue", x + 8f, 100.6f, -14f).Put("banc", x - 5f, 94f, 180f).Put("banc", x + 5f, 94f, 180f);
                    break;
                case "Y": plan.Put("monument", x, 97f, 0f, SignOf(plan.Area)).Put("banc", x - 6f, 95f, 90f).Put("banc", x + 6f, 95f, -90f); break;
                case "Z": plan.Put("scene", x, 98f, 0f, SignOf(plan.Area)).Put("danseuse", x - 11f, 93f, 30f); break;
                case "F": plan.Put("fromager", x, 97f, 0f).Put("banc", x - 5f, 94f, 0f).Put("banc", x + 5f, 94f, 0f); break;
                case "G": plan.Maquis(x, 98f, 0f, Pick(plan, Bars, 1)).Put("tablee", x - 7.5f, 94.5f, 0f).Put("tablee", x + 7.5f, 94.5f, 0f); break;
                case "V": plan.Put("etals_vivres", x, 97f, 0f).Put("parasol", x - 7f, 96f, 0f).Put("parasol", x + 7f, 96f, 40f); break;
                default: plan.Put("arbre", x - 6f, 97f, 0f).Put("arbre", x + 6f, 97f, 80f).Put("banc", x - 2.4f, 94.5f, 0f).Put("banc", x + 2.4f, 94.5f, 0f).Put("table", x, 98f, 0f); break;
            }
        }

        // ---------------------------------------------------------------- Un quartier

        const float SouthRow = 18.6f, NorthRow = 45.4f;

        /// <summary>Une route, une rue qui monte, et deux rangs de bâtiments de chaque côté. Quatre places du bord restent des terrains à vendre.</summary>
        static Built Quarter(AreaPlan plan, Look look)
        {
            const int width = 96, depth = 72;
            if (look.Edge != Laterite) plan.Zone(Sand, 0, 0, width, 12);
            if (look.Edge != Laterite) plan.Zone(Water, 0, 0, width, look.Edge == Water ? 8 : 5);
            plan.Zone(Paving, 0, 25, width, 28).Zone(Paving, 0, 36, width, 39).Zone(Tarmac, 0, 28, width, 36, true)
                .Zone(Paving, 41, 39, 44, depth).Zone(Paving, 51, 39, 54, depth).Zone(Tarmac, 44, 36, 51, depth, true);

            float[] south = { 8f, 24f, 40f, 56f, 72f, 88f }, west = { 6.8f, 20.6f, 34.4f }, east = { 60.6f, 74.6f, 88.6f };
            int front = 0, back = 0;
            for (int i = 0; i < south.Length; i++)
            {
                if (i == 1 || i == 4) Land(plan, south[i], SouthRow, 180f, 25f);
                else Put(plan, look.Front[front++], south[i], SouthRow, 180f);
                if (look.Edge == Laterite) Put(plan, look.Back[back++], south[i], 5.4f, 180f);
                else plan.Put(i % 2 == 0 ? "pirogue" : "palmier_a", south[i], i % 2 == 0 ? look.Edge == Water ? 5.6f : 9f : 10.4f, i * 25f);
            }
            for (int i = 0; i < 3; i++)
            {
                if (i == 1) Land(plan, west[i], NorthRow, 0f, 39f);
                else Put(plan, look.Front[front++], west[i], NorthRow, 0f);
                if (i == 1) Land(plan, east[i], NorthRow, 0f, 39f);
                else Put(plan, look.Front[front++], east[i], NorthRow, 0f);
                Put(plan, look.Back[back++], west[i], 60.6f, 0f);
                Put(plan, look.Back[back++], east[i], 60.6f, 0f);
            }
            plan.Put("panneau", 48f, 24.2f, 180f, SignOf(plan.Area));
            foreach (float x in new[] { 16f, 32f, 64f, 80f }) plan.Put("lampadaire", x, 25.4f, 180f);
            foreach (float x in new[] { 13.7f, 67.6f, 81.6f }) plan.Put("poteau_bois", x, 38.6f, 0f);
            string ride = WoroWoro.File(plan.Area.Parent.Id) ?? "taxi";
            plan.Put("passage_pieton", 37.5f, 32f, 0f).Put(ride, 42.3f, 56f, 180f).Put("passant", 31f, 26.8f, 90f).Put("passante", 78.4f, 37.4f, -90f).Put("passante", 52.4f, 47f, 180f).Put("passant", 63f, 26.8f, 200f)
                .Place("Le carrefour", 40.5f, 37.5f).Place("La grande rue", 14f, 26.5f).Place("Le bas de la rue", 82f, 26.5f).Place("Le haut du quartier", 52.5f, 66f);
            return plan.Build(width, depth, 38.5f, 26.5f);
        }

        static void Land(AreaPlan plan, float x, float y, float yaw, float curb)
        {
            bool isSouth = yaw > 90f;
            plan.Zone(Grass, x - 5.8f, isSouth ? 13f : curb, x + 5.8f, isSouth ? curb : 51f);
            plan.Lot(x, y, yaw, 11.4f, 11.4f, new MapPoint(x, isSouth ? curb + 1.5f : curb - 1.5f));
        }

        static readonly string[] Bars = { "maquis_coude", "maquis_virage", "maquis_manguier", "maquis_pause" }, Snacks = { "garba_minute", "garba_voisin", "garba_tonton" };
        static readonly string[] Shops = { "mandarine", "atn", "bouj" };

        /// <summary>Toujours la même enseigne au même endroit, mais pas la même d'un quartier à l'autre.</summary>
        static string Pick(AreaPlan plan, string[] signs, int offset)
        {
            int sum = offset;
            foreach (char letter in plan.Area.Id) sum += letter;
            return signs[sum % signs.Length];
        }

        /// <summary>L'enseigne au nom du lieu (Outils/enseignes_quartiers.py).</summary>
        static string SignOf(Area area) => "lieu_" + area.Id.Replace('/', '_');

        /// <summary>Pose le bâtiment d'une lettre ; son avant regarde la rue.</summary>
        static void Put(AreaPlan plan, char kind, float x, float y, float yaw)
        {
            // Vers la rue.
            float ahead = yaw > 90f ? 1f : -1f;
            switch (kind)
            {
                case '.': plan.Put("arbre", x, y, x * 7f); break;
                case 'c': plan.Put("cour", x, y, yaw); break;
                case 'i': plan.Put("immeuble_balcons", x, y, yaw); break;
                case 'a': case 'e': case 'h': case 'n': case 's': plan.Put("maison_" + kind, x, y, yaw); break;
                case 'A': case 'C': case 'E': case 'H':
                    // Les plus étroits vont par deux.
                    string block = "immeuble_" + char.ToLowerInvariant(kind);
                    if (kind == 'E') plan.Put(block, x, y, yaw);
                    else plan.Put(block, x - 3.1f, y, yaw).Put(block, x + 3.1f, y, yaw);
                    break;
                case 'J': plan.Put("arbre", x - 3.4f, y + 1f, 20f).Put("palmier_b", x + 3.4f, y - 1f, 100f).Put("banc", x, y + ahead * 3f, yaw); break;
                case 'G': plan.Put("garbadrome", x, y, yaw, Pick(plan, Snacks, 0)).Put("tablee", x - 2.4f, y + ahead * 4.2f, 0f).Put("tablee", x + 2.4f, y + ahead * 4.2f, 180f); break;
                case 'M':
                    plan.Maquis(x, y - ahead * 1.6f, yaw, Pick(plan, Bars, (int)x % 2)).Put("tablee", x - 3f, y + ahead * 4f, 0f).Put("tablee", x + 3f, y + ahead * 4f, 180f)
                        .Put("assise", x - 3.85f, y + ahead * 4f, -90f).Put("assis", x - 2.15f, y + ahead * 4f, 90f);
                    break;
                case 'K':
                    plan.Put("kiosque", x - 4.4f, y + ahead * 2.6f, yaw, "vague").Put("kiosque", x, y + ahead * 2.6f, yaw, Pick(plan, Shops, 0)).Put("kiosque", x + 4.4f, y + ahead * 2.6f, yaw, Pick(plan, Shops, 1));
                    break;
                case 'V': plan.Put("etals_vivres", x, y + ahead * 3.4f, yaw).Put("etals_vivres", x, y - ahead * 2f, yaw).Put("vendeuse", x + 1f, y + ahead * 0.6f, yaw); break;
                case 'P': plan.Put("etals_pagnes", x, y + ahead * 3.4f, yaw).Put("etals_pagnes", x, y - ahead * 2f, yaw).Put("vendeuse", x - 1f, y + ahead * 0.6f, yaw); break;
                case 'T': plan.Put("etals_telephones", x, y + ahead * 3.4f, yaw).Put("cour", x, y - ahead * 3f, yaw); break;
                case 'S': plan.Put("station", x, y, yaw, "petroleo"); break;
                case 'O': plan.Put("chapelle", x, y - ahead * 1.6f, yaw); break;
                case 'B': plan.Put("phare", x, y - ahead * 2f, yaw); break;
                default: throw new ArgumentOutOfRangeException(nameof(kind), kind.ToString());
            }
        }

        /// <summary>Un plan en cours de montage.</summary>
        sealed class AreaPlan
        {
            public readonly Area Area;
            public Ground Ground;
            readonly List<StreetZone> zones = new List<StreetZone>();
            readonly List<StreetProp> props = new List<StreetProp>();
            readonly List<StreetPlace> places = new List<StreetPlace>();
            readonly List<Plot> lots = new List<Plot>();

            public AreaPlan(Area area, Ground ground)
            {
                Area = area;
                Ground = ground;
            }

            public AreaPlan Zone(Ground kind, float minX, float minY, float maxX, float maxY, bool hasLine = false)
            {
                zones.Add(new StreetZone { Ground = kind, MinX = minX, MinY = minY, MaxX = maxX, MaxY = maxY, HasLine = hasLine });
                return this;
            }

            public AreaPlan Round(Ground kind, float x, float y, float radius)
            {
                zones.Add(new StreetZone { Ground = kind, MinX = x - radius, MinY = y - radius, MaxX = x + radius, MaxY = y + radius, IsRound = true });
                return this;
            }

            public AreaPlan Put(string model, float x, float y, float yaw, string sign = null)
            {
                props.Add(new StreetProp { Model = model, X = x, Y = y, Yaw = yaw, Sign = sign });
                return this;
            }

            public AreaPlan Viaduct(DeckKind kind, float width, string sign, params float[] points)
            {
                props.AddRange(StreetDeck.Along(kind, width, sign, points));
                return this;
            }

            public AreaPlan Maquis(float x, float y, float yaw, string sign)
            {
                double angle = yaw * Math.PI / 180;
                return Put("maquis", x, y, yaw, sign).Put("comptoir", x + 2.4f * (float)Math.Sin(angle), y + 2.4f * (float)Math.Cos(angle), yaw);
            }

            public AreaPlan Lot(float x, float y, float yaw, float width, float depth, MapPoint door)
            {
                lots.Add(new Plot { X = x, Y = y, Yaw = yaw, Width = width, Depth = depth, Door = door });
                return this;
            }

            public AreaPlan Place(string name, float x, float y)
            {
                places.Add(new StreetPlace { Name = name, Entrance = new MapPoint(x, y) });
                return this;
            }

            /// <summary>La porte d'un magasin où l'on entre. Elle remplace le repère du même nom, pour que le GPS mène devant.</summary>
            public void Door(string name, float x, float y)
            {
                places.RemoveAll(place => place.Name == name);
                places.Add(new StreetPlace { Name = name, Entrance = new MapPoint(x, y), Use = PlaceUse.EnterShop });
            }

            public Built Build(int width, int depth, float spawnX, float spawnY)
            {
                Atms.Complete(Area.Id, props);
                return new Built { Map = new StreetMap(Area.Id, width, depth, new MapPoint(spawnX, spawnY), Ground, zones, props, places, lots), Lots = lots };
            }
        }
    }
}
