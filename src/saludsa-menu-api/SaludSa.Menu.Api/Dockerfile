FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS base
WORKDIR /app
EXPOSE 80
EXPOSE 443

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY ["saludsa-menu-api/SaludSa.Menu.Api/SaludSa.Menu.Api.csproj", "saludsa-menu-api/SaludSa.Menu.Api/"]
RUN dotnet restore "saludsa-menu-api/SaludSa.Menu.Api/SaludSa.Menu.Api.csproj"
COPY . .
WORKDIR "/src/saludsa-menu-api/SaludSa.Menu.Api"
RUN dotnet build "SaludSa.Menu.Api.csproj" -c Release -o /app/build

FROM build AS publish
RUN dotnet publish "SaludSa.Menu.Api.csproj" -c Release -o /app/publish

FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .
ENTRYPOINT ["dotnet", "SaludSa.Menu.Api.dll"]
