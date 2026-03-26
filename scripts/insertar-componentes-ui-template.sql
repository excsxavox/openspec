-- ============================================================================
-- Script template para insertar ComponentesUI
-- 
-- INSTRUCCIONES:
-- 1. Reemplazar los valores en la sección "DEFINICIÓN DE PERMISOS"
-- 2. Ejecutar el script completo
-- ============================================================================

-- Variables
DECLARE @UsuarioSistema NVARCHAR(100) = 'SYSTEM';
DECLARE @FechaActual DATETIME2 = GETUTCDATE();
DECLARE @TotalInsertados INT = 0;

BEGIN TRANSACTION;

BEGIN TRY
    -- ========================================================================
    -- INSERTAR COMPONENTES UI
    -- ========================================================================
    PRINT 'Iniciando inserción de componentes UI...';
    PRINT '';

    -- ========================================================================
    -- DEFINICIÓN DE PERMISOS
    -- Formato: INSERT INTO ... VALUES(NEWID(), 'IdComponentePadre', 'CodigoComponente', 'NombreComponente', Ruta, Icono, Orden, ...)
    -- ========================================================================
    
    -- Ejemplo 1: Permisos bajo componente padre '0C06938F-BB10-42CD-96A0-85ED3E41C9DC'
    INSERT INTO [DB-nexsa-dev].dbo.ComponentesUI
    (IdComponenteUI, IdComponentePadre, CodigoComponente, NombreComponente, Ruta, Icono, Orden, EsVisible, Activo, FechaCreacion, FechaModificacion, FechaEliminacion, UsuarioCreacion, UsuarioModificacion, UsuarioEliminacion)
    VALUES(NEWID(), '0C06938F-BB10-42CD-96A0-85ED3E41C9DC', 'VENTA_CREAR', 'Crear Venta', NULL, NULL, 0, 1, 1, GETUTCDATE(), GETUTCDATE(), NULL, 'SYSTEM', 'SYSTEM', NULL);

    INSERT INTO [DB-nexsa-dev].dbo.ComponentesUI
    (IdComponenteUI, IdComponentePadre, CodigoComponente, NombreComponente, Ruta, Icono, Orden, EsVisible, Activo, FechaCreacion, FechaModificacion, FechaEliminacion, UsuarioCreacion, UsuarioModificacion, UsuarioEliminacion)
    VALUES(NEWID(), '0C06938F-BB10-42CD-96A0-85ED3E41C9DC', 'VENTA_EDITAR', 'Editar Venta', NULL, NULL, 0, 1, 1, GETUTCDATE(), GETUTCDATE(), NULL, 'SYSTEM', 'SYSTEM', NULL);

    INSERT INTO [DB-nexsa-dev].dbo.ComponentesUI
    (IdComponenteUI, IdComponentePadre, CodigoComponente, NombreComponente, Ruta, Icono, Orden, EsVisible, Activo, FechaCreacion, FechaModificacion, FechaEliminacion, UsuarioCreacion, UsuarioModificacion, UsuarioEliminacion)
    VALUES(NEWID(), '0C06938F-BB10-42CD-96A0-85ED3E41C9DC', 'VENTA_CAMBIAR_PLAN', 'Cambiar Plan', NULL, NULL, 0, 1, 1, GETUTCDATE(), GETUTCDATE(), NULL, 'SYSTEM', 'SYSTEM', NULL);

    INSERT INTO [DB-nexsa-dev].dbo.ComponentesUI
    (IdComponenteUI, IdComponentePadre, CodigoComponente, NombreComponente, Ruta, Icono, Orden, EsVisible, Activo, FechaCreacion, FechaModificacion, FechaEliminacion, UsuarioCreacion, UsuarioModificacion, UsuarioEliminacion)
    VALUES(NEWID(), '0C06938F-BB10-42CD-96A0-85ED3E41C9DC', 'VENTA_GENERAR_CERTIFICADO', 'Generar Certificado', NULL, NULL, 0, 1, 1, GETUTCDATE(), GETUTCDATE(), NULL, 'SYSTEM', 'SYSTEM', NULL);

    INSERT INTO [DB-nexsa-dev].dbo.ComponentesUI
    (IdComponenteUI, IdComponentePadre, CodigoComponente, NombreComponente, Ruta, Icono, Orden, EsVisible, Activo, FechaCreacion, FechaModificacion, FechaEliminacion, UsuarioCreacion, UsuarioModificacion, UsuarioEliminacion)
    VALUES(NEWID(), '0C06938F-BB10-42CD-96A0-85ED3E41C9DC', 'VENTA_DIGITALIZAR', 'Digitalizar', NULL, NULL, 0, 1, 1, GETUTCDATE(), GETUTCDATE(), NULL, 'SYSTEM', 'SYSTEM', NULL);

    -- Ejemplo 2: Permisos bajo componente padre '23A98D49-8B6D-4E6B-9F8D-A15C8C1AE78C' (REPORTE_VENTAS)
    INSERT INTO [DB-nexsa-dev].dbo.ComponentesUI
    (IdComponenteUI, IdComponentePadre, CodigoComponente, NombreComponente, Ruta, Icono, Orden, EsVisible, Activo, FechaCreacion, FechaModificacion, FechaEliminacion, UsuarioCreacion, UsuarioModificacion, UsuarioEliminacion)
    VALUES(NEWID(), '23A98D49-8B6D-4E6B-9F8D-A15C8C1AE78C', 'REPORTE_VENTAS_GENERAR_REPORTE', 'Generar Reporte', NULL, NULL, 0, 1, 1, GETUTCDATE(), GETUTCDATE(), NULL, 'SYSTEM', 'SYSTEM', NULL);

    INSERT INTO [DB-nexsa-dev].dbo.ComponentesUI
    (IdComponenteUI, IdComponentePadre, CodigoComponente, NombreComponente, Ruta, Icono, Orden, EsVisible, Activo, FechaCreacion, FechaModificacion, FechaEliminacion, UsuarioCreacion, UsuarioModificacion, UsuarioEliminacion)
    VALUES(NEWID(), '23A98D49-8B6D-4E6B-9F8D-A15C8C1AE78C', 'REPORTE_VENTAS_CONSULTAR', 'Consultar', NULL, NULL, 0, 1, 1, GETUTCDATE(), GETUTCDATE(), NULL, 'SYSTEM', 'SYSTEM', NULL);

    INSERT INTO [DB-nexsa-dev].dbo.ComponentesUI
    (IdComponenteUI, IdComponentePadre, CodigoComponente, NombreComponente, Ruta, Icono, Orden, EsVisible, Activo, FechaCreacion, FechaModificacion, FechaEliminacion, UsuarioCreacion, UsuarioModificacion, UsuarioEliminacion)
    VALUES(NEWID(), '23A98D49-8B6D-4E6B-9F8D-A15C8C1AE78C', 'REPORTE_VENTAS_EXPORTAR', 'Exportar', NULL, NULL, 0, 1, 1, GETUTCDATE(), GETUTCDATE(), NULL, 'SYSTEM', 'SYSTEM', NULL);

    -- Ejemplo 3: Permisos bajo componente padre '5A7B46DB-A7C8-433D-B2CF-80BF4F099CBD' (USUARIOS)
    INSERT INTO [DB-nexsa-dev].dbo.ComponentesUI
    (IdComponenteUI, IdComponentePadre, CodigoComponente, NombreComponente, Ruta, Icono, Orden, EsVisible, Activo, FechaCreacion, FechaModificacion, FechaEliminacion, UsuarioCreacion, UsuarioModificacion, UsuarioEliminacion)
    VALUES(NEWID(), '5A7B46DB-A7C8-433D-B2CF-80BF4F099CBD', 'USUARIOS_CREAR', 'Crear Usuario', NULL, NULL, 0, 1, 1, GETUTCDATE(), GETUTCDATE(), NULL, 'SYSTEM', 'SYSTEM', NULL);

    INSERT INTO [DB-nexsa-dev].dbo.ComponentesUI
    (IdComponenteUI, IdComponentePadre, CodigoComponente, NombreComponente, Ruta, Icono, Orden, EsVisible, Activo, FechaCreacion, FechaModificacion, FechaEliminacion, UsuarioCreacion, UsuarioModificacion, UsuarioEliminacion)
    VALUES(NEWID(), '5A7B46DB-A7C8-433D-B2CF-80BF4F099CBD', 'USUARIOS_EDITAR', 'Editar Usuario', NULL, NULL, 0, 1, 1, GETUTCDATE(), GETUTCDATE(), NULL, 'SYSTEM', 'SYSTEM', NULL);

    INSERT INTO [DB-nexsa-dev].dbo.ComponentesUI
    (IdComponenteUI, IdComponentePadre, CodigoComponente, NombreComponente, Ruta, Icono, Orden, EsVisible, Activo, FechaCreacion, FechaModificacion, FechaEliminacion, UsuarioCreacion, UsuarioModificacion, UsuarioEliminacion)
    VALUES(NEWID(), '5A7B46DB-A7C8-433D-B2CF-80BF4F099CBD', 'USUARIOS_ELIMINAR', 'Eliminar Usuario', NULL, NULL, 0, 1, 1, GETUTCDATE(), GETUTCDATE(), NULL, 'SYSTEM', 'SYSTEM', NULL);

    -- Ejemplo 4: Permisos bajo componente padre 'FDBB0832-2D2D-4E16-A9CA-846860A67D86' (REPORTE_CANCELACIONES)
    INSERT INTO [DB-nexsa-dev].dbo.ComponentesUI
    (IdComponenteUI, IdComponentePadre, CodigoComponente, NombreComponente, Ruta, Icono, Orden, EsVisible, Activo, FechaCreacion, FechaModificacion, FechaEliminacion, UsuarioCreacion, UsuarioModificacion, UsuarioEliminacion)
    VALUES(NEWID(), 'FDBB0832-2D2D-4E16-A9CA-846860A67D86', 'REPORTE_CANCELACIONES_CONSULTAR', 'Consultar', NULL, NULL, 0, 1, 1, GETUTCDATE(), GETUTCDATE(), NULL, 'SYSTEM', 'SYSTEM', NULL);

    INSERT INTO [DB-nexsa-dev].dbo.ComponentesUI
    (IdComponenteUI, IdComponentePadre, CodigoComponente, NombreComponente, Ruta, Icono, Orden, EsVisible, Activo, FechaCreacion, FechaModificacion, FechaEliminacion, UsuarioCreacion, UsuarioModificacion, UsuarioEliminacion)
    VALUES(NEWID(), 'FDBB0832-2D2D-4E16-A9CA-846860A67D86', 'REPORTE_CANCELACIONES_EXPORTAR', 'Exportar', NULL, NULL, 0, 1, 1, GETUTCDATE(), GETUTCDATE(), NULL, 'SYSTEM', 'SYSTEM', NULL);

    -- Ejemplo 5: Permisos bajo componente padre '4066EBA7-6F65-4F09-9F84-962105B9E4B7' (REPORTE_TOTAL)
    INSERT INTO [DB-nexsa-dev].dbo.ComponentesUI
    (IdComponenteUI, IdComponentePadre, CodigoComponente, NombreComponente, Ruta, Icono, Orden, EsVisible, Activo, FechaCreacion, FechaModificacion, FechaEliminacion, UsuarioCreacion, UsuarioModificacion, UsuarioEliminacion)
    VALUES(NEWID(), '4066EBA7-6F65-4F09-9F84-962105B9E4B7', 'REPORTE_TOTAL_CONSULTAR', 'Consultar', NULL, NULL, 0, 1, 1, GETUTCDATE(), GETUTCDATE(), NULL, 'SYSTEM', 'SYSTEM', NULL);

    INSERT INTO [DB-nexsa-dev].dbo.ComponentesUI
    (IdComponenteUI, IdComponentePadre, CodigoComponente, NombreComponente, Ruta, Icono, Orden, EsVisible, Activo, FechaCreacion, FechaModificacion, FechaEliminacion, UsuarioCreacion, UsuarioModificacion, UsuarioEliminacion)
    VALUES(NEWID(), '4066EBA7-6F65-4F09-9F84-962105B9E4B7', 'REPORTE_TOTAL_EXPORTAR', 'Exportar', NULL, NULL, 0, 1, 1, GETUTCDATE(), GETUTCDATE(), NULL, 'SYSTEM', 'SYSTEM', NULL);

    -- Ejemplo 6: Permisos bajo componente padre '38E3CF84-5D54-1D7C-2DA4-CF45A3FFFA6E' (REPORTE_DESEMPENIO)
    INSERT INTO [DB-nexsa-dev].dbo.ComponentesUI
    (IdComponenteUI, IdComponentePadre, CodigoComponente, NombreComponente, Ruta, Icono, Orden, EsVisible, Activo, FechaCreacion, FechaModificacion, FechaEliminacion, UsuarioCreacion, UsuarioModificacion, UsuarioEliminacion)
    VALUES(NEWID(), '38E3CF84-5D54-1D7C-2DA4-CF45A3FFFA6E', 'REPORTE_DESEMPENIO_CONSULTAR', 'Consultar', NULL, NULL, 0, 1, 1, GETUTCDATE(), GETUTCDATE(), NULL, 'SYSTEM', 'SYSTEM', NULL);

    INSERT INTO [DB-nexsa-dev].dbo.ComponentesUI
    (IdComponenteUI, IdComponentePadre, CodigoComponente, NombreComponente, Ruta, Icono, Orden, EsVisible, Activo, FechaCreacion, FechaModificacion, FechaEliminacion, UsuarioCreacion, UsuarioModificacion, UsuarioEliminacion)
    VALUES(NEWID(), '38E3CF84-5D54-1D7C-2DA4-CF45A3FFFA6E', 'REPORTE_DESEMPENIO_EXPORTAR', 'Exportar', NULL, NULL, 0, 1, 1, GETUTCDATE(), GETUTCDATE(), NULL, 'SYSTEM', 'SYSTEM', NULL);

    -- ========================================================================
    -- AGREGAR MÁS PERMISOS AQUÍ
    -- Copiar y pegar el bloque INSERT anterior, modificando:
    --   - IdComponentePadre: GUID del componente padre
    --   - CodigoComponente: Código único del permiso (ej: 'VENTA_NUEVO_PERMISO')
    --   - NombreComponente: Nombre descriptivo (ej: 'Nuevo Permiso')
    --   - Ruta: Ruta del componente (NULL si no aplica)
    --   - Icono: Nombre del icono (NULL si no aplica)
    --   - Orden: Orden de visualización (número entero)
    -- ========================================================================

    SET @TotalInsertados = @@ROWCOUNT;
    
    PRINT 'Componentes UI insertados correctamente: ' + CAST(@TotalInsertados AS NVARCHAR(10));
    PRINT '';

    -- ========================================================================
    -- CONFIRMAR TRANSACCIÓN
    -- ========================================================================
    COMMIT TRANSACTION;

    PRINT '';
    PRINT '========================================';
    PRINT 'INSERCIÓN COMPLETADA EXITOSAMENTE';
    PRINT '========================================';
    PRINT 'Total de componentes insertados: ' + CAST(@TotalInsertados AS NVARCHAR(10));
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

    RAISERROR(@ErrorMessage, @ErrorSeverity, @ErrorState);
END CATCH;

-- ============================================================================
-- VERIFICACIÓN DE DATOS INSERTADOS
-- ============================================================================
PRINT '';
PRINT 'Verificando componentes UI insertados...';
PRINT '';

-- Modificar esta consulta según los códigos de componentes que se insertaron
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
    -- Agregar más códigos aquí según los permisos insertados
)
ORDER BY IdComponentePadre, Orden, CodigoComponente;

PRINT '';
PRINT 'Verificación completada.';
