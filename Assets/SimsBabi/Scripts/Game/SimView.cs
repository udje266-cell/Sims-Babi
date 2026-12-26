using SimsBabi.Core;
using UnityEngine;

namespace SimsBabi.Game
{
    /// <summary>Affiche un habitant à partir de son état dans le monde.</summary>
    public sealed class SimView : MonoBehaviour
    {
        Transform body;
        GameObject selectionRing;

        public SimAgent Sim { get; private set; }

        public void Initialize(SimAgent sim, Shapes shapes, Color clothes)
        {
            Sim = sim;
            body = new GameObject("Corps").transform;
            body.SetParent(transform, false);

            Color skin = new Color(0.42f, 0.26f, 0.16f);
            Color hair = new Color(0.08f, 0.06f, 0.05f);
            shapes.Add(body, PrimitiveType.Capsule, new Vector3(0f, 0.65f, 0f), new Vector3(0.42f, 0.62f, 0.32f), clothes, true);
            shapes.Add(body, PrimitiveType.Sphere, new Vector3(0f, 1.42f, 0f), Vector3.one * 0.36f, skin, true);
            shapes.Add(body, PrimitiveType.Sphere, new Vector3(0f, 1.5f, -0.04f), new Vector3(0.38f, 0.3f, 0.36f), hair);
            // Petit nez : on voit dans quel sens il regarde.
            shapes.Add(body, PrimitiveType.Sphere, new Vector3(0f, 1.4f, 0.18f), Vector3.one * 0.07f, skin);

            selectionRing = shapes.Add(transform, PrimitiveType.Cylinder, new Vector3(0f, 0.02f, 0f),
                new Vector3(0.8f, 0.01f, 0.8f), new Color(1f, 0.75f, 0.1f));
            selectionRing.SetActive(false);
            Refresh(1f);
        }

        public void SetSelected(bool selected) => selectionRing.SetActive(selected);

        void Update()
        {
            if (Sim != null) Refresh(1f - Mathf.Exp(-12f * Time.deltaTime));
        }

        void Refresh(float blend)
        {
            transform.localPosition = new Vector3(Sim.X, 0f, Sim.Y);

            Vector3 position = Vector3.zero;
            Quaternion rotation = Quaternion.LookRotation(new Vector3(Sim.Facing.X, 0f, Sim.Facing.Y));

            if (Sim.State == SimState.Using)
            {
                Furniture item = Sim.Current.Furniture;
                Vector3 onItem = Shapes.CenterOf(item) - transform.localPosition;
                Quaternion itemRotation = Shapes.ToRotation(item.Rotation);
                if (item.Definition.Pose == UsePose.Lie)
                {
                    // Allongé sur le dos, la tête côté oreiller.
                    position = onItem + itemRotation * new Vector3(0f, 0.65f, -0.75f);
                    rotation = itemRotation * Quaternion.Euler(-90f, 180f, 0f);
                }
                else if (item.Definition.Pose == UsePose.Sit)
                {
                    position = onItem + Vector3.up * 0.25f;
                    rotation = itemRotation * Quaternion.Euler(0f, 180f, 0f);
                }
            }
            else if (Sim.State == SimState.Walking)
            {
                position.y = Mathf.Abs(Mathf.Sin((Sim.X + Sim.Y) * Mathf.PI * 1.5f)) * 0.06f;
            }

            body.localPosition = Vector3.Lerp(body.localPosition, position, blend);
            body.localRotation = Quaternion.Slerp(body.localRotation, rotation, blend);
        }
    }
}
