using System.Runtime.CompilerServices;

// Les tests installent quelqu'un ou salissent la vaisselle sans attendre le hasard ; le jeu, lui, n'y a pas accès.
[assembly: InternalsVisibleTo("SimsBabi.Core.Tests")]
[assembly: InternalsVisibleTo("Tests")]
