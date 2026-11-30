# Etapa 1: compilar con el SDK (pesado, no llega a producción)
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Primero solo el .csproj: si no cambian los paquetes, Docker reutiliza el restore en caché
COPY Warmth_API.csproj .
RUN dotnet restore

COPY . .
RUN dotnet publish -c Release -o /app --no-restore /p:UseAppHost=false

# Etapa 2: solo el runtime de ASP.NET con la app publicada
FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=build /app .

# Usuario sin privilegios que ya trae la imagen oficial
USER $APP_UID

# Railway asigna el puerto en PORT al arrancar; 8080 si se corre fuera de Railway
CMD ["sh", "-c", "ASPNETCORE_HTTP_PORTS=${PORT:-8080} exec dotnet Warmth_API.dll"]
