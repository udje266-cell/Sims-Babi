# Sims Babi

Simulation de vie en ligne qui se passe à Abidjan, jouée sur un téléphone Android, en paysage. Unity 6 (URP) pour le jeu, .NET 8 pour le serveur.

## Lancer

1. Le serveur, sur l'ordinateur : installer le [SDK .NET 8](https://dotnet.microsoft.com/download), puis `cd Serveur && dotnet run`. Il écoute sur le port 8080.
2. Le jeu : ouvrir ce dossier avec Unity **6000.3.31f1**, puis la scène `Assets/SimsBabi/Scenes/Maison.unity`, et appuyer sur **Play**. Tout le décor est créé au lancement.

### L'APK

1. Unity avec le module **Android Build Support**, son SDK et son NDK : menu **BabiSims > Fabriquer l'APK**, ou, sans ouvrir l'éditeur,
   `Unity -batchmode -quit -projectPath . -buildTarget Android -executeMethod SimsBabi.EditorTools.AndroidBuild.Run -apk <fichier.apk> -serveur wss://<adresse du serveur>/jeu`.
2. L'adresse du serveur est dans `Assets/SimsBabi/Resources/serveur.txt` ; `-serveur` la remplace pour cette fabrication. Le téléphone doit pouvoir la joindre : sans serveur en ligne, l'application s'ouvre mais ne va pas plus loin que la connexion.
3. L'APK est signé avec la clé d'essai d'Unity : bon pour tester, pas pour une boutique.

### Le jeu web (abandonné le 29 décembre 2026)

1. Fabriquer la page, avec le module **Web Build Support** d'Unity : menu **BabiSims > Fabriquer le jeu web**, ou, sans ouvrir l'éditeur,
   `Unity -batchmode -quit -projectPath . -buildTarget WebGL -executeMethod SimsBabi.EditorTools.WebBuild.Run -page <dossier>`.
2. Lancer le serveur avec ce dossier : `cd Serveur && dotnet run --page <dossier>`. Il sert la page et la partie à la même adresse ; il n'y a rien à régler dans le jeu.
3. Ouvrir l'adresse du serveur dans un navigateur.

Les fichiers sont compressés en Brotli : hors de l'ordinateur lui-même, les navigateurs ne l'acceptent qu'en HTTPS. HTTPS protège aussi le secret du compte, et le micro l'exige.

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
