using System;
using System.Collections.Generic;

namespace SimsBabi.Core.Online
{
    /// <summary>
    /// Les distributeurs La Vague : dépôt, retrait et solde, à toute heure et sans agent. Chez les adultes, on peut tenter d'en forcer un.
    /// Demandés par le créateur le 31 décembre 2026 : une chance de réussir sur trois, et un gain tiré au sort entre 10 000 et 750 000 F.
    /// </summary>
    public static partial class Atms
    {
        public const string Model = "distributeur";

        /// <summary>Réussite : une fois sur WinOdds. Gain au hasard, par billets de 1 000.</summary>
        public const int WinOdds = 3, MinGain = 10000, MaxGain = 750000, GainStep = 1000;

        /// <summary>Temps réel devant la machine, puis pendant lequel elle reste hors service, en secondes.</summary>
        public const int RobSeconds = 15, BrokenSeconds = 3600;

        /// <summary>Jours de jeu avant qu'un même joueur recommence : un jour réel.</summary>
        public const int RestDays = GameClock.DaysPerRealDay;

        /// <summary>Indices laissés par un braquage réussi, puis abandonné. Raté, c'est une étoile.</summary>
        public const float WonClues = 35f, LeftClues = 15f;

        /// <summary>Ajoute au plan d'une commune ou d'un quartier ses distributeurs (voir AtmPlaces.cs).</summary>
        internal static void Complete(string placeId, List<StreetProp> props)
        {
            if (!Places.TryGetValue(placeId, out float[] spots)) return;
            for (int i = 0; i + 2 < spots.Length; i += 3) props.Add(new StreetProp { Model = Model, Sign = Kiosk.WaveSign, X = spots[i], Y = spots[i + 1], Yaw = spots[i + 2] });
        }
    }

    /// <summary>Les distributeurs de la rue où l'on est : ceux qui sont hors service, et le braquage que l'on tente soi-même.</summary>
    public sealed class AtmState
    {
        /// <summary>Rang dans Kiosk.Of, puis heure du serveur où il remarche.</summary>
        public readonly Dictionary<int, long> Broken = new Dictionary<int, long>();

        /// <summary>Fin de son propre braquage, ou 0.</summary>
        public long RobbingUntil;

        public bool IsBroken(int index, long now) => Broken.TryGetValue(index, out long until) && now < until;

        public void Write(PacketWriter packet)
        {
            packet.Add(RobbingUntil).Add((byte)Broken.Count);
            foreach (KeyValuePair<int, long> one in Broken) packet.Add((byte)one.Key).Add(one.Value);
        }

        public static AtmState Read(PacketReader packet)
        {
            var state = new AtmState { RobbingUntil = packet.Long() };
            for (int left = packet.Byte(); left > 0; left--) state.Broken[packet.Byte()] = packet.Long();
            return state;
        }
    }
}
