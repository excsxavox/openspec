-- =============================================================================
-- Script: Perfil "Administrador" con todos los ComponentesUI (menú)
-- Descripción:
--   Inserta un perfil Administrador para un tenant y relaciona todos los
--   registros activos de ComponentesUI (microservicio Menu) vía PerfilComponentesUI.
--
--   Ejecutar en la base de datos del microservicio Perfil (tablas Perfil,
--   PerfilComponentesUI). Los IdComponenteUI deben coincidir con la tabla
--   ComponentesUI del microservicio Menu.
--
-- Parámetros (modificar antes de ejecutar):
--   @IdTenant              = IdTenant de CompaniaNegocios (Guid del tenant).
--   @NombreBaseDatosMenu   = Nombre lógico de la BD Menu en la misma instancia;
--                            NULL = se asume ComponentesUI en la BD actual (dbo).
--   @CodigoPerfil          = Código único del perfil por compañía (índice IX_Perfil_CodigoPerfil).
--   @NombrePerfil          = Nombre visible del perfil.
--   @UsuarioAuditoria      = Usuario de auditoría (ej. 'SYSTEM').
-- =============================================================================

DECLARE @IdTenant UNIQUEIDENTIFIER = '00000000-0000-0000-0000-000000000000'; -- Reemplazar por IdTenant real

-- Si Menu está en otra base del mismo servidor, poner el nombre (sin corchetes):
-- Ejemplo: N'SaludSa_Menu'  →  se consulta [SaludSa_Menu].dbo.ComponentesUI
DECLARE @NombreBaseDatosMenu SYSNAME = NULL;

DECLARE @CodigoPerfil         NVARCHAR(100)  = N'ADMINISTRADOR';
DECLARE @NombrePerfil         NVARCHAR(255)  = N'Administrador';
DECLARE @UsuarioAuditoria     NVARCHAR(100)  = N'SYSTEM';
DECLARE @Ahora                DATETIME2      = SYSUTCDATETIME();

DECLARE @IdPerfil UNIQUEIDENTIFIER = NEWID();

DECLARE @FuenteComponentesUI NVARCHAR(512) =
    CASE
        WHEN @NombreBaseDatosMenu IS NULL OR LTRIM(RTRIM(@NombreBaseDatosMenu)) = N''
            THEN N'dbo.ComponentesUI'
        ELSE QUOTENAME(@NombreBaseDatosMenu) + N'.dbo.ComponentesUI'
    END;

DECLARE @Sql NVARCHAR(MAX) = N'
IF EXISTS (
    SELECT 1
    FROM dbo.Perfil
    WHERE IdCompania = @pIdTenant
      AND CodigoPerfil = @pCodigoPerfil
      AND Activo = 1
      AND FechaEliminacion IS NULL
)
BEGIN
    RAISERROR(N''Ya existe un perfil activo con el código indicado para este tenant.'', 16, 1);
    RETURN;
END;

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
    @pIdPerfil,
    @pCodigoPerfil,
    @pNombrePerfil,
    @pIdTenant,
    N''Perfil con todos los componentes de menú (ComponentesUI).'',
    NULL,
    1,
    @pAhora,
    @pAhora,
    NULL,
    @pUsuarioAuditoria,
    @pUsuarioAuditoria,
    NULL
);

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
    @pIdPerfil,
    c.IdComponenteUI,
    1,
    1,
    @pAhora,
    @pAhora,
    NULL,
    @pUsuarioAuditoria,
    @pUsuarioAuditoria,
    NULL
FROM ' + @FuenteComponentesUI + N' c
WHERE c.Activo = 1
  AND c.FechaEliminacion IS NULL;
';

EXEC sp_executesql
    @Sql,
    N'@pIdTenant UNIQUEIDENTIFIER, @pIdPerfil UNIQUEIDENTIFIER, @pCodigoPerfil NVARCHAR(100), @pNombrePerfil NVARCHAR(255), @pUsuarioAuditoria NVARCHAR(100), @pAhora DATETIME2',
    @pIdTenant = @IdTenant,
    @pIdPerfil = @IdPerfil,
    @pCodigoPerfil = @CodigoPerfil,
    @pNombrePerfil = @NombrePerfil,
    @pUsuarioAuditoria = @UsuarioAuditoria,
    @pAhora = @Ahora;

-- SELECT @IdPerfil AS IdPerfilCreado;

-- =============================================================================
-- NOTAS
-- =============================================================================
-- 1. IdCompania en Perfil es el IdTenant de CompaniaNegocios (no otro id de compañía).
-- 2. Si @NombreBaseDatosMenu es NULL, la consulta a ComponentesUI usa la BD actual;
--    en despliegues reales suele ser necesario asignar el nombre de la BD Menu.
-- 3. Si necesita reutilizar un perfil existente en lugar de crear uno nuevo,
--    no ejecute este script; asigne manualmente @IdPerfil e inserte solo en
--    PerfilComponentesUI (o use la API de perfiles).
-- =============================================================================
