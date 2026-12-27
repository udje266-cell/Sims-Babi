using System.Collections.Generic;
using SimsBabi.Core;
using SimsBabi.Core.Online;
using UnityEngine;

namespace SimsBabi.Game
{
    /// <summary>Le quartier dans le téléphone : les nouvelles des voisins, puis où chacun se trouve en ce moment.</summary>
    public sealed partial class PhoneScreen
    {
        static readonly Color QuarterColor = new Color(0.66f, 0.32f, 0.3f);
        const float NewsHeight = 116f;

        void ShowQuarter()
        {
            Head("Quartier", QuarterColor);
            Quarter quarter = world.Quarter;
            if (quarter.Unread > 0) client.Do(ActionKind.ReadNews);
            IReadOnlyList<QuarterNews> news = quarter.News;
            float newsHeight = news.Count > 0 ? news.Count * NewsHeight : 84f;
            RectTransform list = List(4f, 2f * Heading + newsHeight + Neighbour.All.Count * Row);
            Ui.Label(list, new Rect(Pad, 0f, Column, Heading), "Les nouvelles", Ui.Small, Ui.Muted);
            float y = Heading;
            if (news.Count == 0) Ui.Label(list, new Rect(Pad, y, Column, 76f), "Rien de neuf. Reviens demain.", Ui.Small);
            foreach (QuarterNews each in news)
            {
                AddNews(list, y, each);
                y += NewsHeight;
            }
            y = Heading + newsHeight;
            Ui.Label(list, new Rect(Pad, y, Column, Heading), "En ce moment", Ui.Small, Ui.Muted);
            y += Heading;
            foreach (Neighbour neighbour in Neighbour.All)
            {
                Neighbour rival = quarter.RivalOf(neighbour);
                string trade = quarter.TradeOf(neighbour).NameFor(neighbour.IsWoman);
                AddRow(list, y, neighbour.Name.Substring(0, 1), NeighbourColor, neighbour.Name, rival != null ? $"Fâché{(neighbour.IsWoman ? "e" : "")} avec {rival.Name}" : trade.Substring(0, 1).ToUpperInvariant() + trade.Substring(1),
                    null, quarter.PlaceOf(neighbour), Ui.Muted);
                y += Row;
            }
        }

        void AddNews(RectTransform list, float y, QuarterNews news)
        {
            var row = Ui.Box(list, new Rect(0f, y, Inside, NewsHeight - 8f), Ui.Card);
            Ui.Icon(row.transform, new Rect(20f, 34f, 40f, 40f), news.Icon, news.Kind == NewsKind.Quarrel ? Ui.GoldEdge : Color.white);
            Ui.Fit(Ui.Label(row.transform, new Rect(78f, 4f, Inside - 90f, 70f), news.Text, Ui.Small));
            Ui.Label(row.transform, new Rect(78f, 70f, Inside - 90f, 34f), AgeOf(news.Day), Ui.Small, Ui.Muted);
        }

        string AgeOf(int day)
        {
            int age = world.Clock.Day - day;
            return age <= 0 ? "Aujourd'hui" : age == 1 ? "Hier" : $"Il y a {age} jours";
        }
    }
}
