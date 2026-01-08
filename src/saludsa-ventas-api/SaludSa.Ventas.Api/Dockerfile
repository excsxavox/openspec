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

# Etapa final con Chromium para generación de PDF
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final

# Instalar Chromium y dependencias necesarias para PuppeteerSharp
RUN apt-get update && apt-get install -y \
    chromium \
    fonts-liberation \
    fonts-noto-color-emoji \
    fonts-noto-cjk \
    libasound2 \
    libatk-bridge2.0-0 \
    libatk1.0-0 \
    libcups2 \
    libdbus-1-3 \
    libdrm2 \
    libgbm1 \
    libgtk-3-0 \
    libnspr4 \
    libnss3 \
    libx11-xcb1 \
    libxcomposite1 \
    libxdamage1 \
    libxrandr2 \
    xdg-utils \
    --no-install-recommends \
    && rm -rf /var/lib/apt/lists/* \
    && apt-get clean

# Configurar variable de entorno para que PuppeteerSharp use Chromium del sistema
ENV PUPPETEER_EXECUTABLE_PATH=/usr/bin/chromium

WORKDIR /app
COPY --from=publish /app/publish .

# Exponer puertos
EXPOSE 7008

ENTRYPOINT ["dotnet", "SaludSa.Ventas.Api.dll"]

