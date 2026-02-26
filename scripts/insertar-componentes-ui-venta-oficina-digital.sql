-- ============================================================================
-- Script para insertar ComponentesUI de Ventas (ocultar / visibilidad)
--
-- Inserta los cuatro códigos de la imagen:
--   - VENTA_OFICINA (Ocultar venta oficina)
--   - VENTA_DIGITAL (Ocultar venta digital)
--   - VENTA_OCULTAR_DIGITALIZACION (Ocultar digitalización)
--   - VENTA_OCULTAR_ENVIO_DIGITAL (Ocultar envio digital)
--
-- Padre: VENTAS (0C06938F-BB10-42CD-96A0-85ED3E41C9DC)
-- Verifica existencia antes de insertar para evitar duplicados.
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

BEGIN TRANSACTION;

BEGIN TRY
    PRINT 'Iniciando inserción: componentes Ocultar de Ventas...';
    PRINT '';

    -- ========================================================================
    -- PERMISOS PARA VENTAS (0C06938F-BB10-42CD-96A0-85ED3E41C9DC)
    -- ========================================================================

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
    PRINT '========================================';
    PRINT 'RESUMEN DE INSERCIÓN';
    PRINT '========================================';
    PRINT 'Total insertados: ' + CAST(@TotalInsertados AS NVARCHAR(10));
    PRINT 'Total omitidos (ya existían): ' + CAST(@TotalOmitidos AS NVARCHAR(10));
    PRINT '========================================';
    PRINT '';

    SET @Ok = 1;
    COMMIT TRANSACTION;

    PRINT '========================================';
    PRINT 'INSERCIÓN COMPLETADA EXITOSAMENTE';
    PRINT '========================================';

END TRY
BEGIN CATCH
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
    PRINT '========================================';
    PRINT 'IMPORTANTE: La transacción fue revertida.';

    RAISERROR(@ErrorMessage, @ErrorSeverity, @ErrorState);
END CATCH;

-- Verificación (solo si la transacción se confirmó)
IF @Ok = 1
BEGIN
    PRINT '';
    PRINT 'Verificando componentes insertados...';
    PRINT '';

    SELECT 
        IdComponenteUI,
        IdComponentePadre,
        CodigoComponente,
        NombreComponente,
        Orden,
        Activo,
        FechaCreacion
    FROM [DB-nexsa-dev].dbo.ComponentesUI
    WHERE CodigoComponente IN ('VENTA_OFICINA', 'VENTA_DIGITAL', 'VENTA_OCULTAR_DIGITALIZACION', 'VENTA_OCULTAR_ENVIO_DIGITAL')
    ORDER BY Orden;

    PRINT '';
    PRINT 'Verificación completada.';
END;
