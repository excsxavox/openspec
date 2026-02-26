-- ============================================================================
-- Script para insertar ComponenteUI: Editar otras ventas (Ventas Pendientes)
--
-- Inserta únicamente:
--   - VENTAS_PENDIENTES_EDITAR_OTRAS_VENTAS (Editar otras ventas)
--
-- Padre: VENTAS_PENDIENTES (se resuelve por CodigoComponente en la BD)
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
DECLARE @IdVentasPendientes UNIQUEIDENTIFIER;

BEGIN TRANSACTION;

BEGIN TRY
    PRINT 'Iniciando inserción: Editar otras ventas (Ventas Pendientes)...';
    PRINT '';

    SELECT @IdVentasPendientes = IdComponenteUI
    FROM [DB-nexsa-dev].dbo.ComponentesUI
    WHERE CodigoComponente = 'VENTAS_PENDIENTES';

    IF @IdVentasPendientes IS NULL
    BEGIN
        PRINT '  ✗ ERROR: No existe el componente VENTAS_PENDIENTES en la base de datos.';
        PRINT '    Ejecute primero el script que crea la estructura (ej. restaurar-componentes-ui-completo.sql).';
        ROLLBACK TRANSACTION;
        RETURN;
    END

    -- ========================================================================
    -- PERMISO PARA VENTAS_PENDIENTES
    -- ========================================================================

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
    PRINT 'Verificando componente insertado...';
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
    WHERE CodigoComponente = 'VENTAS_PENDIENTES_EDITAR_OTRAS_VENTAS';

    PRINT '';
    PRINT 'Verificación completada.';
END;
