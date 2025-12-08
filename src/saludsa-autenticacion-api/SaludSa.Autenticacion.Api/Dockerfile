# Imagen base para runtime
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS base
WORKDIR /app
EXPOSE 8080
EXPOSE 8081

# Imagen base para build
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Copiar archivos de proyecto y restaurar dependencias
COPY ["src/Servicios/Autenticacion/Autenticacion.Api/Autenticacion.Api.csproj", "src/Servicios/Autenticacion/Autenticacion.Api/"]
COPY ["src/Servicios/Autenticacion/Autenticacion.Aplicacion/Autenticacion.Aplicacion.csproj", "src/Servicios/Autenticacion/Autenticacion.Aplicacion/"]
COPY ["src/Servicios/Autenticacion/Autenticacion.Dominio/Autenticacion.Dominio.csproj", "src/Servicios/Autenticacion/Autenticacion.Dominio/"]
COPY ["src/Servicios/Autenticacion/Autenticacion.Infraestructura/Autenticacion.Infraestructura.csproj", "src/Servicios/Autenticacion/Autenticacion.Infraestructura/"]
COPY ["src/Compartido/Dominio.Compartido/Dominio.Compartido.csproj", "src/Compartido/Dominio.Compartido/"]
COPY ["src/Compartido/Aplicacion.Compartido/Aplicacion.Compartido.csproj", "src/Compartido/Aplicacion.Compartido/"]
COPY ["src/Compartido/Infraestructura.Compartido/Infraestructura.Compartido.csproj", "src/Compartido/Infraestructura.Compartido/"]

RUN dotnet restore "src/Servicios/Autenticacion/Autenticacion.Api/Autenticacion.Api.csproj"

# Copiar todo el código y compilar
COPY . .
WORKDIR "/src/src/Servicios/Autenticacion/Autenticacion.Api"
RUN dotnet build "Autenticacion.Api.csproj" -c Release -o /app/build

# Publicar
FROM build AS publish
RUN dotnet publish "Autenticacion.Api.csproj" -c Release -o /app/publish /p:UseAppHost=false

# Imagen final
FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .
ENTRYPOINT ["dotnet", "Autenticacion.Api.dll"]

