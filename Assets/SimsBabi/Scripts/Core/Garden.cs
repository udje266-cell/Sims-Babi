using System;
using System.Collections.Generic;

namespace SimsBabi.Core
{
    /// <summary>Ce qu'on peut semer dans un bac.</summary>
    public sealed class Crop
    {
        public string Id, Name;
        public int Level, Seeds, Days, Price, Meals;

        public static readonly IReadOnlyList<Crop> All = new[]
        {
            new Crop { Id = "gombo", Name = "Gombo", Seeds = 500, Days = 2, Price = 3500, Meals = 2 },
            new Crop { Id = "tomate", Name = "Tomate", Level = 1, Seeds = 1000, Days = 3, Price = 7000, Meals = 3 },
            new Crop { Id = "piment", Name = "Piment", Level = 3, Seeds = 1500, Days = 4, Price = 12000, Meals = 2 },
            new Crop { Id = "aubergine", Name = "Aubergine", Level = 5, Seeds = 2500, Days = 5, Price = 18000, Meals = 6 },
        };

        public static Crop Find(string id)
        {
            foreach (Crop crop in All)
                if (crop.Id == id) return crop;
            return null;
        }
    }

    /// <summary>
    /// Le bac potager : un seul par logement. La culture gagne un jour chaque fois qu'on l'arrose, une fois par jour ;
    /// un arrosage raté fait une récolte plus maigre.
    /// </summary>
    public sealed class Garden
    {
        public const string FurnitureId = "garden";
        const int WaterPoints = 18, HarvestPoints = 25;
        const float WorstHarvest = 0.4f;

        readonly World world;
        int care;

        internal Garden(World world) => this.world = world;

        public Crop Crop { get; private set; }

        /// <summary>Jours de pousse gagnés, et dernier jour arrosé.</summary>
        public int Grown { get; private set; }
        public int WateredDay { get; private set; } = -1;

        public bool IsRipe => Crop != null && Grown >= Crop.Days;
        public bool IsThirsty => Crop != null && !IsRipe && WateredDay != world.Clock.Day;

        /// <summary>Soin moyen, de 0 à 1.</summary>
        public float Care => Grown == 0 ? 1f : care / (100f * Grown);
        public int SalePrice => Crop == null ? 0 : (int)(Crop.Price * (WorstHarvest + (1f - WorstHarvest) * Care)) / 100 * 100;
        public int Meals => Crop == null ? 0 : Math.Max(1, (int)Math.Round(Crop.Meals * (WorstHarvest + (1f - WorstHarvest) * Care)));

        /// <summary>Ce que montre le bac : 0 terre nue, 1 pousses, 2 plants, 3 à récolter.</summary>
        public int Stage => Crop == null ? 0 : IsRipe ? 3 : Grown * 2 >= Crop.Days ? 2 : 1;

        public bool Plant(Crop crop)
        {
            if (Crop != null || crop == null || !world.Owns(FurnitureId)) return false;
            if (world.Skills.Level(Skill.Gardening) < crop.Level)
            {
                world.Notify($"Jardinage niveau {crop.Level} demandé.");
                return false;
            }
            if (!world.TryPay(crop.Seeds, $"Semences, {crop.Name}")) return false;
            Crop = crop;
            Grown = care = 0;
            WateredDay = -1;
            world.ChangeLooks();
            return true;
        }

        public bool Water(int score)
        {
            if (!IsThirsty || !world.Owns(FurnitureId)) return false;
            WateredDay = world.Clock.Day;
            Grown++;
            care += score;
            world.Skills.Gain(Skill.Gardening, WaterPoints * Math.Max(20, score) / 100);
            world.Player.Needs[NeedType.Fun] += 4f;
            world.ChangeLooks();
            world.Notify(IsRipe ? $"{Crop.Name} : c'est prêt, tu peux récolter !" : score >= 60 ? "Bien arrosé. Reviens demain." : "Arrosage raté : la récolte sera plus maigre.");
            return true;
        }

        public bool Harvest(bool sell)
        {
            if (!IsRipe || !world.Owns(FurnitureId)) return false;
            if (sell) world.Earn(SalePrice, CashOrigin.Sale);
            else world.AddProvisions(Meals);
            world.Notify(sell ? $"{Crop.Name} : vendu {Francs.Of(SalePrice)}." : $"{Crop.Name} : {Meals} repas de provisions.");
            world.Skills.Gain(Skill.Gardening, HarvestPoints);
            world.Feelings.Feel("recolte");
            world.Report(Wish.Harvested);
            Clear();
            return true;
        }

        /// <summary>Le bac est vendu, ou resté dans l'ancien logement.</summary>
        internal void Clear()
        {
            Crop = null;
            Grown = care = 0;
            WateredDay = -1;
            world.ChangeLooks();
        }

        internal void SaveTo(SaveData data)
        {
            data.cropId = Crop?.Id ?? "";
            data.cropDays = Grown;
            data.cropCare = care;
            data.wateredDay = WateredDay;
        }

        internal void LoadFrom(SaveData data)
        {
            Crop = Crop.Find(data.cropId);
            Grown = data.cropDays;
            care = data.cropCare;
            WateredDay = data.wateredDay;
        }
    }
}
