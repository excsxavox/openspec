-- ============================================================================
-- Script para insertar Compañía TPA con Jerarquía de Roles
-- Estructura: TPA (raíz) -> Sponsor y Broker (nodos hijos)
-- ============================================================================

-- Variables para almacenar los GUIDs generados
DECLARE @IdCompaniaTPA UNIQUEIDENTIFIER = NEWID();
DECLARE @IdRolTPA UNIQUEIDENTIFIER = NEWID();
DECLARE @IdRolSponsor UNIQUEIDENTIFIER = NEWID();
DECLARE @IdRolBroker UNIQUEIDENTIFIER = NEWID();
DECLARE @UsuarioAuditoria NVARCHAR(100) = 'SISTEMA';
DECLARE @FechaActual DATETIME2 = GETUTCDATE();

BEGIN TRANSACTION;

BEGIN TRY
    -- ========================================================================
    -- 1. INSERTAR COMPAÑÍA TPA
    -- ========================================================================
    INSERT INTO Companias (
        IdCompania,
        CodigoCompania,
        RazonSocial,
        Activo,
        FechaCreacion,
        FechaModificacion,
        FechaEliminacion,
        UsuarioCreacion,
        UsuarioModificacion,
        UsuarioEliminacion
    )
    VALUES (
        @IdCompaniaTPA,
        'TPA',
        'TPA - Third Party Administrator',
        1, -- Activo
        @FechaActual,
        @FechaActual,
        NULL,
        @UsuarioAuditoria,
        @UsuarioAuditoria,
        NULL
    );

    PRINT 'Compañía TPA insertada correctamente. IdCompania: ' + CAST(@IdCompaniaTPA AS NVARCHAR(50));

    -- ========================================================================
    -- 2. INSERTAR ROL TPA (RAÍZ)
    -- ========================================================================
    INSERT INTO JerarquiaRoles (
        IdRol,
        IdCompania,
        IdRolPadre,
        CodigoRol,
        NombreRol,
        RutaRol,
        Nivel,
        Activo,
        FechaCreacion,
        FechaModificacion,
        FechaEliminacion,
        UsuarioCreacion,
        UsuarioModificacion,
        UsuarioEliminacion
    )
    VALUES (
        @IdRolTPA,
        @IdCompaniaTPA,
        NULL, -- NULL porque es raíz
        'TPA',
        'TPA - Third Party Administrator',
        '/ROL/' + CAST(@IdRolTPA AS NVARCHAR(50)), -- Ruta para raíz
        0, -- Nivel 0 (raíz)
        1, -- Activo
        @FechaActual,
        @FechaActual,
        NULL,
        @UsuarioAuditoria,
        @UsuarioAuditoria,
        NULL
    );

    PRINT 'Rol TPA (raíz) insertado correctamente. IdRol: ' + CAST(@IdRolTPA AS NVARCHAR(50));

    -- ========================================================================
    -- 3. INSERTAR ROL SPONSOR (HIJO DE TPA)
    -- ========================================================================
    INSERT INTO JerarquiaRoles (
        IdRol,
        IdCompania,
        IdRolPadre,
        CodigoRol,
        NombreRol,
        RutaRol,
        Nivel,
        Activo,
        FechaCreacion,
        FechaModificacion,
        FechaEliminacion,
        UsuarioCreacion,
        UsuarioModificacion,
        UsuarioEliminacion
    )
    VALUES (
        @IdRolSponsor,
        @IdCompaniaTPA,
        @IdRolTPA, -- Padre: TPA
        'SPONSOR',
        'Sponsor',
        '/ROL/' + CAST(@IdRolTPA AS NVARCHAR(50)) + '/' + CAST(@IdRolSponsor AS NVARCHAR(50)), -- Ruta: /ROL/{IdTPA}/{IdSponsor}
        1, -- Nivel 1 (hijo de raíz)
        1, -- Activo
        @FechaActual,
        @FechaActual,
        NULL,
        @UsuarioAuditoria,
        @UsuarioAuditoria,
        NULL
    );

    PRINT 'Rol Sponsor insertado correctamente. IdRol: ' + CAST(@IdRolSponsor AS NVARCHAR(50));

    -- ========================================================================
    -- 4. INSERTAR ROL BROKER (HIJO DE TPA)
    -- ========================================================================
    INSERT INTO JerarquiaRoles (
        IdRol,
        IdCompania,
        IdRolPadre,
        CodigoRol,
        NombreRol,
        RutaRol,
        Nivel,
        Activo,
        FechaCreacion,
        FechaModificacion,
        FechaEliminacion,
        UsuarioCreacion,
        UsuarioModificacion,
        UsuarioEliminacion
    )
    VALUES (
        @IdRolBroker,
        @IdCompaniaTPA,
        @IdRolTPA, -- Padre: TPA
        'BROKER',
        'Broker',
        '/ROL/' + CAST(@IdRolTPA AS NVARCHAR(50)) + '/' + CAST(@IdRolBroker AS NVARCHAR(50)), -- Ruta: /ROL/{IdTPA}/{IdBroker}
        1, -- Nivel 1 (hijo de raíz)
        1, -- Activo
        @FechaActual,
        @FechaActual,
        NULL,
        @UsuarioAuditoria,
        @UsuarioAuditoria,
        NULL
    );

    PRINT 'Rol Broker insertado correctamente. IdRol: ' + CAST(@IdRolBroker AS NVARCHAR(50));

    -- ========================================================================
    -- CONFIRMAR TRANSACCIÓN
    -- ========================================================================
    COMMIT TRANSACTION;

    PRINT '';
    PRINT '========================================';
    PRINT 'INSERCIÓN COMPLETADA EXITOSAMENTE';
    PRINT '========================================';
    PRINT 'Compañía TPA creada con IdCompania: ' + CAST(@IdCompaniaTPA AS NVARCHAR(50));
    PRINT 'Jerarquía de roles creada:';
    PRINT '  - TPA (Raíz) - IdRol: ' + CAST(@IdRolTPA AS NVARCHAR(50));
    PRINT '    ├─ Sponsor - IdRol: ' + CAST(@IdRolSponsor AS NVARCHAR(50));
    PRINT '    └─ Broker - IdRol: ' + CAST(@IdRolBroker AS NVARCHAR(50));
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

    PRINT '';
    PRINT '========================================';
    PRINT 'ERROR AL INSERTAR DATOS';
    PRINT '========================================';
    PRINT 'Mensaje: ' + @ErrorMessage;
    PRINT 'Severidad: ' + CAST(@ErrorSeverity AS NVARCHAR(10));
    PRINT 'Estado: ' + CAST(@ErrorState AS NVARCHAR(10));
    PRINT '========================================';

    RAISERROR(@ErrorMessage, @ErrorSeverity, @ErrorState);
END CATCH;

-- ============================================================================
-- VERIFICACIÓN DE DATOS INSERTADOS
-- ============================================================================
PRINT '';
PRINT 'Verificando datos insertados...';
PRINT '';

SELECT 
    c.IdCompania,
    c.CodigoCompania,
    c.RazonSocial,
    c.Activo,
    COUNT(jr.IdRol) AS TotalRoles
FROM Companias c
LEFT JOIN JerarquiaRoles jr ON c.IdCompania = jr.IdCompania
WHERE c.CodigoCompania = 'TPA'
GROUP BY c.IdCompania, c.CodigoCompania, c.RazonSocial, c.Activo;

SELECT 
    jr.IdRol,
    jr.CodigoRol,
    jr.NombreRol,
    jr.Nivel,
    jr.IdRolPadre,
    padre.CodigoRol AS CodigoRolPadre,
    jr.RutaRol,
    jr.Activo
FROM JerarquiaRoles jr
LEFT JOIN JerarquiaRoles padre ON jr.IdRolPadre = padre.IdRol
WHERE jr.IdCompania = @IdCompaniaTPA
ORDER BY jr.Nivel, jr.CodigoRol;

