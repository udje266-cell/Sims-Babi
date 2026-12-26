using System;
using System.Collections.Generic;

namespace SimsBabi.Core.Online
{
    public sealed class CircleMember
    {
        public string Id = "", Name = "";

        /// <summary>Mois où il n'a pas pu cotiser, visibles de tous.</summary>
        public int Missed;
    }

    /// <summary>Un membre qui n'a pas cotisé pour un autre.</summary>
    public sealed class CircleDebt
    {
        public string From = "", To = "";
    }

    /// <summary>
    /// Une tontine entre amis, payée avec La Vague. Chaque fin de mois, tous cotisent pour un membre, dans un ordre tiré au sort.
    /// L'argent va toujours d'un joueur à un autre : celui qui manque une cotisation la doit, et n'en recevra pas de cet ami-là.
    /// </summary>
    public sealed class Circle
    {
        public const int MinMembers = 3, MaxMembers = 8;
        public static readonly int[] Amounts = { 10000, 25000, 50000, 100000 };

        /// <summary>Le premier membre l'a créée ; une fois lancée, l'ordre est celui des versements.</summary>
        public string OrganizerId = "";
        public int Amount;
        public List<CircleMember> Members = new List<CircleMember>();
        public List<CircleDebt> Debts = new List<CircleDebt>();
        public bool IsRunning;
        public int RoundsDone;

        /// <summary>Fin du mois en cours, en minutes de l'heure commune.</summary>
        public double NextRoundAt;

        /// <summary>Ce que reçoit chacun à son tour : la cotisation de tous les autres.</summary>
        public int Pot => Amount * (Members.Count - 1);
        public bool IsFull => Members.Count >= MaxMembers;
        public CircleMember Winner => IsRunning && RoundsDone < Members.Count ? Members[RoundsDone] : null;
        public CircleMember Find(string id) => Members.Find(member => member.Id == id);
        public bool Owes(string from, string to) => Debts.Exists(debt => debt.From == from && debt.To == to);

        /// <summary>Tire l'ordre au sort et fixe le premier versement à la fin du mois.</summary>
        public void Launch(double now, Random random)
        {
            for (int i = Members.Count - 1; i > 0; i--)
            {
                int other = random.Next(i + 1);
                CircleMember moved = Members[i];
                Members[i] = Members[other];
                Members[other] = moved;
            }
            IsRunning = true;
            NextRoundAt = MonthAfter(now);
        }

        /// <summary>Minuit entre le dimanche et le lundi suivants.</summary>
        public static double MonthAfter(double now)
        {
            const double month = GameClock.DaysPerMonth * GameClock.MinutesPerDay;
            return (Math.Floor(now / month) + 1) * month;
        }

        /// <summary>Un tour. « pay » prend une somme sur le compte d'un membre, et répond faux s'il ne l'a pas.</summary>
        /// <returns>La somme réunie pour celui dont c'est le tour.</returns>
        public int PlayRound(Func<CircleMember, bool> pay, Action<CircleMember, CircleMember> settle)
        {
            // Les retards d'abord : l'argent va directement à celui qui l'attendait.
            foreach (CircleDebt debt in Debts.ToArray())
            {
                CircleMember late = Find(debt.From);
                if (!pay(late)) continue;
                Debts.Remove(debt);
                settle(late, Find(debt.To));
            }

            CircleMember winner = Winner;
            int collected = 0;
            foreach (CircleMember member in Members)
            {
                if (member == winner) continue;
                if (Owes(winner.Id, member.Id))
                {
                    // Il n'avait rien versé pour ce membre : ils sont quittes.
                    Debts.RemoveAll(debt => debt.From == winner.Id && debt.To == member.Id);
                    continue;
                }
                if (pay(member)) collected += Amount;
                else
                {
                    member.Missed++;
                    Debts.Add(new CircleDebt { From = member.Id, To = winner.Id });
                }
            }
            RoundsDone++;
            NextRoundAt += GameClock.DaysPerMonth * GameClock.MinutesPerDay;
            return collected;
        }
    }
}
