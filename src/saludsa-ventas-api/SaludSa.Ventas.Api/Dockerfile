# Etapa de compilación
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Copiar archivos de proyecto
COPY ["SaludSa.Ventas.Api/SaludSa.Ventas.Api.csproj", "SaludSa.Ventas.Api/"]
COPY ["SaludSa.Ventas.Core/SaludSa.Ventas.Core.csproj", "SaludSa.Ventas.Core/"]
COPY ["SaludSa.Ventas.Infraestructura/SaludSa.Ventas.Infraestructura.csproj", "SaludSa.Ventas.Infraestructura/"]
COPY ["../SaludSa.Compartido/SaludSa.Compartido.csproj", "../SaludSa.Compartido/"]

# Restaurar dependencias
RUN dotnet restore "SaludSa.Ventas.Api/SaludSa.Ventas.Api.csproj"

# Copiar todo el código
COPY . .

# Compilar
WORKDIR "/src/SaludSa.Ventas.Api"
RUN dotnet build "SaludSa.Ventas.Api.csproj" -c Release -o /app/build

# Publicar
FROM build AS publish
RUN dotnet publish "SaludSa.Ventas.Api.csproj" -c Release -o /app/publish /p:UseAppHost=false

# Etapa final
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
COPY --from=publish /app/publish .

# Exponer puertos
EXPOSE 7008

ENTRYPOINT ["dotnet", "SaludSa.Ventas.Api.dll"]


