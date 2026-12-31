# Le serveur du jeu et la version iPhone (PWA) : le jeu Android se fabrique à part.
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS fabrique
WORKDIR /jeu
COPY Assets/SimsBabi/Scripts/Core Assets/SimsBabi/Scripts/Core
COPY Assets/SimsBabi/Resources/*.txt Assets/SimsBabi/Resources/
COPY Serveur Serveur
# Compilé d'avance : le démarrage est plus court sur un petit serveur.
RUN dotnet publish Serveur -c Release -r linux-x64 --self-contained false -p:PublishReadyToRun=true -o /serveur

# La page est trop lourde pour git : elle est gardée par Git LFS, et Render n'en reçoit que l'étiquette.
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS page
COPY Telechargement/page.sha256 /
ADD https://github.com/udje266-cell/Sims-Babi/raw/claude/pensive-carson-oemocs/Telechargement/page.tar /page.tar
RUN sha256sum -c /page.sha256 && mkdir /page && tar -xf /page.tar -C /page

FROM mcr.microsoft.com/dotnet/aspnet:8.0
WORKDIR /serveur
COPY --from=fabrique /serveur .
COPY --from=page /page page
ENTRYPOINT ["dotnet", "Serveur.dll", "--urls", "http://0.0.0.0:8080", "--donnees", "/var/data/ville"]
