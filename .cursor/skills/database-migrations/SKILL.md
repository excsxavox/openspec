---
name: database-migrations
description: Guía para crear y aplicar migraciones de Entity Framework Core. Valida que las migraciones sean reversibles, documentadas y sigan convenciones de nombrado. Se aplica a cambios en modelos de datos y esquema de BD.
---

# Migraciones de Base de Datos - Estándar SaludSA

## Instrucciones Generales

**OBLIGATORIO**: Cualquier cambio en esquema de BD debe ser manejado via migraciones de Entity Framework Core. Nunca modificar BD directamente.

## Reglas Estrictas

### 1. Estructura de DbContext

**Ubicación**: `{Microservicio}/Infraestructura/Data/{Microservicio}ContextoDb.cs`

**Formato obligatorio:**

```csharp
// Ejemplo: SaludSa.Usuarios/Infraestructura/Data/UsuariosContextoDb.cs
using Microsoft.EntityFrameworkCore;
using SaludSa.Usuarios.Core.Usuario.Dominio.Entidades;

namespace SaludSa.Usuarios.Infraestructura.Data;

/// <summary>
/// Contexto de base de datos para el microservicio de usuarios
/// </summary>
public class UsuariosContextoDb : DbContext
{
    public DbSet<Usuario> Usuarios { get; set; }
    public DbSet<Rol> Roles { get; set; }
    public DbSet<Permiso> Permisos { get; set; }

    public UsuariosContextoDb(DbContextOptions<UsuariosContextoDb> opciones)
        : base(opciones)
    {
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Configurar entidades
        modelBuilder.Entity<Usuario>(entity =>
        {
            entity.HasKey(e => e.IdUsuario);
            entity.Property(e => e.Nombre).IsRequired().HasMaxLength(100);
            entity.Property(e => e.Correo).IsRequired().HasMaxLength(255);
            entity.HasIndex(e => e.Correo).IsUnique();
            
            // Relaciones
            entity.HasMany(e => e.Roles)
                .WithMany(r => r.Usuarios)
                .UsingEntity<UsuarioRol>();
        });

        // Más configuraciones...
    }
}
```

**Reglas:**
- ✅ Una `DbSet<T>` por entidad
- ✅ Constructor recibe `DbContextOptions<TContext>`
- ✅ `OnModelCreating` para configuración de entidades
- ✅ Índices explícitos para campos de búsqueda frecuente
- ✅ Máximo de caracteres en strings
- ✅ Constraints de unique, foreign keys

### 2. Crear una Migración

**Comando obligatorio:**

```bash
dotnet ef migrations add {NombreMigracion} \
  --project src/{Microservicio}/{Microservicio}.Infraestructura \
  --startup-project src/{Microservicio}/{Microservicio}.Api
```

**Ejemplo:**
```bash
dotnet ef migrations add AgregarTablaUsuarios \
  --project src/saludsa-usuarios-api/SaludSa.Usuarios.Infraestructura \
  --startup-project src/saludsa-usuarios-api/SaludSa.Usuarios.Api
```

**Nombrado de migraciones:**

**✅ Correcto:**
- `AgregarTablaUsuarios` - Agregar tabla nueva
- `AgregarColumnasAUsuario` - Agregar columnas
- `RenombrarTablaPermisosADerechos` - Renombrar tabla
- `AgregarIndiceAUsuarioCorreo` - Agregar índice
- `CrearRelacionRolPermiso` - Crear relación
- `AgregarRestriccionUnicaCorreo` - Agregar constraint

**❌ Incorrecto:**
- `Migration1` - Nombre genérico
- `Cambios` - Vago
- `FixBug` - Descripción pobre
- `test` - No descriptivo

### 3. Estructura de Archivo de Migración

**Ubicación**: `{Microservicio}/Infraestructura/Data/Migrations/{Timestamp}{NombreMigracion}.cs`

El archivo se genera automáticamente, pero validar que tenga esta estructura:

```csharp
// src/saludsa-usuarios-api/SaludSa.Usuarios.Infraestructura/Data/Migrations/20260408120000_AgregarTablaUsuarios.cs
using Microsoft.EntityFrameworkCore.Migrations;

namespace SaludSa.Usuarios.Infraestructura.Data.Migrations;

/// <inheritdoc />
public partial class AgregarTablaUsuarios : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "Usuarios",
            columns: table => new
            {
                IdUsuario = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                Nombre = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                Correo = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: false),
                FechaCreacion = table.Column<DateTime>(type: "datetime2", nullable: false),
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Usuarios", x => x.IdUsuario);
            });

        migrationBuilder.CreateIndex(
            name: "IX_Usuarios_Correo",
            table: "Usuarios",
            column: "Correo",
            unique: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "Usuarios");
    }
}
```

**Reglas obligatorias:**
- ✅ `Up()` y `Down()` métodos completos y reversibles
- ✅ Nombres de índices con prefijo `IX_`
- ✅ Nombres de constraints con prefijo `PK_`, `FK_`, `UQ_`
- ✅ Tipos SQL explícitos (`nvarchar`, `datetime2`, etc.)
- ✅ Máximos de longitud especificados
- ✅ `Down()` hace lo inverso de `Up()`

### 4. Patrones Comunes de Migraciones

#### A. Agregar Nueva Tabla

```csharp
protected override void Up(MigrationBuilder migrationBuilder)
{
    migrationBuilder.CreateTable(
        name: "Permisos",
        columns: table => new
        {
            IdPermiso = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
            Nombre = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
            Descripcion = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
        },
        constraints: table =>
        {
            table.PrimaryKey("PK_Permisos", x => x.IdPermiso);
        });
}

protected override void Down(MigrationBuilder migrationBuilder)
{
    migrationBuilder.DropTable(name: "Permisos");
}
```

#### B. Agregar Columna

```csharp
protected override void Up(MigrationBuilder migrationBuilder)
{
    migrationBuilder.AddColumn<string>(
        name: "Telefono",
        table: "Usuarios",
        type: "nvarchar(20)",
        maxLength: 20,
        nullable: true);
}

protected override void Down(MigrationBuilder migrationBuilder)
{
    migrationBuilder.DropColumn(
        name: "Telefono",
        table: "Usuarios");
}
```

#### C. Renombrar Columna

```csharp
protected override void Up(MigrationBuilder migrationBuilder)
{
    migrationBuilder.RenameColumn(
        name: "FechaCreacion",
        table: "Usuarios",
        newName: "FechaCreacionUtc");
}

protected override void Down(MigrationBuilder migrationBuilder)
{
    migrationBuilder.RenameColumn(
        name: "FechaCreacionUtc",
        table: "Usuarios",
        newName: "FechaCreacion");
}
```

#### D. Cambiar Propiedad de Columna

```csharp
protected override void Up(MigrationBuilder migrationBuilder)
{
    migrationBuilder.AlterColumn<string>(
        name: "Nombre",
        table: "Usuarios",
        type: "nvarchar(200)",  // ← Cambió de 100 a 200
        maxLength: 200,
        nullable: false,
        oldClrType: typeof(string),
        oldType: "nvarchar(100)",
        oldMaxLength: 100);
}

protected override void Down(MigrationBuilder migrationBuilder)
{
    migrationBuilder.AlterColumn<string>(
        name: "Nombre",
        table: "Usuarios",
        type: "nvarchar(100)",
        maxLength: 100,
        nullable: false,
        oldClrType: typeof(string),
        oldType: "nvarchar(200)",
        oldMaxLength: 200);
}
```

#### E. Crear Índice

```csharp
protected override void Up(MigrationBuilder migrationBuilder)
{
    migrationBuilder.CreateIndex(
        name: "IX_Usuarios_Correo_Activo",
        table: "Usuarios",
        columns: new[] { "Correo", "Activo" },
        unique: false);
}

protected override void Down(MigrationBuilder migrationBuilder)
{
    migrationBuilder.DropIndex(
        name: "IX_Usuarios_Correo_Activo",
        table: "Usuarios");
}
```

#### F. Agregar Foreign Key

```csharp
protected override void Up(MigrationBuilder migrationBuilder)
{
    migrationBuilder.CreateIndex(
        name: "IX_Usuarios_IdRol",
        table: "Usuarios",
        column: "IdRol");

    migrationBuilder.AddForeignKey(
        name: "FK_Usuarios_Roles_IdRol",
        table: "Usuarios",
        column: "IdRol",
        principalTable: "Roles",
        principalColumn: "IdRol",
        onDelete: ReferentialAction.Cascade);
}

protected override void Down(MigrationBuilder migrationBuilder)
{
    migrationBuilder.DropForeignKey(
        name: "FK_Usuarios_Roles_IdRol",
        table: "Usuarios");

    migrationBuilder.DropIndex(
        name: "IX_Usuarios_IdRol",
        table: "Usuarios");
}
```

### 5. Migraciones con Data (Seed Data)

**Para inserciones de datos de configuración:**

```csharp
protected override void Up(MigrationBuilder migrationBuilder)
{
    // Crear tabla
    migrationBuilder.CreateTable(name: "Roles", ...);

    // Insertar datos de configuración
    migrationBuilder.InsertData(
        table: "Roles",
        columns: new[] { "IdRol", "Nombre", "Descripcion" },
        values: new object[,]
        {
            { Guid.Parse("00000000-0000-0000-0000-000000000001"), "Admin", "Administrador del sistema" },
            { Guid.Parse("00000000-0000-0000-0000-000000000002"), "Usuario", "Usuario estándar" },
            { Guid.Parse("00000000-0000-0000-0000-000000000003"), "Invitado", "Usuario invitado" },
        });
}

protected override void Down(MigrationBuilder migrationBuilder)
{
    migrationBuilder.DropTable(name: "Roles");
}
```

### 6. Aplicar una Migración

**Comando para aplicar en desarrollo:**

```bash
dotnet ef database update \
  --project src/{Microservicio}/{Microservicio}.Infraestructura \
  --startup-project src/{Microservicio}/{Microservicio}.Api
```

**Comando para rollback:**

```bash
dotnet ef database update {NombreMigracionPrevia} \
  --project src/{Microservicio}/{Microservicio}.Infraestructura \
  --startup-project src/{Microservicio}/{Microservicio}.Api
```

**Comando para obtener script SQL:**

```bash
dotnet ef migrations script \
  --project src/{Microservicio}/{Microservicio}.Infraestructura \
  --startup-project src/{Microservicio}/{Microservicio}.Api \
  --output migration.sql
```

### 7. Validación de Migraciones

**Checklist antes de commit:**

- [ ] ¿La migración fue nombrada descriptivamente?
- [ ] ¿El método `Down()` es exactamente inverso a `Up()`?
- [ ] ¿Se ejecutó localmente sin errores?
- [ ] ¿Se puede deshacer la migración sin pérdida de datos?
- [ ] ¿Todos los índices están nombrados?
- [ ] ¿Todos los constraints están nombrados?
- [ ] ¿Los tipos SQL son correctos para el dominio?
- [ ] ¿Se agregaron comentarios si la migración es compleja?

### 8. Migraciones Complejas

**Para migraciones que requieren transformación de datos:**

```csharp
protected override void Up(MigrationBuilder migrationBuilder)
{
    // Paso 1: Agregar columna nueva
    migrationBuilder.AddColumn<string>(
        name: "NombreCompleto",
        table: "Usuarios",
        type: "nvarchar(200)",
        maxLength: 200,
        nullable: true);

    // Paso 2: Migrar datos (SQL directo si es complejo)
    migrationBuilder.Sql(
        "UPDATE Usuarios SET NombreCompleto = CONCAT(Nombre, ' ', Apellido)");

    // Paso 3: Hacer NOT NULL después de llenar datos
    migrationBuilder.AlterColumn<string>(
        name: "NombreCompleto",
        table: "Usuarios",
        type: "nvarchar(200)",
        maxLength: 200,
        nullable: false,
        oldClrType: typeof(string),
        oldType: "nvarchar(200)",
        oldMaxLength: 200,
        oldNullable: true);

    // Paso 4: Eliminar columnas antiguas
    migrationBuilder.DropColumn(name: "Nombre", table: "Usuarios");
    migrationBuilder.DropColumn(name: "Apellido", table: "Usuarios");
}

protected override void Down(MigrationBuilder migrationBuilder)
{
    // Inverso en orden opuesto
    migrationBuilder.AddColumn<string>(
        name: "Nombre",
        table: "Usuarios",
        type: "nvarchar(100)",
        maxLength: 100,
        nullable: false);

    migrationBuilder.AddColumn<string>(
        name: "Apellido",
        table: "Usuarios",
        type: "nvarchar(100)",
        maxLength: 100,
        nullable: false);

    migrationBuilder.Sql(
        "UPDATE Usuarios SET Nombre = LEFT(NombreCompleto, CHARINDEX(' ', NombreCompleto) - 1), Apellido = RIGHT(NombreCompleto, LEN(NombreCompleto) - CHARINDEX(' ', NombreCompleto))");

    migrationBuilder.DropColumn(name: "NombreCompleto", table: "Usuarios");
}
```

### 9. Configuración en Program.cs

**Aplicar migraciones automáticamente en inicio:**

```csharp
// Program.cs
var builder = WebApplication.CreateBuilder(args);

// ... agregar servicios ...

var app = builder.Build();

// Aplicar migraciones al iniciar
using (var scope = app.Services.CreateScope())
{
    var contexto = scope.ServiceProvider.GetRequiredService<UsuariosContextoDb>();
    contexto.Database.Migrate();
}

app.Run();
```

### 10. Versionado de Migraciones

**Mantener control de versiones:**

```
Migrations/
├── 20260101000000_InitialCreate.cs
├── 20260115120000_AgregarTablaUsuarios.cs
├── 20260220150000_AgregarColumnaTelefono.cs
├── 20260308091000_CrearIndicesPerformance.cs
└── ContextoDbModelSnapshot.cs  (NO editar manualmente)
```

**Nunca modificar migraciones ya aplicadas a producción.**
**Si es necesario corregir, crear una nueva migración.**

## Troubleshooting

### Error: "Cannot drop table because it is referenced by a FOREIGN KEY constraint"

**Causa:** Intentar eliminar tabla sin primero eliminar foreign keys

**Solución:** Eliminar constraints antes:
```csharp
migrationBuilder.DropForeignKey(name: "FK_...", table: "...");
migrationBuilder.DropIndex(name: "IX_...", table: "...");
migrationBuilder.DropTable(name: "...");
```

### Error: "The model backing the 'UsuariosContextoDb' context has changed"

**Causa:** DbContext cambió pero no hay migración

**Solución:**
```bash
dotnet ef migrations add {NombreMigracion} --force
```

### Error: "Unable to determine the relationship"

**Causa:** Ambigüedad en relaciones en `OnModelCreating`

**Solución:** Ser explícito en configuración:
```csharp
entity.HasOne(u => u.Rol)
    .WithMany(r => r.Usuarios)
    .HasForeignKey(u => u.IdRol);
```

## Checklist de Calidad

- [ ] Migración es reversible (Up y Down completos)
- [ ] Nombrado descriptivo y convencional
- [ ] Tipos SQL correctos (`nvarchar`, `uniqueidentifier`, etc.)
- [ ] Índices nombrados con `IX_` prefix
- [ ] Constraints nombrados apropiadamente
- [ ] Probada localmente en BD
- [ ] Sin archivos generados modificados manualmente
- [ ] `ContextModelSnapshot` actualizado automáticamente

## Notas Importantes

- **Nunca editar migraciones manualmente**: Pueden causar inconsistencias
- **Siempre reversible**: El método `Down()` debe poder deshacerse
- **Producción**: Usar scripts SQL generados, no `dotnet ef` directamente
- **Equipo**: Sincronizar migraciones antes de merge en master
- **Performance**: Agregar índices para columnas de búsqueda frecuente

---

**Entity Framework Core**: 9.0+
**SQL Server**: Compatible con versiones recientes
**Última actualización**: 2026-04-08
