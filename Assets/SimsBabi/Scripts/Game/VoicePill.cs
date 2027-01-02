using System;
using SimsBabi.Core.Online;
using UnityEngine;
using UnityEngine.UI;

namespace SimsBabi.Game
{
    /// <summary>Le bouton pour parler de vive voix aux gens autour, dans la rue, en voiture ou dans une maison.</summary>
    public sealed class VoicePill
    {
        public const float Width = 388f, Height = 152f;
        const float Pad = 14f, Top = 46f, MicWidth = 254f, Step = Ui.Touch + 14f;

        readonly VoiceLine voice;
        readonly GameObject root, listening, inviting;
        readonly RectTransform panel;
        readonly Text state;
        readonly Image mic, micIcon;
        readonly Text micLabel;
        bool wasOpen;

        /// <param name="onWrite">Montre ou cache la discussion écrite ; null là où un autre bouton le fait.</param>
        public VoicePill(Transform parent, VoiceLine voice, Vector2 anchor, Vector2 offset, Action onWrite = null)
        {
            this.voice = voice;
            float width = Width + (onWrite != null ? Step : 0f);
            panel = Ui.Anchored(parent, anchor, offset, new Vector2(width, Height), Ui.Panel, "Voix");
            root = panel.gameObject;
            state = Ui.Label(panel, new Rect(22f, 6f, width - 36f, 38f), "", Ui.Small, Ui.Muted);

            RectTransform invite = Ui.Fill(panel, "Accepter");
            inviting = invite.gameObject;
            Ui.Button(invite, new Rect(Pad, Top, width - 2f * Pad, Ui.Touch), "Activer la voix", Ui.Accent, voice.TapMic, Ui.Body, "micro");

            RectTransform talk = Ui.Fill(panel, "Parler");
            listening = talk.gameObject;
            mic = Ui.Button(talk, new Rect(Pad, Top, MicWidth, Ui.Touch), null, Ui.Card, voice.TapMic);
            micIcon = Ui.Icon(mic.transform, new Rect(22f, 22f, 48f, 48f), "micro_coupe");
            micLabel = Ui.Label(mic.transform, new Rect(84f, 0f, MicWidth - 92f, Ui.Touch), "Parler", Ui.Body);
            if (onWrite != null) Ui.Button(talk, new Rect(Pad + MicWidth + 14f, Top, Ui.Touch, Ui.Touch), null, Ui.Card, onWrite, Ui.Body, "message");
            Ui.Button(talk, new Rect(width - Pad - Ui.Touch, Top, Ui.Touch, Ui.Touch), null, Ui.Card, () => voice.SetAround(false), Ui.Body, "fermer");
        }

        public void MoveTo(Vector2 offset) => panel.anchoredPosition = offset;

        /// <param name="canTalk">Faux quand autre chose prend la place : le micro se coupe avec le bouton.</param>
        public void Tick(bool canTalk)
        {
            bool isShown = canTalk && voice.IsAvailable && !voice.IsCall;
            if (root.activeSelf != isShown)
            {
                root.SetActive(isShown);
                if (!isShown && !voice.IsCall) voice.CloseMic();
            }
            if (!isShown) return;
            if (inviting.activeSelf == voice.HearsAround) inviting.SetActive(!voice.HearsAround);
            if (listening.activeSelf != voice.HearsAround) listening.SetActive(voice.HearsAround);
            bool isOpen = voice.IsMicOpen;
            state.text = Describe(isOpen);
            state.color = Daylight.Writing(panel, isOpen ? Ui.Accent : Ui.Muted);
            if (isOpen == wasOpen) return;
            wasOpen = isOpen;
            Color color = Daylight.Surface(mic.transform.parent, isOpen ? Ui.Accent : Ui.Card);
            mic.color = color;
            micIcon.sprite = Ui.Sprite(isOpen ? "Icones/micro" : "Icones/micro_coupe");
            micIcon.color = micLabel.color = Daylight.Writing(mic.transform, Ui.On(color));
            micLabel.text = isOpen ? "Couper" : "Parler";
        }

        string Describe(bool isOpen)
        {
            if (!voice.HearsAround) return "Parle aux gens à côté de toi";
            if (voice.State == VoiceState.Asking) return "Autorise le micro";
            if (voice.State == VoiceState.Connecting) return "Connexion de la voix…";
            if (voice.State == VoiceState.Failed) return $"Voix indisponible {voice.FailedStep}";
            if (voice.State == VoiceState.NoMicrophone) return "Le micro n'est pas autorisé";
            if (voice.State == VoiceState.Off) return "Personne à côté";
            if (voice.Speaker.Length > 0) return $"{voice.NameOf(voice.Speaker)} parle";
            string near = voice.Listeners == 0 ? "Personne n'a encore activé sa voix" : voice.Listeners == 1 ? "1 personne t'entend" : $"{voice.Listeners} personnes t'entendent";
            return !isOpen ? "Micro coupé" : voice.IsHeard ? "On t'entend" : near;
        }
    }
}
