using SimsBabi.Core;
using SimsBabi.Core.Online;
using UnityEngine;
using UnityEngine.UI;

namespace SimsBabi.Game
{
    /// <summary>UriMotor : acheter ou louer une voiture de prestige.</summary>
    public sealed partial class PhoneScreen
    {
        static readonly Color MotorColor = new Color(0.11f, 0.11f, 0.13f);
        readonly CarPicture cars;
        CarModel luxury;
        int luxuryColor;

        void Photo(Transform parent, Rect area, Texture picture)
        {
            var image = Ui.Place(Ui.Rect(parent, "Photo"), area).gameObject.AddComponent<RawImage>();
            image.texture = picture;
            image.raycastTarget = false;
        }

        void ShowMotor()
        {
            Head("UriMotor");
            const float height = 134f, wide = 178f;
            RectTransform list = List(4f, CarModel.Prestige.Length * height);
            for (int i = 0; i < CarModel.Prestige.Length; i++)
            {
                CarModel model = CarModel.Prestige[i];
                Fleet.Vehicle about = Fleet.Vehicles[model.Id];
                Image row = Ui.Box(list, new Rect(Pad, i * height, Column, height - 8f), Ui.Card);
                Ui.MakeClickable(row, () =>
                {
                    luxury = model;
                    luxuryColor = world.Garage.Car == model ? world.Garage.Color : 0;
                    Go(ShowLuxury);
                });
                Photo(row.transform, new Rect(6f, 7f, wide, 112f), cars.Small(model.Id));
                float left = wide + 14f, column = Column - left - 10f;
                Ui.Label(row.transform, new Rect(left, 4f, column, 34f), about.Brand, Ui.Small, Ui.Muted);
                Ui.Fit(Ui.Label(row.transform, new Rect(left, 36f, column, 42f), about.Name, Ui.Body));
                bool isMine = world.Garage.Car == model, isOther = !isMine && OwnsAside(model);
                Ui.Label(row.transform, new Rect(left, 80f, column, 38f), isMine && world.Garage.IsRented ? "Louée" : isMine || isOther ? "À toi" : Ui.Money(model.Price), Ui.Small, isMine || isOther ? Ui.Gain : Ui.GoldEdge);
            }
        }

        /// <summary>Elle fait partie de ses autres voitures.</summary>
        bool OwnsAside(CarModel model)
        {
            foreach (SaveData.CarState car in world.Garage.Others)
                if (car.car == model.Id) return true;
            return false;
        }

        void ShowLuxury()
        {
            Fleet.Vehicle about = Fleet.Vehicles[luxury.Id];
            Head(about.Brand);
            float y = TitleHeight;
            Photo(page, new Rect(Pad, y, Column, 206f), cars.Large(luxury.Id, luxuryColor));
            y += 206f;
            Ui.Label(page, new Rect(Pad + 6f, y, Column, 44f), about.Name, Ui.Heading);
            Ui.Label(page, new Rect(Pad + 6f, y + 44f, Column, 38f), $"{luxury.Seats} places, {luxury.KilometersPerHour} km/h", Ui.Small, Ui.Muted);
            Ui.Label(page, new Rect(Pad + 6f, y + 44f, Column - 12f, 38f), about.Colors[luxuryColor].Name, Ui.Small, null, TextAnchor.MiddleRight);
            y += 86f;

            const float dot = 46f, line = 62f;
            const int across = 4;
            for (int i = 0; i < about.Colors.Length; i++)
            {
                int pick = i;
                Image area = Ui.Box(page, new Rect(Pad + i % across * Column / across, y + i / across * line, Column / across, line), Color.clear);
                var middle = new Rect((Column / across - dot) / 2f, (line - dot) / 2f, dot, dot);
                // Un liseré partout : une peinture noire se perdrait sur la page.
                float edge = i == luxuryColor ? 5f : 2f;
                Ui.Box(area.transform, new Rect(middle.x - edge, middle.y - edge, dot + 2f * edge, dot + 2f * edge), i == luxuryColor ? Ui.Accent : Ui.Muted, "_rond");
                Ui.Box(area.transform, middle, about.Colors[i].Color, "_rond");
                Ui.MakeClickable(area, () =>
                {
                    luxuryColor = pick;
                    Draw();
                });
            }
            y += 2f * line + 6f;

            Garage garage = world.Garage;
            PriceLine(ref y, "Prix", Ui.Money(luxury.Price), Ui.GoldEdge, Ui.Body);
            PriceLine(ref y, "Location, par jour", Ui.Money(luxury.RentPrice));
            float bottom = Height - 2f * Edge - StatusHeight - Ui.Touch - 14f, half = (Column - 10f) / 2f;
            bool isMine = garage.Car == luxury;
            int deal = CarLoan.Encode(luxuryColor, false, 0, 0);
            string noRent = garage.WhyCannotRent(luxury), noSale = garage.WhyCannotBuy(luxury, deal);
            // La raison qui bloque l'achat, sauf si c'est sa voiture.
            string note = !isMine && OwnsAside(luxury) ? "Elle est à toi." : isMine ? garage.IsRented ? "Louée. Un jour de plus ?" : "Elle est à toi." : noSale;
            if (note != null) Ui.Label(page, new Rect(Pad + 6f, y, Column - 12f, bottom - y - 4f), note, Ui.Small, isMine ? Ui.Gain : Ui.Warning, TextAnchor.UpperLeft);
            Ui.Button(page, new Rect(Pad, bottom, half, Ui.Touch), "Louer", noRent == null ? Ui.Card : Ui.Disabled, noRent == null ? () => Go(ShowLuxuryRent) : (System.Action)null, Ui.Body);
            Ui.Button(page, new Rect(Pad + half + 10f, bottom, half, Ui.Touch), "Acheter", noSale == null ? Ui.Accent : Ui.Disabled, noSale == null ? () => Go(ShowLuxurySale) : (System.Action)null, Ui.Body);
        }

        string LuxuryLabel => $"{Fleet.Vehicles[luxury.Id].Name}, {Fleet.Vehicles[luxury.Id].Colors[luxuryColor].Name.ToLowerInvariant()}";

        void ShowLuxurySale() => Confirm("Acheter cette voiture ?", LuxuryLabel, luxury.Price, "Elle se paie en une fois. Elle t'attend ensuite dans la rue, avec un demi-plein.", "Acheter",
            () => client.Do(ActionKind.BuyCar, luxury.Id, CarLoan.Encode(luxuryColor, false, 0, 0)), ShowMotor);

        void ShowLuxuryRent() => Confirm("Louer cette voiture ?", LuxuryLabel, luxury.RentPrice, "Pour une journée de jeu, soit 48 minutes. L'essence est à ta charge.", "Louer",
            () => client.Do(ActionKind.RentCar, luxury.Id, luxuryColor), ShowMotor);
    }
}
