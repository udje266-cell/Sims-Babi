using SimsBabi.Core;
using SimsBabi.Core.Online;
using UnityEngine;

namespace SimsBabi.Game
{
    /// <summary>UrImmobilier : le terrain, puis le chantier étape par étape.</summary>
    public sealed partial class PhoneScreen
    {
        /// <summary>« Murs, prêt dans 1 j 4 h », ou ce que le joueur peut faire.</summary>
        string SiteState => world.IsBuilding ? $"{Works.Label(world.NextStage)}, prêt dans {TimeLeft(world.WorksUntil - world.Clock.TotalMinutes)}"
            : world.SiteStage == BuildStage.Finished ? "Finie, tu peux emménager" : $"À lancer : {Works.Label(world.NextStage).ToLowerInvariant()}";

        void ShowLandPrice(float y)
        {
            int all = Works.Spent(offer.Commune, offer.Type, BuildStage.Finished), whole = Estate.Price(offer.Commune, offer.Type, false);
            PriceLine(ref y, "Terrain", Ui.Money(offer.Price), Ui.GoldEdge, Ui.Body);
            PriceLine(ref y, "Travaux, en 4 fois", Ui.Money(all - offer.Price));
            PriceLine(ref y, "Tout compris", Ui.Money(all));
            PriceLine(ref y, "Moins cher de", Ui.Money(whole - all), Ui.Gain);
            OfferButtons("Acheter", world.WhyCannotBuyLand(offer.Commune, offer.Type), () => Go(ShowLandConfirm));
        }

        void ShowLandConfirm() => Confirm("Acheter ce terrain ?", $"{ShortLabel(offer.Type)} à construire, {OfferPlace}", offer.Price,
            "Tu gardes ton logement pendant les travaux. Ils durent cinq jours de jeu, et chaque étape se paie avant de commencer.", "Acheter", () => client.Do(offer.Lot != null ? ActionKind.BuyLot : ActionKind.BuyLand, offer.Lot != null ? offer.Lot.Id : offer.Commune.Id, (int)offer.Type));

        void ShowSellLandConfirm() => Confirm("Vendre le terrain ?", $"{ShortLabel(world.SiteHousing)}, {world.SiteCommune.Name}", world.SiteResale,
            "L'agence reprend le terrain et les travaux déjà payés, un peu moins cher.", "Vendre", () => client.Do(ActionKind.SellLand));

        void ShowMoveInConfirm() => Confirm("Emménager ?", $"{ShortLabel(world.SiteHousing)}, {world.SiteCommune.Name}", 0,
            world.IsOwner ? $"L'agence reprend ton logement actuel pour {Ui.Money(world.HomeResale)}. Tes meubles y sont revendus." : "Tes meubles actuels sont revendus et ta caution t'est rendue.",
            "Emménager", () => client.Do(ActionKind.MoveIn));

        void ShowSite()
        {
            if (!world.HasSite)
            {
                Back();
                return;
            }
            Head("Mon chantier", EstateColor);
            float y = TitleHeight;
            BuildStage done = world.SiteStage;
            Ui.Picture(page, new Rect(Pad, y, Column, 214f), done == BuildStage.Finished ? PhotoOf(world.SiteHousing, false) : $"chantier_{(int)done}");
            y += 222f;
            Ui.Label(page, new Rect(Pad + 6f, y, Column, 44f), $"{ShortLabel(world.SiteHousing)}, {(world.SiteLot != null ? world.SiteLot.Area.Name : world.SiteCommune.Name)}", Ui.Heading);
            y += 50f;
            for (var stage = BuildStage.Land; stage <= BuildStage.Finished; stage++)
            {
                bool isDone = stage <= done, isNow = world.IsBuilding && stage == world.NextStage;
                string state = isDone ? "Fait" : isNow ? TimeLeft(world.WorksUntil - world.Clock.TotalMinutes) : Ui.Money(Works.Price(world.SiteCommune, world.SiteHousing, stage));
                if (isDone) Ui.Icon(page, new Rect(Pad + 6f, y + 5f, 30f, 30f), "ok", Ui.Gain);
                else if (isNow) Ui.Icon(page, new Rect(Pad + 6f, y + 5f, 30f, 30f), "horloge", Ui.GoldEdge);
                Ui.Label(page, new Rect(Pad + 48f, y, Column - 60f, 40f), Works.Label(stage), Ui.Small, isDone || isNow ? Color.white : Ui.Muted);
                Ui.Label(page, new Rect(Pad + 48f, y, Column - 60f, 40f), state, Ui.Small, isDone ? Ui.Gain : isNow ? Ui.GoldEdge : Ui.Muted, TextAnchor.MiddleRight);
                y += 42f;
            }

            float bottom = Height - 2f * Edge - StatusHeight - Ui.Touch - 14f, half = (Column - 10f) / 2f;
            bool isFinished = done == BuildStage.Finished;
            string problem = isFinished ? world.WhyCannotMoveIn() : world.IsBuilding ? null : world.WhyCannotBuild();
            if (problem != null) Ui.Label(page, new Rect(Pad + 6f, y + 2f, Column - 12f, 40f), problem, Ui.Small, Ui.Warning);
            Ui.Button(page, new Rect(Pad, bottom - Ui.Touch - 10f, half, Ui.Touch), "Voir", Ui.Card, () =>
            {
                frame.gameObject.SetActive(false);
                onTour(World.PlanSite(world.SiteHousing, done, world.SiteCommune), $"{ShortLabel(world.SiteHousing)}, {world.SiteCommune.Name}");
            }, Ui.Body);
            Ui.Button(page, new Rect(Pad + half + 10f, bottom - Ui.Touch - 10f, half, Ui.Touch), "Vendre", Ui.Card, () => Go(ShowSellLandConfirm), Ui.Body);
            if (isFinished) Ui.Button(page, new Rect(Pad, bottom, Column, Ui.Touch), "Emménager", problem == null ? Ui.Accent : Ui.Disabled, problem == null ? () => Go(ShowMoveInConfirm) : (System.Action)null, Ui.Body);
            else if (world.IsBuilding) Ui.Button(page, new Rect(Pad, bottom, Column, Ui.Touch), "Les maçons travaillent", Ui.Disabled, null, Ui.Body);
            else
                Ui.Button(page, new Rect(Pad, bottom, Column, Ui.Touch), $"{Works.Label(world.NextStage)}, {Ui.Money(world.NextStagePrice)}", problem == null ? Ui.Accent : Ui.Disabled,
                    problem == null ? () => client.Do(ActionKind.Build) : (System.Action)null, Ui.Body);
        }
    }
}
