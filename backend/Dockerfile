# Imagen de la API: se compila con el SDK de .NET 11 y corre sobre la imagen de ASP.NET Core 11.
# El contexto de construcción es la raíz del repositorio (docker-compose.yml lo fija así) por global.json.

FROM mcr.microsoft.com/dotnet/sdk:11.0 AS build
WORKDIR /src

# Primero solo lo que decide el restore: mientras no cambien los paquetes, Docker reutiliza esta capa.
COPY global.json ./
COPY backend/Directory.Build.props backend/
COPY backend/src/Reporteador.Core/Reporteador.Core.csproj backend/src/Reporteador.Core/
COPY backend/src/Reporteador.Datos/Reporteador.Datos.csproj backend/src/Reporteador.Datos/
COPY backend/src/Reporteador.Excel/Reporteador.Excel.csproj backend/src/Reporteador.Excel/
COPY backend/src/Reporteador.Pdf/Reporteador.Pdf.csproj backend/src/Reporteador.Pdf/
COPY backend/src/Reporteador.Api/Reporteador.Api.csproj backend/src/Reporteador.Api/
RUN dotnet restore backend/src/Reporteador.Api/Reporteador.Api.csproj

COPY backend/src/ backend/src/
RUN dotnet publish backend/src/Reporteador.Api/Reporteador.Api.csproj -c Release -o /app --no-restore -p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:11.0

# curl lo usa el healthcheck de docker-compose.yml; tzdata, la hora de México de "generado el".
RUN apt-get update \
    && DEBIAN_FRONTEND=noninteractive apt-get install -y --no-install-recommends curl tzdata \
    && rm -rf /var/lib/apt/lists/*

WORKDIR /app

# Usuario sin privilegios que traen las imágenes de .NET.
USER $APP_UID

COPY --from=build /app .
EXPOSE 8080
ENTRYPOINT ["dotnet", "Reporteador.Api.dll"]
