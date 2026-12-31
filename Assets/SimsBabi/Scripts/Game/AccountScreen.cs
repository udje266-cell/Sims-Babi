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
            shade.gameObject.AddComponent<Daylight>();
            shade.gameObject.AddComponent<Image>().color = Ui.Veil;
            root = shade.gameObject;
            panel = Ui.Anchored(shade, Vector2.one * 0.5f, Vector2.zero, new Vector2(920f, 520f), Ui.Window);

            if (isLinked)
            {
                Build("Ton compte est protégé", "Il est lié à Google. Sur un nouveau téléphone, choisis « J'ai déjà un compte » au démarrage.");
                return;
            }
            Build(isRecovery ? "Retrouver mon compte" : "Protéger mon compte", isRecovery
                ? "Connecte-toi avec le compte Google lié à ton personnage. Il s'ouvrira ici, et l'ancien téléphone sera déconnecté."
                : "Si tu perds ce téléphone, tu perds ton personnage. Lie-le à Google pour le retrouver partout. Le jeu ne voit ni ton adresse ni tes contacts.");
            Ui.Button(panel, new Rect(36f, 384f, 848f, 100f), "Continuer avec Google", Ui.Accent, () => Run(OpenBrowser), 32, "cadenas");
        }

        void Build(string title, string text)
        {
            Ui.Clear(panel);
            Ui.Label(panel, new Rect(36f, 16f, 740f, 88f), title, 40);
            Ui.CloseButton(panel, 920f, Close);
            Ui.Label(panel, new Rect(36f, 122f, 848f, 180f), text, 29, Ui.Muted, TextAnchor.UpperLeft);
            status = Ui.Label(panel, new Rect(36f, 312f, 848f, 60f), "", 26, Ui.Warning);
        }

        async Task OpenBrowser()
        {
            string page = await link.StartAsync();
            if (root == null) return;
            Application.OpenURL(page);

            Build("Recopie le code", "Après la connexion, ton navigateur affiche un code à 6 chiffres. Reviens ici et recopie-le.");
            Image field = Ui.Box(panel, new Rect(36f, 384f, 530f, 100f), Ui.Card);
            field.raycastTarget = true;
            var input = field.gameObject.AddComponent<InputField>();
            input.textComponent = Ui.Label(field.transform, new Rect(28f, 0f, 474f, 100f), "", 46);
            input.placeholder = Ui.Label(field.transform, new Rect(28f, 0f, 474f, 100f), "Code", 36, Ui.Muted);
            input.characterLimit = 6;
            input.contentType = InputField.ContentType.IntegerNumber;
            Ui.Button(panel, new Rect(582f, 384f, 302f, 100f), "Valider", Ui.Accent, () => Run(async () =>
            {
                string token = await link.FinishAsync(input.text);
                if (root == null) return;
                Close();
                done(token);
            }), 32, "ok");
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
