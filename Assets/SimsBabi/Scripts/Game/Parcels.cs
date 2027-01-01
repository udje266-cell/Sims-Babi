using System.Collections.Generic;
using SimsBabi.Core;
using SimsBabi.Core.Online;
using UnityEngine;

namespace SimsBabi.Game
{
    /// <summary>Les colis UriEx posés devant la porte, de part et d'autre du passage. Celui qu'il ramasse passe dans ses bras (voir SimView.Carry).</summary>
    public sealed class Parcels : MonoBehaviour
    {
        const string Model = "colis_uriex";
        const float Tall = 0.35f, Touch = 0.8f;

        readonly List<GameObject> boxes = new List<GameObject>();
        World world;
        Shapes shapes;
        HouseView house;

        public void Initialize(World newWorld, Shapes newShapes, HouseView newHouse)
        {
            world = newWorld;
            shapes = newShapes;
            house = newHouse;
        }

        public void Tick()
        {
            int count = world.Orders.Door.Count - (world.Orders.IsInHands ? 1 : 0);
            while (boxes.Count < count) boxes.Add(Put(boxes.Count));
            while (boxes.Count > count)
            {
                Destroy(boxes[boxes.Count - 1]);
                boxes.RemoveAt(boxes.Count - 1);
            }
            transform.localPosition = Vector3.up * house.HeightOf(0);
            bool isShown = house.IsShown(HomeTemplate.Entrance);
            foreach (GameObject box in boxes)
                if (box.activeSelf != isShown) box.SetActive(isShown);
        }

        /// <summary>Deux piles, un peu de travers comme les pose un livreur.</summary>
        GameObject Put(int rank)
        {
            Vector3 place = new Vector3(OnlineOrders.SpotOf(rank).X, rank / 2 * Tall, OnlineOrders.SpotOf(rank).Y);
            return shapes.AddModel(transform, Model, place, rank * 47 % 31 - 15f);
        }

        /// <summary>Un colis touché par le doigt ? La zone déborde un peu du carton, petit sur un téléphone.</summary>
        public bool IsHit(Ray ray, out float distance)
        {
            distance = float.MaxValue;
            foreach (GameObject box in boxes)
                if (box.activeSelf && new Bounds(box.transform.position + Vector3.up * (Tall / 2f), new Vector3(Touch, Touch, Touch)).IntersectRay(ray, out float at) && at < distance) distance = at;
            return distance < float.MaxValue;
        }
    }
}
