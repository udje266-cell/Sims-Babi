using System;
using System.Globalization;
using System.Threading.Tasks;
using SimsBabi.Core.Online;
using UnityEngine;
using UnityEngine.UI;

namespace SimsBabi.Game
{
    /// <summary>
    /// Lie le personnage à un compte Google, ou le retrouve sur un nouveau téléphone. « J'ai un compte » part directement chez Google :
    /// dans le navigateur, la page du jeu s'en va puis se rouvre (voir Resume) ; sur Android, un bouton de la page ramène ici, et le code se recopie sinon.
    /// Un téléphone qui manque de mémoire ferme le jeu pendant que Google est ouvert : la demande est donc gardée, et le jeu la reprend en redémarrant.
    /// </summary>
    public sealed class AccountScreen
    {
        const string PendingKey = "compte_demande";

        AccountLink link;
        Action<string> done;

        /// <summary>Reçoit le secret de l'autre personnage quand ce compte Google en garde déjà un ; null si l'on ne peut pas changer ici.</summary>
        Action<string> changed;
        string gameAddress;
        readonly GameObject root;
        readonly RectTransform panel;
        bool isRecovery;
        Text status;
        bool isBusy;

        /// <param name="token">Secret du compte à lier ; vide pour en retrouver un.</param>
        /// <param name="onDone">Reçoit le secret du compte retrouvé, ou un texte vide après une liaison.</param>
        /// <param name="onChanged">Pour une liaison : reçoit le secret de l'autre personnage, si le joueur préfère l'ouvrir.</param>
        /// <param name="isReplacing">Un personnage vit déjà sur ce téléphone : on prévient avant d'en ouvrir un autre.</param>
        public AccountScreen(RectTransform parent, string gameAddress, string token, bool isLinked, Action<string> onDone, Action<string> onChanged = null, bool isReplacing = false)
            : this(parent, onDone, token.Length == 0)
        {
            this.gameAddress = gameAddress;
            changed = onChanged;
            link = new AccountLink(gameAddress, token);
            if (isLinked)
            {
                Build("Ton compte est protégé", "Il est lié à Google. Sur un nouveau téléphone, choisis « J'ai un compte » au démarrage.");
                return;
            }
            if (isReplacing) Build("Changer de personnage", "Choisis le compte Google de ton autre personnage. Celui d'ici t'attendra s'il est lié à Google ; sinon, tu ne pourras plus y revenir.");
            else Build(isRecovery ? "On ouvre Google" : "Protéger mon compte", isRecovery
                ? "Choisis le compte Google lié à ton personnage. Il s'ouvrira ici, et l'ancien téléphone sera déconnecté."
                : "Si tu perds ce téléphone, tu perds ton personnage. Lie-le à Google pour le retrouver partout. Le jeu ne voit ni ton adresse ni tes contacts.");
            OfferGoogle("Continuer avec Google");
            // Il vient de dire qu'il a un compte : rien à relire, rien à toucher de plus.
            if (isRecovery && !isReplacing) Run(OpenBrowser);
        }

        AccountScreen(RectTransform parent, Action<string> onDone, bool isRecovery)
        {
            done = onDone;
            this.isRecovery = isRecovery;
            RectTransform shade = Ui.Fill(parent, "Compte");
            shade.offsetMin = Vector2.one * -200f;
            shade.offsetMax = Vector2.one * 200f;
            shade.gameObject.AddComponent<Daylight>();
            shade.gameObject.AddComponent<Image>().color = Ui.Veil;
            root = shade.gameObject;
            panel = Ui.Anchored(shade, Vector2.one * 0.5f, Vector2.zero, new Vector2(920f, 520f), Ui.Window);
        }

        /// <summary>Le jeu se rouvre après un passage chez Google : vrai s'il y a une demande à finir. Avec le code dans l'adresse, elle se finit seule ; sinon on le recopie.</summary>
        /// <param name="token">Secret gardé sur ce téléphone, ou un texte vide.</param>
        /// <param name="onRecovered">Le secret du compte retrouvé.</param>
        /// <param name="onLinked">Le personnage d'ici est lié.</param>
        public static bool Resume(RectTransform parent, string gameAddress, string token, Action<string> onRecovered, Action onLinked)
        {
            string code = AccountLink.CodeIn(Application.absoluteURL);
            string[] pending = PlayerPrefs.GetString(PendingKey, "").Split(' ');
            if (pending.Length != 3) return false;
            bool isFresh = long.TryParse(pending[2], NumberStyles.Integer, CultureInfo.InvariantCulture, out long since) && Minutes() - since < AccountLink.MinutesToFinish;
#if UNITY_WEBGL && !UNITY_EDITOR
            // La page revient toujours avec son code : sans lui, le joueur a renoncé.
            Forget();
            if (code.Length == 0) return false;
#endif
            if (!isFresh)
            {
                Forget();
                return false;
            }
            bool isRecovery = pending[1] == RecoverMark;
            var screen = new AccountScreen(parent, found =>
            {
                if (isRecovery) onRecovered(found);
                else onLinked();
            }, isRecovery) { link = AccountLink.Resume(gameAddress, pending[0], isRecovery ? "" : token), gameAddress = gameAddress, changed = onRecovered };
#if UNITY_WEBGL && !UNITY_EDITOR
            screen.Build(isRecovery ? "On retrouve ton personnage" : "On lie ton compte", "Un instant, le serveur vérifie.");
            screen.OfferGoogle("Recommencer avec Google");
#else
            screen.AskCode(code);
#endif
            if (code.Length > 0) screen.Run(() => screen.Finish(code));
            return true;
        }

        const string RecoverMark = "retrouver";

        /// <summary>De quoi reprendre la demande si le jeu se ferme : son secret, son but et l'heure.</summary>
        string Pending => $"{link.Secret} {(isRecovery ? RecoverMark : "lier")} {Minutes()}";

        static long Minutes() => DateTimeOffset.UtcNow.ToUnixTimeSeconds() / 60;

        static void Forget()
        {
            PlayerPrefs.DeleteKey(PendingKey);
            PlayerPrefs.Save();
        }

        void Build(string title, string text)
        {
            Ui.Clear(panel);
            Ui.Label(panel, new Rect(36f, 16f, 740f, 88f), title, 40);
            Ui.CloseButton(panel, 920f, () =>
            {
                Forget();
                Close();
            });
            Ui.Label(panel, new Rect(36f, 122f, 848f, 180f), text, 29, Ui.Muted, TextAnchor.UpperLeft);
            status = Ui.Label(panel, new Rect(36f, 312f, 848f, 60f), "", 26, Ui.Warning);
        }

        void OfferGoogle(string label) => Ui.Button(panel, new Rect(36f, 384f, 848f, 100f), label, Ui.Accent, () => Run(OpenBrowser), 32, "cadenas");

        /// <summary>Ce compte Google garde déjà un personnage, souvent celui d'un autre appareil : sans ce choix, le joueur ne pourrait ni lier celui d'ici ni retrouver l'autre.</summary>
        void OfferOther()
        {
            Forget();
            Application.deepLinkActivated -= ComeBack;
            Build("Tu as déjà un personnage", "Ce compte Google garde un autre personnage. Tu peux l'ouvrir ici. Celui de cet appareil n'est pas lié à Google : tu ne pourras plus y revenir.");
            Ui.Button(panel, new Rect(36f, 384f, 848f, 100f), "Ouvrir mon autre personnage", Ui.Accent, () =>
            {
                if (isBusy) return;
                isRecovery = true;
                done = changed;
                link = new AccountLink(gameAddress, "");
                Run(OpenBrowser);
            }, 32, "cadenas");
        }

        async Task OpenBrowser()
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            string away = await link.StartAsync(AccountLink.FromPage);
            if (root == null) return;
            // Un nouvel onglet serait bloqué : c'est la page du jeu qui part chez Google et qui revient.
            WebWire.Leave(away, PendingKey, Pending);
#else
            string page = await link.StartAsync(AccountLink.FromApp);
            if (root == null) return;
            // Avant de partir : Android peut fermer le jeu dès que le navigateur s'ouvre.
            PlayerPrefs.SetString(PendingKey, Pending);
            PlayerPrefs.Save();
            AskCode("");
            Application.OpenURL(page);
#endif
        }

        /// <summary>Le bouton « Revenir dans le jeu » de la page a rouvert l'application avec le code.</summary>
        void ComeBack(string address)
        {
            string code = AccountLink.CodeIn(address);
            if (root == null) Application.deepLinkActivated -= ComeBack;
            else if (code.Length > 0) Run(() => Finish(code));
        }

        /// <param name="known">Le code déjà revenu de la page, ou un texte vide.</param>
        void AskCode(string known)
        {
            Application.deepLinkActivated -= ComeBack;
            Application.deepLinkActivated += ComeBack;
            Build(known.Length > 0 ? "On finit la connexion" : "Il manque ton code", "Choisis ton compte Google, puis touche « Revenir dans le jeu » sur la page. Tu peux aussi recopier ici le code à 6 chiffres.");
            Image field = Ui.Box(panel, new Rect(36f, 384f, 400f, 100f), Ui.Card);
            field.raycastTarget = true;
            var input = field.gameObject.AddComponent<InputField>();
            input.textComponent = Ui.Label(field.transform, new Rect(28f, 0f, 344f, 100f), "", 46);
            input.placeholder = Ui.Label(field.transform, new Rect(28f, 0f, 344f, 100f), "Code", 36, Ui.Muted);
            input.characterLimit = AccountLink.CodeLength;
            input.contentType = InputField.ContentType.IntegerNumber;
            input.text = known;
            Ui.Button(panel, new Rect(452f, 384f, 208f, 100f), "Valider", Ui.Accent, () => Run(() => Finish(input.text)), 32);
            Ui.Button(panel, new Rect(676f, 384f, 208f, 100f), "Rouvrir", Ui.Card, () => Run(OpenBrowser), 32);
        }

        async Task Finish(string code)
        {
            string token = await link.FinishAsync(code);
            // Le code ne sert qu'une fois : la demande est finie, même si l'écran a été fermé entre-temps.
            Forget();
            if (root == null) return;
            Close();
            done(token);
        }

        async void Run(Func<Task> step)
        {
            if (isBusy) return;
            isBusy = true;
            status.text = "";
            try { await step(); }
            catch (AccountException error)
            {
                if (root == null) return;
                if (!isRecovery && changed != null && error.Message == AccountLink.TakenWords) OfferOther();
                else status.text = error.Message;
            }
            finally { isBusy = false; }
        }

        void Close()
        {
            Application.deepLinkActivated -= ComeBack;
            UnityEngine.Object.Destroy(root);
        }
    }
}
