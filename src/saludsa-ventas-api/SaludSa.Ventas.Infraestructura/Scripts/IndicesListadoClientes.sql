-- =============================================================================
-- Script: Índices para optimizar consultas del listado de clientes (ficha cliente)
-- Ejecutar en la base de datos del proyecto Ventas.
-- Soporta: listado sin IdSponsor, búsqueda por nombre/apellido/cédula/RUC/pasaporte,
-- resolución desde Intervinientes, COUNT y paginación.
-- =============================================================================

-- 1. Clientes: listado ordenado por fecha (ConsultarConIntervinienteAsync sin IdSponsor)
--    Permite filtrar por Activo y ordenar por FechaCreacion DESC sin sort costoso.
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_Clientes_Activo_FechaCreacion' AND object_id = OBJECT_ID('Clientes.Clientes'))
BEGIN
    CREATE NONCLUSTERED INDEX IX_Clientes_Activo_FechaCreacion
    ON Clientes.Clientes (Activo, FechaCreacion DESC)
    WHERE Activo = 1;
    PRINT 'Índice IX_Clientes_Activo_FechaCreacion creado.';
END
ELSE
    PRINT 'Índice IX_Clientes_Activo_FechaCreacion ya existe.';
GO

-- 2. Clientes: JOIN con Intervinientes y filtro IdIntervinientes IN (...)
--    Cuando se resuelven IDs desde Intervinientes (búsqueda por nombre/cédula/etc.).
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_Clientes_Activo_IdIntervinientes' AND object_id = OBJECT_ID('Clientes.Clientes'))
BEGIN
    CREATE NONCLUSTERED INDEX IX_Clientes_Activo_IdIntervinientes
    ON Clientes.Clientes (Activo, IdIntervinientes)
    WHERE Activo = 1;
    PRINT 'Índice IX_Clientes_Activo_IdIntervinientes creado.';
END
ELSE
    PRINT 'Índice IX_Clientes_Activo_IdIntervinientes ya existe.';
GO

-- 3. Intervinientes: listado desde intervinientes por sponsor (flujo con IdSponsor)
--    Filtro Activo + IdCompania para el flujo Intervinientes → Clientes → Ventas.
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_Intervinientes_Activo_IdCompania' AND object_id = OBJECT_ID('Clientes.Intervinientes'))
BEGIN
    CREATE NONCLUSTERED INDEX IX_Intervinientes_Activo_IdCompania
    ON Clientes.Intervinientes (Activo, IdCompania)
    WHERE Activo = 1;
    PRINT 'Índice IX_Intervinientes_Activo_IdCompania creado.';
END
ELSE
    PRINT 'Índice IX_Intervinientes_Activo_IdCompania ya existe.';
GO

-- 4. Intervinientes: búsqueda por cédula/RUC/pasaporte (NumeroIdentificacion)
--    Usado en ObtenerIdsIntervinientesPorBusquedaTextoAsync y búsqueda numérica.
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_Intervinientes_Activo_NumeroIdentificacion' AND object_id = OBJECT_ID('Clientes.Intervinientes'))
BEGIN
    CREATE NONCLUSTERED INDEX IX_Intervinientes_Activo_NumeroIdentificacion
    ON Clientes.Intervinientes (Activo, NumeroIdentificacion)
    WHERE Activo = 1 AND NumeroIdentificacion IS NOT NULL;
    PRINT 'Índice IX_Intervinientes_Activo_NumeroIdentificacion creado.';
END
ELSE
    PRINT 'Índice IX_Intervinientes_Activo_NumeroIdentificacion ya existe.';
GO

-- 5. Documentos: búsqueda por número de certificado en listado de clientes
--    Subconsulta Ventas + Documentos cuando la búsqueda es numérica (certificado).
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_Documentos_IdVentas_NumeroCertificado' AND object_id = OBJECT_ID('Ventas.Documentos'))
BEGIN
    CREATE NONCLUSTERED INDEX IX_Documentos_IdVentas_NumeroCertificado
    ON Ventas.Documentos (IdVentas, NumeroCertificado)
    WHERE NumeroCertificado IS NOT NULL;
    PRINT 'Índice IX_Documentos_IdVentas_NumeroCertificado creado.';
END
ELSE
    PRINT 'Índice IX_Documentos_IdVentas_NumeroCertificado ya existe.';
GO

-- 6. Ventas: restricción por ventas completadas del sponsor (EXISTS en AplicarFiltroRestriccionVentasCompletadasSponsor)
--    Filtro Activo + IdCompania + IdCatEstado para el EXISTS por IdClienteTipoTitular/IdClienteTipoContratante.
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_Ventas_Activo_IdCompania_IdCatEstado' AND object_id = OBJECT_ID('Ventas.Ventas'))
BEGIN
    CREATE NONCLUSTERED INDEX IX_Ventas_Activo_IdCompania_IdCatEstado
    ON Ventas.Ventas (Activo, IdCompania, IdCatEstado)
    WHERE Activo = 1;
    PRINT 'Índice IX_Ventas_Activo_IdCompania_IdCatEstado creado.';
END
ELSE
    PRINT 'Índice IX_Ventas_Activo_IdCompania_IdCatEstado ya existe.';
GO

-- 7. Ventas: lookup por cliente (titular/contratante) para EXISTS y join con Documentos
--    Acelera EXISTS (v.IdClienteTipoTitular = c.IdClientes OR v.IdClienteTipoContratante = c.IdClientes).
--    Nota: Los índices filtrados en SQL Server no permiten OR en el predicado; se crea sin filtro.
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_Ventas_IdClienteTipoTitular_IdClienteTipoContratante' AND object_id = OBJECT_ID('Ventas.Ventas'))
BEGIN
    CREATE NONCLUSTERED INDEX IX_Ventas_IdClienteTipoTitular_IdClienteTipoContratante
    ON Ventas.Ventas (IdClienteTipoTitular, IdClienteTipoContratante);
    PRINT 'Índice IX_Ventas_IdClienteTipoTitular_IdClienteTipoContratante creado.';
END
ELSE
    PRINT 'Índice IX_Ventas_IdClienteTipoTitular_IdClienteTipoContratante ya existe.';
GO

PRINT 'Script de índices para listado de clientes finalizado.';
