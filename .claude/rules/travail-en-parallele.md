# Travailler à plusieurs agents

Quatre agents sont dans `.claude/agents` : `unity` (téléphone), `serveur` (serveur et règles du jeu), `tests`, `relecture`. Une petite correction se fait sans eux : chaque agent use la limite du forfait. Au plus trois agents à la fois.

## À qui est chaque fichier

| Qui | Fichiers |
|---|---|
| `unity` | `Assets/SimsBabi/Scripts/Game/`, `Assets/SimsBabi/Editor/`, `Outils/Apercu/Unity.cs` |
| `serveur` | `Serveur/`, `Assets/SimsBabi/Scripts/Core/` sauf les trois fichiers du contrat |
| `tests` | `Serveur.Tests/`, `Assets/SimsBabi/Tests/` |
| `relecture` | aucun, il lit seulement |
| Session principale | tout le reste, dont le contrat (`Core/Online/Protocol.cs`, `Core/Online/OnlineClient.cs`, `Core/SaveData.cs`), `CLAUDE.md`, `Docs/`, `Packages/`, la scène, `Resources/` et `Outils/` |

Un fichier n'a qu'un seul agent à la fois. Deux agents du même genre travaillent ensemble seulement sur des fichiers différents, nommés dans leur consigne. Dans ce cas, `GameManager.cs`, `StreetHud.cs`, `Ui.cs`, `GameServer.cs`, `World.cs` et `Player.cs` restent à la session principale, qui fait les branchements à la fin.

## Dans l'ordre

1. **Préparer.** `git fetch`, puis regarder si une autre branche `claude/*` change les mêmes fichiers. Vérifier que `dotnet --version` répond ; sinon installer `dotnet-sdk-8.0` une fois, avant de lancer les agents.
2. **Écrire le contrat.** La session principale ajoute les actions, les paquets, les champs enregistrés et `Protocol.Version` (au-dessus de toutes les branches), compile, puis **commite**. Les agents partent du dernier commit : ce qui n'est pas commité leur manque.
3. **Lancer ensemble**, dans un même message, `serveur` et `unity`. `tests` peut partir en même temps sur du code déjà en place ; pour la nouvelle fonction, il attend l'étape 4.
4. **Réunir une branche à la fois** : `serveur`, puis `unity`, puis `tests`. Compiler et tester après chacune. En cas de conflit, garder les deux ajouts, jamais un côté en bloc.
5. **Tout vérifier** une fois réuni, sans agent en cours :
   - `dotnet build Outils/Apercu/Apercu.csproj`
   - `dotnet test .claude/verification`
   - `dotnet test Serveur.Tests`, tests réseau compris
   - l'éditeur Unity et les captures, s'il est installé.
6. **Relire** avec `relecture`, corriger, puis pousser.

Ne pas lancer en parallèle deux tâches dont l'une attend le résultat de l'autre.

## La consigne d'un agent

Il ne voit pas la conversation. Lui donner : le but pour le joueur, les décisions du créateur mot pour mot, les fichiers qu'il peut toucher, le commit du contrat, et comment savoir que c'est fini.
