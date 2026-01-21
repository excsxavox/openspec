# SaludSa Requerimientos API

Microservicio para gestión de solicitudes de atención al cliente (requerimientos).

## Arquitectura

Este microservicio sigue una arquitectura hexagonal con las siguientes capas:

- **API**: Controladores REST y configuración de la aplicación
- **Core**: Lógica de negocio, entidades de dominio, casos de uso y DTOs
- **Infraestructura**: Persistencia con EF Core, repositorios y configuraciones

## Estructura de Base de Datos

### Esquema: `AtencionCliente`

#### Tabla: `Solicitudes`
- `IdSolicitudes` (GUID, PK)
- `IdClientes` (GUID) - Referencia lógica al microservicio de Clientes
- `IdCatTipoSolicitud` (nvarchar(100))
- `IdCatTipoSolicitante` (nvarchar(100))
- `NombreSolicitante` (nvarchar(255), nullable)
- `RelacionConTitular` (nvarchar(255), nullable)
- `Observacion` (nvarchar(MAX), nullable)
- `IdCatEstadoSolicitud` (nvarchar(100))
- `IdUsuarioAsignado` (GUID, nullable)
- `FechaResolucion` (datetime, nullable)
- `ObservacionResolucion` (nvarchar(MAX), nullable)
- Campos de auditoría estándar

#### Tabla: `TelefonosContacto`
- `IdTelefonosContacto` (GUID, PK)
- `IdSolicitudes` (GUID, FK → Solicitudes)
- `IdCatTipoContacto` (nvarchar(100))
- `CodigoPais` (nvarchar(10))
- `NumeroTelefono` (nvarchar(50))
- `EsPrincipal` (bit)
- Campos de auditoría estándar

## Configuración Inicial

### 1. Crear Base de Datos con Docker

```bash
# Desde la raíz del proyecto
cd src/saludsa-requerimientos-api
docker-compose up -d
```

Esto creará un contenedor SQL Server 2022 en el puerto 1433.

### 2. Ejecutar Script SQL

Ejecutar el script `scripts/crear-esquema-requerimientos.sql` para crear el esquema y las tablas:

```bash
# Conectarse a SQL Server
sqlcmd -S localhost,1433 -U SA -P Password123! -d RequerimientosDb -i ../../scripts/crear-esquema-requerimientos.sql
```

O desde SQL Server Management Studio, conectarse a `localhost,1433` con usuario `SA` y contraseña `Password123!`, seleccionar la base de datos `RequerimientosDb` y ejecutar el script.

### 3. Crear Migraciones EF Core (Opcional)

Si prefieres usar migraciones EF Core en lugar del script SQL:

```bash
cd src/saludsa-requerimientos-api/SaludSa.Requerimientos.Infraestructura
dotnet ef migrations add MigracionInicial --startup-project ../SaludSa.Requerimientos.Api
dotnet ef database update --startup-project ../SaludSa.Requerimientos.Api
```

## Endpoints

### Health Check
- **GET** `/api/requerimientos/v1/salud`
- Sin autenticación
- Retorna estado del servicio

### Crear Solicitud
- **POST** `/api/requerimientos/v1/solicitudes`
- Requiere autenticación JWT
- Crea una nueva solicitud con sus teléfonos de contacto

#### Request Body:
```json
{
  "idClientes": "guid",
  "idCatTipoSolicitud": "T_STUD_NOTIFICACION",
  "idCatTipoSolicitante": "T_STNTE_TITULAR",
  "nombreSolicitante": "string (opcional, requerido si TipoSolicitante es 'Otro')",
  "relacionConTitular": "string (opcional, requerido si TipoSolicitante es 'Otro')",
  "observacion": "string (opcional)",
  "idCatEstadoSolicitud": "string",
  "idUsuarioAsignado": "guid (opcional)",
  "telefonosContacto": [
    {
      "idCatTipoContacto": "string",
      "codigoPais": "+593",
      "numeroTelefono": "966-111-222",
      "esPrincipal": true
    }
  ]
}
```

#### Response (201 Created):
```json
{
  "datos": {
    "idSolicitud": "guid",
    "idClientes": "guid",
    "idCatTipoSolicitud": "string",
    "fechaCreacion": "datetime",
    "totalTelefonosContacto": 2
  },
  "codigo": 201,
  "mensaje": "Solicitud creada exitosamente"
}
```

## Validaciones

- `IdClientes` no puede ser vacío
- `IdCatTipoSolicitud`, `IdCatTipoSolicitante`, `IdCatEstadoSolicitud` son requeridos
- Si `TipoSolicitante` es "Otro", `NombreSolicitante` y `RelacionConTitular` son requeridos
- Debe haber al menos un teléfono de contacto
- Solo puede haber un teléfono principal por solicitud
- Todos los teléfonos deben tener `IdCatTipoContacto`, `CodigoPais` y `NumeroTelefono`

## Desarrollo

### Compilar
```bash
dotnet build src/saludsa-requerimientos-api/SaludSa.Requerimientos.Api.sln
```

### Ejecutar
```bash
cd src/saludsa-requerimientos-api/SaludSa.Requerimientos.Api
dotnet run
```

La API estará disponible en `http://localhost:7003` y Swagger en `http://localhost:7003/swagger`

## Configuración

### Connection String
- Desarrollo local: `appsettings.development.json` → `ConnectionStrings:RequerimientosDatabase`
- Producción: Azure Key Vault → `RequerimientosConnectionSecret`

### Key Vault
Configurar en `appsettings.development.json`:
- `KeyVault:UrlKeyVault`
- `KeyVault:TenantId`
- `KeyVault:ClientId`
- `KeyVault:ClientSecret`
- `KeyVault:RequerimientosConnectionSecret`

## Notas

- El campo `IdClientes` es una referencia lógica (sin FK física) porque el cliente está en otro microservicio
- Los catálogos (`TipoSolicitud`, `TipoSolicitante`, `EstadoSolicitud`, `TipoContacto`) deben existir en el servicio de catálogos
- El servicio utiliza soft delete (campo `Activo`)
