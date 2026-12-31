using System.Collections.Generic;
using SimsBabi.Core;
using SimsBabi.Core.Online;
using UnityEngine;

namespace SimsBabi.Game
{
    /// <summary>Les habitants gérés par le jeu qui marchent dans la rue, plus ou moins nombreux selon la commune et l'heure.</summary>
    public sealed class StreetCrowd : MonoBehaviour
    {
        /// <summary>Au-delà, le personnage n'est plus dessiné : inutile de l'animer.</summary>
        const float Reach = 45f;
        const float ModelSpeed = 1.25f / Walk.MetersPerSecond;

        sealed class Citizen
        {
            public Passer Passer;
            public ClipPlayer Player;
            public GameObject Body;
            public bool IsOut;
        }

        readonly List<Citizen> citizens = new List<Citizen>();
        Commune commune;

        /// <summary>Un passant à la fois : les habiller tous d'un coup figerait l'image.</summary>
        public IEnumerable<object> Steps(string communeId, Shapes shapes)
        {
            commune = Abidjan.City.FindPlace(communeId);
            // La cour de la prison n'est pas une commune.
            if (commune == null) yield break;
            foreach (Passer passer in Passers.Of(commune))
            {
                var body = new GameObject("Passant");
                body.transform.SetParent(transform, false);
                ClipPlayer player = Look.Create(Look.ForPasser(passer.Seed, passer.Seed % 2 == 0), body.transform, shapes, false, Reach);
                body.SetActive(false);
                citizens.Add(new Citizen { Passer = passer, Player = player, Body = body });
                yield return null;
            }
        }

        /// <param name="center">Ce que regarde la caméra.</param>
        /// <param name="steps">Pour s'écarter de ceux que l'on croise.</param>
        public void Tick(long now, float hour, Vector3 center, SideSteps steps)
        {
            if (commune == null) return;
            float share = Passers.ShareAt(commune, hour);
            foreach (Citizen citizen in citizens)
            {
                bool isWalking = citizen.Passer.At(now, out MapPoint position, out MapPoint direction);
                var place = new Vector3(position.X, 0f, position.Y);
                bool isNear = (place - center).magnitude < Reach;
                // On sort ou on rentre au bout du chemin, pas au milieu de la rue sous les yeux du joueur.
                if (!isWalking || !isNear) citizen.IsOut = citizen.Passer.Rank < share;
                bool isShown = citizen.IsOut && isNear, wasShown = citizen.Body.activeSelf;
                if (wasShown != isShown) citizen.Body.SetActive(isShown);
                if (!isShown) continue;
                var way = new Vector3(direction.X, 0f, direction.Y);
                citizen.Body.transform.localPosition = place + steps.Of(citizen.Body.transform, place, isWalking ? way : Vector3.zero, false, Time.deltaTime);
                Quaternion facing = Quaternion.LookRotation(way);
                citizen.Body.transform.localRotation = wasShown ? Quaternion.Slerp(citizen.Body.transform.localRotation, facing, 1f - Mathf.Exp(-6f * Time.deltaTime)) : facing;
                citizen.Player.Play(isWalking ? "Walk" : "Idle", isWalking ? ModelSpeed : 1f);
                citizen.Player.Tick(Time.deltaTime);
            }
        }

        void OnDestroy()
        {
            foreach (Citizen citizen in citizens) citizen.Player.Dispose();
        }
    }
}
