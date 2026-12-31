using System;
using System.Collections.Generic;
using SimsBabi.Core;
using SimsBabi.Core.Online;
using UnityEngine;

namespace SimsBabi.Game
{
    /// <summary>
    /// Les tenues de travail, lues dans Personnage/tenues_metier.txt (écrit par Outils/Uma/metiers.py). Elles ne sont ni en boutique ni dans la création :
    /// on ne les porte que pour travailler. Le corps, le visage et les cheveux restent ceux du joueur.
    /// </summary>
    public static class Uniforms
    {
        public struct Piece
        {
            public string Part, Texture;
            public Color Color;
        }

        static Dictionary<string, Piece[]> outfits;

        /// <param name="sex">0 = femme, 1 = homme, comme dans PlayerLook.</param>
        /// <returns>Les morceaux de cette tenue, ou null si elle n'a pas été dessinée.</returns>
        public static Piece[] Of(Uniform uniform, int sex)
        {
            if (uniform == Uniform.None) return null;
            if (outfits == null) Read();
            return outfits.TryGetValue(uniform + (sex == 0 ? "f" : "h"), out Piece[] pieces) ? pieces : null;
        }

        /// <summary>La tenue que porte ce joueur ; ceux du jeu ont la leur sans prendre de service.</summary>
        public static Uniform Worn(RemotePlayer player) => player.Uniform != Uniform.None ? player.Uniform : Of(player.OnDuty);

        static Uniform Of(DutyKind duty)
        {
            switch (duty)
            {
                case DutyKind.Police: return Uniform.Police;
                case DutyKind.Health: return Uniform.Ambulance;
                case DutyKind.Repair: return Uniform.Mechanic;
                case DutyKind.Law: return Uniform.Lawyer;
                case DutyKind.Fire: return Uniform.Firefighter;
                default: return Uniform.None;
            }
        }

        // Colonnes : tenue | nom | sexe | morceau;image;couleur | …
        static void Read()
        {
            outfits = new Dictionary<string, Piece[]>();
            foreach (string line in Resources.Load<TextAsset>("Personnage/tenues_metier").text.Split(new[] { '\n' }, StringSplitOptions.RemoveEmptyEntries))
            {
                string[] f = line.Trim().Split('|');
                var pieces = new Piece[f.Length - 3];
                for (int i = 0; i < pieces.Length; i++)
                {
                    string[] part = f[i + 3].Split(';');
                    pieces[i] = new Piece { Part = part[0], Texture = "Personnage/" + part[1], Color = Color.white };
                    if (part[2].Length > 0) ColorUtility.TryParseHtmlString(part[2], out pieces[i].Color);
                }
                outfits[f[1] + f[2]] = pieces;
            }
        }
    }
}
