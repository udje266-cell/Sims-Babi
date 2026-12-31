# Le serveur du jeu, seul : le jeu Android se fabrique à part.
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS fabrique
WORKDIR /jeu
COPY Assets/SimsBabi/Scripts/Core Assets/SimsBabi/Scripts/Core
COPY Assets/SimsBabi/Resources/*.txt Assets/SimsBabi/Resources/
COPY Serveur Serveur
# Compilé d'avance : le démarrage est plus court sur un petit serveur.
RUN dotnet publish Serveur -c Release -r linux-x64 --self-contained false -p:PublishReadyToRun=true -o /serveur

FROM mcr.microsoft.com/dotnet/aspnet:8.0
WORKDIR /serveur
COPY --from=fabrique /serveur .
ENTRYPOINT ["dotnet", "Serveur.dll", "--urls", "http://0.0.0.0:8080", "--donnees", "/var/data/ville"]
