-- ============================================================================
-- Replicar ComponentesUI de DEV a TEST (mismo servidor SQL)
-- ============================================================================
-- Ejecutar en el servidor donde existan ambas bases: DEV y TEST.
-- Ajusta los nombres de base de datos según tu entorno:
--   @BaseDev  = base de desarrollo (ej: DB-nexsa-dev, NexsaDev, etc.)
--   @BaseTest = base de test (ej: DB-nexsa-test, NexsaTest, etc.)
--
-- Solo se insertan en TEST los registros que no existan (por IdComponenteUI).
-- ============================================================================

DECLARE @BaseDev  NVARCHAR(128) = N'DB-nexsa-dev';   -- Cambiar si aplica
DECLARE @BaseTest NVARCHAR(128) = N'DB-nexsa-test';  -- Cambiar si aplica

DECLARE @Sql NVARCHAR(MAX) = N'
INSERT INTO [' + @BaseTest + N'].dbo.ComponentesUI
(IdComponenteUI, IdComponentePadre, CodigoComponente, NombreComponente, Ruta, Icono, Orden, EsVisible, Activo, FechaCreacion, FechaModificacion, FechaEliminacion, UsuarioCreacion, UsuarioModificacion, UsuarioEliminacion)
SELECT
    D.IdComponenteUI,
    D.IdComponentePadre,
    D.CodigoComponente,
    D.NombreComponente,
    D.Ruta,
    D.Icono,
    D.Orden,
    D.EsVisible,
    D.Activo,
    D.FechaCreacion,
    D.FechaModificacion,
    D.FechaEliminacion,
    D.UsuarioCreacion,
    D.UsuarioModificacion,
    D.UsuarioEliminacion
FROM [' + @BaseDev + N'].dbo.ComponentesUI D
WHERE NOT EXISTS (
    SELECT 1
    FROM [' + @BaseTest + N'].dbo.ComponentesUI T
    WHERE T.IdComponenteUI = D.IdComponenteUI
);
';

PRINT N'Replicando ComponentesUI de [' + @BaseDev + N'] a [' + @BaseTest + N']...';
EXEC sp_executesql @Sql;
PRINT N'Listo. Revisa la tabla ComponentesUI en la base de TEST.';
