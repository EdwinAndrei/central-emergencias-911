FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build

ARG BUILD_CONFIGURATION=Release

WORKDIR /src

# Copiamos primero los archivos de proyecto.
# Esto permite que Docker restaure los paquetes NuGet.
COPY ["CentralEmergencias/CentralEmergencias.Api/CentralEmergencias.Api.csproj", "CentralEmergencias/CentralEmergencias.Api/"]

COPY ["CentralEmergencias/CentralEmergencias.Shared/CentralEmergencias.Shared.csproj", "CentralEmergencias/CentralEmergencias.Shared/"]

RUN dotnet restore \
    "CentralEmergencias/CentralEmergencias.Api/CentralEmergencias.Api.csproj"

# Copiamos todo el repositorio.
COPY . .

# Entramos al proyecto de la API.
WORKDIR "/src/CentralEmergencias/CentralEmergencias.Api"

# Generamos la versión que se ejecutará dentro del contenedor.
RUN dotnet publish \
    "CentralEmergencias.Api.csproj" \
    -c $BUILD_CONFIGURATION \
    -o /app/publish \
    --no-restore \
    /p:UseAppHost=false

# =========================================================
# ETAPA 2: EJECUTAR LA API
# =========================================================

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final

WORKDIR /app

# Instalamos curl para comprobar el endpoint /health.
RUN apt-get update \
    && apt-get install -y --no-install-recommends curl \
    && rm -rf /var/lib/apt/lists/*

# La API escuchará dentro del contenedor en el puerto 8080.
ENV ASPNETCORE_URLS=http://+:8080

EXPOSE 8080

# Copiamos el resultado compilado de la primera etapa.
COPY --from=build /app/publish .

# Iniciamos la API.
ENTRYPOINT ["dotnet", "CentralEmergencias.Api.dll"]