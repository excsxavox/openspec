-- ============================================
-- Script para crear catálogo de Reportes de Alertas
-- Fecha: 2026-01-13
-- ============================================
-- Crea el catálogo REPORTES_ALERTAS con los 4 sub-reportes
-- del módulo de Alertas para consumo del frontend
-- ============================================

BEGIN TRANSACTION;

DECLARE @FechaActual DATETIME = GETUTCDATE();
DECLARE @UsuarioMigracion NVARCHAR(100) = 'SYSTEM';
DECLARE @IdReportesAlertas UNIQUEIDENTIFIER;

-- ============================================
-- CATÁLOGO: Reportes de Alertas
-- ============================================
SET @IdReportesAlertas = NEWID();

INSERT INTO [Sistema].[Catalogo] (
    [IdCatalogos], [IdCompanias], [Codigo], [Valor], [Activo], 
    [FechaCreacion], [FechaModificacion], [UsuarioCreacion], [UsuarioModificacion]
)
VALUES (
    @IdReportesAlertas, NULL, 'REPORTES_ALERTAS', 'Reportes de Alertas', 1,
    @FechaActual, @FechaActual, @UsuarioMigracion, @UsuarioMigracion
);

INSERT INTO [Sistema].[CatalogoDetalles] (
    [IdCatalogoDetalles], [IdCatalogos], [IdCatalogoDetallePadre], [Codigo], [Valor], [Orden], 
    [Activo], [FechaCreacion], [FechaModificacion], [UsuarioCreacion], [UsuarioModificacion]
)
VALUES
    -- 1. Re-ventas
    (NEWID(), @IdReportesAlertas, NULL, 'REVENTAS', 'Re-ventas', 1, 1, 
     @FechaActual, @FechaActual, @UsuarioMigracion, @UsuarioMigracion),
    
    -- 2. Cancelaciones en cuota 0 y 1
    (NEWID(), @IdReportesAlertas, NULL, 'CANCELACIONES_CUOTA_01', 'Cancelaciones Cuota 0 y 1', 2, 1, 
     @FechaActual, @FechaActual, @UsuarioMigracion, @UsuarioMigracion),
    
    -- 3. Porcentaje de cancelaciones por vendedor
    (NEWID(), @IdReportesAlertas, NULL, 'CANCELACIONES_VENDEDOR', 'Cancelaciones por Vendedor', 3, 1, 
     @FechaActual, @FechaActual, @UsuarioMigracion, @UsuarioMigracion),
    
    -- 4. Devoluciones
    (NEWID(), @IdReportesAlertas, NULL, 'DEVOLUCIONES', 'Devoluciones', 4, 1, 
     @FechaActual, @FechaActual, @UsuarioMigracion, @UsuarioMigracion);

COMMIT TRANSACTION;

-- Verificación
SELECT 
    c.Codigo AS Catalogo,
    cd.Codigo AS CodigoReporte,
    cd.Valor AS NombreReporte,
    cd.Orden
FROM [Sistema].[Catalogo] c
INNER JOIN [Sistema].[CatalogoDetalles] cd ON c.IdCatalogos = cd.IdCatalogos
WHERE c.Codigo = 'REPORTES_ALERTAS'
ORDER BY cd.Orden;
