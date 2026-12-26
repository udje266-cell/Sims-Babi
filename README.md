# Sims Babi

Simulation de vie en ligne qui se passe à Abidjan, pour mobile, en paysage. Unity 6 (URP) pour le téléphone, .NET 8 pour le serveur.

## Lancer

1. Le serveur, sur l'ordinateur : installer le [SDK .NET 8](https://dotnet.microsoft.com/download), puis `cd Serveur && dotnet run`. Il écoute sur le port 8080.
2. Le jeu : ouvrir ce dossier avec Unity **6000.3.31f1**, puis la scène `Assets/SimsBabi/Scenes/Maison.unity`, et appuyer sur **Play**. Tout le décor est créé au lancement.

### Deux téléphones Android

1. Mettre les téléphones et l'ordinateur sur le même Wi-Fi, et autoriser le port 8080 dans le pare-feu.
2. Dans la scène, sur l'objet qui porte `GameManager`, mettre `Server Address` à `ws://<adresse locale de l'ordinateur>:8080/jeu`.
3. **File > Build Profiles > Android > Build**, puis installer l'APK sur les deux téléphones.

Pour un vrai lancement, le serveur doit être derrière HTTPS et l'adresse commencer par `wss://` : en `ws://`, le secret du compte circule en clair.

### Se parler de vive voix

La voix est désactivée tant que le serveur n'a pas ses clés Vivox. Les étapes sont dans [Docs/ARCHITECTURE.md](Docs/ARCHITECTURE.md), partie « La voix ». La clé `Vivox__Key` ne va jamais dans le dépôt ni dans le jeu.

### Retrouver son compte avec Google

La liaison est désactivée tant que le serveur n'a pas ses identifiants Google :

1. Avoir une adresse publique en HTTPS pour le serveur. Google refuse les adresses locales du type `192.168.…`.
2. Dans la [console Google Cloud](https://console.cloud.google.com/apis/credentials), créer un identifiant OAuth de type **Application Web**, avec l'URI de redirection `https://<adresse du serveur>/compte/google/retour`.
3. Lancer le serveur avec les variables d'environnement `Google__ClientId`, `Google__ClientSecret` et `Google__AdressePublique` (`https://<adresse du serveur>`). Le secret ne va jamais dans le dépôt ni dans le jeu.

## Organisation

- `Assets/SimsBabi/Scripts/Core` : règles du jeu, sans Unity. Le même code tourne sur le téléphone et sur le serveur.
- `Assets/SimsBabi/Scripts/Core/Online` : messages échangés, trajets, plan de la rue, connexion.
- `Assets/SimsBabi/Scripts/Game` : affichage et contrôles.
- `Serveur`, `Serveur.Tests` : le serveur et ses tests (`cd Serveur.Tests && dotnet test`).
- `Outils/Robots` : faux joueurs, pour mesurer le serveur.
- `Outils/Apercu` : exécute le code du jeu hors de Unity, pour en tirer des images de contrôle.
- `Docs` : [architecture et coûts](Docs/ARCHITECTURE.md), [recherches](Docs/RECHERCHES.md), [crédits](Docs/CREDITS.md).
