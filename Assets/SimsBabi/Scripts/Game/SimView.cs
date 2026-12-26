using SimsBabi.Core;
using SimsBabi.Core.Online;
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
        bool isShown = true;
        float floor;

        public SimAgent Sim { get; private set; }

        public void Initialize(SimAgent sim, PlayerLook look, Shapes shapes)
        {
            Sim = sim;
            body = new GameObject("Corps").transform;
            body.SetParent(transform, false);
            player = Look.Create(look, body, shapes);
            Refresh(1f);
        }

        void OnDestroy() => player?.Dispose();

        /// <param name="now">Heure du serveur, en millisecondes.</param>
        public void Tick(long now, HouseView house)
        {
            Sim.Follow(now);
            // Derrière les portes de l'ascenseur, on ne le voit plus.
            isShown = !Sim.IsInLift && house.IsShown(Sim.Cell);
            floor = house.HeightOf(Sim.Cell.Level) + Sim.Climb * Shapes.StoreyHeight;
            Refresh(1f - Mathf.Exp(-12f * Time.deltaTime));
        }

        void Refresh(float blend)
        {
            bool visible = Sim.IsHome && isShown;
            if (body.gameObject.activeSelf != visible) body.gameObject.SetActive(visible);
            transform.localPosition = new Vector3(Sim.X, floor, Sim.Y);
            if (!visible) return;

            Vector3 position = Vector3.zero;
            Quaternion rotation = Quaternion.LookRotation(new Vector3(Sim.Facing.X, 0f, Sim.Facing.Y));
            string clip = "Idle";
            float speed = 1f;

            if (Sim.IsMoving)
            {
                clip = "Walk";
                speed = 1.25f;
            }
            else if (Sim.State == SimState.Talking) clip = "Clap";
            else if (Sim.State == SimState.Using)
            {
                Furniture item = Sim.Current.Furniture;
                Vector3 onItem = Shapes.CenterOf(item) - transform.localPosition;
                onItem.y = 0f;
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
                        position = onItem + itemRotation * new Vector3(-0.35f + 0.7f * Sim.Seat, SitDrop, -0.1f);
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
                    case "pool":
                    case "small_pool":
                        // Dans l'eau jusqu'à la poitrine : le reste passe sous le bassin.
                        position = onItem + new Vector3(-0.7f + 1.4f * Sim.Seat, -1.05f, 0f);
                        rotation = Quaternion.Euler(0f, 205f, 0f);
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
            return Sim.IsHome && isShown && bounds.IntersectRay(ray, out distance);
        }
    }
}
