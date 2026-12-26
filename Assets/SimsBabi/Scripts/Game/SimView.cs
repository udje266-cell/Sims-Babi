using SimsBabi.Core;
using UnityEngine;

namespace SimsBabi.Game
{
    /// <summary>Affiche un habitant à partir de son état dans le monde.</summary>
    public sealed class SimView : MonoBehaviour
    {
        // Hauteur du bassin assis dans l'animation, et hauteur d'assise des meubles.
        const float SitDrop = 0.02f;
        const float MattressHeight = 0.52f;

        ClipPlayer player;
        Transform body;

        public SimAgent Sim { get; private set; }

        public void Initialize(SimAgent sim, Look look, Shapes shapes)
        {
            Sim = sim;
            body = new GameObject("Corps").transform;
            body.SetParent(transform, false);
            player = look.Create(body, shapes);
            Refresh(1f, 0f);
        }

        void OnDestroy() => player?.Dispose();

        /// <param name="gameSpeed">Vitesse du jeu, pour accorder la marche au déplacement.</param>
        public void Tick(float gameSpeed) => Refresh(1f - Mathf.Exp(-12f * Time.deltaTime), gameSpeed);

        void Refresh(float blend, float gameSpeed)
        {
            bool visible = Sim.State != SimState.Away;
            if (body.gameObject.activeSelf != visible) body.gameObject.SetActive(visible);
            transform.localPosition = new Vector3(Sim.X, 0f, Sim.Y);
            if (!visible) return;

            Vector3 position = Vector3.zero;
            Quaternion rotation = Quaternion.LookRotation(new Vector3(Sim.Facing.X, 0f, Sim.Facing.Y));
            string clip = "Idle";
            float speed = Mathf.Min(gameSpeed, 2f);

            if (Sim.State == SimState.Walking)
            {
                clip = "Walk";
                speed = Mathf.Clamp(gameSpeed, 0f, 4f);
            }
            else if (Sim.State == SimState.Talking) clip = "Clap";
            else if (Sim.State == SimState.Using)
            {
                Furniture item = Sim.Current.Furniture;
                Vector3 onItem = Shapes.CenterOf(item) - transform.localPosition;
                Quaternion itemRotation = Shapes.ToRotation(item.Rotation);
                switch (item.Definition.Id)
                {
                    case "bed":
                    case "bigbed":
                        // Allongé sur le dos, la tête côté oreiller.
                        position = onItem + itemRotation * new Vector3(0f, MattressHeight, -0.82f);
                        rotation = itemRotation * Quaternion.Euler(-90f, 180f, 0f);
                        break;
                    case "sofa":
                        clip = "Sit";
                        position = onItem + itemRotation * new Vector3(-0.35f, SitDrop, -0.1f);
                        rotation = itemRotation * Quaternion.Euler(0f, 180f, 0f);
                        break;
                    case "toilet":
                        clip = "Sit";
                        position = onItem + itemRotation * new Vector3(0f, SitDrop, -0.1f);
                        rotation = itemRotation * Quaternion.Euler(0f, 180f, 0f);
                        break;
                    case "desk":
                        clip = "Sit";
                        position = onItem + itemRotation * new Vector3(0f, SitDrop, -0.3f);
                        rotation = itemRotation;
                        break;
                    case "shower":
                        position = onItem;
                        rotation = itemRotation * Quaternion.Euler(0f, 180f, 0f);
                        break;
                    case "radio":
                        clip = "Clap";
                        rotation = itemRotation * Quaternion.Euler(0f, 180f, 0f);
                        break;
                }
            }

            player.Play(clip, speed);
            player.Tick(Time.deltaTime);
            body.localPosition = Vector3.Lerp(body.localPosition, position, blend);
            body.localRotation = Quaternion.Slerp(body.localRotation, rotation, blend);
        }

        public bool IsHit(Ray ray, out float distance)
        {
            distance = float.MaxValue;
            var bounds = new Bounds(transform.position + Vector3.up * 0.85f, new Vector3(0.6f, 1.7f, 0.6f));
            return Sim.State != SimState.Away && bounds.IntersectRay(ray, out distance);
        }
    }
}
