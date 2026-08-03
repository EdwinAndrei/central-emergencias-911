# =========================================================
# ETAPA 1: COMPILAR Y PUBLICAR EL WORKER
# =========================================================

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build

ARG BUILD_CONFIGURATION=Release

WORKDIR /src

# Copiamos primero los archivos de proyecto para restaurar NuGet.
COPY ["CentralEmergencias/CentralEmergencias.Worker/CentralEmergencias.Worker.csproj", "CentralEmergencias/CentralEmergencias.Worker/"]

COPY ["CentralEmergencias/CentralEmergencias.Shared/CentralEmergencias.Shared.csproj", "CentralEmergencias/CentralEmergencias.Shared/"]

RUN dotnet restore \
    "CentralEmergencias/CentralEmergencias.Worker/CentralEmergencias.Worker.csproj"

# Copiamos el resto del repositorio.
COPY . .

# Entramos al proyecto del Worker.
WORKDIR "/src/CentralEmergencias/CentralEmergencias.Worker"

# Publicamos el Worker.
RUN dotnet publish \
    "CentralEmergencias.Worker.csproj" \
    -c $BUILD_CONFIGURATION \
    -o /app/publish \
    --no-restore \
    /p:UseAppHost=false

# =========================================================
# ETAPA 2: EJECUTAR EL WORKER
# =========================================================

FROM mcr.microsoft.com/dotnet/runtime:10.0 AS final

WORKDIR /app

COPY --from=build /app/publish .

ENTRYPOINT ["dotnet", "CentralEmergencias.Worker.dll"]