FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS base
WORKDIR /app
EXPOSE 80
EXPOSE 443

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY ["saludsa-perfil-api/SaludSa.Perfil.Api/SaludSa.Perfil.Api.csproj", "saludsa-perfil-api/SaludSa.Perfil.Api/"]
RUN dotnet restore "saludsa-perfil-api/SaludSa.Perfil.Api/SaludSa.Perfil.Api.csproj"
COPY . .
WORKDIR "/src/saludsa-perfil-api/SaludSa.Perfil.Api"
RUN dotnet build "SaludSa.Perfil.Api.csproj" -c Release -o /app/build

FROM build AS publish
RUN dotnet publish "SaludSa.Perfil.Api.csproj" -c Release -o /app/publish

FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .
ENTRYPOINT ["dotnet", "SaludSa.Perfil.Api.dll"]
