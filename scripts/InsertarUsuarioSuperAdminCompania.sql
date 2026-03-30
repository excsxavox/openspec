-- =============================================================================
-- Script: Insertar usuario Super Administrador por compañía
-- Descripción:
--   Crea un usuario, un perfil "Super Administrador" con todos los componentes UI
--   (permisos de menú) asignados, y asigna ese perfil al usuario.
--   Requiere ejecutar en dos bases: Usuarios y Perfil.
--   La tabla ComponentesUI debe ser accesible desde la base de Perfil
--   (misma instancia; si está en otra base usar [NombreBaseMenu].dbo.ComponentesUI).
--
-- Parámetros (modificar antes de ejecutar):
--   @IdCompania     = IdTenant de CompaniaNegocios (Guid de la compañía/tenant).
--   @Nombre         = Nombre del usuario.
--   @Apellidos      = Apellidos del usuario.
--   @CI             = Número de identificación (cédula).
--   @Email          = Correo electrónico (y típicamente NombreUsuario).
--   @NombrePerfil   = Nombre del perfil (ej. 'Super Administrador').
--   @EstadoActivo   = 1 Activo, 0 Inactivo.
--   @UsuarioAuditoria = Usuario que ejecuta (ej. 'SYSTEM').
-- =============================================================================

-- Parámetros (cambiar según el usuario a crear)
DECLARE @IdCompania      UNIQUEIDENTIFIER = '00000000-0000-0000-0000-000000000000'; -- Reemplazar por IdTenant de CompaniaNegocios
DECLARE @Nombre          NVARCHAR(100)   = N'Alejandra';
DECLARE @Apellidos       NVARCHAR(100)   = N'León Arcos';
DECLARE @CI              NVARCHAR(50)    = N'1715222277';
DECLARE @Email           NVARCHAR(500)   = N'aleon@saludsa.com.ec';
DECLARE @NombrePerfil    NVARCHAR(200)   = N'Super Administrador';
DECLARE @EstadoActivo    BIT             = 1;
DECLARE @UsuarioAuditoria NVARCHAR(100)   = N'SYSTEM';

-- Código del perfil (único por compañía; debe no existir)
DECLARE @CodigoPerfil    NVARCHAR(50)    = N'SUPER_ADMIN';

-- IDs generados (se rellenan en cada sección)
DECLARE @IdUsuario       UNIQUEIDENTIFIER;
DECLARE @IdPerfil        UNIQUEIDENTIFIER;
DECLARE @Ahora           DATETIME2       = SYSUTCDATETIME();

-- =============================================================================
-- PARTE 1: Base de datos de USUARIOS
-- Ejecutar esta sección en la base de datos del microservicio de Usuarios.
-- Asegurarse de que @IdCompania exista en CompaniaNegocios.IdTenant.
-- =============================================================================
-- USE [NombreBaseUsuarios];
-- GO

SET @IdUsuario = NEWID();

INSERT INTO dbo.Usuarios (
    IdUsuario,
    IdCompania,
    Correo,
    Documento,
    TipoIdentificacion,
    CodigoIdentificacion,
    NombreUsuario,
    Nombre,
    Apellido,
    Tipo,
    IdAffinity,
    Activo,
    FechaCreacion,
    FechaModificacion,
    FechaEliminacion,
    UsuarioCreacion,
    UsuarioModificacion,
    UsuarioEliminacion
) VALUES (
    @IdUsuario,
    @IdCompania,
    @Email,
    @CI,
    NULL,
    NULL,
    @Email,                    -- NombreUsuario = correo
    @Nombre,
    @Apellidos,
    1,                        -- Tipo: 1 = Interno
    NULL,
    @EstadoActivo,
    @Ahora,
    @Ahora,
    CASE WHEN @EstadoActivo = 1 THEN NULL ELSE @Ahora END,
    @UsuarioAuditoria,
    @UsuarioAuditoria,
    CASE WHEN @EstadoActivo = 1 THEN NULL ELSE @UsuarioAuditoria END
);

-- SELECT @IdUsuario AS IdUsuarioCreado;

-- =============================================================================
-- PARTE 2: Base de datos de PERFIL
-- Ejecutar esta sección en la base de datos del microservicio de Perfil.
-- La tabla ComponentesUI debe estar en la misma instancia (ajustar nombre si
-- está en otra base: [BaseMenu].dbo.ComponentesUI).
--
-- Si ejecuta Parte 1 y Parte 2 en sesiones distintas: después de Parte 1 ejecute
--   SELECT @IdUsuario AS IdUsuarioCreado;
-- y en Parte 2 asigne ese valor: SET @IdUsuario = '...';
-- =============================================================================
-- USE [NombreBasePerfil];
-- GO
-- Si ejecuta en otro batch, declare y asigne:
-- DECLARE @IdCompania UNIQUEIDENTIFIER = '...';
-- DECLARE @NombrePerfil NVARCHAR(200) = N'Super Administrador';
-- DECLARE @CodigoPerfil NVARCHAR(50) = N'SUPER_ADMIN';
-- DECLARE @UsuarioAuditoria NVARCHAR(100) = N'SYSTEM';
-- DECLARE @IdUsuario UNIQUEIDENTIFIER = '...';  -- IdUsuario de la Parte 1
-- DECLARE @IdPerfil UNIQUEIDENTIFIER;
-- DECLARE @Ahora DATETIME2 = SYSUTCDATETIME();

SET @IdPerfil = NEWID();

-- 2.1 Insertar el perfil
INSERT INTO dbo.Perfil (
    IdPerfil,
    CodigoPerfil,
    NombrePerfil,
    IdCompania,
    DescripcionPerfil,
    IdAffinity,
    Activo,
    FechaCreacion,
    FechaModificacion,
    FechaEliminacion,
    UsuarioCreacion,
    UsuarioModificacion,
    UsuarioEliminacion
) VALUES (
    @IdPerfil,
    @CodigoPerfil,
    @NombrePerfil,
    @IdCompania,
    N'Perfil con todos los permisos de menú (ComponentesUI)',
    NULL,
    1,
    @Ahora,
    @Ahora,
    NULL,
    @UsuarioAuditoria,
    @UsuarioAuditoria,
    NULL
);

-- 2.2 Asignar todos los ComponentesUI al perfil (permisos de menú)
-- Si ComponentesUI está en otra base del mismo servidor, usar: [NombreBaseMenu].dbo.ComponentesUI
INSERT INTO dbo.PerfilComponentesUI (
    IdPerfilComponente,
    IdPerfil,
    IdComponenteUI,
    EsVisible,
    Activo,
    FechaCreacion,
    FechaModificacion,
    FechaEliminacion,
    UsuarioCreacion,
    UsuarioModificacion,
    UsuarioEliminacion
)
SELECT
    NEWID(),
    @IdPerfil,
    c.IdComponenteUI,
    1,                    -- EsVisible
    1,                    -- Activo
    @Ahora,
    @Ahora,
    NULL,
    @UsuarioAuditoria,
    @UsuarioAuditoria,
    NULL
FROM dbo.ComponentesUI c
WHERE c.Activo = 1
  AND c.FechaEliminacion IS NULL;

-- 2.3 Asignar el perfil al usuario
INSERT INTO dbo.PerfilUsuario (
    IdUsuarioPerfil,
    IdUsuario,
    IdPerfil,
    IdCompania,
    FechaAsignacion,
    VigenteDesde,
    VigenteHasta,
    Activo,
    FechaCreacion,
    FechaModificacion,
    FechaEliminacion,
    UsuarioCreacion,
    UsuarioModificacion,
    UsuarioEliminacion
) VALUES (
    NEWID(),
    @IdUsuario,
    @IdPerfil,
    @IdCompania,
    @Ahora,
    @Ahora,
    NULL,                 -- VigenteHasta NULL = vigente indefinidamente
    1,
    @Ahora,
    @Ahora,
    NULL,
    @UsuarioAuditoria,
    @UsuarioAuditoria,
    NULL
);

-- SELECT @IdPerfil AS IdPerfilCreado, @IdUsuario AS IdUsuarioAsignado;

-- =============================================================================
-- NOTAS
-- =============================================================================
-- 1. IdCompania: debe ser el IdTenant de la tabla CompaniaNegocios (base Usuarios),
--    no el IdCompania de la tabla Companias. Es el identificador del tenant/negocio.
-- 2. Si el perfil con CodigoPerfil = 'SUPER_ADMIN' ya existe para esa compañía,
--    puede reutilizarlo: comente 2.1 y 2.2, asigne @IdPerfil = (SELECT IdPerfil FROM Perfil WHERE CodigoPerfil = @CodigoPerfil AND IdCompania = @IdCompania).
-- 3. Si ComponentesUI está en otra base (ej. Menu), en la Parte 2 reemplace
--    "FROM dbo.ComponentesUI" por "FROM [NombreBaseMenu].dbo.ComponentesUI".
-- 4. Para ejecutar en un solo batch con dos bases en la misma instancia, use
--    USE [BaseUsuarios]; ... ; USE [BasePerfil]; ... (en dos bloques separados).
-- =============================================================================
