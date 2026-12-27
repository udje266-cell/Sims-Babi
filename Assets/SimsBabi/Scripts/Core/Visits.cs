using System;
using System.Collections.Generic;
using SimsBabi.Core.Online;

namespace SimsBabi.Core
{
    /// <summary>
    /// Les visites : des amis entrent, se servent des meubles et discutent, mais ne changent rien à la maison.
    /// Un visiteur garde ses propres besoins et son propre argent, ceux de sa partie à lui.
    /// </summary>
    public sealed partial class World
    {
        public const int MaxVisitors = 6;

        /// <summary>Un ami qui cuisine paie ce qu'il prend.</summary>
        public const int IngredientPrice = 700;

        /// <summary>La porte s'ouvre aux amis. Hors ligne, elle est toujours fermée.</summary>
        public bool IsHomeOpen { get; private set; } = true;

        /// <summary>Les amis peuvent aussi dormir et se doucher.</summary>
        public bool LendsBedAndShower { get; private set; }

        public int VisitorCount
        {
            get
            {
                int count = 0;
                foreach (SimAgent sim in sims)
                    if (sim.IsVisitor) count++;
                return count;
            }
        }

        public void SetAccess(bool isOpen, bool lendsBedAndShower)
        {
            IsHomeOpen = isOpen;
            LendsBedAndShower = lendsBedAndShower;
        }

        public SimAgent FindVisitor(string id) => sims.Find(sim => sim.IsVisitor && sim.Id == id);

        /// <summary>Renvoie null si un ami peut entrer, sinon la raison du refus.</summary>
        /// <param name="id">Celui qui frappe : l'autre joueur qui habite ici a toujours sa clé.</param>
        public string WhyCannotVisit(string id = "")
        {
            if (!HasHome) return $"{Player.Name} n'a pas de logement en ce moment";
            if (id.Length > 0 && id == Household.FlatmateId) return null;
            if (!IsHomeOpen) return $"{Player.Name} ne reçoit pas en ce moment";
            if (VisitorCount >= MaxVisitors) return $"Il y a déjà trop de monde chez {Player.Name}";
            return null;
        }

        /// <param name="own">Partie du visiteur : ses besoins, son argent et ses messages.</param>
        public SimAgent Welcome(string id, string name, PlayerLook look, World own)
        {
            var visitor = new SimAgent(this, name, HomeTemplate.Entrance, false, own) { Id = id, Look = look };
            sims.Add(visitor);
            PoseVersion++;
            SimsChanged?.Invoke();
            return visitor;
        }

        public void SeeOff(string id)
        {
            SimAgent visitor = FindVisitor(id);
            if (visitor == null) return;
            foreach (SimAgent sim in sims) sim.OnSimRemoved(visitor);
            visitor.CancelAll();
            sims.Remove(visitor);
            PoseVersion++;
            SimsChanged?.Invoke();
        }

        void SeeEveryoneOff()
        {
            for (int i = sims.Count - 1; i >= 0; i--)
                if (sims[i].IsVisitor) SeeOff(sims[i].Id);
        }

        // ---------------------------------------------------------------- Copie sur le téléphone

        public List<SimPose> Poses(long now)
        {
            var poses = new List<SimPose>();
            foreach (SimAgent sim in sims) poses.Add(sim.Pose(now));
            return poses;
        }

        /// <summary>Le même enfant, au même âge : en grandissant, il change de personnage.</summary>
        static bool IsSame(Child one, Child other) => one == null || other == null ? one == other : one.Slot == other.Slot && one.Stage == other.Stage;

        /// <summary>Reprend les habitants envoyés par le serveur. Un habitant déjà affiché garde son objet.</summary>
        public void ShowPoses(bool outside, List<SimPose> poses)
        {
            IsOutside = outside;
            var before = new List<SimAgent>(sims);
            sims.Clear();
            foreach (SimPose pose in poses)
            {
                SimAgent sim = before.Find(agent => agent.IsGuest == pose.IsGuest && agent.Id == pose.Id && agent.Housemate == pose.Housemate && IsSame(agent.Child, pose.Child) && (agent == Player || agent.Name == pose.Name));
                if (sim == null)
                    sim = new SimAgent(this, pose.Name, HomeTemplate.Entrance, pose.IsGuest, null, pose.Housemate != null ? Household.Find(pose.Housemate) ?? new Housemate { Person = pose.Housemate } : null, pose.Child)
                    {
                        Id = pose.Id, Look = pose.Look
                    };
                sims.Add(sim);
            }
            Guest = sims.Find(sim => sim.IsGuest);
            // En deux temps : un habitant peut discuter avec un autre placé plus loin dans la liste.
            for (int i = 0; i < poses.Count; i++) sims[i].Show(poses[i]);
            SimsChanged?.Invoke();
        }
    }
}
