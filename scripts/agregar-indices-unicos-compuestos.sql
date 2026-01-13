-- ============================================
-- Script para agregar índices únicos compuestos
-- Fecha: 2026-01-12
-- ============================================
-- Este script agrega dos índices únicos compuestos:
-- 1. Personas: IdCompania + NumeroIdentificacion
-- 2. Contactos: IdClientes + Identificacion

USE [DB-ventas-nexsa];
GO

BEGIN TRANSACTION;

-- ============================================
-- 1. ÍNDICE ÚNICO COMPUESTO: Personas
-- ============================================
-- No puede existir el mismo número de identificación para la misma compañía
IF NOT EXISTS (
    SELECT 1 
    FROM sys.indexes 
    WHERE name = 'IX_Personas_IdCompania_NumeroIdentificacion' 
    AND object_id = OBJECT_ID('Clientes.Personas')
)
BEGIN
    CREATE UNIQUE NONCLUSTERED INDEX [IX_Personas_IdCompania_NumeroIdentificacion]
    ON [Clientes].[Personas] ([IdCompania], [NumeroIdentificacion]);
    
    PRINT 'Índice único IX_Personas_IdCompania_NumeroIdentificacion creado exitosamente';
END
ELSE
BEGIN
    PRINT 'El índice IX_Personas_IdCompania_NumeroIdentificacion ya existe';
END

-- ============================================
-- 2. ÍNDICE ÚNICO COMPUESTO: Contactos
-- ============================================
-- No puede existir el mismo número de identificación para el mismo cliente
IF NOT EXISTS (
    SELECT 1 
    FROM sys.indexes 
    WHERE name = 'IX_Contactos_IdClientes_Identificacion' 
    AND object_id = OBJECT_ID('Clientes.Contactos')
)
BEGIN
    CREATE UNIQUE NONCLUSTERED INDEX [IX_Contactos_IdClientes_Identificacion]
    ON [Clientes].[Contactos] ([IdClientes], [Identificacion]);
    
    PRINT 'Índice único IX_Contactos_IdClientes_Identificacion creado exitosamente';
END
ELSE
BEGIN
    PRINT 'El índice IX_Contactos_IdClientes_Identificacion ya existe';
END

COMMIT TRANSACTION;

-- Verificar los índices creados
SELECT 
    OBJECT_SCHEMA_NAME(i.object_id) AS SchemaName,
    OBJECT_NAME(i.object_id) AS TableName,
    i.name AS IndexName,
    i.is_unique AS IsUnique,
    STRING_AGG(c.name, ', ') WITHIN GROUP (ORDER BY ic.key_ordinal) AS IndexColumns
FROM sys.indexes i
INNER JOIN sys.index_columns ic ON i.object_id = ic.object_id AND i.index_id = ic.index_id
INNER JOIN sys.columns c ON ic.object_id = c.object_id AND ic.column_id = c.column_id
WHERE i.name IN (
    'IX_Personas_IdCompania_NumeroIdentificacion',
    'IX_Contactos_IdClientes_Identificacion'
)
GROUP BY 
    OBJECT_SCHEMA_NAME(i.object_id),
    OBJECT_NAME(i.object_id),
    i.name,
    i.is_unique
ORDER BY SchemaName, TableName, IndexName;

GO
