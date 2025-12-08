# Imagen base para runtime
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS base
WORKDIR /app
EXPOSE 8080
EXPOSE 8081

# Imagen base para build
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Copiar archivos de proyecto y restaurar dependencias
COPY ["src/Servicios/Reportes/Reportes.Api/Reportes.Api.csproj", "src/Servicios/Reportes/Reportes.Api/"]
COPY ["src/Servicios/Reportes/Reportes.Aplicacion/Reportes.Aplicacion.csproj", "src/Servicios/Reportes/Reportes.Aplicacion/"]
COPY ["src/Servicios/Reportes/Reportes.Dominio/Reportes.Dominio.csproj", "src/Servicios/Reportes/Reportes.Dominio/"]
COPY ["src/Servicios/Reportes/Reportes.Infraestructura/Reportes.Infraestructura.csproj", "src/Servicios/Reportes/Reportes.Infraestructura/"]
COPY ["src/Compartido/Dominio.Compartido/Dominio.Compartido.csproj", "src/Compartido/Dominio.Compartido/"]
COPY ["src/Compartido/Aplicacion.Compartido/Aplicacion.Compartido.csproj", "src/Compartido/Aplicacion.Compartido/"]
COPY ["src/Compartido/Infraestructura.Compartido/Infraestructura.Compartido.csproj", "src/Compartido/Infraestructura.Compartido/"]

RUN dotnet restore "src/Servicios/Reportes/Reportes.Api/Reportes.Api.csproj"

# Copiar todo el código y compilar
COPY . .
WORKDIR "/src/src/Servicios/Reportes/Reportes.Api"
RUN dotnet build "Reportes.Api.csproj" -c Release -o /app/build

# Publicar
FROM build AS publish
RUN dotnet publish "Reportes.Api.csproj" -c Release -o /app/publish /p:UseAppHost=false

# Imagen final
FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .
ENTRYPOINT ["dotnet", "Reportes.Api.dll"]
