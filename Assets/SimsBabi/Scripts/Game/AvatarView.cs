using SimsBabi.Core;
using SimsBabi.Core.Online;
using UnityEngine;
using UnityEngine.UI;

namespace SimsBabi.Game
{
    /// <summary>Un joueur visible dans la rue, avec son prénom et sa bulle.</summary>
    public sealed class AvatarView : MonoBehaviour
    {
        const float BubbleSeconds = 6f;
        const float LabelHeight = 1.95f;

        ClipPlayer player;
        RectTransform nameTag, bubble;
        Text bubbleText;
        float bubbleUntil;

        public RemotePlayer Player { get; private set; }

        public void Initialize(RemotePlayer remote, bool isMe, Shapes shapes, RectTransform labels)
        {
            player = Look.From(remote.Look).Create(transform, shapes);

            nameTag = Ui.Rect(labels, remote.Name);
            nameTag.anchorMin = nameTag.anchorMax = Vector2.zero;
            nameTag.sizeDelta = Vector2.zero;
            RectTransform plate = Ui.Anchored(nameTag, Vector2.one * 0.5f, Vector2.zero, new Vector2(40f + remote.Name.Length * 14f, 38f),
                isMe ? new Color(0.96f, 0.5f, 0.1f, 0.9f) : new Color(0.07f, 0.16f, 0.24f, 0.8f));
            plate.GetComponent<Image>().raycastTarget = false;
            Ui.Label(plate, new Rect(0f, 0f, plate.sizeDelta.x, 38f), remote.Name, 23, null, TextAnchor.MiddleCenter);

            bubble = Ui.Anchored(nameTag, new Vector2(0.5f, 0f), Vector2.zero, new Vector2(380f, 90f), new Color(1f, 1f, 1f, 0.96f));
            bubble.anchoredPosition = new Vector2(0f, 26f);
            bubble.GetComponent<Image>().raycastTarget = false;
            bubbleText = Ui.Label(bubble, new Rect(18f, 0f, 344f, 90f), "", 23, new Color(0.1f, 0.18f, 0.25f), TextAnchor.MiddleCenter);
            bubble.gameObject.SetActive(false);
            Refresh(remote);
        }

        /// <summary>Le serveur renvoie un nouvel objet à chaque reconnexion : l'avatar, lui, reste.</summary>
        public void Refresh(RemotePlayer remote) => Player = remote;

        public void Say(string text)
        {
            bubbleText.text = text;
            float lines = Mathf.Ceil(text.Length / 30f);
            bubble.sizeDelta = new Vector2(lines > 1f ? 380f : 60f + text.Length * 12f, 30f + lines * 30f);
            Ui.Place(bubbleText.rectTransform, new Rect(16f, 0f, bubble.sizeDelta.x - 32f, bubble.sizeDelta.y));
            bubbleUntil = Time.unscaledTime + BubbleSeconds;
            bubble.gameObject.SetActive(true);
            nameTag.SetAsLastSibling();
        }

        public void Tick(long now, Camera view, float labelScale)
        {
            bool walking = Player.Walk.At(now, out MapPoint position, out MapPoint direction);
            var goal = new Vector3(position.X, 0f, position.Y);
            // Une correction du serveur se fait en glissant ; un vrai saut (changement d'instance) est immédiat.
            float gap = (goal - transform.localPosition).magnitude;
            transform.localPosition = gap > 4f ? goal : Vector3.Lerp(transform.localPosition, goal, 1f - Mathf.Exp(-15f * Time.deltaTime));
            if (direction.X != 0f || direction.Y != 0f)
                transform.localRotation = Quaternion.Slerp(transform.localRotation,
                    Quaternion.LookRotation(new Vector3(direction.X, 0f, direction.Y)), 1f - Mathf.Exp(-10f * Time.deltaTime));
            player.Play(walking ? "Walk" : "Idle", walking ? 1.25f : 1f);
            player.Tick(Time.deltaTime);

            Vector3 screen = view.WorldToScreenPoint(transform.position + Vector3.up * LabelHeight);
            bool visible = screen.z > 0f && screen.z < 45f;
            if (nameTag.gameObject.activeSelf != visible) nameTag.gameObject.SetActive(visible);
            nameTag.anchoredPosition = new Vector2(screen.x, screen.y) * labelScale;
            if (bubble.gameObject.activeSelf && Time.unscaledTime > bubbleUntil) bubble.gameObject.SetActive(false);
        }

        public bool IsHit(Ray ray, out float distance)
        {
            var bounds = new Bounds(transform.position + Vector3.up * 0.9f, new Vector3(0.8f, 1.8f, 0.8f));
            return bounds.IntersectRay(ray, out distance);
        }

        void OnDestroy()
        {
            player?.Dispose();
            if (nameTag != null) Destroy(nameTag.gameObject);
        }
    }
}
