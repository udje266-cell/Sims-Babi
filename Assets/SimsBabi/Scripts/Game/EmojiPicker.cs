using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace SimsBabi.Game
{
    /// <summary>Le clavier d'émojis : un bouton dans le champ d'un message, et une fenêtre en haut de l'écran pour ne pas cacher ce que l'on écrit. Il marche aussi là où le clavier du téléphone n'en a pas.</summary>
    public static class EmojiPicker
    {
        const int Columns = 10, MostRecent = 30;
        const float Step = Ui.Touch, Pad = 16f, Width = Columns * Step + 2f * Pad, Visible = 4.5f * Step, ButtonWidth = 76f;
        const string RecentKey = "emojis_recents";

        /// <summary>L'émoji qui nomme l'onglet, puis ceux qu'il contient. Les gestes existent en jaune et en peau foncée.</summary>
        static readonly (string Icon, string All)[] Pages =
        {
            ("😀", "😂🤣😭😅😆😁😄😃😀😊🙂🙃😉😍🥰😘😗😙😚😋😛😜🤪😝🤑🤗🤭🤫🤔🤐🤨😐😑😶😏😒🙄😬😌😔😪🤤😴😷🤒🤕🤢🤮🤧🥵🥶🥴😵🤯🤠🥳😎🤓🧐😕😟🙁😮😯😲😳🥺😦😧😨😰😥😢😱😖😣😞😓😩😫🥱😤😡😠🤬😈👿💀💩🤡👻👽🤖😺🙈🙉🙊"),
            ("👍", "👍🏾👍👎🏾👎👏🏾👏🙏🏾🙏🙌🏾🙌💪🏾💪👌🏾👌✌🏾✌️🤞🏾🤞🤙🏾🤙🤘🏾🤘👊🏾👊✊🏾✊🤝👋🏾👋🖐🏾🖐️✋🏾✋👈🏾👈👉🏾👉👆🏾👆👇🏾👇☝🏾☝️✍🏾✍️🤲🏾🤲💅🏾💅🤳🏾🤳🤷🏾🤷🤦🏾🤦🙋🏾🙋🙅🏾🙅🙆🏾🙆🙇🏾🙇💁🏾💁🏃🏾🏃🚶🏾🚶💃🏾💃🕺🏾🕺👑👀👂🏾👂🧠👅👄"),
            ("❤️", "❤️🧡💛💚💙💜🤎🖤🤍💔❣️💕💞💓💗💖💘💝💟💯💢💥💫💦💨💬💭💤❤️‍🔥🔥✨⭐🌟⚡💋💌💍💎🌹🌺🌸🌼🌻💐"),
            ("🎉", "🎉🎊🎈🎂🎁🎆🎇🥂🍾🍻🍺🍷🍹🎵🎶🎤🎧🎸🥁🎷🎺🎹🎬🎭🎨🎮🎲🎯🏆🥇🥈🥉⚽🏀🏈🎾🏐🥊🏊🏾🚴🏾🎣🎓"),
            ("🍗", "🍗🍖🍚🍛🍲🥘🐟🦐🍤🥩🍔🍟🍕🌭🥪🌮🥙🍳🥚🍞🥖🧀🥗🍝🍜🍠🌽🍅🍆🥑🌶️🧅🥭🍌🍍🍊🍋🍉🍇🍓🥥🥜🍫🍬🍭🍰🍩🍪🍦☕🍵🥤🧃🧊💧"),
            ("🌍", "🌍☀️🌤️⛅🌧️⛈️🌈🌙🌊🌴🌳🌵🌱🍃🐶🐱🐐🐑🐄🐓🐔🦁🐘🐒🐊🐍🦋🐝🦅🐢🐠🏠🏡🏢🏥🏫🏪🏨🕌⛪🚗🚕🚌🚐🏍️🛵🚲🚚🚓🚑🚒✈️⛵🚦⛽🏖️"),
            ("💡", "💡📱💻⌚📷📺📞🔋🔌💰💵💸💳🧾📈📉📊💼👜🎒👕👗👖👟👠🧢👓🕶️💄🔑🔒🔓🔨🔧🧹🧺🧼🚿🛏️🛋️🚪📚📖✏️📝📌📍📅⏰⏳🔔🔕📢✅❌❓❗⚠️🚫➡️⬅️⬆️⬇️🆗🆕🔞♻️"),
            ("🇨🇮", "🇨🇮🇧🇫🇲🇱🇸🇳🇬🇭🇹🇬🇧🇯🇳🇪🇬🇳🇱🇷🇸🇱🇬🇲🇬🇼🇲🇷🇨🇻🇳🇬🇨🇲🇬🇦🇨🇬🇨🇩🇹🇩🇨🇫🇷🇼🇧🇮🇰🇪🇹🇿🇺🇬🇪🇹🇿🇦🇦🇴🇲🇬🇲🇺🇲🇦🇩🇿🇹🇳🇪🇬🇱🇧🇫🇷🇧🇪🇨🇭🇨🇦🇺🇸🇬🇧🇧🇷🇪🇸🇮🇹🇩🇪🇵🇹🇨🇳🇯🇵🇰🇷🏴‍☠️🏳️🏁"),
        };

        static GameObject open;
        static int page;

        /// <summary>Ajoute le bouton au bout d'un champ d'une ligne ; ce que l'on y écrit s'arrête juste avant.</summary>
        public static void AddTo(InputField input)
        {
            var field = (RectTransform)input.transform;
            Shorten(input.textComponent);
            if (input.placeholder is Text hint) Shorten(hint);
            Image area = Ui.Box(field, new Rect(field.sizeDelta.x - ButtonWidth, 0f, ButtonWidth, Ui.Touch), Color.clear);
            Ui.MakeClickable(area, () => Open(input));
            Picture(area.transform, new Rect((ButtonWidth - 44f) / 2f - 4f, (Ui.Touch - 44f) / 2f, 44f, 44f), Emojis.Split("😀")[0].Rank);
        }

        static void Shorten(Text text)
        {
            RectTransform line = text.rectTransform;
            line.sizeDelta = new Vector2(line.sizeDelta.x - ButtonWidth + 12f, line.sizeDelta.y);
        }

        static void Picture(Transform parent, Rect area, int rank)
        {
            var image = Ui.Place(Ui.Rect(parent, "Émoji"), area).gameObject.AddComponent<RawImage>();
            image.texture = Emojis.Sheet;
            image.uvRect = Emojis.PlaceOf(rank);
            image.raycastTarget = false;
        }

        static void Close()
        {
            if (open != null) Object.Destroy(open);
            open = null;
        }

        static void Open(InputField input)
        {
            Close();
            // Tout en haut de l'écran : la fenêtre passe devant le téléphone du jeu comme devant la rue.
            Transform top = input.transform;
            while (top.parent is RectTransform) top = top.parent;
            RectTransform root = Ui.Fill(top, "Émojis");
            root.SetAsLastSibling();
            root.gameObject.AddComponent<Daylight>();
            open = root.gameObject;
            Ui.MakeClickable(Ui.Box(root, new Rect(-200f, -200f, Ui.Width + 800f, Ui.Height + 400f), new Color(0.04f, 0.08f, 0.14f, 0.35f)), Close);
            RectTransform panel = Ui.Anchored(root, new Vector2(0.5f, 1f), new Vector2(0f, -10f), new Vector2(Width, 2f * Pad + Step + 8f + Visible), Ui.Window, "Émojis");
            Draw(panel, input);
        }

        static void Draw(RectTransform panel, InputField input)
        {
            Ui.Clear(panel);
            string recent = PlayerPrefs.GetString(RecentKey, "");
            bool hasRecent = recent.Length > 0;
            int tabs = Pages.Length + 1;
            float wide = (Width - 2f * Pad) / (tabs + 1);
            for (int i = 0; i < tabs; i++)
            {
                int pick = i;
                if (i == 0 && !hasRecent) continue;
                Image tab = Ui.Box(panel, new Rect(Pad + i * wide, Pad, wide - 6f, Step - 8f), page == i - 1 ? Ui.Accent : Ui.Card);
                Ui.MakeClickable(tab, () =>
                {
                    page = pick - 1;
                    Draw(panel, input);
                });
                if (i == 0) Ui.Icon(tab.transform, new Rect((wide - 50f) / 2f, 20f, 44f, 44f), "horloge");
                else Picture(tab.transform, new Rect((wide - 50f) / 2f, 20f, 44f, 44f), Emojis.Split(Pages[i - 1].Icon)[0].Rank);
            }
            Image shut = Ui.Box(panel, new Rect(Pad + tabs * wide, Pad, wide - 6f, Step - 8f), Ui.Card);
            Ui.Icon(shut.transform, new Rect((wide - 46f) / 2f, 22f, 40f, 40f), "fermer");
            Ui.MakeClickable(shut, Close);

            List<(string Emoji, int Rank)> all = Emojis.Split(page < 0 ? recent : Pages[page].All);
            int rows = (all.Count + Columns - 1) / Columns;
            RectTransform list = Ui.Scroll(panel, new Rect(Pad, Pad + Step + 8f, Columns * Step, Visible), new Vector2(Columns * Step, rows * Step));
            for (int i = 0; i < all.Count; i++)
            {
                string emoji = all[i].Emoji;
                Image cell = Ui.Box(list, new Rect(i % Columns * Step, i / Columns * Step, Step, Step), Color.clear);
                Ui.MakeClickable(cell, () => Write(input, emoji));
                Picture(cell.transform, new Rect(18f, 18f, Step - 36f, Step - 36f), all[i].Rank);
            }
        }

        /// <summary>L'ajoute au bout du message, s'il tient encore, et le garde pour la prochaine fois.</summary>
        static void Write(InputField input, string emoji)
        {
            if (input == null)
            {
                Close();
                return;
            }
            if (input.characterLimit > 0 && input.text.Length + emoji.Length > input.characterLimit) return;
            input.text += emoji;
            string kept = emoji;
            int count = 1;
            foreach ((string one, int _) in Emojis.Split(PlayerPrefs.GetString(RecentKey, "")))
                if (one != emoji && count++ < MostRecent) kept += one;
            PlayerPrefs.SetString(RecentKey, kept);
        }
    }
}
