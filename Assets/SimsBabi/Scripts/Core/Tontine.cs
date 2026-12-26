using System;

namespace SimsBabi.Core
{
    /// <summary>Tontine à cinq : chacun cotise chaque mois, et le pot revient à un membre différent à chaque tour.</summary>
    [Serializable]
    public sealed class Tontine
    {
        public const int Members = 5;
        public const int Contribution = 25000;
        public const int Pot = Members * Contribution;

        public bool IsActive;

        /// <summary>Tours déjà passés, et tour où le joueur reçoit le pot (à partir de 1).</summary>
        public int RoundsDone;
        public int MyRound;
    }
}
