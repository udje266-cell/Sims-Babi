using SimsBabi.Core;
using UnityEngine;

namespace SimsBabi.Game
{
    /// <summary>La boîte de vitesses que l'on entend et que l'on lit au compteur. Elle ne change rien à la conduite, que le serveur calcule.</summary>
    public sealed class Gearbox
    {
        /// <summary>Vitesse où chaque rapport s'arrête, en part de la vitesse maximale.</summary>
        static readonly float[] Tops = { 0.24f, 0.43f, 0.63f, 0.84f, 1.05f };
        const float Idle = 0.16f, DownAt = 0.72f, ShiftSeconds = 0.22f;

        int gear;
        float shiftEnd;

        /// <summary>De 0,16 au ralenti à 1 au régime le plus haut.</summary>
        public float Revs { get; private set; } = Idle;
        public bool IsShifting => Time.time < shiftEnd;

        /// <summary>Le rapport à afficher : « R », « N », puis 1 à 5.</summary>
        static readonly string[] Numbers = { "1", "2", "3", "4", "5", "6", "7", "8" };
        public string Label { get; private set; } = "N";

        public void Tick(CarModel model, float speed, float push)
        {
            float part = Mathf.Abs(speed) / model.TopSpeed;
            if (gear < Tops.Length - 1 && part > Tops[gear]) Shift(1);
            else if (gear > 0 && part < Tops[gear - 1] * DownAt) Shift(-1);
            // Embrayage au départ : le moteur monte avant la voiture.
            float wanted = Mathf.Max(Idle + Mathf.Clamp01(push) * 0.2f, Mathf.Clamp01(part / Tops[gear]));
            if (IsShifting) wanted *= 0.7f;
            Revs = Mathf.Lerp(Revs, Mathf.Max(Idle, wanted), 1f - Mathf.Exp(-9f * Time.deltaTime));
            Label = speed < -0.1f ? "R" : part < 0.01f ? "N" : Numbers[Mathf.Min(gear, Numbers.Length - 1)];
        }

        void Shift(int step)
        {
            gear += step;
            shiftEnd = Time.time + ShiftSeconds;
        }
    }
}
