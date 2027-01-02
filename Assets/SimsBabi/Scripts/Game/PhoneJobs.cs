using System;
using System.Collections.Generic;
using System.Linq;
using SimsBabi.Core;
using SimsBabi.Core.Online;
using UnityEngine;
using UnityEngine.UI;

namespace SimsBabi.Game
{
    /// <summary>UriJob : les offres d'emploi, ce qu'elles paient et ce qu'elles demandent. Les métiers illégaux n'y passent pas d'annonce.</summary>
    public sealed partial class PhoneScreen
    {
        static readonly Color JobsColor = new Color(0.01f, 0.41f, 0.63f);
        Job posting;
        bool allJobs;

        /// <summary>Ce qui ferme une offre, en deux mots ; null si l'on peut postuler.</summary>
        string LackFor(Job job) => world.WhyCannotTake(job) is not { } problem ? null
            : (job.Craft == null || world.Skills.Level(job.Craft.Value) >= job.CraftLevel) && world.Funds < job.Investment ? $"Il te manque {Ui.Money(job.Investment - world.Funds)}" : problem;

        int PayOf(Job job) => world.PayFor(job, world.Job == job ? world.JobLevel : 1);

        void ShowOffers()
        {
            Head("UriJob");
            float half = (Column - 10f) / 2f, y = 0f;
            const float height = 118f;
            for (int i = 0; i < 2; i++)
            {
                bool all = i == 1, isHere = all == allJobs;
                Ui.Button(page, new Rect(Pad + i * (half + 10f), TitleHeight, half, 76f), all ? "Toutes" : "Pour moi", isHere ? Ui.Accent : Ui.Card, () =>
                {
                    allJobs = all;
                    Draw();
                }, Ui.Body);
            }

            // Les mieux payées d'abord ; dans « Toutes », celles qui restent fermées viennent après.
            List<Job> jobs = Job.All.Where(job => !job.IsIllegal && job != world.Job && (allJobs || world.WhyCannotTake(job) == null))
                .OrderBy(job => world.WhyCannotTake(job) != null).ThenBy(job => (world.WhyCannotTake(job) != null ? 1 : -1) * PayOf(job)).ToList();
            bool hasOffers = client.CompanyOffers.Count > 0;
            RectTransform list = List(86f, (jobs.Count + (world.Job != null ? 1 : 0) + (hasOffers ? 1 : 0)) * height + (jobs.Count == 0 ? 120f : 10f));

            Image Line(string picture, string title, string detail, string value, Color? tint, Action onClick, Color? background = null)
            {
                Image row = Ui.Box(list, new Rect(Pad, y, Column, height - 8f), background ?? Ui.Card);
                Ui.MakeClickable(row, onClick);
                Ui.Picture(row.transform, new Rect(10f, 17f, 76f, 76f), picture);
                float left = 98f, wide = Column - left - 12f;
                Ui.Fit(Ui.Label(row.transform, new Rect(left, 6f, wide, 38f), title, Ui.Body));
                Ui.Fit(Ui.Label(row.transform, new Rect(left, 42f, wide, 32f), detail, Ui.Small, tint ?? Ui.Muted));
                Ui.Label(row.transform, new Rect(left, 72f, wide, 34f), value, Ui.Small, Ui.Gain);
                y += height;
                return row;
            }

            if (world.Job != null) Line(Sheet.PictureOf(world.Job), world.Job.Name, "Ton poste", $"{Ui.Money(PayOf(world.Job))} par mois", Ui.GoldEdge, () => Open(world.Job));
            // Un joueur qui a son entreprise t'a proposé un contrat.
            if (hasOffers) Line("travail", "Offres de joueurs", "Une entreprise veut t'embaucher", $"{client.CompanyOffers.Count} à lire", null, () => Go(ShowBusinesses));
            foreach (Job job in jobs)
            {
                Job one = job;
                string lack = LackFor(one);
                Line(Sheet.PictureOf(one), one.Name, lack ?? $"{world.City.Find(one.CommuneId).Name}, {one.StartHour}h-{one.EndHour}h", $"{Ui.Money(PayOf(one))} par mois", lack != null ? Ui.Warning : (Color?)null, () => Open(one));
            }
            if (jobs.Count == 0) Ui.Label(list, new Rect(Pad, y, Column, 110f), "Rien d'ouvert pour l'instant. Regarde « Toutes » : chaque offre dit ce qui te manque.", Ui.Small, Ui.Muted, TextAnchor.MiddleCenter);

            void Open(Job job)
            {
                posting = job;
                Go(ShowPosting);
            }
        }

        void ShowPosting()
        {
            Job job = posting;
            Head("Offre d'emploi");
            float y = TitleHeight;
            Ui.Picture(page, new Rect((Inside - 80f) / 2f, y, 80f, 80f), Sheet.PictureOf(job));
            y += 84f;
            PaperCard.Shrink(Ui.Label(page, new Rect(Pad, y, Column, 48f), job.Name, Ui.Heading, null, TextAnchor.MiddleCenter));
            y += 56f;
            int pay = PayOf(job), fare = 2 * world.City.Fare(world.Commune.Id, job.CommuneId);
            PriceLine(ref y, "Par mois", Ui.Money(pay), Ui.Gain, Ui.Body);
            PriceLine(ref y, "Soit, par jour réel", Ui.Money(pay * GameClock.DaysPerRealDay / GameClock.DaysPerMonth));
            PriceLine(ref y, "Payé", job.PaidDaily ? "Chaque soir" : $"Toutes les {GameClock.PaydayLength}");
            PriceLine(ref y, "Lieu", world.City.Find(job.CommuneId).Name);
            PriceLine(ref y, "Horaires", $"{job.StartHour}h-{job.EndHour}h");
            PriceLine(ref y, "Trajet, par journée", fare > 0 ? Ui.Money(fare) : "Gratuit", fare > 0 ? Ui.Warning : Ui.Gain);
            if (job.Investment > 0) PriceLine(ref y, "Mise de départ", Ui.Money(job.Investment), Ui.Warning);
            if (job.ExamFee > 0) PriceLine(ref y, "Concours", $"{Ui.Money(job.ExamFee)}, {world.ExamChance * 100:0} % de chances", Ui.Warning);

            bool isMine = world.Job == job;
            string lack = isMine ? null : LackFor(job);
            float bottom = Height - 2f * Edge - StatusHeight - Ui.Touch - 14f;
            bool isEarned = Promotion.IsEarned(job);
            float half = (Column - 10f) / 2f;
            Ui.Button(page, new Rect(Pad, y + 6f, isEarned ? half : Column, 72f), isEarned ? "À faire" : "Ce qu'il faut faire", Ui.Card, () => Go(ShowDuties), Ui.Small, "travail");
            if (isEarned) Ui.Button(page, new Rect(Pad + half + 10f, y + 6f, half, 72f), "Échelons", Ui.Card, () => Go(ShowCareer), Ui.Small, "trophee");
            y += 84f;
            string note = isMine ? CareerLine(job)
                : lack != null ? $"{lack}.{WayTo(job)}" : world.Job != null ? $"Tu quitteras ton poste : {world.Job.Name}." : "Tu remplis toutes les conditions.";
            Ui.Fit(Ui.Label(page, new Rect(Pad + 6f, y + 4f, Column - 12f, bottom - y - 10f), note, Ui.Small, lack != null ? Ui.Warning : isMine || world.Job == null ? Ui.Gain : Ui.Muted, TextAnchor.UpperLeft));
            if (isMine)
            {
                Ui.Button(page, new Rect(Pad, bottom, Column, Ui.Touch), "Quitter ce travail", Ui.Card, () => Go(() => Confirm("Quitter ton travail ?", job.Name, PayOf(job), "C'est ton salaire du mois. Les journées déjà faites te seront payées.", "Quitter",
                    () => client.Do(ActionKind.QuitJob), ShowOffers, true)), Ui.Body);
                return;
            }
            Ui.Button(page, new Rect(Pad, bottom, Column, Ui.Touch), job.ExamFee > 0 ? "Passer le concours" : "Postuler", lack == null ? Ui.Accent : Ui.Disabled, lack != null ? (Action)null : () =>
            {
                client.Do(ActionKind.TakeJob, job.Id);
                BackTo(ShowOffers);
            }, Ui.Body);
        }

        /// <summary>« Brigadier. Encore 4 missions avant « Sergent ». »</summary>
        string CareerLine(Job job)
        {
            string title = Promotion.TitleOf(job, world.JobLevel);
            if (!Promotion.IsEarned(job)) return $"Ton poste, échelon {world.JobLevel} sur {Job.MaxLevel}.";
            if (world.JobLevel >= Job.MaxLevel) return $"{title}, tout en haut de l'échelle.";
            int left = Math.Max(1, Promotion.MissionsFor(world.JobLevel) - world.Merits);
            return $"{title}. Encore {Plural(left, "mission", "missions")} avant « {Promotion.TitleOf(job, world.JobLevel + 1)} ».";
        }

        /// <summary>Les cinq échelons du métier : le titre, ce que l'on y fait, ce que l'on y gagne, et où l'on en est.</summary>
        void ShowCareer()
        {
            Job job = posting;
            bool isMine = world.Job == job;
            Head("Échelons");
            RectTransform list = List(0f, 100f);
            float y = 0f;
            Text lead = Ui.Label(list, new Rect(Pad + 6f, y, Column - 12f, 40f), "On monte en réussissant ses missions soi-même, jusqu'à la question.", Ui.Small, Ui.Muted, TextAnchor.UpperLeft);
            y += Tall(lead) + 12f;
            for (int level = 1; level <= Job.MaxLevel; level++)
            {
                bool isHere = isMine && world.JobLevel == level, isNext = level < Job.MaxLevel;
                Image card = Ui.Box(list, new Rect(Pad, y, Column, 100f), isHere ? Ui.GoldEdge : Ui.Card);
                Ui.Badge(card.transform, new Rect(12f, 12f, 40f, 40f), level.ToString(), isHere || isMine && level < world.JobLevel ? Ui.Accent : Ui.Muted);
                Ui.Fit(Ui.Label(card.transform, new Rect(62f, 10f, Column - 74f, 44f), Promotion.TitleOf(job, level), Ui.Body));
                Text duty = Ui.Label(card.transform, new Rect(14f, 58f, Column - 28f, 40f), Promotion.DutyAt(level), Ui.Small, Ui.Muted, TextAnchor.UpperLeft);
                float tall = 58f + Tall(duty) + 6f;
                Ui.Label(card.transform, new Rect(14f, tall, Column - 28f, 34f), $"{Ui.Money(world.PayFor(job, level))} par mois", Ui.Small, Ui.Gain);
                tall += 38f;
                int all = Promotion.MissionsFor(level);
                if (isHere && isNext)
                {
                    Ui.Label(card.transform, new Rect(14f, tall, Column - 28f, 34f), $"{world.Merits} sur {Plural(all, "mission", "missions")}", Ui.Small);
                    Ui.Bar(card.transform, new Rect(14f, tall + 38f, Column - 28f, 10f), Mathf.Clamp01(world.Merits / (float)all), Color.white);
                    tall += 54f;
                }
                else if (isNext && !(isMine && level < world.JobLevel))
                {
                    Ui.Label(card.transform, new Rect(14f, tall, Column - 28f, 34f), $"{Plural(all, "mission", "missions")} pour monter", Ui.Small, Ui.Muted);
                    tall += 38f;
                }
                card.rectTransform.sizeDelta = new Vector2(Column, tall + 6f);
                y += tall + 16f;
            }
            list.sizeDelta = new Vector2(list.sizeDelta.x, y + 10f);

            static float Tall(Text label)
            {
                float tall = Mathf.Max(34f, label.preferredHeight);
                label.rectTransform.sizeDelta = new Vector2(label.rectTransform.sizeDelta.x, tall);
                return tall;
            }
        }

        /// <summary>Le métier en une phrase, puis ce qu'il faut faire, pas à pas.</summary>
        void ShowDuties()
        {
            Job job = posting;
            Head(job.Name);
            List<string> steps = JobGuide.Steps(job, world.Job == job, Duty.Of(job) == DutyKind.Law && client.Town == Town.Youth ? DutyKind.None : Duty.Of(job));
            RectTransform list = List(0f, 100f);
            float y = 0f;
            Write(JobGuide.Of(job), 0f, Ui.Muted);
            for (int i = 0; i < steps.Count; i++)
            {
                Ui.Badge(list, new Rect(Pad, y, 40f, 40f), (i + 1).ToString(), Ui.Accent);
                Write(steps[i], 52f, Color.white);
            }
            list.sizeDelta = new Vector2(list.sizeDelta.x, y + 10f);

            void Write(string text, float left, Color color)
            {
                Text label = Ui.Label(list, new Rect(Pad + left, y + 4f, Column - left - 6f, 40f), text, Ui.Small, color, TextAnchor.UpperLeft);
                float tall = label.preferredHeight;
                label.rectTransform.sizeDelta = new Vector2(label.rectTransform.sizeDelta.x, tall);
                y += Mathf.Max(40f, tall) + 18f;
            }
        }

        /// <summary>Comment ouvrir une offre fermée.</summary>
        string WayTo(Job job) =>
            job.NeedsLicence && !world.Garage.HasLicence ? " Il se passe dans la rue, avec une voiture."
            : job.Field != null && world.LevelIn(job.Field) < job.Required || job.Field == null && !world.HasLevel(job.Required) ? " Inscris-toi chez toi : Travail, puis Études."
            : job.Craft != null && world.Skills.Level(job.Craft.Value) < job.CraftLevel ? " " + Sheet.AdviceFor(job.Craft.Value) : "";
    }
}
