-- ============================================================================
-- Listado de ComponentesUI de DEV para replicar en TEST
-- ============================================================================
-- Uso:
-- 1. Ejecutar este script conectado a la base de datos de DEV.
-- 2. En "Resultados" obtienes:
--    - Primera consulta: listado de todos los componentes (para revisión).
--    - Segunda consulta: script de INSERT por cada fila (copiar y ejecutar en TEST).
--
-- Al ejecutar el script generado en TEST, cada INSERT usa WHERE NOT EXISTS
-- por IdComponenteUI, por lo que solo se insertan los que no existen (no duplica).
--
-- Si DEV y TEST están en el mismo servidor, puedes usar el script alternativo
-- replicar-componentes-ui-dev-a-test-mismo-servidor.sql
-- ============================================================================

-- ----------------------------------------------------------------------------
-- 1) Listado de todos los permisos (ComponentesUI) en DEV
-- ----------------------------------------------------------------------------
SELECT
    IdComponenteUI,
    IdComponentePadre,
    CodigoComponente,
    NombreComponente,
    Ruta,
    Icono,
    Orden,
    EsVisible,
    Activo,
    FechaCreacion,
    FechaModificacion
FROM dbo.ComponentesUI
ORDER BY IdComponentePadre, Orden, CodigoComponente;

-- ----------------------------------------------------------------------------
-- 2) Generar script INSERT para ejecutar en TEST (solo inserta si no existe)
-- Copia la columna [ScriptINSERT] completa y ejecútala en la base TEST.
-- ----------------------------------------------------------------------------
SELECT
    ScriptINSERT = 
    'INSERT INTO dbo.ComponentesUI (IdComponenteUI, IdComponentePadre, CodigoComponente, NombreComponente, Ruta, Icono, Orden, EsVisible, Activo, FechaCreacion, FechaModificacion, FechaEliminacion, UsuarioCreacion, UsuarioModificacion, UsuarioEliminacion) '
    + 'SELECT N''' + REPLACE(CAST(IdComponenteUI AS NVARCHAR(50)), '''', '''''') + ''', '
    + ISNULL('N''' + REPLACE(CAST(IdComponentePadre AS NVARCHAR(50)), '''', '''''') + '''', 'NULL') + ', '
    + 'N''' + REPLACE(ISNULL(CodigoComponente, ''), '''', '''''') + ''', '
    + 'N''' + REPLACE(ISNULL(NombreComponente, ''), '''', '''''') + ''', '
    + ISNULL('N''' + REPLACE(ISNULL(Ruta, ''), '''', '''''') + '''', 'NULL') + ', '
    + ISNULL('N''' + REPLACE(ISNULL(CAST(Icono AS NVARCHAR(500)), ''), '''', '''''') + '''', 'NULL') + ', '
    + CAST(ISNULL(Orden, 0) AS NVARCHAR(20)) + ', '
    + CAST(ISNULL(EsVisible, 1) AS NVARCHAR(1)) + ', '
    + CAST(ISNULL(Activo, 1) AS NVARCHAR(1)) + ', '
    + 'CONVERT(DATETIME2, ''' + CONVERT(NVARCHAR(30), ISNULL(FechaCreacion, GETUTCDATE()), 126) + ''', 126), '
    + 'CONVERT(DATETIME2, ''' + CONVERT(NVARCHAR(30), ISNULL(FechaModificacion, GETUTCDATE()), 126) + ''', 126), '
    + CASE WHEN FechaEliminacion IS NULL THEN 'NULL' ELSE 'CONVERT(DATETIME2, ''' + CONVERT(NVARCHAR(30), FechaEliminacion, 126) + ''', 126)' END + ', '
    + 'N''' + REPLACE(ISNULL(UsuarioCreacion, 'SYSTEM'), '''', '''''') + ''', '
    + 'N''' + REPLACE(ISNULL(UsuarioModificacion, 'SYSTEM'), '''', '''''') + ''', '
    + CASE WHEN UsuarioEliminacion IS NULL THEN 'NULL' ELSE 'N''' + REPLACE(UsuarioEliminacion, '''', '''''') + '''' END + ' '
    + 'WHERE NOT EXISTS (SELECT 1 FROM dbo.ComponentesUI WHERE IdComponenteUI = N''' + REPLACE(CAST(IdComponenteUI AS NVARCHAR(50)), '''', '''''') + ''')'
FROM dbo.ComponentesUI
ORDER BY IdComponentePadre, Orden, CodigoComponente;
