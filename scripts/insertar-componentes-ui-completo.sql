-- ============================================================================
-- Script completo para insertar ComponentesUI
--
-- Este script:
-- 1. Mantiene TODOS los datos actuales existentes
-- 2. Agrega SOLO los nuevos permisos que no existen
-- 3. Verifica existencia antes de insertar para evitar duplicados
-- 4. Preserva todas las relaciones padre-hijo existentes
--
-- NOTA: El nombre de base de datos [DB-nexsa-dev] está fijo. Para otros
--       entornos (QA, prod) buscar y reemplazar por el nombre correspondiente.
-- ============================================================================

-- Variables
DECLARE @UsuarioSistema NVARCHAR(100) = 'SYSTEM';
DECLARE @FechaActual DATETIME2 = GETUTCDATE();
DECLARE @TotalInsertados INT = 0;
DECLARE @TotalOmitidos INT = 0;
DECLARE @Ok BIT = 0;
DECLARE @IdVentasPendientes UNIQUEIDENTIFIER;

BEGIN TRANSACTION;

BEGIN TRY
    -- ========================================================================
    -- INSERTAR NUEVOS PERMISOS
    -- Solo se insertan si no existen previamente
    -- ========================================================================
    PRINT 'Iniciando inserción de nuevos permisos...';
    PRINT 'Verificando existencia antes de insertar...';
    PRINT '';

    -- ========================================================================
    -- PERMISOS PARA VENTAS (0C06938F-BB10-42CD-96A0-85ED3E41C9DC)
    -- Nota: VENTA_CAMBIAR_PLAN, VENTA_GENERAR_CERTIFICADO, VENTA_DIGITALIZAR ya existen
    -- Se agregan: VENTA_CREAR y VENTA_EDITAR (nuevos códigos)
    -- ========================================================================
    
    -- VENTA_CREAR
    IF NOT EXISTS (SELECT 1 FROM [DB-nexsa-dev].dbo.ComponentesUI WHERE CodigoComponente = 'VENTA_CREAR')
    BEGIN
        INSERT INTO [DB-nexsa-dev].dbo.ComponentesUI
        (IdComponenteUI, IdComponentePadre, CodigoComponente, NombreComponente, Ruta, Icono, Orden, EsVisible, Activo, FechaCreacion, FechaModificacion, FechaEliminacion, UsuarioCreacion, UsuarioModificacion, UsuarioEliminacion)
        VALUES(NEWID(), '0C06938F-BB10-42CD-96A0-85ED3E41C9DC', 'VENTA_CREAR', 'Crear Venta', NULL, NULL, 1, 1, 1, @FechaActual, @FechaActual, NULL, @UsuarioSistema, @UsuarioSistema, NULL);
        SET @TotalInsertados = @TotalInsertados + 1;
        PRINT '  ✓ Insertado: VENTA_CREAR';
    END
    ELSE
    BEGIN
        SET @TotalOmitidos = @TotalOmitidos + 1;
        PRINT '  ⊗ Omitido (ya existe): VENTA_CREAR';
    END

    -- VENTA_EDITAR
    IF NOT EXISTS (SELECT 1 FROM [DB-nexsa-dev].dbo.ComponentesUI WHERE CodigoComponente = 'VENTA_EDITAR')
    BEGIN
        INSERT INTO [DB-nexsa-dev].dbo.ComponentesUI
        (IdComponenteUI, IdComponentePadre, CodigoComponente, NombreComponente, Ruta, Icono, Orden, EsVisible, Activo, FechaCreacion, FechaModificacion, FechaEliminacion, UsuarioCreacion, UsuarioModificacion, UsuarioEliminacion)
        VALUES(NEWID(), '0C06938F-BB10-42CD-96A0-85ED3E41C9DC', 'VENTA_EDITAR', 'Editar Venta', NULL, NULL, 2, 1, 1, @FechaActual, @FechaActual, NULL, @UsuarioSistema, @UsuarioSistema, NULL);
        SET @TotalInsertados = @TotalInsertados + 1;
        PRINT '  ✓ Insertado: VENTA_EDITAR';
    END
    ELSE
    BEGIN
        SET @TotalOmitidos = @TotalOmitidos + 1;
        PRINT '  ⊗ Omitido (ya existe): VENTA_EDITAR';
    END

    -- VENTA_CAMBIAR_PLAN (verificar si existe con código diferente)
    IF NOT EXISTS (SELECT 1 FROM [DB-nexsa-dev].dbo.ComponentesUI WHERE CodigoComponente = 'VENTA_CAMBIAR_PLAN')
    BEGIN
        INSERT INTO [DB-nexsa-dev].dbo.ComponentesUI
        (IdComponenteUI, IdComponentePadre, CodigoComponente, NombreComponente, Ruta, Icono, Orden, EsVisible, Activo, FechaCreacion, FechaModificacion, FechaEliminacion, UsuarioCreacion, UsuarioModificacion, UsuarioEliminacion)
        VALUES(NEWID(), '0C06938F-BB10-42CD-96A0-85ED3E41C9DC', 'VENTA_CAMBIAR_PLAN', 'Cambiar Plan', NULL, NULL, 3, 1, 1, @FechaActual, @FechaActual, NULL, @UsuarioSistema, @UsuarioSistema, NULL);
        SET @TotalInsertados = @TotalInsertados + 1;
        PRINT '  ✓ Insertado: VENTA_CAMBIAR_PLAN';
    END
    ELSE
    BEGIN
        SET @TotalOmitidos = @TotalOmitidos + 1;
        PRINT '  ⊗ Omitido (ya existe): VENTA_CAMBIAR_PLAN';
    END

    -- VENTA_GENERAR_CERTIFICADO (verificar si existe)
    IF NOT EXISTS (SELECT 1 FROM [DB-nexsa-dev].dbo.ComponentesUI WHERE CodigoComponente = 'VENTA_GENERAR_CERTIFICADO')
    BEGIN
        INSERT INTO [DB-nexsa-dev].dbo.ComponentesUI
        (IdComponenteUI, IdComponentePadre, CodigoComponente, NombreComponente, Ruta, Icono, Orden, EsVisible, Activo, FechaCreacion, FechaModificacion, FechaEliminacion, UsuarioCreacion, UsuarioModificacion, UsuarioEliminacion)
        VALUES(NEWID(), '0C06938F-BB10-42CD-96A0-85ED3E41C9DC', 'VENTA_GENERAR_CERTIFICADO', 'Generar Certificado', NULL, NULL, 4, 1, 1, @FechaActual, @FechaActual, NULL, @UsuarioSistema, @UsuarioSistema, NULL);
        SET @TotalInsertados = @TotalInsertados + 1;
        PRINT '  ✓ Insertado: VENTA_GENERAR_CERTIFICADO';
    END
    ELSE
    BEGIN
        SET @TotalOmitidos = @TotalOmitidos + 1;
        PRINT '  ⊗ Omitido (ya existe): VENTA_GENERAR_CERTIFICADO';
    END

    -- VENTA_DIGITALIZAR (verificar si existe)
    IF NOT EXISTS (SELECT 1 FROM [DB-nexsa-dev].dbo.ComponentesUI WHERE CodigoComponente = 'VENTA_DIGITALIZAR')
    BEGIN
        INSERT INTO [DB-nexsa-dev].dbo.ComponentesUI
        (IdComponenteUI, IdComponentePadre, CodigoComponente, NombreComponente, Ruta, Icono, Orden, EsVisible, Activo, FechaCreacion, FechaModificacion, FechaEliminacion, UsuarioCreacion, UsuarioModificacion, UsuarioEliminacion)
        VALUES(NEWID(), '0C06938F-BB10-42CD-96A0-85ED3E41C9DC', 'VENTA_DIGITALIZAR', 'Digitalizar', NULL, NULL, 5, 1, 1, @FechaActual, @FechaActual, NULL, @UsuarioSistema, @UsuarioSistema, NULL);
        SET @TotalInsertados = @TotalInsertados + 1;
        PRINT '  ✓ Insertado: VENTA_DIGITALIZAR';
    END
    ELSE
    BEGIN
        SET @TotalOmitidos = @TotalOmitidos + 1;
        PRINT '  ⊗ Omitido (ya existe): VENTA_DIGITALIZAR';
    END

    -- VENTA_OFICINA
    IF NOT EXISTS (SELECT 1 FROM [DB-nexsa-dev].dbo.ComponentesUI WHERE CodigoComponente = 'VENTA_OFICINA')
    BEGIN
        INSERT INTO [DB-nexsa-dev].dbo.ComponentesUI
        (IdComponenteUI, IdComponentePadre, CodigoComponente, NombreComponente, Ruta, Icono, Orden, EsVisible, Activo, FechaCreacion, FechaModificacion, FechaEliminacion, UsuarioCreacion, UsuarioModificacion, UsuarioEliminacion)
        VALUES(NEWID(), '0C06938F-BB10-42CD-96A0-85ED3E41C9DC', 'VENTA_OFICINA', 'Ocultar venta oficina', NULL, NULL, 0, 1, 1, @FechaActual, @FechaActual, NULL, @UsuarioSistema, @UsuarioSistema, NULL);
        SET @TotalInsertados = @TotalInsertados + 1;
        PRINT '  ✓ Insertado: VENTA_OFICINA';
    END
    ELSE
    BEGIN
        SET @TotalOmitidos = @TotalOmitidos + 1;
        PRINT '  ⊗ Omitido (ya existe): VENTA_OFICINA';
    END

    -- VENTA_DIGITAL
    IF NOT EXISTS (SELECT 1 FROM [DB-nexsa-dev].dbo.ComponentesUI WHERE CodigoComponente = 'VENTA_DIGITAL')
    BEGIN
        INSERT INTO [DB-nexsa-dev].dbo.ComponentesUI
        (IdComponenteUI, IdComponentePadre, CodigoComponente, NombreComponente, Ruta, Icono, Orden, EsVisible, Activo, FechaCreacion, FechaModificacion, FechaEliminacion, UsuarioCreacion, UsuarioModificacion, UsuarioEliminacion)
        VALUES(NEWID(), '0C06938F-BB10-42CD-96A0-85ED3E41C9DC', 'VENTA_DIGITAL', 'Ocultar venta digital', NULL, NULL, 0, 1, 1, @FechaActual, @FechaActual, NULL, @UsuarioSistema, @UsuarioSistema, NULL);
        SET @TotalInsertados = @TotalInsertados + 1;
        PRINT '  ✓ Insertado: VENTA_DIGITAL';
    END
    ELSE
    BEGIN
        SET @TotalOmitidos = @TotalOmitidos + 1;
        PRINT '  ⊗ Omitido (ya existe): VENTA_DIGITAL';
    END

    -- VENTA_OCULTAR_DIGITALIZACION
    IF NOT EXISTS (SELECT 1 FROM [DB-nexsa-dev].dbo.ComponentesUI WHERE CodigoComponente = 'VENTA_OCULTAR_DIGITALIZACION')
    BEGIN
        INSERT INTO [DB-nexsa-dev].dbo.ComponentesUI
        (IdComponenteUI, IdComponentePadre, CodigoComponente, NombreComponente, Ruta, Icono, Orden, EsVisible, Activo, FechaCreacion, FechaModificacion, FechaEliminacion, UsuarioCreacion, UsuarioModificacion, UsuarioEliminacion)
        VALUES(NEWID(), '0C06938F-BB10-42CD-96A0-85ED3E41C9DC', 'VENTA_OCULTAR_DIGITALIZACION', 'Ocultar digitalización', NULL, NULL, 0, 1, 1, @FechaActual, @FechaActual, NULL, @UsuarioSistema, @UsuarioSistema, NULL);
        SET @TotalInsertados = @TotalInsertados + 1;
        PRINT '  ✓ Insertado: VENTA_OCULTAR_DIGITALIZACION';
    END
    ELSE
    BEGIN
        SET @TotalOmitidos = @TotalOmitidos + 1;
        PRINT '  ⊗ Omitido (ya existe): VENTA_OCULTAR_DIGITALIZACION';
    END

    -- VENTA_OCULTAR_ENVIO_DIGITAL
    IF NOT EXISTS (SELECT 1 FROM [DB-nexsa-dev].dbo.ComponentesUI WHERE CodigoComponente = 'VENTA_OCULTAR_ENVIO_DIGITAL')
    BEGIN
        INSERT INTO [DB-nexsa-dev].dbo.ComponentesUI
        (IdComponenteUI, IdComponentePadre, CodigoComponente, NombreComponente, Ruta, Icono, Orden, EsVisible, Activo, FechaCreacion, FechaModificacion, FechaEliminacion, UsuarioCreacion, UsuarioModificacion, UsuarioEliminacion)
        VALUES(NEWID(), '0C06938F-BB10-42CD-96A0-85ED3E41C9DC', 'VENTA_OCULTAR_ENVIO_DIGITAL', 'Ocultar envio digital', NULL, NULL, 0, 1, 1, @FechaActual, @FechaActual, NULL, @UsuarioSistema, @UsuarioSistema, NULL);
        SET @TotalInsertados = @TotalInsertados + 1;
        PRINT '  ✓ Insertado: VENTA_OCULTAR_ENVIO_DIGITAL';
    END
    ELSE
    BEGIN
        SET @TotalOmitidos = @TotalOmitidos + 1;
        PRINT '  ⊗ Omitido (ya existe): VENTA_OCULTAR_ENVIO_DIGITAL';
    END

    PRINT '';

    -- ========================================================================
    -- PERMISOS PARA VENTAS_PENDIENTES (padre resuelto por código)
    -- ========================================================================
    SELECT @IdVentasPendientes = IdComponenteUI FROM [DB-nexsa-dev].dbo.ComponentesUI WHERE CodigoComponente = 'VENTAS_PENDIENTES';

    IF @IdVentasPendientes IS NOT NULL
    BEGIN
        -- VENTAS_PENDIENTES_EDITAR_OTRAS_VENTAS
        IF NOT EXISTS (SELECT 1 FROM [DB-nexsa-dev].dbo.ComponentesUI WHERE CodigoComponente = 'VENTAS_PENDIENTES_EDITAR_OTRAS_VENTAS')
        BEGIN
            INSERT INTO [DB-nexsa-dev].dbo.ComponentesUI
            (IdComponenteUI, IdComponentePadre, CodigoComponente, NombreComponente, Ruta, Icono, Orden, EsVisible, Activo, FechaCreacion, FechaModificacion, FechaEliminacion, UsuarioCreacion, UsuarioModificacion, UsuarioEliminacion)
            VALUES(NEWID(), @IdVentasPendientes, 'VENTAS_PENDIENTES_EDITAR_OTRAS_VENTAS', 'Editar otras ventas', NULL, NULL, 0, 1, 1, @FechaActual, @FechaActual, NULL, @UsuarioSistema, @UsuarioSistema, NULL);
            SET @TotalInsertados = @TotalInsertados + 1;
            PRINT '  ✓ Insertado: VENTAS_PENDIENTES_EDITAR_OTRAS_VENTAS';
        END
        ELSE
        BEGIN
            SET @TotalOmitidos = @TotalOmitidos + 1;
            PRINT '  ⊗ Omitido (ya existe): VENTAS_PENDIENTES_EDITAR_OTRAS_VENTAS';
        END
    END
    ELSE
        PRINT '  ⊗ Omitido: VENTAS_PENDIENTES no existe; no se inserta VENTAS_PENDIENTES_EDITAR_OTRAS_VENTAS.';

    PRINT '';

    -- ========================================================================
    -- PERMISOS PARA REPORTE_VENTAS (23A98D49-8B6D-4E6B-9F8D-A15C8C1AE78C)
    -- ========================================================================
    
    -- REPORTE_VENTAS_GENERAR_REPORTE
    IF NOT EXISTS (SELECT 1 FROM [DB-nexsa-dev].dbo.ComponentesUI WHERE CodigoComponente = 'REPORTE_VENTAS_GENERAR_REPORTE')
    BEGIN
        INSERT INTO [DB-nexsa-dev].dbo.ComponentesUI
        (IdComponenteUI, IdComponentePadre, CodigoComponente, NombreComponente, Ruta, Icono, Orden, EsVisible, Activo, FechaCreacion, FechaModificacion, FechaEliminacion, UsuarioCreacion, UsuarioModificacion, UsuarioEliminacion)
        VALUES(NEWID(), '23A98D49-8B6D-4E6B-9F8D-A15C8C1AE78C', 'REPORTE_VENTAS_GENERAR_REPORTE', 'Generar Reporte', NULL, NULL, 1, 1, 1, @FechaActual, @FechaActual, NULL, @UsuarioSistema, @UsuarioSistema, NULL);
        SET @TotalInsertados = @TotalInsertados + 1;
        PRINT '  ✓ Insertado: REPORTE_VENTAS_GENERAR_REPORTE';
    END
    ELSE
    BEGIN
        SET @TotalOmitidos = @TotalOmitidos + 1;
        PRINT '  ⊗ Omitido (ya existe): REPORTE_VENTAS_GENERAR_REPORTE';
    END

    -- REPORTE_VENTAS_CONSULTAR
    IF NOT EXISTS (SELECT 1 FROM [DB-nexsa-dev].dbo.ComponentesUI WHERE CodigoComponente = 'REPORTE_VENTAS_CONSULTAR')
    BEGIN
        INSERT INTO [DB-nexsa-dev].dbo.ComponentesUI
        (IdComponenteUI, IdComponentePadre, CodigoComponente, NombreComponente, Ruta, Icono, Orden, EsVisible, Activo, FechaCreacion, FechaModificacion, FechaEliminacion, UsuarioCreacion, UsuarioModificacion, UsuarioEliminacion)
        VALUES(NEWID(), '23A98D49-8B6D-4E6B-9F8D-A15C8C1AE78C', 'REPORTE_VENTAS_CONSULTAR', 'Consultar', NULL, NULL, 2, 1, 1, @FechaActual, @FechaActual, NULL, @UsuarioSistema, @UsuarioSistema, NULL);
        SET @TotalInsertados = @TotalInsertados + 1;
        PRINT '  ✓ Insertado: REPORTE_VENTAS_CONSULTAR';
    END
    ELSE
    BEGIN
        SET @TotalOmitidos = @TotalOmitidos + 1;
        PRINT '  ⊗ Omitido (ya existe): REPORTE_VENTAS_CONSULTAR';
    END

    -- REPORTE_VENTAS_EXPORTAR
    IF NOT EXISTS (SELECT 1 FROM [DB-nexsa-dev].dbo.ComponentesUI WHERE CodigoComponente = 'REPORTE_VENTAS_EXPORTAR')
    BEGIN
        INSERT INTO [DB-nexsa-dev].dbo.ComponentesUI
        (IdComponenteUI, IdComponentePadre, CodigoComponente, NombreComponente, Ruta, Icono, Orden, EsVisible, Activo, FechaCreacion, FechaModificacion, FechaEliminacion, UsuarioCreacion, UsuarioModificacion, UsuarioEliminacion)
        VALUES(NEWID(), '23A98D49-8B6D-4E6B-9F8D-A15C8C1AE78C', 'REPORTE_VENTAS_EXPORTAR', 'Exportar', NULL, NULL, 3, 1, 1, @FechaActual, @FechaActual, NULL, @UsuarioSistema, @UsuarioSistema, NULL);
        SET @TotalInsertados = @TotalInsertados + 1;
        PRINT '  ✓ Insertado: REPORTE_VENTAS_EXPORTAR';
    END
    ELSE
    BEGIN
        SET @TotalOmitidos = @TotalOmitidos + 1;
        PRINT '  ⊗ Omitido (ya existe): REPORTE_VENTAS_EXPORTAR';
    END

    PRINT '';

    -- ========================================================================
    -- PERMISOS PARA USUARIOS (5A7B46DB-A7C8-433D-B2CF-80BF4F099CBD)
    -- ========================================================================
    
    -- USUARIOS_CREAR
    IF NOT EXISTS (SELECT 1 FROM [DB-nexsa-dev].dbo.ComponentesUI WHERE CodigoComponente = 'USUARIOS_CREAR')
    BEGIN
        INSERT INTO [DB-nexsa-dev].dbo.ComponentesUI
        (IdComponenteUI, IdComponentePadre, CodigoComponente, NombreComponente, Ruta, Icono, Orden, EsVisible, Activo, FechaCreacion, FechaModificacion, FechaEliminacion, UsuarioCreacion, UsuarioModificacion, UsuarioEliminacion)
        VALUES(NEWID(), '5A7B46DB-A7C8-433D-B2CF-80BF4F099CBD', 'USUARIOS_CREAR', 'Crear Usuario', NULL, NULL, 1, 1, 1, @FechaActual, @FechaActual, NULL, @UsuarioSistema, @UsuarioSistema, NULL);
        SET @TotalInsertados = @TotalInsertados + 1;
        PRINT '  ✓ Insertado: USUARIOS_CREAR';
    END
    ELSE
    BEGIN
        SET @TotalOmitidos = @TotalOmitidos + 1;
        PRINT '  ⊗ Omitido (ya existe): USUARIOS_CREAR';
    END

    -- USUARIOS_EDITAR
    IF NOT EXISTS (SELECT 1 FROM [DB-nexsa-dev].dbo.ComponentesUI WHERE CodigoComponente = 'USUARIOS_EDITAR')
    BEGIN
        INSERT INTO [DB-nexsa-dev].dbo.ComponentesUI
        (IdComponenteUI, IdComponentePadre, CodigoComponente, NombreComponente, Ruta, Icono, Orden, EsVisible, Activo, FechaCreacion, FechaModificacion, FechaEliminacion, UsuarioCreacion, UsuarioModificacion, UsuarioEliminacion)
        VALUES(NEWID(), '5A7B46DB-A7C8-433D-B2CF-80BF4F099CBD', 'USUARIOS_EDITAR', 'Editar Usuario', NULL, NULL, 2, 1, 1, @FechaActual, @FechaActual, NULL, @UsuarioSistema, @UsuarioSistema, NULL);
        SET @TotalInsertados = @TotalInsertados + 1;
        PRINT '  ✓ Insertado: USUARIOS_EDITAR';
    END
    ELSE
    BEGIN
        SET @TotalOmitidos = @TotalOmitidos + 1;
        PRINT '  ⊗ Omitido (ya existe): USUARIOS_EDITAR';
    END

    -- USUARIOS_ELIMINAR
    IF NOT EXISTS (SELECT 1 FROM [DB-nexsa-dev].dbo.ComponentesUI WHERE CodigoComponente = 'USUARIOS_ELIMINAR')
    BEGIN
        INSERT INTO [DB-nexsa-dev].dbo.ComponentesUI
        (IdComponenteUI, IdComponentePadre, CodigoComponente, NombreComponente, Ruta, Icono, Orden, EsVisible, Activo, FechaCreacion, FechaModificacion, FechaEliminacion, UsuarioCreacion, UsuarioModificacion, UsuarioEliminacion)
        VALUES(NEWID(), '5A7B46DB-A7C8-433D-B2CF-80BF4F099CBD', 'USUARIOS_ELIMINAR', 'Eliminar Usuario', NULL, NULL, 3, 1, 1, @FechaActual, @FechaActual, NULL, @UsuarioSistema, @UsuarioSistema, NULL);
        SET @TotalInsertados = @TotalInsertados + 1;
        PRINT '  ✓ Insertado: USUARIOS_ELIMINAR';
    END
    ELSE
    BEGIN
        SET @TotalOmitidos = @TotalOmitidos + 1;
        PRINT '  ⊗ Omitido (ya existe): USUARIOS_ELIMINAR';
    END

    PRINT '';

    -- ========================================================================
    -- PERMISOS PARA REPORTE_CANCELACIONES (FDBB0832-2D2D-4E16-A9CA-846860A67D86)
    -- ========================================================================
    
    -- REPORTE_CANCELACIONES_CONSULTAR
    IF NOT EXISTS (SELECT 1 FROM [DB-nexsa-dev].dbo.ComponentesUI WHERE CodigoComponente = 'REPORTE_CANCELACIONES_CONSULTAR')
    BEGIN
        INSERT INTO [DB-nexsa-dev].dbo.ComponentesUI
        (IdComponenteUI, IdComponentePadre, CodigoComponente, NombreComponente, Ruta, Icono, Orden, EsVisible, Activo, FechaCreacion, FechaModificacion, FechaEliminacion, UsuarioCreacion, UsuarioModificacion, UsuarioEliminacion)
        VALUES(NEWID(), 'FDBB0832-2D2D-4E16-A9CA-846860A67D86', 'REPORTE_CANCELACIONES_CONSULTAR', 'Consultar', NULL, NULL, 1, 1, 1, @FechaActual, @FechaActual, NULL, @UsuarioSistema, @UsuarioSistema, NULL);
        SET @TotalInsertados = @TotalInsertados + 1;
        PRINT '  ✓ Insertado: REPORTE_CANCELACIONES_CONSULTAR';
    END
    ELSE
    BEGIN
        SET @TotalOmitidos = @TotalOmitidos + 1;
        PRINT '  ⊗ Omitido (ya existe): REPORTE_CANCELACIONES_CONSULTAR';
    END

    -- REPORTE_CANCELACIONES_EXPORTAR
    IF NOT EXISTS (SELECT 1 FROM [DB-nexsa-dev].dbo.ComponentesUI WHERE CodigoComponente = 'REPORTE_CANCELACIONES_EXPORTAR')
    BEGIN
        INSERT INTO [DB-nexsa-dev].dbo.ComponentesUI
        (IdComponenteUI, IdComponentePadre, CodigoComponente, NombreComponente, Ruta, Icono, Orden, EsVisible, Activo, FechaCreacion, FechaModificacion, FechaEliminacion, UsuarioCreacion, UsuarioModificacion, UsuarioEliminacion)
        VALUES(NEWID(), 'FDBB0832-2D2D-4E16-A9CA-846860A67D86', 'REPORTE_CANCELACIONES_EXPORTAR', 'Exportar', NULL, NULL, 2, 1, 1, @FechaActual, @FechaActual, NULL, @UsuarioSistema, @UsuarioSistema, NULL);
        SET @TotalInsertados = @TotalInsertados + 1;
        PRINT '  ✓ Insertado: REPORTE_CANCELACIONES_EXPORTAR';
    END
    ELSE
    BEGIN
        SET @TotalOmitidos = @TotalOmitidos + 1;
        PRINT '  ⊗ Omitido (ya existe): REPORTE_CANCELACIONES_EXPORTAR';
    END

    PRINT '';

    -- ========================================================================
    -- PERMISOS PARA REPORTE_TOTAL (4066EBA7-6F65-4F09-9F84-962105B9E4B7)
    -- ========================================================================
    
    -- REPORTE_TOTAL_CONSULTAR
    IF NOT EXISTS (SELECT 1 FROM [DB-nexsa-dev].dbo.ComponentesUI WHERE CodigoComponente = 'REPORTE_TOTAL_CONSULTAR')
    BEGIN
        INSERT INTO [DB-nexsa-dev].dbo.ComponentesUI
        (IdComponenteUI, IdComponentePadre, CodigoComponente, NombreComponente, Ruta, Icono, Orden, EsVisible, Activo, FechaCreacion, FechaModificacion, FechaEliminacion, UsuarioCreacion, UsuarioModificacion, UsuarioEliminacion)
        VALUES(NEWID(), '4066EBA7-6F65-4F09-9F84-962105B9E4B7', 'REPORTE_TOTAL_CONSULTAR', 'Consultar', NULL, NULL, 1, 1, 1, @FechaActual, @FechaActual, NULL, @UsuarioSistema, @UsuarioSistema, NULL);
        SET @TotalInsertados = @TotalInsertados + 1;
        PRINT '  ✓ Insertado: REPORTE_TOTAL_CONSULTAR';
    END
    ELSE
    BEGIN
        SET @TotalOmitidos = @TotalOmitidos + 1;
        PRINT '  ⊗ Omitido (ya existe): REPORTE_TOTAL_CONSULTAR';
    END

    -- REPORTE_TOTAL_EXPORTAR
    IF NOT EXISTS (SELECT 1 FROM [DB-nexsa-dev].dbo.ComponentesUI WHERE CodigoComponente = 'REPORTE_TOTAL_EXPORTAR')
    BEGIN
        INSERT INTO [DB-nexsa-dev].dbo.ComponentesUI
        (IdComponenteUI, IdComponentePadre, CodigoComponente, NombreComponente, Ruta, Icono, Orden, EsVisible, Activo, FechaCreacion, FechaModificacion, FechaEliminacion, UsuarioCreacion, UsuarioModificacion, UsuarioEliminacion)
        VALUES(NEWID(), '4066EBA7-6F65-4F09-9F84-962105B9E4B7', 'REPORTE_TOTAL_EXPORTAR', 'Exportar', NULL, NULL, 2, 1, 1, @FechaActual, @FechaActual, NULL, @UsuarioSistema, @UsuarioSistema, NULL);
        SET @TotalInsertados = @TotalInsertados + 1;
        PRINT '  ✓ Insertado: REPORTE_TOTAL_EXPORTAR';
    END
    ELSE
    BEGIN
        SET @TotalOmitidos = @TotalOmitidos + 1;
        PRINT '  ⊗ Omitido (ya existe): REPORTE_TOTAL_EXPORTAR';
    END

    PRINT '';

    -- ========================================================================
    -- PERMISOS PARA REPORTE_DESEMPENIO (38E3CF84-5D54-1D7C-2DA4-CF45A3FFFA6E)
    -- ========================================================================
    
    -- REPORTE_DESEMPENIO_CONSULTAR
    IF NOT EXISTS (SELECT 1 FROM [DB-nexsa-dev].dbo.ComponentesUI WHERE CodigoComponente = 'REPORTE_DESEMPENIO_CONSULTAR')
    BEGIN
        INSERT INTO [DB-nexsa-dev].dbo.ComponentesUI
        (IdComponenteUI, IdComponentePadre, CodigoComponente, NombreComponente, Ruta, Icono, Orden, EsVisible, Activo, FechaCreacion, FechaModificacion, FechaEliminacion, UsuarioCreacion, UsuarioModificacion, UsuarioEliminacion)
        VALUES(NEWID(), '38E3CF84-5D54-1D7C-2DA4-CF45A3FFFA6E', 'REPORTE_DESEMPENIO_CONSULTAR', 'Consultar', NULL, NULL, 1, 1, 1, @FechaActual, @FechaActual, NULL, @UsuarioSistema, @UsuarioSistema, NULL);
        SET @TotalInsertados = @TotalInsertados + 1;
        PRINT '  ✓ Insertado: REPORTE_DESEMPENIO_CONSULTAR';
    END
    ELSE
    BEGIN
        SET @TotalOmitidos = @TotalOmitidos + 1;
        PRINT '  ⊗ Omitido (ya existe): REPORTE_DESEMPENIO_CONSULTAR';
    END

    -- REPORTE_DESEMPENIO_EXPORTAR
    IF NOT EXISTS (SELECT 1 FROM [DB-nexsa-dev].dbo.ComponentesUI WHERE CodigoComponente = 'REPORTE_DESEMPENIO_EXPORTAR')
    BEGIN
        INSERT INTO [DB-nexsa-dev].dbo.ComponentesUI
        (IdComponenteUI, IdComponentePadre, CodigoComponente, NombreComponente, Ruta, Icono, Orden, EsVisible, Activo, FechaCreacion, FechaModificacion, FechaEliminacion, UsuarioCreacion, UsuarioModificacion, UsuarioEliminacion)
        VALUES(NEWID(), '38E3CF84-5D54-1D7C-2DA4-CF45A3FFFA6E', 'REPORTE_DESEMPENIO_EXPORTAR', 'Exportar', NULL, NULL, 2, 1, 1, @FechaActual, @FechaActual, NULL, @UsuarioSistema, @UsuarioSistema, NULL);
        SET @TotalInsertados = @TotalInsertados + 1;
        PRINT '  ✓ Insertado: REPORTE_DESEMPENIO_EXPORTAR';
    END
    ELSE
    BEGIN
        SET @TotalOmitidos = @TotalOmitidos + 1;
        PRINT '  ⊗ Omitido (ya existe): REPORTE_DESEMPENIO_EXPORTAR';
    END

    PRINT '';
    PRINT '========================================';
    PRINT 'RESUMEN DE INSERCIÓN';
    PRINT '========================================';
    PRINT 'Total insertados: ' + CAST(@TotalInsertados AS NVARCHAR(10));
    PRINT 'Total omitidos (ya existían): ' + CAST(@TotalOmitidos AS NVARCHAR(10));
    PRINT '========================================';
    PRINT '';

    -- ========================================================================
    -- CONFIRMAR TRANSACCIÓN
    -- ========================================================================
    SET @Ok = 1;
    COMMIT TRANSACTION;

    PRINT '';
    PRINT '========================================';
    PRINT 'INSERCIÓN COMPLETADA EXITOSAMENTE';
    PRINT '========================================';
    PRINT 'Todos los datos actuales se mantienen intactos.';
    PRINT 'Solo se agregaron los nuevos permisos que no existían.';
    PRINT '========================================';

END TRY
BEGIN CATCH
    -- ========================================================================
    -- MANEJO DE ERRORES
    -- ========================================================================
    IF @@TRANCOUNT > 0
        ROLLBACK TRANSACTION;

    DECLARE @ErrorMessage NVARCHAR(4000) = ERROR_MESSAGE();
    DECLARE @ErrorSeverity INT = ERROR_SEVERITY();
    DECLARE @ErrorState INT = ERROR_STATE();
    DECLARE @ErrorLine INT = ERROR_LINE();

    PRINT '';
    PRINT '========================================';
    PRINT 'ERROR AL INSERTAR COMPONENTES UI';
    PRINT '========================================';
    PRINT 'Mensaje: ' + @ErrorMessage;
    PRINT 'Línea: ' + CAST(@ErrorLine AS NVARCHAR(10));
    PRINT 'Severidad: ' + CAST(@ErrorSeverity AS NVARCHAR(10));
    PRINT 'Estado: ' + CAST(@ErrorState AS NVARCHAR(10));
    PRINT '========================================';
    PRINT '';
    PRINT 'IMPORTANTE: La transacción fue revertida.';
    PRINT 'Ningún dato fue modificado.';

    RAISERROR(@ErrorMessage, @ErrorSeverity, @ErrorState);
END CATCH;

-- ============================================================================
-- VERIFICACIÓN DE DATOS INSERTADOS (solo si la transacción se confirmó)
-- ============================================================================
IF @Ok = 1
BEGIN
    PRINT '';
    PRINT 'Verificando componentes UI insertados...';
    PRINT '';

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
        FechaCreacion
    FROM [DB-nexsa-dev].dbo.ComponentesUI
    WHERE CodigoComponente IN (
        'VENTA_CREAR',
        'VENTA_EDITAR',
        'VENTA_CAMBIAR_PLAN',
        'VENTA_GENERAR_CERTIFICADO',
        'VENTA_DIGITALIZAR',
        'VENTA_OFICINA',
        'VENTA_DIGITAL',
        'VENTA_OCULTAR_DIGITALIZACION',
        'VENTA_OCULTAR_ENVIO_DIGITAL',
        'VENTAS_PENDIENTES_EDITAR_OTRAS_VENTAS',
        'REPORTE_VENTAS_GENERAR_REPORTE',
        'REPORTE_VENTAS_CONSULTAR',
        'REPORTE_VENTAS_EXPORTAR',
        'USUARIOS_CREAR',
        'USUARIOS_EDITAR',
        'USUARIOS_ELIMINAR',
        'REPORTE_CANCELACIONES_CONSULTAR',
        'REPORTE_CANCELACIONES_EXPORTAR',
        'REPORTE_TOTAL_CONSULTAR',
        'REPORTE_TOTAL_EXPORTAR',
        'REPORTE_DESEMPENIO_CONSULTAR',
        'REPORTE_DESEMPENIO_EXPORTAR'
    )
    ORDER BY IdComponentePadre, Orden, CodigoComponente;

    PRINT '';
    PRINT 'Verificación completada.';
    PRINT '';
    PRINT 'NOTA: Este script mantiene todos los datos existentes intactos.';
    PRINT 'Los permisos existentes con códigos diferentes (ej: VENTA_CREAR_VENTA)';
    PRINT 'se mantienen y no son afectados por este script.';
END;
