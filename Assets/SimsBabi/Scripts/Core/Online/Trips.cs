namespace SimsBabi.Core.Online
{
    /// <summary>Où en est une course. Queue = on attend le départ d'un gbaka, d'un woro-woro ou d'un taxi.</summary>
    public enum TripPhase : byte { None, Queue, Searching, Coming, Waiting, Riding, Rating }

    /// <summary>La course en cours, vue par un téléphone : celui du client, ou celui du chauffeur.</summary>
    public sealed class RemoteTrip
    {
        public TripPhase Phase;
        public Service Service;
        public bool IsDriver;

        /// <summary>L'autre personne, et sa note ; vide tant qu'aucun chauffeur n'a accepté.</summary>
        public string PartnerName = "";
        public float Rating;

        /// <summary>La voiture qui vient, et la commune où elle roule.</summary>
        public string CarId = "", ModelId = "", CarCommuneId = "";
        public byte Color;

        /// <summary>Communes de départ et d'arrivée.</summary>
        public string From = "", To = "";
        public int Price;
        public bool WithWave;

        /// <summary>Vrai avec un chauffeur géré par le jeu : le client peut passer le trajet.</summary>
        public bool CanSkip;

        /// <summary>Là où il faut aller maintenant : la rencontre, puis l'arrivée.</summary>
        public string TargetCommuneId = "";
        public MapPoint Target;

        /// <summary>Fin de cette attente, à l'heure du serveur, ou 0.</summary>
        public long Until;

        /// <summary>UriDeliver : le nom du maquis, les plats commandés et leur prix ; Price est alors celui de la livraison.</summary>
        public string Kitchen = "", Meal = "";
        public int Food;

        /// <summary>Où est le livreur, pour qui n'est pas dans la rue.</summary>
        public MapPoint Place;
        public bool IsDelivery => Service == Service.UriDeliver;

        /// <summary>Le joueur conduit un gbaka ou un woro-woro : passagers à bord, places, et monde à l'arrêt. Price est ce qu'ils paieront à l'arrivée.</summary>
        public byte Aboard, Places, Waiting;
        public bool IsLine => IsDriver && Fares.IsStreet(Service);
        public int Total => Price + Food;

        /// <summary>Ce que le chauffeur touche, commission retirée.</summary>
        public int Gain => Fares.Gain(Price);
    }

    /// <summary>Une course proposée à un chauffeur en ligne. Le premier qui accepte l'a.</summary>
    public sealed class RemoteOffer
    {
        public int Id;
        public Service Service;
        public string ClientName = "", From = "", To = "";

        /// <summary>UriDeliver : où prendre la commande.</summary>
        public string Kitchen = "";
        public int Price;
        public bool WithWave;
        public long Until;
        public int Gain => Fares.Gain(Price);
    }
}
