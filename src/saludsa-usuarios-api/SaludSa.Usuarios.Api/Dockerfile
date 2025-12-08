# Imagen base para runtime
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS base
WORKDIR /app
EXPOSE 8080
EXPOSE 8081

# Imagen base para build
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Copiar archivos de proyecto y restaurar dependencias
COPY ["src/Servicios/Usuarios/Usuarios.Api/Usuarios.Api.csproj", "src/Servicios/Usuarios/Usuarios.Api/"]
COPY ["src/Servicios/Usuarios/Usuarios.Aplicacion/Usuarios.Aplicacion.csproj", "src/Servicios/Usuarios/Usuarios.Aplicacion/"]
COPY ["src/Servicios/Usuarios/Usuarios.Dominio/Usuarios.Dominio.csproj", "src/Servicios/Usuarios/Usuarios.Dominio/"]
COPY ["src/Servicios/Usuarios/Usuarios.Infraestructura/Usuarios.Infraestructura.csproj", "src/Servicios/Usuarios/Usuarios.Infraestructura/"]
COPY ["src/Compartido/Dominio.Compartido/Dominio.Compartido.csproj", "src/Compartido/Dominio.Compartido/"]
COPY ["src/Compartido/Aplicacion.Compartido/Aplicacion.Compartido.csproj", "src/Compartido/Aplicacion.Compartido/"]
COPY ["src/Compartido/Infraestructura.Compartido/Infraestructura.Compartido.csproj", "src/Compartido/Infraestructura.Compartido/"]

RUN dotnet restore "src/Servicios/Usuarios/Usuarios.Api/Usuarios.Api.csproj"

# Copiar todo el código y compilar
COPY . .
WORKDIR "/src/src/Servicios/Usuarios/Usuarios.Api"
RUN dotnet build "Usuarios.Api.csproj" -c Release -o /app/build

# Publicar
FROM build AS publish
RUN dotnet publish "Usuarios.Api.csproj" -c Release -o /app/publish /p:UseAppHost=false

# Imagen final
FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .
ENTRYPOINT ["dotnet", "Usuarios.Api.dll"]

