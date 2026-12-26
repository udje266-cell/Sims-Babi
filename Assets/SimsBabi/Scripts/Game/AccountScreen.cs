using System;
using System.Threading.Tasks;
using SimsBabi.Core.Online;
using UnityEngine;
using UnityEngine.UI;

namespace SimsBabi.Game
{
    /// <summary>Lie le personnage à un compte Google, ou le retrouve sur un nouveau téléphone.</summary>
    public sealed class AccountScreen
    {
        readonly AccountLink link;
        readonly Action<string> done;
        readonly GameObject root;
        readonly RectTransform panel;
        readonly bool isRecovery;
        Text status;
        bool isBusy;

        /// <param name="token">Secret du compte à lier ; vide pour en retrouver un.</param>
        /// <param name="onDone">Reçoit le secret du compte retrouvé, ou un texte vide après une liaison.</param>
        public AccountScreen(RectTransform parent, string gameAddress, string token, bool isLinked, Action<string> onDone)
        {
            link = new AccountLink(gameAddress, token);
            done = onDone;
            isRecovery = token.Length == 0;
            RectTransform shade = Ui.Fill(parent, "Compte");
            shade.offsetMin = Vector2.one * -200f;
            shade.offsetMax = Vector2.one * 200f;
            shade.gameObject.AddComponent<Image>().color = new Color(0.02f, 0.06f, 0.1f, 0.55f);
            root = shade.gameObject;
            panel = Ui.Anchored(shade, Vector2.one * 0.5f, Vector2.zero, new Vector2(820f, 440f), Ui.Panel);

            if (isLinked)
            {
                Build("Ton compte est protégé", "Il est lié à Google. Sur un nouveau téléphone, choisis « J'ai déjà un compte » au démarrage.");
                return;
            }
            Build(isRecovery ? "Retrouver mon compte" : "Protéger mon compte", isRecovery
                ? "Connecte-toi avec le compte Google lié à ton personnage. Il s'ouvrira ici, et l'ancien téléphone sera déconnecté."
                : "Si tu perds ce téléphone, tu perds ton personnage. Lie-le à Google pour le retrouver partout. Le jeu ne voit ni ton adresse ni tes contacts.");
            Ui.Button(panel, new Rect(36f, 300f, 748f, 84f), "Continuer avec Google", Ui.Green, () => Run(OpenBrowser), 28, "humeur");
        }

        void Build(string title, string text)
        {
            Ui.Clear(panel);
            Ui.Label(panel, new Rect(36f, 18f, 660f, 64f), title, 38);
            Ui.Button(panel, new Rect(724f, 18f, 72f, 64f), null, Ui.Card, Close, 26, "fermer");
            Ui.Label(panel, new Rect(36f, 96f, 748f, 130f), text, 25, Ui.Muted, TextAnchor.UpperLeft);
            status = Ui.Label(panel, new Rect(36f, 236f, 748f, 48f), "", 23, new Color(1f, 0.6f, 0.5f));
        }

        async Task OpenBrowser()
        {
            string page = await link.StartAsync();
            if (root == null) return;
            Application.OpenURL(page);

            Build("Recopie le code", "Après la connexion, ton navigateur affiche un code à 6 chiffres. Reviens ici et recopie-le.");
            Image field = Ui.Box(panel, new Rect(36f, 300f, 460f, 84f), Ui.Card);
            field.raycastTarget = true;
            var input = field.gameObject.AddComponent<InputField>();
            input.textComponent = Ui.Label(field.transform, new Rect(24f, 0f, 412f, 84f), "", 40);
            input.placeholder = Ui.Label(field.transform, new Rect(24f, 0f, 412f, 84f), "Code", 32, Ui.Muted);
            input.characterLimit = 6;
            input.contentType = InputField.ContentType.IntegerNumber;
            Ui.Button(panel, new Rect(512f, 300f, 272f, 84f), "Valider", Ui.Green, () => Run(async () =>
            {
                string token = await link.FinishAsync(input.text);
                if (root == null) return;
                Close();
                done(token);
            }), 28, "ok");
        }

        async void Run(Func<Task> step)
        {
            if (isBusy) return;
            isBusy = true;
            status.text = "";
            try { await step(); }
            catch (AccountException error)
            {
                if (root != null) status.text = error.Message;
            }
            finally { isBusy = false; }
        }

        void Close() => UnityEngine.Object.Destroy(root);
    }
}
