using System;
using System.Collections.Generic;
using SimsBabi.Core.Online;
using UnityEngine;
using UnityEngine.UI;

namespace SimsBabi.Game
{
    /// <summary>
    /// La rubrique « Entreprise » de la mairie : choisir un genre, seul ou en société, puis le nom et le logo.
    /// L'onglet n'existe que pour qui n'a pas d'entreprise. Le nom et l'argent se vérifient sur le serveur.
    /// </summary>
    public sealed partial class CivicPanel
    {
        const float Field = Ui.Touch;

        CompanyKind firm = CompanyKind.All[0];
        bool isSociety, isNaming;
        string firmName = "", firstWord = "", secondWord = "";
        int logoIcon, logoColor, firstKind;
        const int KindsShown = 3;

        /// <summary>Le nom sur l'enseigne d'essai et le bouton suivent ce que l'on tape, sans refaire la page : le clavier resterait fermé.</summary>
        Text signName;
        GameObject payButton, nameHint;

        bool HasCompany => client.MyCompany.Id.Length > 0;

        /// <summary>Avant la réponse du serveur, on ne sait pas encore s'il en a une.</summary>
        bool MayFound => client.CompanyVersion > 0 && !HasCompany;

        /// <summary>Le nom composé, chez ceux qui n'écrivent pas librement ; sinon le nom tapé.</summary>
        string FullName => client.MayWrite ? firmName.Trim() : firstWord.Length > 0 && secondWord.Length > 0 ? $"{firstWord} {secondWord}" : "";
        bool IsNamed => client.MayWrite ? FullName.Length >= Company.MinName && FullName.IndexOf('|') < 0 : FullName.Length > 0;

        /// <summary>Tout ce qui refait la rubrique. Le nom n'y est pas, ni l'heure : on tape tranquille.</summary>
        string FirmState => $"entreprise {client.CivicVersion == versionBefore} {firm.Id} {firstKind} {isSociety} {isNaming} {logoIcon} {logoColor} {client.MayWrite} {HasCompany} {FirmProblem} {choice?.Title} {IsBusy}";

        void ForgetFirm()
        {
            firm = CompanyKind.All[0];
            isSociety = isNaming = false;
            firstKind = 0;
            firmName = firstWord = secondWord = "";
            logoIcon = logoColor = 0;
        }

        /// <summary>Ce qui bloque déjà, dit avant de remplir ; le serveur a le dernier mot.</summary>
        string FirmProblem
        {
            get
            {
                Core.World world = client.World;
                if (world.Law.RecordDaysLeft > 0) return $"Casier judiciaire : encore {world.Law.RecordDaysLeft} jours de jeu.";
                if (!world.Wave.IsOpen) return "Il te faut un compte La Vague : achète un téléphone et une puce.";
                if (world.Wave.IsBlocked) return "Ton compte La Vague est bloqué.";
                int cost = Company.CreationCost(firm, isSociety);
                return world.Wave.CanPay(cost) ? "" : $"Il te faut {Ui.Money(cost)} sur La Vague. Tu as {Ui.Money(world.Wave.Total)}.";
            }
        }

        void BuildFirm()
        {
            if (HasCompany) BuildFounded();
            else if (isNaming) BuildNaming();
            else BuildKinds();
        }

        // ---------------------------------------------------------------- Le genre

        void BuildKinds()
        {
            const float tall = 382f;
            float inside = width - 2f * Pad, arrow = Ui.Touch * 0.7f, each = (inside - 2f * (arrow + Gap) - (KindsShown - 1) * Gap) / KindsShown, half = (inside - Gap) / 2f, y = Head;
            void Arrow(float x, string icon, int by)
            {
                int next = Mathf.Clamp(firstKind + by, 0, CompanyKind.All.Count - KindsShown);
                Ui.Button(body, new Rect(x, y + (tall - Ui.Touch) / 2f, arrow, Ui.Touch), null, next == firstKind ? Ui.Disabled : Ui.Card, next == firstKind ? (Action)null : () => firstKind = next, Ui.Body, icon);
            }
            Arrow(Pad, "precedent", -KindsShown);
            Arrow(Pad + inside - arrow, "suivant", KindsShown);
            for (int i = 0; i < KindsShown; i++)
            {
                int rank = firstKind + i;
                CompanyKind kind = CompanyKind.All[rank];
                float x = Pad + arrow + Gap + i * (each + Gap), photo = Mathf.Min(176f, (each - 16f) * 0.7619f);
                if (kind == firm) Ui.Outline(body, new Rect(x - 2f, y - 2f, each + 4f, tall + 4f), Ui.Accent);
                Image card = Ui.Box(body, new Rect(x, y, each, tall), kind == firm ? Chosen : Ui.Card);
                Ui.MakeClickable(card, () => firm = kind);
                var image = Ui.Place(Ui.Rect(card.transform, "Photo"), new Rect((each - photo * 1.3125f) / 2f, 8f, photo * 1.3125f, photo)).gameObject.AddComponent<RawImage>();
                image.texture = photos.Building(kind, 1, Premises.Encode(kind.IsTech ? Premises.Techno : (rank * 3 + 1) % Premises.Techno, (rank * 7 + 2) % Premises.Walls.Length), (byte)(rank % Company.LogoColors), kind.Id);
                image.raycastTarget = false;
                float at = 190f;
                void Line(string words, int size, Color? color = null, float height = 36f)
                {
                    PaperCard.Shrink(Ui.Label(card.transform, new Rect(14f, at, each - 28f, height), words, size, color, TextAnchor.MiddleCenter));
                    at += height;
                }
                Line(kind.Name, Ui.Body, null, 40f);
                Line(Ui.Money(kind.Stake), Ui.Heading, null, 46f);
                // Une journée pleine, marchandises payées : ce qu'il reste au plus pour l'équipe et le patron.
                Line($"Au plus {Ui.Money(kind.DayLimit - Company.StockCost(kind.DayLimit))}", Ui.Small, Ui.Gain, 34f);
                Line("par jour de jeu", Ui.Small, Ui.Muted, 32f);
                Line($"{kind.At(1).Seats} personnes", Ui.Small, Ui.Muted, 32f);
            }
            y += tall + 14f;
            Way(Pad, false, "Seul", Company.SoloFee);
            Way(Pad + half + Gap, true, "En société", Company.SocietyFee);
            y += Ui.Touch + 4f;
            Ui.Label(body, new Rect(Pad + 4f, y, inside, 38f), isSociety ? $"Tu peux vendre des parts à {Company.MaxPartners} associés." : "Tu décides de tout et tu gardes tout.", Ui.Small, Ui.Muted);
            Foot("Continuer", FirmProblem, () => isNaming = true);

            void Way(float x, bool society, string label, int fee) =>
                Ui.Tab(body, new Rect(x, y, half, Ui.Touch), $"{label}, {Ui.Money(fee)}", isSociety == society, () => isSociety = society);
        }

        /// <summary>Le total à gauche, le bouton à droite ; ou la raison, à la place des deux.</summary>
        GameObject Foot(string label, string problem, Action onClick)
        {
            const float y = Height - 20f - Ui.Touch;
            float inside = width - 2f * Pad, half = (inside - Gap) / 2f;
            Ui.Label(body, new Rect(Pad + 4f, y, half, 38f), isNaming ? "En tout" : "En tout, avec La Vague", Ui.Small, Ui.Muted);
            Ui.Label(body, new Rect(Pad + 4f, y + 36f, half, 50f), Ui.Money(Company.CreationCost(firm, isSociety)), Ui.Heading);
            var place = new Rect(Pad + half + Gap, y, half, Ui.Touch);
            if (problem.Length == 0) return Ui.Button(body, place, label, Ui.Accent, onClick).gameObject;
            Ui.Label(body, place, problem, Ui.Small, Ui.Warning, TextAnchor.MiddleCenter);
            return null;
        }

        // ---------------------------------------------------------------- Le nom et le logo

        void BuildNaming()
        {
            float inside = width - 2f * Pad, y = Head;
            byte logo = CompanyLogo.Encode(logoIcon, logoColor);
            Transform sign = Ui.Box(body, new Rect(Pad, y, inside, 112f), CompanyLogo.ColorOf(logo)).transform;
            Ui.Icon(sign, new Rect(26f, 22f, 68f, 68f), CompanyLogo.IconOf(logo), Color.white);
            signName = PaperCard.Shrink(Ui.Label(sign, new Rect(118f, 0f, inside - 140f, 112f), "", Ui.Title, Color.white));
            y += 112f + 12f;
            if (client.MayWrite)
            {
                AddNameField(new Rect(Pad, y, inside, Field));
                y += Field + 12f;
            }
            else
            {
                SetPhrases.Explain();
                AddWords(ref y, Company.FirstWords, firstWord, "Premier mot", word => firstWord = word);
                AddWords(ref y, Company.SecondWords, secondWord, "Deuxième mot", word => secondWord = word);
            }
            const int count = Company.LogoIcons;
            // Huit cases à toucher tiennent tout juste sur l'écran le plus étroit.
            float step = Mathf.Min(120f, (inside - Ui.Touch) / (count - 1));
            for (int i = 0; i < count; i++)
            {
                int pick = i;
                var place = new Rect(Pad + i * step, y, Ui.Touch, Ui.Touch);
                Image cell = Ui.Box(body, place, i == logoIcon ? Ui.Accent : Ui.Card);
                Ui.Icon(cell.transform, new Rect(22f, 22f, 48f, 48f), CompanyLogo.Icons[i]);
                Ui.MakeClickable(cell, () => logoIcon = pick);
                var under = new Rect(place.x, y + Ui.Touch + 12f, Ui.Touch, Ui.Touch);
                Image paint = Ui.Box(body, under, CompanyLogo.Colors[i]);
                if (i == logoColor) Ui.Icon(paint.transform, new Rect(24f, 24f, 44f, 44f), "ok", Color.white);
                Ui.MakeClickable(paint, () => logoColor = pick);
            }
            float foot = Height - 20f - Ui.Touch, half = (inside - Gap) / 2f;
            payButton = Foot("Ouvrir", FirmProblem, AskFounding);
            nameHint = payButton == null ? null : Ui.Label(body, new Rect(Pad + half + Gap, foot, half, Ui.Touch), client.MayWrite ? $"Écris un nom, {Company.MinName} lettres au moins" : "Choisis les deux mots", Ui.Small, Ui.Muted, TextAnchor.MiddleCenter).gameObject;
            // Revenir au genre : l'onglet déjà ouvert le fait aussi, mais personne ne le devine.
            Ui.Button(body, new Rect(Pad + half - 170f, foot, 160f, Ui.Touch), "Revenir", Ui.Card, () => isNaming = false, Ui.Small);
            ShowName();
        }

        void ShowName()
        {
            string name = FullName;
            signName.text = name.Length > 0 ? name : "Ton enseigne";
            if (payButton == null) return;
            payButton.SetActive(IsNamed);
            nameHint.SetActive(!IsNamed);
        }

        void AddNameField(Rect area)
        {
            Image box = Ui.Box(body, area, Ui.Card);
            box.raycastTarget = true;
            var field = box.gameObject.AddComponent<InputField>();
            var place = new Rect(24f, 0f, area.width - 48f, area.height);
            field.textComponent = Ui.Label(box.transform, place, "", Ui.Body);
            field.placeholder = Ui.Label(box.transform, place, "Le nom de ton entreprise", Ui.Body, Ui.Muted);
            field.customCaretColor = true;
            field.caretColor = Daylight.Ink;
            field.characterLimit = Company.MaxName;
            field.text = firmName;
            field.onValueChanged.AddListener(text =>
            {
                firmName = text;
                ShowName();
            });
        }

        void AddWords(ref float y, IReadOnlyList<string> words, string chosen, string hint, Action<string> onPick)
        {
            SetPhrases.Stepper(body, new Rect(Pad, y, width - 2f * Pad, Ui.Touch), words, chosen, hint, word =>
            {
                onPick(word);
                ShowName();
            });
            y += Ui.Touch + 12f;
        }

        /// <summary>Le nom part tel que le serveur l'attend : écrit, ou les rangs des deux mots.</summary>
        void AskFounding()
        {
            if (!IsNamed) return;
            string name = client.MayWrite ? FullName : $"{Array.IndexOf(Company.FirstWords, firstWord)}|{Array.IndexOf(Company.SecondWords, secondWord)}";
            string text = $"{firm.Id}|{CompanyLogo.Encode(logoIcon, logoColor)}|{name}";
            int society = isSociety ? 1 : 0, cost = Company.CreationCost(firm, isSociety);
            choice = new Choice
            {
                Title = $"Ouvrir « {FullName} » ?", Yes = $"Payer {Ui.Money(cost)}", Color = Ui.Accent,
                Words = $"{firm.Name}, {(isSociety ? "en société" : "seul")}. {Ui.Money(firm.Stake)} de mise et {Ui.Money(isSociety ? Company.SocietyFee : Company.SoloFee)} de déclaration, pris sur La Vague. Le genre, le nom et le logo ne changeront plus.",
                Act = () =>
                {
                    client.Do(ActionKind.CreateCompany, text, society);
                    client.Do(ActionKind.AskCompany);
                }
            };
        }

        // ---------------------------------------------------------------- C'est fait

        void BuildFounded()
        {
            Company mine = client.MyCompany;
            float x = (width - 140f) / 2f;
            CompanyLogo.Draw(body, new Rect(x, 210f, 140f, 140f), mine.Logo);
            PaperCard.Shrink(Ui.Label(body, new Rect(Pad, 370f, width - 2f * Pad, 60f), mine.Name, Ui.Title, null, TextAnchor.MiddleCenter));
            Ui.Label(body, new Rect(Pad, 440f, width - 2f * Pad, 120f), "Ton entreprise est ouverte. Elle t'attend dans la rue.\nSur ton téléphone, ouvre MyBusiness pour embaucher et grandir.", Ui.Body, Ui.Muted, TextAnchor.UpperCenter);
        }
    }
}
