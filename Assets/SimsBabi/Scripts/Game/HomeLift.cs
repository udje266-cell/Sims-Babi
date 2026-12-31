using SimsBabi.Core;
using UnityEngine;

namespace SimsBabi.Game
{
    /// <summary>L'ascenseur d'une maison, au niveau que l'on regarde : ses portes coulissent, sa cabine monte et descend avec celui qui la prend.</summary>
    public sealed class HomeLift : MonoBehaviour
    {
        const float DoorSpeed = 1.9f, HalfWidth = 0.42f, Parked = 0.12f, Away = 1.3f;

        Transform car;
        readonly Transform[] doors = new Transform[2];
        float open;

        public Cell Stop { get; private set; }

        public static HomeLift Create(Transform parent, Shapes shapes, Cell stop, byte style)
        {
            var root = new GameObject("Ascenseur");
            root.transform.SetParent(parent, false);
            root.transform.localPosition = new Vector3(stop.X, 0f, stop.Y);
            var lift = root.AddComponent<HomeLift>();
            lift.Stop = stop;

            var frame = new MeshBuilder();
            MansionParts.AddLiftFrame(frame, shapes, Vector3.zero, style);
            frame.Build(root.transform);

            lift.car = new GameObject("Cabine").transform;
            lift.car.SetParent(root.transform, false);
            var cabin = new MeshBuilder();
            MansionParts.AddLiftCar(cabin, shapes, Vector3.zero, style);
            cabin.Build(lift.car);

            for (int i = 0; i < 2; i++)
            {
                Transform door = lift.doors[i] = new GameObject("Porte").transform;
                door.SetParent(root.transform, false);
                door.localPosition = new Vector3(i == 0 ? -HalfWidth : HalfWidth, 0f, style == 3 ? -0.42f : -0.49f);
                door.localRotation = Quaternion.Euler(0f, i == 0 ? 0f : 180f, 0f);
                var leaf = new MeshBuilder();
                MansionParts.AddLiftDoor(leaf, shapes, style);
                leaf.Build(door);
            }
            lift.Slide();
            return lift;
        }

        /// <param name="height">Hauteur de la cabine au-dessus de ce niveau, en mètres.</param>
        public void Tick(float height, bool isOpen, bool isRidden)
        {
            float before = open;
            open = Mathf.MoveTowards(open, isOpen ? 1f : 0f, DoorSpeed * Time.deltaTime);
            if (open != before) Slide();
            car.localPosition = Vector3.up * height;
            // Partie à un autre étage, elle ne flotte pas au-dessus de la maison.
            bool isHere = !isRidden || height < Shapes.StoreyHeight * Away;
            if (car.gameObject.activeSelf != isHere) car.gameObject.SetActive(isHere);
        }

        void Slide()
        {
            float width = Mathf.Lerp(HalfWidth, Parked * HalfWidth, Mathf.SmoothStep(0f, 1f, open));
            foreach (Transform door in doors) door.localScale = new Vector3(width, 1f, 1f);
        }
    }
}
