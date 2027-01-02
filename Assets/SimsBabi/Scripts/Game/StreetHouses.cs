using System.Collections.Generic;
using SimsBabi.Core;
using SimsBabi.Core.Online;
using UnityEngine;

namespace SimsBabi.Game
{
    /// <summary>
    /// Les maisons des joueurs, chacune sur sa parcelle : portes fermées et toit posé, vues de la rue. Leurs commerces aussi.
    /// Et leurs immeubles et hôtels, du terrain clôturé au bâtiment fini.
    /// Dans une cité ou un quartier, on voit aussi les chantiers, les maisons à vendre et les terrains vierges.
    /// </summary>
    public sealed class StreetHouses : MonoBehaviour
    {
        const float Overhang = 0.8f;

        /// <summary>Taille des dix bâtiments « commerce_ », la même pour tous (Outils/blender/commerces.py).</summary>
        const float ShopWidth = 10f, ShopDepth = 8f;

        sealed class Built
        {
            public Facade Facade;
            public GameObject Object;
        }

        readonly Dictionary<int, Built> houses = new Dictionary<int, Built>();
        readonly List<int> gone = new List<int>();
        readonly Dictionary<int, GameObject> signs = new Dictionary<int, GameObject>();

        /// <summary>Une boîte aux lettres devant chaque maison (demandé le 2 janvier 2027).</summary>
        readonly Dictionary<int, GameObject> mailboxes = new Dictionary<int, GameObject>();
        StreetView street;
        Shapes shapes;
        IReadOnlyList<Plot> plots;

        /// <summary>Dans un quartier ou une cité : ce que montre chaque parcelle tant que personne ne l'a achetée. Vide ailleurs.</summary>
        readonly List<Facade> unsold = new List<Facade>();
        Color original;
        int shownVersion = -1;
        CivicStreet works;
        FestivalDecor feast;

        public void Initialize(StreetView newStreet, Shapes newShapes)
        {
            street = newStreet;
            shapes = newShapes;
            works = new CivicStreet(street, shapes, transform);
            feast = new FestivalDecor(street, shapes, transform);
            plots = Plots.Of(StreetMap.Of(street.CommuneId));
            original = HouseShell.OriginalPaint(Area.ParentId(street.CommuneId));
            if (!(Abidjan.City.FindPlace(street.CommuneId) is Area area)) return;
            var models = new Dictionary<HousingType, HouseGrid>();
            for (int i = 0; i < area.Lots.Count; i++)
            {
                HouseGrid house = null;
                if (area.Lots[i] is HousingType type && !models.TryGetValue(type, out house)) models.Add(type, house = Facade.Of(World.Plan(type, Fitting.Empty).Grid));
                unsold.Add(new Facade { Plot = i, House = house });
            }
        }

        public void Tick(OnlineClient client)
        {
            if (client.StreetCommuneId == street.CommuneId)
            {
                works.Show(client.StreetWorks);
                feast.Tick(client);
            }
            // Pendant un trajet, les maisons reçues sont déjà celles de l'autre commune.
            if (shownVersion == client.FacadesVersion || client.StreetCommuneId != street.CommuneId) return;
            shownVersion = client.FacadesVersion;
            gone.Clear();
            foreach (int plot in houses.Keys)
                if (ShownAt(client, plot) != houses[plot].Facade) gone.Add(plot);
            foreach (int plot in gone)
            {
                street.ShowHouse(plots[plot], null);
                foreach (MapPoint slot in plots[plot].Slots) street.ShowHouse(PlaceOf(slot), null);
                MeshBuilder.Clear(houses[plot].Object);
                houses.Remove(plot);
            }
            ShowSigns(client);
            ShowMailboxes(client);
            for (int i = 0; i < plots.Count; i++)
            {
                Facade shown = ShownAt(client, i);
                // Largeur nulle : un appartement, déjà dessiné avec son immeuble.
                if (shown == null || houses.ContainsKey(i) || plots[i].Width <= 0f) continue;
                bool isLand = shown.House == null && !shown.IsBusiness && !shown.IsBuilding;
                float height = isLand || shown.Stage <= BuildStage.Foundations ? Worksite.FenceHeight : 0f;
                GameObject house = isLand ? BuildLand(plots[i], shown.Id.Length == 0) : shown.IsBuilding ? BuildBlock(shown, plots[i], out height) : shown.IsCompany ? BuildCompany(shown, plots[i], out height) : shown.IsBusiness ? BuildShop(shown, plots[i]) : Build(shown, plots[i]);
                // Dans une cité, rien n'attendait sur la parcelle, et un terrain vide ne cache personne. Ailleurs, il prend la place d'un bâtiment du décor.
                if (unsold.Count > 0 ? !isLand && shown.Stage > BuildStage.Foundations : true) Show(plots[i], house, height);
                houses.Add(i, new Built { Facade = shown, Object = house });
            }
        }

        /// <summary>Devant chaque maison habitée ou à prendre ; rien devant un commerce, un terrain ou un chantier.</summary>
        void ShowMailboxes(OnlineClient client)
        {
            for (int i = 0; i < plots.Count; i++)
            {
                Facade shown = ShownAt(client, i);
                bool isMine = shown != null && shown.Id == client.PlayerId && !shown.IsBusiness && !shown.IsCompany && !shown.IsBuilding;
                // Une maison du décor, tant qu'une grande maison ne la couvre pas ; sinon celle d'un joueur, ou d'une cité.
                bool isHome = isMine || plots[i].Width > 0f && (shown == null ? !plots[i].IsEstate && IsFree(client, plots, i) : shown.House != null && !shown.IsBusiness && !shown.IsCompany && !shown.IsBuilding);
                if (!mailboxes.TryGetValue(i, out GameObject box))
                {
                    if (!isHome) continue;
                    box = Child(plots[i]);
                    box.name = "Boîte aux lettres";
                    Vector3 place = box.transform.InverseTransformPoint(MailboxAt(plots[i]));
                    shapes.AddModel(box.transform, "boite_lettres", place, 0f);
                    mailboxes.Add(i, box);
                }
                if (box.activeSelf != isHome) box.SetActive(isHome);
            }
        }

        /// <summary>À gauche de la porte, contre la façade : là où est la boîte de cette maison.</summary>
        public static Vector3 MailboxAt(Plot plot)
        {
            Quaternion turn = Quaternion.Euler(0f, plot.Yaw, 0f);
            Vector3 middle = new Vector3(plot.X, 0f, plot.Y), door = Quaternion.Inverse(turn) * (new Vector3(plot.Door.X, 0f, plot.Door.Y) - middle);
            float side = plot.Width / 2f - 0.5f;
            return middle + turn * (plot.Width > 0f ? new Vector3(Mathf.Clamp(door.x - 1.4f, -side, side), 0f, -plot.Depth / 2f - 0.35f) : new Vector3(door.x - 1.3f, 0f, door.z + 0.6f));
        }

        /// <summary>« À vendre » ou « À louer » devant les maisons vides de la commune, tant que personne ne s'y installe.</summary>
        void ShowSigns(OnlineClient client)
        {
            foreach (Dwelling dwelling in Citizens.Of(street.CommuneId))
            {
                if (!dwelling.IsVacant) continue;
                bool isFree = IsFree(client, plots, dwelling.Plot);
                if (!signs.TryGetValue(dwelling.Plot, out GameObject sign))
                {
                    if (!isFree) continue;
                    Plot plot = plots[dwelling.Plot];
                    sign = Child(plot);
                    sign.name = "Panneau";
                    var builder = new MeshBuilder();
                    AddSaleSign(builder, shapes, plot.Width / 2f - 1.3f, -plot.Depth / 2f - 0.15f, 2.2f, dwelling.IsForSale ? "a_vendre" : "a_louer");
                    builder.Build(sign.transform);
                    signs.Add(dwelling.Plot, sign);
                }
                if (sign.activeSelf != isFree) sign.SetActive(isFree);
            }
        }

        /// <summary>Vrai si aucun joueur n'occupe cette parcelle, ni une grande maison posée dessus.</summary>
        public static bool IsFree(OnlineClient client, IReadOnlyList<Plot> plots, int plot) => !client.Facades.ContainsKey(plot) && (plots[plot].CoveredBy < 0 || !client.Facades.ContainsKey(plots[plot].CoveredBy));

        static Plot PlaceOf(MapPoint slot) => new Plot { X = slot.X, Y = slot.Y };

        void Show(Plot plot, GameObject house, float height)
        {
            street.ShowHouse(plot, house, height);
            foreach (MapPoint slot in plot.Slots)
            {
                // Rien à la place des deux bâtiments ordinaires.
                var nothing = new GameObject("Vide");
                nothing.transform.SetParent(house.transform, false);
                street.ShowHouse(PlaceOf(slot), nothing);
            }
        }

        /// <summary>La maison du propriétaire, ou ce qui est à vendre ; null s'il n'y a rien à ajouter au décor.</summary>
        Facade ShownAt(OnlineClient client, int plot) => client.Facades.TryGetValue(plot, out Facade facade) ? facade : plot < unsold.Count ? unsold[plot] : null;

        /// <summary>Un commerce tout fait : son bâtiment, teinté et décoré aux couleurs de son patron.</summary>
        GameObject BuildShop(Facade facade, Plot plot)
        {
            string kindId = facade.BusinessId;
            var decor = new Premises(facade.Id, kindId, facade.Level);
            float scale = Mathf.Min(1f, plot.Width / ShopWidth, plot.Depth / ShopDepth);
            GameObject shop = Child(plot);
            var body = new GameObject("Bâtiment");
            body.transform.SetParent(shop.transform, false);
            body.transform.localScale = Vector3.one * scale;
            body.transform.localPosition = new Vector3(0f, 0f, (ShopDepth * scale - plot.Depth) / 2f);
            shapes.IsPremium = PremiumLight.Covers(street.CommuneId);
            shapes.AddModel(body.transform, "commerce_" + kindId, Vector3.zero, 0f, model => shapes.TintAll(model, PremisesView.ColorOf(decor.Tint)));
            PremisesView.Build(shapes, body.transform, decor);
            shapes.IsPremium = false;
            CompanySign.Build(shapes, body.transform, decor, $"Chez {Protocol.FirstName(facade.Name)}", decor.Logo);
            if (kindId == "lavage") shapes.AddModel(body.transform, "karite", new Vector3(-3.1f, 0.06f, 0.2f), 180f);
            if (kindId == "gbakas")
            {
                shapes.AddModel(body.transform, "gbaka", new Vector3(-3.3f, 0.06f, 0.5f));
                shapes.AddModel(body.transform, "gbaka_b", new Vector3(-0.2f, 0.06f, 0.9f));
            }
            return shop;
        }

        /// <summary>L'entreprise jouée d'un joueur, au bord de sa parcelle : son bâtiment à lui, au niveau où il l'a menée, avec son enseigne.</summary>
        GameObject BuildCompany(Facade facade, Plot plot, out float height)
        {
            height = Worksite.FenceHeight;
            CompanyKind kind = CompanyKind.Find(facade.BusinessId);
            if (kind == null) return BuildLand(plot, false);
            var premises = new Premises(kind, facade.Level, facade.Paint, facade.Look, facade.CompanyId);
            CompanyStage stage = kind.At(facade.Level);
            float scale = Mathf.Min(1f, plot.Width / stage.Width, plot.Depth / stage.Depth);
            height = premises.Top * scale;
            GameObject stand = Child(plot);
            var body = new GameObject("Entreprise");
            body.transform.SetParent(stand.transform, false);
            body.transform.localScale = Vector3.one * scale;
            body.transform.localPosition = new Vector3(0f, 0f, (stage.Depth * scale - plot.Depth) / 2f);
            // Dans les beaux quartiers, ses vitres reflètent le ciel et s'allument la nuit.
            shapes.IsPremium = PremiumLight.Covers(street.CommuneId);
            PremisesView.Build(shapes, body.transform, premises);
            shapes.IsPremium = false;
            CompanySign.Build(shapes, body.transform, premises, facade.Name, facade.Look);
            return stand;
        }

        /// <summary>Taille d'un modèle d'immeuble : ses finitions ont toutes celle du modèle sans numéro.</summary>
        public static PropSize SizeOf(string model)
        {
            int end = model.LastIndexOf('_');
            // Les kiosques portent le nom de leur métier au lieu d'un numéro.
            return StreetModels.SizeOf(end > 0 && (char.IsDigit(model[model.Length - 1]) || model.StartsWith("kiosque_", System.StringComparison.Ordinal)) ? model.Substring(0, end) : model);
        }

        /// <summary>L'immeuble ou l'hôtel d'un joueur, au bord de sa parcelle, à vraie taille s'il y tient. Avant la fin, son chantier.</summary>
        GameObject BuildBlock(Facade facade, Plot plot, out float height)
        {
            height = Worksite.FenceHeight;
            BuildingKind kind = BuildingKind.Find(facade.BuildingId);
            if (kind == null || kind.Models.Length == 0) return BuildLand(plot, false);
            string model = PhoneScreen.ModelOf(kind, facade.Look);
            PropSize size = SizeOf(model);
            float scale = Mathf.Min(1f, plot.Width / size.X, plot.Depth / size.Y), deep = size.Y * scale;
            GameObject block = Child(plot);
            if (facade.Stage != BuildStage.Finished)
            {
                var builder = new MeshBuilder();
                if (facade.Stage > BuildStage.Foundations) height = size.Height * scale;
                Worksite.BuildBlock(builder, shapes, facade.Stage, plot.Width, plot.Depth, size.X * scale, deep, size.Height * scale);
                builder.Build(block.transform);
                return block;
            }
            height = size.Height * scale;
            var body = new GameObject("Bâtiment");
            body.transform.SetParent(block.transform, false);
            body.transform.localScale = Vector3.one * scale;
            body.transform.localPosition = new Vector3(0f, 0f, (deep - plot.Depth) / 2f);
            shapes.IsPremium = PremiumLight.Covers(street.CommuneId);
            shapes.AddModel(body.transform, model, Vector3.zero);
            shapes.IsPremium = false;
            return block;
        }

        /// <summary>Un terrain vierge : quatre piquets, une corde et, s'il est à vendre, le panneau du côté de la rue.</summary>
        GameObject BuildLand(Plot plot, bool isForSale)
        {
            const float height = 0.7f, thickness = 0.09f;
            GameObject land = Child(plot);
            var builder = new MeshBuilder();
            Material wood = shapes.GetMaterial(new Color(0.62f, 0.44f, 0.26f)), cord = shapes.GetMaterial(new Color(0.95f, 0.78f, 0.2f));
            float x = plot.Width / 2f - 0.3f, y = plot.Depth / 2f - 0.3f;
            foreach (float side in new[] { -1f, 1f })
            {
                foreach (float end in new[] { -1f, 0f, 1f })
                {
                    builder.Box(wood, new Vector3(side * x, height / 2f, end * y), new Vector3(thickness, height, thickness));
                    if (end != 0f) builder.Box(cord, new Vector3(0f, height * 0.8f, end * y), new Vector3(2f * x, 0.035f, 0.035f));
                }
                builder.Box(cord, new Vector3(side * x, height * 0.8f, 0f), new Vector3(0.035f, 0.035f, 2f * y));
            }
            if (isForSale) AddSaleSign(builder, shapes, 0f, -y + 0.5f, 3.4f);
            builder.Build(land.transform);
            return land;
        }

        /// <summary>« À vendre », tourné vers la rue et lisible des deux côtés.</summary>
        static void AddSaleSign(MeshBuilder builder, Shapes shapes, float x, float z, float width, string sign = "a_vendre")
        {
            const float bottom = 0.75f;
            float height = Sculptor.SignHeight(sign, width);
            var sculptor = new Sculptor(builder, shapes);
            foreach (float side in new[] { -1f, 1f }) sculptor.Block(Paint.DarkWood, x + side * width * 0.42f, 0f, z, 0.1f, bottom + height, 0.1f);
            sculptor.Block(Paint.White, x, bottom, z - 0.08f, width + 0.08f, height + 0.08f, 0.06f);
            sculptor.Sign(sign, x, bottom + 0.04f + height / 2f, z - 0.12f, width);
        }

        GameObject Child(Plot plot) => Child(transform, plot);

        static GameObject Child(Transform parent, Plot plot)
        {
            var child = new GameObject("Maison");
            child.transform.SetParent(parent, false);
            child.transform.localPosition = new Vector3(plot.X, 0f, plot.Y);
            child.transform.localRotation = Quaternion.Euler(0f, plot.Yaw, 0f);
            return child;
        }

        GameObject Build(Facade facade, Plot plot) => Draw(transform, shapes, facade, plot, original, PremiumLight.Covers(street.CommuneId));

        /// <summary>Une maison vue de la rue, sur sa parcelle. Sert aussi aux photos d'UrImmobilier (Editor/MansionPhotos).</summary>
        public static GameObject Draw(Transform parent, Shapes shapes, Facade facade, Plot plot, Color original, bool isLitAtNight = false)
        {
            HouseGrid grid = facade.House;
            bool isBare = facade.Stage != BuildStage.Finished;
            float minX = float.MaxValue, minY = float.MaxValue, maxX = float.MinValue, maxY = float.MinValue;
            foreach (Cell cell in grid.Floors)
            {
                minX = Mathf.Min(minX, cell.X - 0.5f);
                maxX = Mathf.Max(maxX, cell.X + 0.5f);
                minY = Mathf.Min(minY, cell.Y - 0.5f);
                maxY = Mathf.Max(maxY, cell.Y + 0.5f);
            }
            bool isEstate = plot.IsEstate && facade.Look > 0;
            // Un plan dessiné occupe tout son terrain, avec son bassin à sa vraie place : c'est le terrain que l'on cale, pas les murs.
            Cell? pool = Mansions.PoolOfLook(facade.Look);
            if (isEstate && pool != null) minX = -0.6f;
            // Sur une grande parcelle, la maison est à vraie taille, au fond de son jardin et à gauche de sa piscine.
            float scale = isEstate ? 1f : Mathf.Min(1f, Mathf.Min(plot.Width / (maxX - minX + Overhang), plot.Depth / (maxY - minY + Overhang)));

            GameObject house = Child(parent, plot);
            Vector3 corner = isEstate ? new Vector3(EstateGarden.Side - plot.Width / 2f - minX, 0f, EstateGarden.Front - plot.Depth / 2f - minY)
                : new Vector3(-(minX + maxX) / 2f * scale, 0f, (Overhang / 2f - minY) * scale - plot.Depth / 2f);
            if (isEstate) new EstateGarden(house.transform, shapes, facade.Look, plot.Width, plot.Depth).Build(grid, corner, corner.x + maxX, corner.z + minY, corner.x + FrontDoorOf(grid), facade.Pool, pool);
            for (int level = 0; level <= grid.HighestLevel; level++)
            {
                var builder = new MeshBuilder();
                var shell = new HouseShell(builder, shapes, grid, original) { IsClosed = true, IsBare = isBare, IsLitAtNight = isLitAtNight };
                if (facade.Look > 0)
                {
                    shell.Outside = EstateGarden.PaintOf(facade.Look);
                    shell.Joinery = EstateGarden.JoineryOf(facade.Look);
                    if (!isBare) EstateGarden.Dress(builder, shapes, facade.Look, grid, level, FrontDoorOf(grid));
                }
                if (isBare && level == 0) Worksite.Build(builder, grid, facade.Stage, shapes);
                if (facade.Stage >= BuildStage.Walls)
                    foreach (WallEdge edge in grid.Walls)
                    {
                        if (edge.Level != level) continue;
                        shell.AddWall(edge, false);
                        if (level < grid.HighestLevel && grid.LookOf(edge).Kind != WallKind.Rail) MansionParts.AddSlab(builder, shapes, edge, facade.Look > 0 ? EstateGarden.TrimOf(facade.Look) : (Color?)null);
                    }
                // Une terrasse se voit d'en face : son sol ferme la maison du dessous.
                if (level > 0 && !isBare) shell.AddFloors(level);
                if (level > 0 && !isBare && pool != null) EstateGarden.AddOverhangs(builder, shapes, facade.Look, grid, level);
                if (!isBare) shell.AddRoof(level);
                var floor = new GameObject("Niveau");
                floor.transform.SetParent(house.transform, false);
                floor.transform.localScale = Vector3.one * scale;
                // La façade vient au bord de la parcelle, côté rue.
                floor.transform.localPosition = corner + Vector3.up * (level * Shapes.StoreyHeight * scale);
                builder.Build(floor.transform);
            }
            if (facade.Id.Length == 0)
            {
                // À côté de la porte, au bord du trottoir.
                var sign = new MeshBuilder();
                AddSaleSign(sign, shapes, plot.Width / 2f - 1.3f, -plot.Depth / 2f + 0.2f, 2f);
                sign.Build(house.transform);
            }
            return house;
        }

        /// <summary>La porte la plus proche de la rue, le long de la façade.</summary>
        static float FrontDoorOf(HouseGrid grid)
        {
            float x = 0f, nearest = float.MaxValue;
            foreach (WallEdge edge in grid.Walls)
            {
                if (edge.Level != 0 || edge.Vertical || edge.Y >= nearest || grid.LookOf(edge).Kind != WallKind.Door) continue;
                nearest = edge.Y;
                x = edge.X;
            }
            return x;
        }
    }
}
