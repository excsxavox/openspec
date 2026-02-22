-- =============================================================================
-- Script para listar ventas disponibles para generar certificados
-- Ejecutar contra la base de datos de Ventas
-- =============================================================================

-- Ventas activas con datos básicos (últimas 50 por fecha de creación)
SELECT TOP 50
    v.IdVentas,
    v.IdCompania,
    v.IdClienteTipoTitular,
    v.IdClienteTipoContratante,
    v.IdIntervinienteTipoFacturacion,
    v.IdPlan,
    v.IdProducto,
    v.Monto,
    v.FechaVenta,
    v.FechaCreacion,
    v.IdCatEstado,
    v.IdCatEtapa
FROM [Ventas].[Ventas] v
WHERE v.Activo = 1
    AND v.FechaEliminacion IS NULL
ORDER BY v.FechaCreacion DESC;

-- =============================================================================
-- Ventas con validación de datos relacionados (cliente e interviniente existan)
-- Útil para asegurar que la generación del certificado no falle por datos faltantes
-- =============================================================================

SELECT TOP 20
    v.IdVentas,
    v.IdCompania,
    v.IdPlan,
    v.Monto,
    v.FechaVenta,
    v.FechaCreacion,
    c.IdClientes AS IdClienteTitular,
    i.Nombres + ' ' + i.Apellidos AS NombreTitular,
    i.NumeroIdentificacion
FROM [Ventas].[Ventas] v
INNER JOIN [Clientes].[Clientes] c 
    ON c.IdClientes = v.IdClienteTipoTitular AND c.Activo = 1
INNER JOIN [Clientes].[Intervinientes] i 
    ON i.IdIntervinientes = c.IdIntervinientes AND i.Activo = 1
WHERE v.Activo = 1
    AND v.FechaEliminacion IS NULL
ORDER BY v.FechaCreacion DESC;
