-- ============================================================================
-- Script completo para restaurar TODA la estructura de ComponentesUI
-- 
-- Este script:
-- 1. Crea TODOS los componentes desde cero (incluso si la tabla está vacía)
-- 2. Mantiene todos los datos actuales pero con nuevos IDs (GUIDs)
-- 3. Preserva todas las relaciones padre-hijo usando códigos de componente
-- 4. Puede ejecutarse múltiples veces (verifica existencia antes de insertar)
-- ============================================================================

-- Variables
DECLARE @UsuarioSistema NVARCHAR(100) = 'SYSTEM';
DECLARE @FechaActual DATETIME2 = GETUTCDATE();
DECLARE @TotalInsertados INT = 0;
DECLARE @TotalOmitidos INT = 0;

-- Variables para almacenar IDs generados (usando códigos como referencia)
DECLARE @IdMenuVentasOnline UNIQUEIDENTIFIER;
DECLARE @IdMenuReportes UNIQUEIDENTIFIER;
DECLARE @IdMenuAdministracion UNIQUEIDENTIFIER;
DECLARE @IdVentas UNIQUEIDENTIFIER;
DECLARE @IdVentasPendientes UNIQUEIDENTIFIER;
DECLARE @IdVentasRealizadas UNIQUEIDENTIFIER;
DECLARE @IdReportesComerciales UNIQUEIDENTIFIER;
DECLARE @IdReporteVentas UNIQUEIDENTIFIER;
DECLARE @IdReporteCancelaciones UNIQUEIDENTIFIER;
DECLARE @IdReporteTotal UNIQUEIDENTIFIER;
DECLARE @IdReporteDesempenio UNIQUEIDENTIFIER;
DECLARE @IdPerfiles UNIQUEIDENTIFIER;
DECLARE @IdUsuarios UNIQUEIDENTIFIER;
DECLARE @IdMenuBi UNIQUEIDENTIFIER;
DECLARE @IdBiGerencias UNIQUEIDENTIFIER;
DECLARE @IdBiAdministradores UNIQUEIDENTIFIER;
DECLARE @IdBiVendedores UNIQUEIDENTIFIER;

BEGIN TRANSACTION;

BEGIN TRY
    PRINT '========================================';
    PRINT 'RESTAURACIÓN COMPLETA DE COMPONENTES UI';
    PRINT '========================================';
    PRINT '';
    PRINT 'Iniciando inserción de componentes...';
    PRINT '';

    -- ========================================================================
    -- NIVEL 1: COMPONENTES RAÍZ (Sin padre)
    -- ========================================================================
    PRINT 'NIVEL 1: Insertando componentes raíz...';
    PRINT '';

    -- MENU_VENTAS_ONLINE
    IF NOT EXISTS (SELECT 1 FROM dbo.ComponentesUI WHERE CodigoComponente = 'MENU_VENTAS_ONLINE')
    BEGIN
        SET @IdMenuVentasOnline = NEWID();
        INSERT INTO dbo.ComponentesUI
        (IdComponenteUI, IdComponentePadre, CodigoComponente, NombreComponente, Ruta, Icono, Orden, EsVisible, Activo, FechaCreacion, FechaModificacion, FechaEliminacion, UsuarioCreacion, UsuarioModificacion, UsuarioEliminacion)
        VALUES(@IdMenuVentasOnline, NULL, 'MENU_VENTAS_ONLINE', 'Ventas Online', NULL, 'shopping_cart', 1, 1, 1, GETUTCDATE(), GETUTCDATE(), NULL, 'SYSTEM', 'SYSTEM', NULL);
        SET @TotalInsertados = @TotalInsertados + 1;
        PRINT '  ✓ Insertado: MENU_VENTAS_ONLINE';
    END
    ELSE
    BEGIN
        SELECT @IdMenuVentasOnline = IdComponenteUI FROM dbo.ComponentesUI WHERE CodigoComponente = 'MENU_VENTAS_ONLINE';
        SET @TotalOmitidos = @TotalOmitidos + 1;
        PRINT '  ⊗ Ya existe: MENU_VENTAS_ONLINE';
    END

    -- MENU_REPORTES
    IF NOT EXISTS (SELECT 1 FROM dbo.ComponentesUI WHERE CodigoComponente = 'MENU_REPORTES')
    BEGIN
        SET @IdMenuReportes = NEWID();
        INSERT INTO dbo.ComponentesUI
        (IdComponenteUI, IdComponentePadre, CodigoComponente, NombreComponente, Ruta, Icono, Orden, EsVisible, Activo, FechaCreacion, FechaModificacion, FechaEliminacion, UsuarioCreacion, UsuarioModificacion, UsuarioEliminacion)
        VALUES(@IdMenuReportes, NULL, 'MENU_REPORTES', 'Reportes', NULL, 'description', 2, 1, 1, GETUTCDATE(), GETUTCDATE(), NULL, 'SYSTEM', 'SYSTEM', NULL);
        SET @TotalInsertados = @TotalInsertados + 1;
        PRINT '  ✓ Insertado: MENU_REPORTES';
    END
    ELSE
    BEGIN
        SELECT @IdMenuReportes = IdComponenteUI FROM dbo.ComponentesUI WHERE CodigoComponente = 'MENU_REPORTES';
        SET @TotalOmitidos = @TotalOmitidos + 1;
        PRINT '  ⊗ Ya existe: MENU_REPORTES';
    END

    -- MENU_ADMINISTRACION
    IF NOT EXISTS (SELECT 1 FROM dbo.ComponentesUI WHERE CodigoComponente = 'MENU_ADMINISTRACION')
    BEGIN
        SET @IdMenuAdministracion = NEWID();
        INSERT INTO dbo.ComponentesUI
        (IdComponenteUI, IdComponentePadre, CodigoComponente, NombreComponente, Ruta, Icono, Orden, EsVisible, Activo, FechaCreacion, FechaModificacion, FechaEliminacion, UsuarioCreacion, UsuarioModificacion, UsuarioEliminacion)
        VALUES(@IdMenuAdministracion, NULL, 'MENU_ADMINISTRACION', 'Administración', NULL, 'settings', 3, 1, 1, GETUTCDATE(), GETUTCDATE(), NULL, 'SYSTEM', 'SYSTEM', NULL);
        SET @TotalInsertados = @TotalInsertados + 1;
        PRINT '  ✓ Insertado: MENU_ADMINISTRACION';
    END
    ELSE
    BEGIN
        SELECT @IdMenuAdministracion = IdComponenteUI FROM dbo.ComponentesUI WHERE CodigoComponente = 'MENU_ADMINISTRACION';
        SET @TotalOmitidos = @TotalOmitidos + 1;
        PRINT '  ⊗ Ya existe: MENU_ADMINISTRACION';
    END

    -- MENU_BI
    IF NOT EXISTS (SELECT 1 FROM dbo.ComponentesUI WHERE CodigoComponente = 'MENU_BI')
    BEGIN
        SET @IdMenuBi = NEWID();
        INSERT INTO dbo.ComponentesUI
        (IdComponenteUI, IdComponentePadre, CodigoComponente, NombreComponente, Ruta, Icono, Orden, EsVisible, Activo, FechaCreacion, FechaModificacion, FechaEliminacion, UsuarioCreacion, UsuarioModificacion, UsuarioEliminacion)
        VALUES(@IdMenuBi, NULL, 'MENU_BI', 'BI', NULL, 'analytics', 4, 1, 1, GETUTCDATE(), GETUTCDATE(), NULL, 'SYSTEM', 'SYSTEM', NULL);
        SET @TotalInsertados = @TotalInsertados + 1;
        PRINT '  ✓ Insertado: MENU_BI';
    END
    ELSE
    BEGIN
        SELECT @IdMenuBi = IdComponenteUI FROM dbo.ComponentesUI WHERE CodigoComponente = 'MENU_BI';
        SET @TotalOmitidos = @TotalOmitidos + 1;
        PRINT '  ⊗ Ya existe: MENU_BI';
    END

    PRINT '';

    -- ========================================================================
    -- NIVEL 2: COMPONENTES CON PADRE RAÍZ
    -- ========================================================================
    PRINT 'NIVEL 2: Insertando componentes de segundo nivel...';
    PRINT '';

    -- VENTAS (hijo de MENU_VENTAS_ONLINE)
    IF NOT EXISTS (SELECT 1 FROM dbo.ComponentesUI WHERE CodigoComponente = 'VENTAS')
    BEGIN
        SET @IdVentas = NEWID();
        INSERT INTO dbo.ComponentesUI
        (IdComponenteUI, IdComponentePadre, CodigoComponente, NombreComponente, Ruta, Icono, Orden, EsVisible, Activo, FechaCreacion, FechaModificacion, FechaEliminacion, UsuarioCreacion, UsuarioModificacion, UsuarioEliminacion)
        VALUES(@IdVentas, @IdMenuVentasOnline, 'VENTAS', 'Ventas', '/ventas-online/ventas', 'shopping_cart', 1, 1, 1, GETUTCDATE(), GETUTCDATE(), NULL, 'SYSTEM', 'SYSTEM', NULL);
        SET @TotalInsertados = @TotalInsertados + 1;
        PRINT '  ✓ Insertado: VENTAS';
    END
    ELSE
    BEGIN
        SELECT @IdVentas = IdComponenteUI FROM dbo.ComponentesUI WHERE CodigoComponente = 'VENTAS';
        SET @TotalOmitidos = @TotalOmitidos + 1;
        PRINT '  ⊗ Ya existe: VENTAS';
    END

    -- VENTAS_PENDIENTES (hijo de MENU_VENTAS_ONLINE)
    IF NOT EXISTS (SELECT 1 FROM dbo.ComponentesUI WHERE CodigoComponente = 'VENTAS_PENDIENTES')
    BEGIN
        SET @IdVentasPendientes = NEWID();
        INSERT INTO dbo.ComponentesUI
        (IdComponenteUI, IdComponentePadre, CodigoComponente, NombreComponente, Ruta, Icono, Orden, EsVisible, Activo, FechaCreacion, FechaModificacion, FechaEliminacion, UsuarioCreacion, UsuarioModificacion, UsuarioEliminacion)
        VALUES(@IdVentasPendientes, @IdMenuVentasOnline, 'VENTAS_PENDIENTES', 'Ventas Pendientes', '/ventas-online/pendientes', 'schedule', 2, 1, 1, GETUTCDATE(), GETUTCDATE(), NULL, 'SYSTEM', 'SYSTEM', NULL);
        SET @TotalInsertados = @TotalInsertados + 1;
        PRINT '  ✓ Insertado: VENTAS_PENDIENTES';
    END
    ELSE
    BEGIN
        SELECT @IdVentasPendientes = IdComponenteUI FROM dbo.ComponentesUI WHERE CodigoComponente = 'VENTAS_PENDIENTES';
        SET @TotalOmitidos = @TotalOmitidos + 1;
        PRINT '  ⊗ Ya existe: VENTAS_PENDIENTES';
    END

    -- VENTAS_REALIZADAS (hijo de MENU_VENTAS_ONLINE)
    IF NOT EXISTS (SELECT 1 FROM dbo.ComponentesUI WHERE CodigoComponente = 'VENTAS_REALIZADAS')
    BEGIN
        SET @IdVentasRealizadas = NEWID();
        INSERT INTO dbo.ComponentesUI
        (IdComponenteUI, IdComponentePadre, CodigoComponente, NombreComponente, Ruta, Icono, Orden, EsVisible, Activo, FechaCreacion, FechaModificacion, FechaEliminacion, UsuarioCreacion, UsuarioModificacion, UsuarioEliminacion)
        VALUES(@IdVentasRealizadas, @IdMenuVentasOnline, 'VENTAS_REALIZADAS', 'Ventas Realizadas', '/ventas-online/realizadas', 'check_circle', 3, 1, 1, GETUTCDATE(), GETUTCDATE(), NULL, 'SYSTEM', 'SYSTEM', NULL);
        SET @TotalInsertados = @TotalInsertados + 1;
        PRINT '  ✓ Insertado: VENTAS_REALIZADAS';
    END
    ELSE
    BEGIN
        SELECT @IdVentasRealizadas = IdComponenteUI FROM dbo.ComponentesUI WHERE CodigoComponente = 'VENTAS_REALIZADAS';
        SET @TotalOmitidos = @TotalOmitidos + 1;
        PRINT '  ⊗ Ya existe: VENTAS_REALIZADAS';
    END

    -- REPORTES_COMERCIALES (hijo de MENU_REPORTES)
    IF NOT EXISTS (SELECT 1 FROM dbo.ComponentesUI WHERE CodigoComponente = 'REPORTES_COMERCIALES')
    BEGIN
        SET @IdReportesComerciales = NEWID();
        INSERT INTO dbo.ComponentesUI
        (IdComponenteUI, IdComponentePadre, CodigoComponente, NombreComponente, Ruta, Icono, Orden, EsVisible, Activo, FechaCreacion, FechaModificacion, FechaEliminacion, UsuarioCreacion, UsuarioModificacion, UsuarioEliminacion)
        VALUES(@IdReportesComerciales, @IdMenuReportes, 'REPORTES_COMERCIALES', 'Reportes Comerciales', NULL, 'description', 1, 1, 1, GETUTCDATE(), GETUTCDATE(), NULL, 'SYSTEM', 'SYSTEM', NULL);
        SET @TotalInsertados = @TotalInsertados + 1;
        PRINT '  ✓ Insertado: REPORTES_COMERCIALES';
    END
    ELSE
    BEGIN
        SELECT @IdReportesComerciales = IdComponenteUI FROM dbo.ComponentesUI WHERE CodigoComponente = 'REPORTES_COMERCIALES';
        SET @TotalOmitidos = @TotalOmitidos + 1;
        PRINT '  ⊗ Ya existe: REPORTES_COMERCIALES';
    END

    -- PERFILES (hijo de MENU_ADMINISTRACION)
    IF NOT EXISTS (SELECT 1 FROM dbo.ComponentesUI WHERE CodigoComponente = 'PERFILES')
    BEGIN
        SET @IdPerfiles = NEWID();
        INSERT INTO dbo.ComponentesUI
        (IdComponenteUI, IdComponentePadre, CodigoComponente, NombreComponente, Ruta, Icono, Orden, EsVisible, Activo, FechaCreacion, FechaModificacion, FechaEliminacion, UsuarioCreacion, UsuarioModificacion, UsuarioEliminacion)
        VALUES(@IdPerfiles, @IdMenuAdministracion, 'PERFILES', 'Perfiles', '/administracion/perfiles', 'people', 1, 1, 1, GETUTCDATE(), GETUTCDATE(), NULL, 'SYSTEM', 'SYSTEM', NULL);
        SET @TotalInsertados = @TotalInsertados + 1;
        PRINT '  ✓ Insertado: PERFILES';
    END
    ELSE
    BEGIN
        SELECT @IdPerfiles = IdComponenteUI FROM dbo.ComponentesUI WHERE CodigoComponente = 'PERFILES';
        SET @TotalOmitidos = @TotalOmitidos + 1;
        PRINT '  ⊗ Ya existe: PERFILES';
    END

    -- USUARIOS (hijo de MENU_ADMINISTRACION)
    IF NOT EXISTS (SELECT 1 FROM dbo.ComponentesUI WHERE CodigoComponente = 'USUARIOS')
    BEGIN
        SET @IdUsuarios = NEWID();
        INSERT INTO dbo.ComponentesUI
        (IdComponenteUI, IdComponentePadre, CodigoComponente, NombreComponente, Ruta, Icono, Orden, EsVisible, Activo, FechaCreacion, FechaModificacion, FechaEliminacion, UsuarioCreacion, UsuarioModificacion, UsuarioEliminacion)
        VALUES(@IdUsuarios, @IdMenuAdministracion, 'USUARIOS', 'Usuarios', '/administracion/usuarios', 'person', 2, 1, 1, GETUTCDATE(), GETUTCDATE(), NULL, 'SYSTEM', 'SYSTEM', NULL);
        SET @TotalInsertados = @TotalInsertados + 1;
        PRINT '  ✓ Insertado: USUARIOS';
    END
    ELSE
    BEGIN
        SELECT @IdUsuarios = IdComponenteUI FROM dbo.ComponentesUI WHERE CodigoComponente = 'USUARIOS';
        SET @TotalOmitidos = @TotalOmitidos + 1;
        PRINT '  ⊗ Ya existe: USUARIOS';
    END

    -- BI_GERENCIAS (hijo de MENU_BI)
    IF NOT EXISTS (SELECT 1 FROM dbo.ComponentesUI WHERE CodigoComponente = 'BI_GERENCIAS')
    BEGIN
        SET @IdBiGerencias = NEWID();
        INSERT INTO dbo.ComponentesUI
        (IdComponenteUI, IdComponentePadre, CodigoComponente, NombreComponente, Ruta, Icono, Orden, EsVisible, Activo, FechaCreacion, FechaModificacion, FechaEliminacion, UsuarioCreacion, UsuarioModificacion, UsuarioEliminacion)
        VALUES(@IdBiGerencias, @IdMenuBi, 'BI_GERENCIAS', 'Gerencias', '/bi/gerencias', 'business', 1, 1, 1, GETUTCDATE(), GETUTCDATE(), NULL, 'SYSTEM', 'SYSTEM', NULL);
        SET @TotalInsertados = @TotalInsertados + 1;
        PRINT '  ✓ Insertado: BI_GERENCIAS';
    END
    ELSE
    BEGIN
        SELECT @IdBiGerencias = IdComponenteUI FROM dbo.ComponentesUI WHERE CodigoComponente = 'BI_GERENCIAS';
        SET @TotalOmitidos = @TotalOmitidos + 1;
        PRINT '  ⊗ Ya existe: BI_GERENCIAS';
    END

    -- BI_ADMINISTRADORES (hijo de MENU_BI)
    IF NOT EXISTS (SELECT 1 FROM dbo.ComponentesUI WHERE CodigoComponente = 'BI_ADMINISTRADORES')
    BEGIN
        SET @IdBiAdministradores = NEWID();
        INSERT INTO dbo.ComponentesUI
        (IdComponenteUI, IdComponentePadre, CodigoComponente, NombreComponente, Ruta, Icono, Orden, EsVisible, Activo, FechaCreacion, FechaModificacion, FechaEliminacion, UsuarioCreacion, UsuarioModificacion, UsuarioEliminacion)
        VALUES(@IdBiAdministradores, @IdMenuBi, 'BI_ADMINISTRADORES', 'Administradores', '/bi/administradores', 'admin_panel_settings', 2, 1, 1, GETUTCDATE(), GETUTCDATE(), NULL, 'SYSTEM', 'SYSTEM', NULL);
        SET @TotalInsertados = @TotalInsertados + 1;
        PRINT '  ✓ Insertado: BI_ADMINISTRADORES';
    END
    ELSE
    BEGIN
        SELECT @IdBiAdministradores = IdComponenteUI FROM dbo.ComponentesUI WHERE CodigoComponente = 'BI_ADMINISTRADORES';
        SET @TotalOmitidos = @TotalOmitidos + 1;
        PRINT '  ⊗ Ya existe: BI_ADMINISTRADORES';
    END

    -- BI_VENDEDORES (hijo de MENU_BI)
    IF NOT EXISTS (SELECT 1 FROM dbo.ComponentesUI WHERE CodigoComponente = 'BI_VENDEDORES')
    BEGIN
        SET @IdBiVendedores = NEWID();
        INSERT INTO dbo.ComponentesUI
        (IdComponenteUI, IdComponentePadre, CodigoComponente, NombreComponente, Ruta, Icono, Orden, EsVisible, Activo, FechaCreacion, FechaModificacion, FechaEliminacion, UsuarioCreacion, UsuarioModificacion, UsuarioEliminacion)
        VALUES(@IdBiVendedores, @IdMenuBi, 'BI_VENDEDORES', 'Vendedores', '/bi/vendedores', 'storefront', 3, 1, 1, GETUTCDATE(), GETUTCDATE(), NULL, 'SYSTEM', 'SYSTEM', NULL);
        SET @TotalInsertados = @TotalInsertados + 1;
        PRINT '  ✓ Insertado: BI_VENDEDORES';
    END
    ELSE
    BEGIN
        SELECT @IdBiVendedores = IdComponenteUI FROM dbo.ComponentesUI WHERE CodigoComponente = 'BI_VENDEDORES';
        SET @TotalOmitidos = @TotalOmitidos + 1;
        PRINT '  ⊗ Ya existe: BI_VENDEDORES';
    END

    PRINT '';

    -- ========================================================================
    -- NIVEL 3: REPORTES (hijos de REPORTES_COMERCIALES)
    -- ========================================================================
    PRINT 'NIVEL 3: Insertando reportes...';
    PRINT '';

    -- REPORTE_VENTAS
    IF NOT EXISTS (SELECT 1 FROM dbo.ComponentesUI WHERE CodigoComponente = 'REPORTE_VENTAS')
    BEGIN
        SET @IdReporteVentas = NEWID();
        INSERT INTO dbo.ComponentesUI
        (IdComponenteUI, IdComponentePadre, CodigoComponente, NombreComponente, Ruta, Icono, Orden, EsVisible, Activo, FechaCreacion, FechaModificacion, FechaEliminacion, UsuarioCreacion, UsuarioModificacion, UsuarioEliminacion)
        VALUES(@IdReporteVentas, @IdReportesComerciales, 'REPORTE_VENTAS', 'Reporte de Ventas', '/reportes/comerciales/ventas', 'show_chart', 1, 1, 1, GETUTCDATE(), GETUTCDATE(), NULL, 'SYSTEM', 'SYSTEM', NULL);
        SET @TotalInsertados = @TotalInsertados + 1;
        PRINT '  ✓ Insertado: REPORTE_VENTAS';
    END
    ELSE
    BEGIN
        SELECT @IdReporteVentas = IdComponenteUI FROM dbo.ComponentesUI WHERE CodigoComponente = 'REPORTE_VENTAS';
        SET @TotalOmitidos = @TotalOmitidos + 1;
        PRINT '  ⊗ Ya existe: REPORTE_VENTAS';
    END

    -- REPORTE_CANCELACIONES
    IF NOT EXISTS (SELECT 1 FROM dbo.ComponentesUI WHERE CodigoComponente = 'REPORTE_CANCELACIONES')
    BEGIN
        SET @IdReporteCancelaciones = NEWID();
        INSERT INTO dbo.ComponentesUI
        (IdComponenteUI, IdComponentePadre, CodigoComponente, NombreComponente, Ruta, Icono, Orden, EsVisible, Activo, FechaCreacion, FechaModificacion, FechaEliminacion, UsuarioCreacion, UsuarioModificacion, UsuarioEliminacion)
        VALUES(@IdReporteCancelaciones, @IdReportesComerciales, 'REPORTE_CANCELACIONES', 'Reporte Cancelaciones', '/reportes/comerciales/reporte-cancelaciones', 'FileX2', 1, 1, 1, GETUTCDATE(), GETUTCDATE(), NULL, 'SYSTEM', 'SYSTEM', NULL);
        SET @TotalInsertados = @TotalInsertados + 1;
        PRINT '  ✓ Insertado: REPORTE_CANCELACIONES';
    END
    ELSE
    BEGIN
        SELECT @IdReporteCancelaciones = IdComponenteUI FROM dbo.ComponentesUI WHERE CodigoComponente = 'REPORTE_CANCELACIONES';
        SET @TotalOmitidos = @TotalOmitidos + 1;
        PRINT '  ⊗ Ya existe: REPORTE_CANCELACIONES';
    END

    -- REPORTE_TOTAL
    IF NOT EXISTS (SELECT 1 FROM dbo.ComponentesUI WHERE CodigoComponente = 'REPORTE_TOTAL')
    BEGIN
        SET @IdReporteTotal = NEWID();
        INSERT INTO dbo.ComponentesUI
        (IdComponenteUI, IdComponentePadre, CodigoComponente, NombreComponente, Ruta, Icono, Orden, EsVisible, Activo, FechaCreacion, FechaModificacion, FechaEliminacion, UsuarioCreacion, UsuarioModificacion, UsuarioEliminacion)
        VALUES(@IdReporteTotal, @IdReportesComerciales, 'REPORTE_TOTAL', 'Reporte Total', '/reportes/comerciales/total', 'description', 2, 1, 1, GETUTCDATE(), GETUTCDATE(), NULL, 'SYSTEM', 'SYSTEM', NULL);
        SET @TotalInsertados = @TotalInsertados + 1;
        PRINT '  ✓ Insertado: REPORTE_TOTAL';
    END
    ELSE
    BEGIN
        SELECT @IdReporteTotal = IdComponenteUI FROM dbo.ComponentesUI WHERE CodigoComponente = 'REPORTE_TOTAL';
        SET @TotalOmitidos = @TotalOmitidos + 1;
        PRINT '  ⊗ Ya existe: REPORTE_TOTAL';
    END

    -- REPORTE_DESEMPENIO
    IF NOT EXISTS (SELECT 1 FROM dbo.ComponentesUI WHERE CodigoComponente = 'REPORTE_DESEMPENIO')
    BEGIN
        SET @IdReporteDesempenio = NEWID();
        INSERT INTO dbo.ComponentesUI
        (IdComponenteUI, IdComponentePadre, CodigoComponente, NombreComponente, Ruta, Icono, Orden, EsVisible, Activo, FechaCreacion, FechaModificacion, FechaEliminacion, UsuarioCreacion, UsuarioModificacion, UsuarioEliminacion)
        VALUES(@IdReporteDesempenio, @IdReportesComerciales, 'REPORTE_DESEMPENIO', 'Reporte de ventas y desempeño', '/reportes/comerciales/ventas-desempeno', 'FileBarChart', 4, 1, 1, GETUTCDATE(), GETUTCDATE(), NULL, 'SYSTEM', 'SYSTEM', NULL);
        SET @TotalInsertados = @TotalInsertados + 1;
        PRINT '  ✓ Insertado: REPORTE_DESEMPENIO';
    END
    ELSE
    BEGIN
        SELECT @IdReporteDesempenio = IdComponenteUI FROM dbo.ComponentesUI WHERE CodigoComponente = 'REPORTE_DESEMPENIO';
        SET @TotalOmitidos = @TotalOmitidos + 1;
        PRINT '  ⊗ Ya existe: REPORTE_DESEMPENIO';
    END

    PRINT '';

    -- ========================================================================
    -- NIVEL 4: PERMISOS PARA VENTAS
    -- ========================================================================
    PRINT 'NIVEL 4: Insertando permisos para VENTAS...';
    PRINT '';

    IF NOT EXISTS (SELECT 1 FROM dbo.ComponentesUI WHERE CodigoComponente = 'VENTA_CREAR')
    BEGIN
        INSERT INTO dbo.ComponentesUI
        (IdComponenteUI, IdComponentePadre, CodigoComponente, NombreComponente, Ruta, Icono, Orden, EsVisible, Activo, FechaCreacion, FechaModificacion, FechaEliminacion, UsuarioCreacion, UsuarioModificacion, UsuarioEliminacion)
        VALUES(NEWID(), @IdVentas, 'VENTA_CREAR', 'Crear Venta', NULL, NULL, 0, 1, 1, GETUTCDATE(), GETUTCDATE(), NULL, 'SYSTEM', 'SYSTEM', NULL);
        SET @TotalInsertados = @TotalInsertados + 1;
        PRINT '  ✓ Insertado: VENTA_CREAR';
    END
    ELSE BEGIN SET @TotalOmitidos = @TotalOmitidos + 1; PRINT '  ⊗ Ya existe: VENTA_CREAR'; END

    IF NOT EXISTS (SELECT 1 FROM dbo.ComponentesUI WHERE CodigoComponente = 'VENTA_EDITAR')
    BEGIN
        INSERT INTO dbo.ComponentesUI
        (IdComponenteUI, IdComponentePadre, CodigoComponente, NombreComponente, Ruta, Icono, Orden, EsVisible, Activo, FechaCreacion, FechaModificacion, FechaEliminacion, UsuarioCreacion, UsuarioModificacion, UsuarioEliminacion)
        VALUES(NEWID(), @IdVentas, 'VENTA_EDITAR', 'Editar Venta', NULL, NULL, 0, 1, 1, GETUTCDATE(), GETUTCDATE(), NULL, 'SYSTEM', 'SYSTEM', NULL);
        SET @TotalInsertados = @TotalInsertados + 1;
        PRINT '  ✓ Insertado: VENTA_EDITAR';
    END
    ELSE BEGIN SET @TotalOmitidos = @TotalOmitidos + 1; PRINT '  ⊗ Ya existe: VENTA_EDITAR'; END

    IF NOT EXISTS (SELECT 1 FROM dbo.ComponentesUI WHERE CodigoComponente = 'VENTA_CAMBIAR_PLAN')
    BEGIN
        INSERT INTO dbo.ComponentesUI
        (IdComponenteUI, IdComponentePadre, CodigoComponente, NombreComponente, Ruta, Icono, Orden, EsVisible, Activo, FechaCreacion, FechaModificacion, FechaEliminacion, UsuarioCreacion, UsuarioModificacion, UsuarioEliminacion)
        VALUES(NEWID(), @IdVentas, 'VENTA_CAMBIAR_PLAN', 'Cambiar Plan', NULL, NULL, 0, 1, 1, GETUTCDATE(), GETUTCDATE(), NULL, 'SYSTEM', 'SYSTEM', NULL);
        SET @TotalInsertados = @TotalInsertados + 1;
        PRINT '  ✓ Insertado: VENTA_CAMBIAR_PLAN';
    END
    ELSE BEGIN SET @TotalOmitidos = @TotalOmitidos + 1; PRINT '  ⊗ Ya existe: VENTA_CAMBIAR_PLAN'; END

    IF NOT EXISTS (SELECT 1 FROM dbo.ComponentesUI WHERE CodigoComponente = 'VENTA_GENERAR_CERTIFICADO')
    BEGIN
        INSERT INTO dbo.ComponentesUI
        (IdComponenteUI, IdComponentePadre, CodigoComponente, NombreComponente, Ruta, Icono, Orden, EsVisible, Activo, FechaCreacion, FechaModificacion, FechaEliminacion, UsuarioCreacion, UsuarioModificacion, UsuarioEliminacion)
        VALUES(NEWID(), @IdVentas, 'VENTA_GENERAR_CERTIFICADO', 'Generar Certificado', NULL, NULL, 0, 1, 1, GETUTCDATE(), GETUTCDATE(), NULL, 'SYSTEM', 'SYSTEM', NULL);
        SET @TotalInsertados = @TotalInsertados + 1;
        PRINT '  ✓ Insertado: VENTA_GENERAR_CERTIFICADO';
    END
    ELSE BEGIN SET @TotalOmitidos = @TotalOmitidos + 1; PRINT '  ⊗ Ya existe: VENTA_GENERAR_CERTIFICADO'; END

    IF NOT EXISTS (SELECT 1 FROM dbo.ComponentesUI WHERE CodigoComponente = 'VENTA_DIGITALIZAR')
    BEGIN
        INSERT INTO dbo.ComponentesUI
        (IdComponenteUI, IdComponentePadre, CodigoComponente, NombreComponente, Ruta, Icono, Orden, EsVisible, Activo, FechaCreacion, FechaModificacion, FechaEliminacion, UsuarioCreacion, UsuarioModificacion, UsuarioEliminacion)
        VALUES(NEWID(), @IdVentas, 'VENTA_DIGITALIZAR', 'Digitalizar', NULL, NULL, 0, 1, 1, GETUTCDATE(), GETUTCDATE(), NULL, 'SYSTEM', 'SYSTEM', NULL);
        SET @TotalInsertados = @TotalInsertados + 1;
        PRINT '  ✓ Insertado: VENTA_DIGITALIZAR';
    END
    ELSE BEGIN SET @TotalOmitidos = @TotalOmitidos + 1; PRINT '  ⊗ Ya existe: VENTA_DIGITALIZAR'; END

    -- VENTAS_REALIZADAS_DIGITALIZAR (permiso para VENTAS_REALIZADAS)
    IF NOT EXISTS (SELECT 1 FROM dbo.ComponentesUI WHERE CodigoComponente = 'VENTAS_REALIZADAS_DIGITALIZAR')
    BEGIN
        INSERT INTO dbo.ComponentesUI
        (IdComponenteUI, IdComponentePadre, CodigoComponente, NombreComponente, Ruta, Icono, Orden, EsVisible, Activo, FechaCreacion, FechaModificacion, FechaEliminacion, UsuarioCreacion, UsuarioModificacion, UsuarioEliminacion)
        VALUES(NEWID(), @IdVentasRealizadas, 'VENTAS_REALIZADAS_DIGITALIZAR', 'Digitalizar', NULL, NULL, 0, 1, 1, GETUTCDATE(), GETUTCDATE(), NULL, 'SYSTEM', 'SYSTEM', NULL);
        SET @TotalInsertados = @TotalInsertados + 1;
        PRINT '  ✓ Insertado: VENTAS_REALIZADAS_DIGITALIZAR';
    END
    ELSE BEGIN SET @TotalOmitidos = @TotalOmitidos + 1; PRINT '  ⊗ Ya existe: VENTAS_REALIZADAS_DIGITALIZAR'; END

    PRINT '';

    -- ========================================================================
    -- PERMISOS PARA REPORTE_VENTAS
    -- ========================================================================
    PRINT 'Insertando permisos para REPORTE_VENTAS...';
    PRINT '';

    IF NOT EXISTS (SELECT 1 FROM dbo.ComponentesUI WHERE CodigoComponente = 'REPORTE_VENTAS_CONSULTAR')
    BEGIN
        INSERT INTO dbo.ComponentesUI
        (IdComponenteUI, IdComponentePadre, CodigoComponente, NombreComponente, Ruta, Icono, Orden, EsVisible, Activo, FechaCreacion, FechaModificacion, FechaEliminacion, UsuarioCreacion, UsuarioModificacion, UsuarioEliminacion)
        VALUES(NEWID(), @IdReporteVentas, 'REPORTE_VENTAS_CONSULTAR', 'Consultar', NULL, NULL, 0, 1, 1, GETUTCDATE(), GETUTCDATE(), NULL, 'SYSTEM', 'SYSTEM', NULL);
        SET @TotalInsertados = @TotalInsertados + 1;
        PRINT '  ✓ Insertado: REPORTE_VENTAS_CONSULTAR';
    END
    ELSE BEGIN SET @TotalOmitidos = @TotalOmitidos + 1; PRINT '  ⊗ Ya existe: REPORTE_VENTAS_CONSULTAR'; END

    IF NOT EXISTS (SELECT 1 FROM dbo.ComponentesUI WHERE CodigoComponente = 'REPORTE_VENTAS_EXPORTAR')
    BEGIN
        INSERT INTO dbo.ComponentesUI
        (IdComponenteUI, IdComponentePadre, CodigoComponente, NombreComponente, Ruta, Icono, Orden, EsVisible, Activo, FechaCreacion, FechaModificacion, FechaEliminacion, UsuarioCreacion, UsuarioModificacion, UsuarioEliminacion)
        VALUES(NEWID(), @IdReporteVentas, 'REPORTE_VENTAS_EXPORTAR', 'Exportar', NULL, NULL, 0, 1, 1, GETUTCDATE(), GETUTCDATE(), NULL, 'SYSTEM', 'SYSTEM', NULL);
        SET @TotalInsertados = @TotalInsertados + 1;
        PRINT '  ✓ Insertado: REPORTE_VENTAS_EXPORTAR';
    END
    ELSE BEGIN SET @TotalOmitidos = @TotalOmitidos + 1; PRINT '  ⊗ Ya existe: REPORTE_VENTAS_EXPORTAR'; END

    PRINT '';

    -- ========================================================================
    -- PERMISOS PARA USUARIOS
    -- ========================================================================
    PRINT 'Insertando permisos para USUARIOS...';
    PRINT '';

    IF NOT EXISTS (SELECT 1 FROM dbo.ComponentesUI WHERE CodigoComponente = 'USUARIOS_CREAR')
    BEGIN
        INSERT INTO dbo.ComponentesUI
        (IdComponenteUI, IdComponentePadre, CodigoComponente, NombreComponente, Ruta, Icono, Orden, EsVisible, Activo, FechaCreacion, FechaModificacion, FechaEliminacion, UsuarioCreacion, UsuarioModificacion, UsuarioEliminacion)
        VALUES(NEWID(), @IdUsuarios, 'USUARIOS_CREAR', 'Crear Usuario', NULL, NULL, 0, 1, 1, GETUTCDATE(), GETUTCDATE(), NULL, 'SYSTEM', 'SYSTEM', NULL);
        SET @TotalInsertados = @TotalInsertados + 1;
        PRINT '  ✓ Insertado: USUARIOS_CREAR';
    END
    ELSE BEGIN SET @TotalOmitidos = @TotalOmitidos + 1; PRINT '  ⊗ Ya existe: USUARIOS_CREAR'; END

    IF NOT EXISTS (SELECT 1 FROM dbo.ComponentesUI WHERE CodigoComponente = 'USUARIOS_EDITAR')
    BEGIN
        INSERT INTO dbo.ComponentesUI
        (IdComponenteUI, IdComponentePadre, CodigoComponente, NombreComponente, Ruta, Icono, Orden, EsVisible, Activo, FechaCreacion, FechaModificacion, FechaEliminacion, UsuarioCreacion, UsuarioModificacion, UsuarioEliminacion)
        VALUES(NEWID(), @IdUsuarios, 'USUARIOS_EDITAR', 'Editar Usuario', NULL, NULL, 0, 1, 1, GETUTCDATE(), GETUTCDATE(), NULL, 'SYSTEM', 'SYSTEM', NULL);
        SET @TotalInsertados = @TotalInsertados + 1;
        PRINT '  ✓ Insertado: USUARIOS_EDITAR';
    END
    ELSE BEGIN SET @TotalOmitidos = @TotalOmitidos + 1; PRINT '  ⊗ Ya existe: USUARIOS_EDITAR'; END

    IF NOT EXISTS (SELECT 1 FROM dbo.ComponentesUI WHERE CodigoComponente = 'USUARIOS_ELIMINAR')
    BEGIN
        INSERT INTO dbo.ComponentesUI
        (IdComponenteUI, IdComponentePadre, CodigoComponente, NombreComponente, Ruta, Icono, Orden, EsVisible, Activo, FechaCreacion, FechaModificacion, FechaEliminacion, UsuarioCreacion, UsuarioModificacion, UsuarioEliminacion)
        VALUES(NEWID(), @IdUsuarios, 'USUARIOS_ELIMINAR', 'Eliminar Usuario', NULL, NULL, 0, 1, 1, GETUTCDATE(), GETUTCDATE(), NULL, 'SYSTEM', 'SYSTEM', NULL);
        SET @TotalInsertados = @TotalInsertados + 1;
        PRINT '  ✓ Insertado: USUARIOS_ELIMINAR';
    END
    ELSE BEGIN SET @TotalOmitidos = @TotalOmitidos + 1; PRINT '  ⊗ Ya existe: USUARIOS_ELIMINAR'; END

    PRINT '';

    -- ========================================================================
    -- PERMISOS PARA REPORTE_CANCELACIONES
    -- ========================================================================
    PRINT 'Insertando permisos para REPORTE_CANCELACIONES...';
    PRINT '';

    IF NOT EXISTS (SELECT 1 FROM dbo.ComponentesUI WHERE CodigoComponente = 'REPORTE_CANCELACIONES_CONSULTAR')
    BEGIN
        INSERT INTO dbo.ComponentesUI
        (IdComponenteUI, IdComponentePadre, CodigoComponente, NombreComponente, Ruta, Icono, Orden, EsVisible, Activo, FechaCreacion, FechaModificacion, FechaEliminacion, UsuarioCreacion, UsuarioModificacion, UsuarioEliminacion)
        VALUES(NEWID(), @IdReporteCancelaciones, 'REPORTE_CANCELACIONES_CONSULTAR', 'Consultar', NULL, NULL, 0, 1, 1, GETUTCDATE(), GETUTCDATE(), NULL, 'SYSTEM', 'SYSTEM', NULL);
        SET @TotalInsertados = @TotalInsertados + 1;
        PRINT '  ✓ Insertado: REPORTE_CANCELACIONES_CONSULTAR';
    END
    ELSE BEGIN SET @TotalOmitidos = @TotalOmitidos + 1; PRINT '  ⊗ Ya existe: REPORTE_CANCELACIONES_CONSULTAR'; END

    IF NOT EXISTS (SELECT 1 FROM dbo.ComponentesUI WHERE CodigoComponente = 'REPORTE_CANCELACIONES_EXPORTAR')
    BEGIN
        INSERT INTO dbo.ComponentesUI
        (IdComponenteUI, IdComponentePadre, CodigoComponente, NombreComponente, Ruta, Icono, Orden, EsVisible, Activo, FechaCreacion, FechaModificacion, FechaEliminacion, UsuarioCreacion, UsuarioModificacion, UsuarioEliminacion)
        VALUES(NEWID(), @IdReporteCancelaciones, 'REPORTE_CANCELACIONES_EXPORTAR', 'Exportar', NULL, NULL, 0, 1, 1, GETUTCDATE(), GETUTCDATE(), NULL, 'SYSTEM', 'SYSTEM', NULL);
        SET @TotalInsertados = @TotalInsertados + 1;
        PRINT '  ✓ Insertado: REPORTE_CANCELACIONES_EXPORTAR';
    END
    ELSE BEGIN SET @TotalOmitidos = @TotalOmitidos + 1; PRINT '  ⊗ Ya existe: REPORTE_CANCELACIONES_EXPORTAR'; END

    PRINT '';

    -- ========================================================================
    -- PERMISOS PARA REPORTE_TOTAL
    -- ========================================================================
    PRINT 'Insertando permisos para REPORTE_TOTAL...';
    PRINT '';

    IF NOT EXISTS (SELECT 1 FROM dbo.ComponentesUI WHERE CodigoComponente = 'REPORTE_TOTAL_CONSULTAR')
    BEGIN
        INSERT INTO dbo.ComponentesUI
        (IdComponenteUI, IdComponentePadre, CodigoComponente, NombreComponente, Ruta, Icono, Orden, EsVisible, Activo, FechaCreacion, FechaModificacion, FechaEliminacion, UsuarioCreacion, UsuarioModificacion, UsuarioEliminacion)
        VALUES(NEWID(), @IdReporteTotal, 'REPORTE_TOTAL_CONSULTAR', 'Consultar', NULL, NULL, 0, 1, 1, GETUTCDATE(), GETUTCDATE(), NULL, 'SYSTEM', 'SYSTEM', NULL);
        SET @TotalInsertados = @TotalInsertados + 1;
        PRINT '  ✓ Insertado: REPORTE_TOTAL_CONSULTAR';
    END
    ELSE BEGIN SET @TotalOmitidos = @TotalOmitidos + 1; PRINT '  ⊗ Ya existe: REPORTE_TOTAL_CONSULTAR'; END

    IF NOT EXISTS (SELECT 1 FROM dbo.ComponentesUI WHERE CodigoComponente = 'REPORTE_TOTAL_EXPORTAR')
    BEGIN
        INSERT INTO dbo.ComponentesUI
        (IdComponenteUI, IdComponentePadre, CodigoComponente, NombreComponente, Ruta, Icono, Orden, EsVisible, Activo, FechaCreacion, FechaModificacion, FechaEliminacion, UsuarioCreacion, UsuarioModificacion, UsuarioEliminacion)
        VALUES(NEWID(), @IdReporteTotal, 'REPORTE_TOTAL_EXPORTAR', 'Exportar', NULL, NULL, 0, 1, 1, GETUTCDATE(), GETUTCDATE(), NULL, 'SYSTEM', 'SYSTEM', NULL);
        SET @TotalInsertados = @TotalInsertados + 1;
        PRINT '  ✓ Insertado: REPORTE_TOTAL_EXPORTAR';
    END
    ELSE BEGIN SET @TotalOmitidos = @TotalOmitidos + 1; PRINT '  ⊗ Ya existe: REPORTE_TOTAL_EXPORTAR'; END

    PRINT '';

    -- ========================================================================
    -- PERMISOS PARA REPORTE_DESEMPENIO
    -- ========================================================================
    PRINT 'Insertando permisos para REPORTE_DESEMPENIO...';
    PRINT '';

    IF NOT EXISTS (SELECT 1 FROM dbo.ComponentesUI WHERE CodigoComponente = 'REPORTE_DESEMPENIO_CONSULTAR')
    BEGIN
        INSERT INTO dbo.ComponentesUI
        (IdComponenteUI, IdComponentePadre, CodigoComponente, NombreComponente, Ruta, Icono, Orden, EsVisible, Activo, FechaCreacion, FechaModificacion, FechaEliminacion, UsuarioCreacion, UsuarioModificacion, UsuarioEliminacion)
        VALUES(NEWID(), @IdReporteDesempenio, 'REPORTE_DESEMPENIO_CONSULTAR', 'Consultar', NULL, NULL, 0, 1, 1, GETUTCDATE(), GETUTCDATE(), NULL, 'SYSTEM', 'SYSTEM', NULL);
        SET @TotalInsertados = @TotalInsertados + 1;
        PRINT '  ✓ Insertado: REPORTE_DESEMPENIO_CONSULTAR';
    END
    ELSE BEGIN SET @TotalOmitidos = @TotalOmitidos + 1; PRINT '  ⊗ Ya existe: REPORTE_DESEMPENIO_CONSULTAR'; END

    IF NOT EXISTS (SELECT 1 FROM dbo.ComponentesUI WHERE CodigoComponente = 'REPORTE_DESEMPENIO_EXPORTAR')
    BEGIN
        INSERT INTO dbo.ComponentesUI
        (IdComponenteUI, IdComponentePadre, CodigoComponente, NombreComponente, Ruta, Icono, Orden, EsVisible, Activo, FechaCreacion, FechaModificacion, FechaEliminacion, UsuarioCreacion, UsuarioModificacion, UsuarioEliminacion)
        VALUES(NEWID(), @IdReporteDesempenio, 'REPORTE_DESEMPENIO_EXPORTAR', 'Exportar', NULL, NULL, 0, 1, 1, GETUTCDATE(), GETUTCDATE(), NULL, 'SYSTEM', 'SYSTEM', NULL);
        SET @TotalInsertados = @TotalInsertados + 1;
        PRINT '  ✓ Insertado: REPORTE_DESEMPENIO_EXPORTAR';
    END
    ELSE BEGIN SET @TotalOmitidos = @TotalOmitidos + 1; PRINT '  ⊗ Ya existe: REPORTE_DESEMPENIO_EXPORTAR'; END

    PRINT '';
    PRINT '========================================';
    PRINT 'RESUMEN DE RESTAURACIÓN';
    PRINT '========================================';
    PRINT 'Total insertados: ' + CAST(@TotalInsertados AS NVARCHAR(10));
    PRINT 'Total omitidos (ya existían): ' + CAST(@TotalOmitidos AS NVARCHAR(10));
    PRINT '========================================';
    PRINT '';

    -- ========================================================================
    -- CONFIRMAR TRANSACCIÓN
    -- ========================================================================
    COMMIT TRANSACTION;

    PRINT '';
    PRINT '========================================';
    PRINT 'RESTAURACIÓN COMPLETADA EXITOSAMENTE';
    PRINT '========================================';
    PRINT 'Todos los componentes han sido restaurados.';
    PRINT 'Las relaciones padre-hijo se mantienen correctamente.';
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
    PRINT 'ERROR AL RESTAURAR COMPONENTES UI';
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
-- VERIFICACIÓN DE ESTRUCTURA RESTAURADA
-- ============================================================================
PRINT '';
PRINT 'Verificando estructura restaurada...';
PRINT '';

-- Mostrar estructura jerárquica completa
SELECT 
    CASE 
        WHEN c.IdComponentePadre IS NULL THEN 'RAÍZ'
        WHEN p.IdComponentePadre IS NULL THEN 'NIVEL 2'
        WHEN pp.IdComponentePadre IS NULL THEN 'NIVEL 3'
        ELSE 'NIVEL 4'
    END AS Nivel,
    c.CodigoComponente,
    c.NombreComponente,
    ISNULL(p.CodigoComponente, 'N/A') AS ComponentePadre,
    c.Orden,
    c.EsVisible,
    c.Activo
FROM dbo.ComponentesUI c
LEFT JOIN dbo.ComponentesUI p ON c.IdComponentePadre = p.IdComponenteUI
LEFT JOIN dbo.ComponentesUI pp ON p.IdComponentePadre = pp.IdComponenteUI
WHERE c.Activo = 1
ORDER BY 
    CASE WHEN c.IdComponentePadre IS NULL THEN 0 ELSE 1 END,
    c.IdComponentePadre,
    c.Orden,
    c.CodigoComponente;

PRINT '';
PRINT 'Verificación completada.';
PRINT '';
PRINT 'NOTA: Este script puede ejecutarse múltiples veces de forma segura.';
PRINT 'Los componentes existentes se omiten y solo se insertan los nuevos.';
