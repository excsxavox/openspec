-- ============================================
-- Script SQL para agregar campo IdAffinity a Clientes.Clientes, Clientes.Intervinientes y Clientes.Contactos
-- Fecha: 2026-01-29
-- Descripción: Agrega el campo IdAffinity (nullable int) a las tablas Clientes.Clientes, Clientes.Intervinientes y Clientes.Contactos
--              Si el campo ya existe como uniqueidentifier o nvarchar, lo convierte a int
-- ============================================

USE [DB-ventas-nexsa];
GO

-- ============================================
-- 1. AGREGAR O ACTUALIZAR IdAffinity A Clientes.Clientes
-- ============================================
PRINT '1. Agregando/actualizando campo IdAffinity a Clientes.Clientes...';

IF NOT EXISTS (
    SELECT * 
    FROM sys.columns 
    WHERE object_id = OBJECT_ID('Clientes.Clientes') 
    AND name = 'IdAffinity'
)
BEGIN
    -- Campo no existe, agregarlo como nvarchar(100)
    ALTER TABLE [Clientes].[Clientes]
    ADD [IdAffinity] int NULL;
    
    PRINT '   ✓ Campo IdAffinity agregado exitosamente a Clientes.Clientes';
END
ELSE
BEGIN
    -- Campo existe, verificar si es del tipo correcto
    DECLARE @TipoActualClientes NVARCHAR(50);
    SELECT @TipoActualClientes = t.name
    FROM sys.columns c
    INNER JOIN sys.types t ON c.user_type_id = t.user_type_id
    WHERE c.object_id = OBJECT_ID('Clientes.Clientes')
    AND c.name = 'IdAffinity';
    
    IF @TipoActualClientes = 'uniqueidentifier' OR @TipoActualClientes = 'nvarchar'
    BEGIN
        -- Cambiar de uniqueidentifier o nvarchar a int
        ALTER TABLE [Clientes].[Clientes]
        ALTER COLUMN [IdAffinity] int NULL;
        
        PRINT '   ✓ Campo IdAffinity actualizado a int en Clientes.Clientes';
    END
    ELSE IF @TipoActualClientes = 'int'
    BEGIN
        PRINT '   ✓ El campo IdAffinity ya existe y es del tipo correcto (int) en Clientes.Clientes';
    END
    ELSE
    BEGIN
        PRINT '   ⚠ El campo IdAffinity existe pero con un tipo diferente: ' + @TipoActualClientes;
    END
END
GO

-- ============================================
-- 2. AGREGAR O ACTUALIZAR IdAffinity A Clientes.Intervinientes
-- ============================================
PRINT '2. Agregando/actualizando campo IdAffinity a Clientes.Intervinientes...';

IF NOT EXISTS (
    SELECT * 
    FROM sys.columns 
    WHERE object_id = OBJECT_ID('Clientes.Intervinientes') 
    AND name = 'IdAffinity'
)
BEGIN
    -- Campo no existe, agregarlo como nvarchar(100)
    ALTER TABLE [Clientes].[Intervinientes]
    ADD [IdAffinity] int NULL;
    
    PRINT '   ✓ Campo IdAffinity agregado exitosamente a Clientes.Intervinientes';
END
ELSE
BEGIN
    -- Campo existe, verificar si es del tipo correcto
    DECLARE @TipoActualIntervinientes NVARCHAR(50);
    SELECT @TipoActualIntervinientes = t.name
    FROM sys.columns c
    INNER JOIN sys.types t ON c.user_type_id = t.user_type_id
    WHERE c.object_id = OBJECT_ID('Clientes.Intervinientes')
    AND c.name = 'IdAffinity';
    
    IF @TipoActualIntervinientes = 'uniqueidentifier' OR @TipoActualIntervinientes = 'nvarchar'
    BEGIN
        -- Cambiar de uniqueidentifier o nvarchar a int
        ALTER TABLE [Clientes].[Intervinientes]
        ALTER COLUMN [IdAffinity] int NULL;
        
        PRINT '   ✓ Campo IdAffinity actualizado a int en Clientes.Intervinientes';
    END
    ELSE IF @TipoActualIntervinientes = 'int'
    BEGIN
        PRINT '   ✓ El campo IdAffinity ya existe y es del tipo correcto (int) en Clientes.Intervinientes';
    END
    ELSE
    BEGIN
        PRINT '   ⚠ El campo IdAffinity existe pero con un tipo diferente: ' + @TipoActualIntervinientes;
    END
END
GO

-- ============================================
-- 3. AGREGAR O ACTUALIZAR IdAffinity A Clientes.Contactos
-- ============================================
PRINT '3. Agregando/actualizando campo IdAffinity a Clientes.Contactos...';

IF NOT EXISTS (
    SELECT * 
    FROM sys.columns 
    WHERE object_id = OBJECT_ID('Clientes.Contactos') 
    AND name = 'IdAffinity'
)
BEGIN
    -- Campo no existe, agregarlo como nvarchar(100)
    ALTER TABLE [Clientes].[Contactos]
    ADD [IdAffinity] int NULL;
    
    PRINT '   ✓ Campo IdAffinity agregado exitosamente a Clientes.Contactos';
END
ELSE
BEGIN
    -- Campo existe, verificar si es del tipo correcto
    DECLARE @TipoActualContactos NVARCHAR(50);
    SELECT @TipoActualContactos = t.name
    FROM sys.columns c
    INNER JOIN sys.types t ON c.user_type_id = t.user_type_id
    WHERE c.object_id = OBJECT_ID('Clientes.Contactos')
    AND c.name = 'IdAffinity';
    
    IF @TipoActualContactos = 'uniqueidentifier' OR @TipoActualContactos = 'nvarchar'
    BEGIN
        -- Cambiar de uniqueidentifier o nvarchar a int
        ALTER TABLE [Clientes].[Contactos]
        ALTER COLUMN [IdAffinity] int NULL;
        
        PRINT '   ✓ Campo IdAffinity actualizado a int en Clientes.Contactos';
    END
    ELSE IF @TipoActualContactos = 'int'
    BEGIN
        PRINT '   ✓ El campo IdAffinity ya existe y es del tipo correcto (int) en Clientes.Contactos';
    END
    ELSE
    BEGIN
        PRINT '   ⚠ El campo IdAffinity existe pero con un tipo diferente: ' + @TipoActualContactos;
    END
END
GO

PRINT '';
PRINT '============================================';
PRINT 'Migración completada.';
PRINT '============================================';
GO
