using System;
using System.Collections.Generic;
using SimsBabi.Core;
using SimsBabi.Core.Online;
using UnityEngine;

namespace SimsBabi.Game
{
    /// <summary>Apparences toutes faites, et passage d'une apparence à un personnage animé.</summary>
    public static class Look
    {
        /// <summary>Coiffures les plus vues en ville, par numéro dans Wardrobe.Hairs ; les plus courantes reviennent plusieurs fois.</summary>
        static readonly int[][] CommonHairs = { new[] { 3, 4, 5, 6, 6, 6, 7, 7, 8, 8, 9, 10, 11, 13, 14 }, new[] { 0, 1, 1, 1, 2, 2, 3, 8, 9 } };
        static readonly int[] ShortestAtRandom = { 150, 162 };
        static readonly string[] Skeletons = { "personnage_f", "personnage_h" };

        /// <summary>Apparence stable pour un voisin, d'après son prénom.</summary>
        public static PlayerLook ForNeighbour(Neighbour neighbour)
        {
            int seed = 0;
            foreach (char c in neighbour.Name) seed = seed * 31 + c;
            return AtRandom(neighbour.IsWoman ? 0 : 1, new System.Random(seed));
        }

        /// <summary>Celui chez qui l'on est : un joueur, ou un habitant du jeu dont le visage vient de son tirage.</summary>
        public static PlayerLook ForHost(OnlineClient client) => Citizens.Is(client.HostId) ? ForPasser(Citizens.SeedOf(client.HostId), Citizens.IsWoman(Citizens.SeedOf(client.HostId))) : client.HostLook;

        /// <summary>Passant de la rue, toujours le même pour une place donnée.</summary>
        public static PlayerLook ForPasser(int seed, bool isWoman) => AtRandom(isWoman ? 0 : 1, new System.Random(seed));

        public static PlayerLook AtRandom(int sex, System.Random random)
        {
            var look = new PlayerLook
            {
                Sex = (byte)sex, Skin = Any(Wardrobe.Skins, random), Eyes = (byte)random.Next(3), Brows = Any(Wardrobe.Brows, random),
                Hair = HairFor(sex, random), HairColor = (byte)(random.Next(4) == 0 ? random.Next(3) : 0),
                Beard = (byte)(sex == 1 && random.Next(2) == 0 ? random.Next(Wardrobe.Beards.Count) : 0),
                Top = Any(Wardrobe.Tops(sex), random), TopColor = Any(Wardrobe.Fabrics, random),
                Bottom = Any(Wardrobe.Bottoms(sex), random), BottomColor = Any(Wardrobe.Fabrics, random),
                Shoes = (byte)(1 + random.Next(Wardrobe.Shoes(sex).Count - 1)), ShoesColor = (byte)random.Next(4)
            };
            // Deux tirages additionnés : les visages restent proches de la moyenne.
            for (int i = 0; i < look.Shape.Length; i++) look.Shape[i] = (byte)(64 + random.Next(65) + random.Next(64));
            look.Height = (byte)(ShortestAtRandom[sex] + random.Next(15) + random.Next(15));
            // Entre 18 et 28 kilos par mètre carré, le plus souvent autour de 22 : surtout des corps minces et moyens.
            look.Weight = (byte)Mathf.RoundToInt((18 + random.Next(5) + random.Next(4) + (random.Next(6) == 0 ? 3 : 0)) * look.Height * look.Height / 10000f);
            BodyMeasures.Clamp(look);
            return look;
        }

        static byte HairFor(int sex, System.Random random) => (byte)CommonHairs[sex][random.Next(CommonHairs[sex].Length)];

        static byte Any<T>(List<T> list, System.Random random) => (byte)random.Next(list.Count);

        /// <summary>Crée le personnage, l'habille et le renvoie avec son lecteur d'animations.</summary>
        /// <param name="child">Un enfant ou un adolescent du jeu ; null pour un adulte. Le bébé a son modèle (voir SimView).</param>
        public static ClipPlayer Create(PlayerLook look, Transform parent, Shapes shapes, bool isPortrait = false, float hideBeyond = 0f, Child child = null, bool isInUniform = false, Uniform uniform = Uniform.None)
        {
            int sex = look.Sex % 2;
            string model = "Modeles/" + Skeletons[sex];
            GameObject body = UnityEngine.Object.Instantiate(Resources.Load<GameObject>(model), parent, false);
            body.name = Skeletons[sex];
            var person = body.AddComponent<Person>();
            person.SetChild(child, isInUniform);
            person.SetUniform(uniform);
            person.Initialize(look, shapes, isPortrait, hideBeyond);
            return new ClipPlayer(body, model);
        }
    }
}
