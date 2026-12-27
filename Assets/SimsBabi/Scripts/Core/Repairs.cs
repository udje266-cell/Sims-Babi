using System;

namespace SimsBabi.Core
{
    /// <summary>
    /// Les appareils électriques tombent en panne, surtout au lendemain d'un délestage.
    /// On répare soi-même, au risque de prendre le jus, ou on paie un technicien.
    /// </summary>
    public sealed class Repairs
    {
        public const int Good = 50;
        const double BreakChance = 0.015, BreakChanceAfterCut = 0.06;
        const int Points = 45, FailPoints = 10;
        const float FixEnergy = 6f, ShockEnergy = 14f;

        readonly World world;

        internal Repairs(World world) => this.world = world;

        /// <summary>Appareil ouvert sur l'établi. N'est pas sauvegardé.</summary>
        public Furniture Open { get; private set; }

        public void Forget() => Open = null;

        /// <summary>Les pièces, quand on répare soi-même.</summary>
        public static int PartsPrice(Furniture item) => Round(item.Definition.Price * 0.04f);

        /// <summary>Le technicien, pièces comprises. Il réussit toujours.</summary>
        public static int TechnicianPrice(Furniture item) => Math.Max(5000, Round(item.Definition.Price * 0.18f));

        static int Round(float price) => Math.Max(500, (int)Math.Ceiling(price / 500f) * 500);

        /// <summary>Une panne par jour au plus.</summary>
        internal void NewDay(bool hadCut)
        {
            double chance = hadCut ? BreakChanceAfterCut : BreakChance;
            foreach (Furniture item in world.Furniture)
            {
                if (!item.Definition.NeedsPower || item.IsBroken || world.Random.NextDouble() >= chance) continue;
                Break(item);
                return;
            }
        }

        public void Break(Furniture item)
        {
            item.IsBroken = true;
            world.ChangeLooks();
            world.Notify($"{item.Definition.Name} : en panne. Touche l'appareil pour le réparer.");
            world.Inspire("panne");
        }

        public bool Start(Furniture item)
        {
            if (item == null || !item.IsBroken || !world.TryPay(PartsPrice(item), $"Pièces, {item.Definition.Name}")) return false;
            Open = item;
            return true;
        }

        public void Finish(int score)
        {
            Furniture item = Open;
            Open = null;
            if (item == null || !item.IsBroken) return;
            bool isFixed = score >= Good;
            world.Skills.Gain(Skill.Repair, isFixed ? Points * score / 100 + 15 : FailPoints);
            world.Player.Needs[NeedType.Energy] -= isFixed ? FixEnergy : ShockEnergy;
            if (isFixed) world.Report(Wish.Repaired);
            if (isFixed) world.Feelings.Feel("repare");
            else world.Feelings.Fail("jus");
            if (isFixed) Fix(item);
            else world.Notify("Court-circuit ! Tu as pris le jus, et la panne est toujours là.");
        }

        public bool CallTechnician(Furniture item)
        {
            if (item == null || !item.IsBroken || !world.TryPay(TechnicianPrice(item), $"Technicien, {item.Definition.Name}")) return false;
            Fix(item);
            return true;
        }

        void Fix(Furniture item)
        {
            item.IsBroken = false;
            world.ChangeLooks();
            world.Notify($"{item.Definition.Name} : ça remarche !");
        }
    }
}
