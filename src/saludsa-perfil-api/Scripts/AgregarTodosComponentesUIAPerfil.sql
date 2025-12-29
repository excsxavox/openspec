-- ============================================================================
-- Script para agregar TODOS los Componentes UI de la tabla ComponentesUI
-- a un Perfil específico
-- ============================================================================

-- ============================================================================
-- CONFIGURACIÓN: Cambiar estos valores según tus necesidades
-- ============================================================================
DECLARE @IdPerfilDestino UNIQUEIDENTIFIER = NULL; -- ⚠️ CAMBIAR: IdPerfil al que se agregarán los componentes
DECLARE @CodigoPerfilDestino NVARCHAR(100) = NULL; -- ⚠️ OPCIONAL: Código del perfil (si prefieres buscar por código)
DECLARE @UsuarioAuditoria NVARCHAR(100) = 'SISTEMA';
DECLARE @FechaActual DATETIME2 = GETUTCDATE();

-- ============================================================================
-- VALIDACIÓN: Verificar que se proporcionó un perfil destino
-- ============================================================================
IF @IdPerfilDestino IS NULL AND @CodigoPerfilDestino IS NULL
BEGIN
    PRINT 'ERROR: Debes proporcionar @IdPerfilDestino o @CodigoPerfilDestino';
    PRINT 'Ejemplo: DECLARE @IdPerfilDestino UNIQUEIDENTIFIER = ''TU-GUID-AQUI'';';
    RETURN;
END

-- Si se proporcionó código, buscar el IdPerfil
IF @IdPerfilDestino IS NULL AND @CodigoPerfilDestino IS NOT NULL
BEGIN
    SELECT @IdPerfilDestino = IdPerfil
    FROM Perfil
    WHERE CodigoPerfil = @CodigoPerfilDestino
      AND Activo = 1;
    
    IF @IdPerfilDestino IS NULL
    BEGIN
        PRINT 'ERROR: No se encontró un perfil activo con código: ' + @CodigoPerfilDestino;
        RETURN;
    END
    
    PRINT 'Perfil encontrado por código. IdPerfil: ' + CAST(@IdPerfilDestino AS NVARCHAR(50));
END

-- Verificar que el perfil existe y está activo
IF NOT EXISTS (SELECT 1 FROM Perfil WHERE IdPerfil = @IdPerfilDestino AND Activo = 1)
BEGIN
    PRINT 'ERROR: El perfil con IdPerfil ' + CAST(@IdPerfilDestino AS NVARCHAR(50)) + ' no existe o está inactivo';
    RETURN;
END

-- ============================================================================
-- DIAGNÓSTICO: Verificar que existe la tabla ComponentesUI
-- ============================================================================
IF NOT EXISTS (SELECT 1 FROM INFORMATION_SCHEMA.TABLES WHERE TABLE_NAME = 'ComponentesUI')
BEGIN
    PRINT 'ERROR: La tabla ComponentesUI no existe en esta base de datos.';
    PRINT 'Si ComponentesUI está en otra base de datos, modifica las consultas para usar:';
    PRINT '  [NombreBaseDatos].[dbo].[ComponentesUI]';
    PRINT '  O configura un Linked Server';
    RETURN;
END

BEGIN TRANSACTION;

BEGIN TRY
    -- ========================================================================
    -- OBTENER TODOS LOS COMPONENTES UI DE LA TABLA ComponentesUI
    -- ========================================================================
    PRINT '';
    PRINT '========================================';
    PRINT 'OBTENIENDO COMPONENTES UI';
    PRINT '========================================';
    
    -- Verificar cuántos componentes UI hay
    DECLARE @TotalComponentesUI INT = (SELECT COUNT(*) FROM ComponentesUI WHERE Activo = 1);
    PRINT 'Total de componentes UI activos en ComponentesUI: ' + CAST(@TotalComponentesUI AS NVARCHAR(10));
    
    IF @TotalComponentesUI = 0
    BEGIN
        PRINT 'ADVERTENCIA: No se encontraron componentes UI activos en la tabla ComponentesUI';
        PRINT 'Mostrando todos los componentes (activos e inactivos):';
        SELECT COUNT(*) AS TotalComponentes FROM ComponentesUI;
        
        -- Si no hay activos, usar todos
        SET @TotalComponentesUI = (SELECT COUNT(*) FROM ComponentesUI);
        IF @TotalComponentesUI = 0
        BEGIN
            PRINT 'ERROR: La tabla ComponentesUI está vacía';
            ROLLBACK TRANSACTION;
            RETURN;
        END
        PRINT 'Usando todos los componentes (incluyendo inactivos): ' + CAST(@TotalComponentesUI AS NVARCHAR(10));
    END
    
    -- Mostrar algunos componentes encontrados
    PRINT '';
    PRINT 'Primeros 10 componentes UI encontrados:';
    SELECT TOP 10 
        IdComponenteUI,
        CodigoComponente,
        NombreComponente,
        Ruta,
        Activo
    FROM ComponentesUI
    ORDER BY Orden, CodigoComponente;
    
    -- ========================================================================
    -- VERIFICAR COMPONENTES QUE YA EXISTEN EN EL PERFIL DESTINO
    -- ========================================================================
    PRINT '';
    PRINT '========================================';
    PRINT 'VERIFICANDO COMPONENTES EXISTENTES';
    PRINT '========================================';
    
    DECLARE @ComponentesExistentes TABLE (
        IdComponenteUI UNIQUEIDENTIFIER
    );
    
    -- Verificar componentes existentes (activos o inactivos) para evitar duplicados
    INSERT INTO @ComponentesExistentes (IdComponenteUI)
    SELECT DISTINCT IdComponenteUI
    FROM PerfilComponentesUI
    WHERE IdPerfil = @IdPerfilDestino;
    
    DECLARE @ComponentesExistentesCount INT = (SELECT COUNT(*) FROM @ComponentesExistentes);
    PRINT 'Componentes ya existentes en el perfil destino: ' + CAST(@ComponentesExistentesCount AS NVARCHAR(10));
    
    -- ========================================================================
    -- OBTENER COMPONENTES NUEVOS A INSERTAR
    -- ========================================================================
    PRINT '';
    PRINT '========================================';
    PRINT 'PREPARANDO INSERCIÓN';
    PRINT '========================================';
    
    DECLARE @ComponentesNuevos TABLE (
        IdComponenteUI UNIQUEIDENTIFIER,
        CodigoComponente NVARCHAR(200),
        NombreComponente NVARCHAR(200)
    );
    
    -- Obtener componentes UI que NO están ya asignados al perfil
    INSERT INTO @ComponentesNuevos (IdComponenteUI, CodigoComponente, NombreComponente)
    SELECT 
        c.IdComponenteUI,
        c.CodigoComponente,
        c.NombreComponente
    FROM ComponentesUI c
    WHERE NOT EXISTS (
        SELECT 1 
        FROM @ComponentesExistentes e 
        WHERE e.IdComponenteUI = c.IdComponenteUI
    )
    AND c.Activo = 1; -- Solo componentes activos
    
    DECLARE @ComponentesNuevosCount INT = (SELECT COUNT(*) FROM @ComponentesNuevos);
    PRINT 'Componentes nuevos a insertar: ' + CAST(@ComponentesNuevosCount AS NVARCHAR(10));
    
    IF @ComponentesNuevosCount = 0
    BEGIN
        PRINT 'INFO: Todos los componentes UI activos ya están asignados al perfil destino';
        PRINT 'No se realizarán inserciones.';
        COMMIT TRANSACTION;
        
        -- Mostrar resumen
        SELECT 
            p.CodigoPerfil,
            p.NombrePerfil,
            COUNT(pc.IdPerfilComponente) AS TotalComponentesAsignados
        FROM Perfil p
        LEFT JOIN PerfilComponentesUI pc ON p.IdPerfil = pc.IdPerfil AND pc.Activo = 1
        WHERE p.IdPerfil = @IdPerfilDestino
        GROUP BY p.CodigoPerfil, p.NombrePerfil;
        
        RETURN;
    END
    
    -- Mostrar los componentes que se van a insertar
    PRINT '';
    PRINT 'Componentes que se insertarán:';
    SELECT IdComponenteUI, CodigoComponente, NombreComponente 
    FROM @ComponentesNuevos 
    ORDER BY CodigoComponente;
    
    -- ========================================================================
    -- INSERTAR LOS COMPONENTES NUEVOS EN EL PERFIL DESTINO
    -- ========================================================================
    PRINT '';
    PRINT '========================================';
    PRINT 'INSERTANDO COMPONENTES UI';
    PRINT '========================================';
    
    INSERT INTO PerfilComponentesUI (
        IdPerfilComponente,
        IdPerfil,
        IdComponenteUI,
        AccionesPermitidas,
        Activo,
        FechaCreacion,
        FechaModificacion,
        FechaEliminacion,
        UsuarioCreacion,
        UsuarioModificacion,
        UsuarioEliminacion
    )
    SELECT 
        NEWID() AS IdPerfilComponente,
        @IdPerfilDestino AS IdPerfil,
        cn.IdComponenteUI,
        NULL AS AccionesPermitidas, -- Sin acciones permitidas por defecto
        1 AS Activo,
        @FechaActual AS FechaCreacion,
        @FechaActual AS FechaModificacion,
        NULL AS FechaEliminacion,
        @UsuarioAuditoria AS UsuarioCreacion,
        @UsuarioAuditoria AS UsuarioModificacion,
        NULL AS UsuarioEliminacion
    FROM @ComponentesNuevos cn;
    
    DECLARE @FilasInsertadas INT = @@ROWCOUNT;
    PRINT 'Filas insertadas: ' + CAST(@FilasInsertadas AS NVARCHAR(10));
    
    -- ========================================================================
    -- ACTUALIZAR FECHA DE MODIFICACIÓN DEL PERFIL
    -- ========================================================================
    UPDATE Perfil
    SET FechaModificacion = @FechaActual,
        UsuarioModificacion = @UsuarioAuditoria
    WHERE IdPerfil = @IdPerfilDestino;
    
    -- ========================================================================
    -- CONFIRMAR TRANSACCIÓN
    -- ========================================================================
    COMMIT TRANSACTION;
    
    PRINT '';
    PRINT '========================================';
    PRINT 'INSERCIÓN COMPLETADA EXITOSAMENTE';
    PRINT '========================================';
    PRINT 'Perfil destino IdPerfil: ' + CAST(@IdPerfilDestino AS NVARCHAR(50));
    PRINT 'Total componentes UI activos en ComponentesUI: ' + CAST(@TotalComponentesUI AS NVARCHAR(10));
    PRINT 'Componentes ya existentes en el perfil: ' + CAST(@ComponentesExistentesCount AS NVARCHAR(10));
    PRINT 'Componentes nuevos insertados: ' + CAST(@FilasInsertadas AS NVARCHAR(10));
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
-- VERIFICACIÓN FINAL DE DATOS INSERTADOS
-- ============================================================================
PRINT '';
PRINT '========================================';
PRINT 'VERIFICACIÓN FINAL';
PRINT '========================================';

SELECT 
    p.CodigoPerfil,
    p.NombrePerfil,
    COUNT(pc.IdPerfilComponente) AS TotalComponentesUI,
    SUM(CASE WHEN pc.Activo = 1 THEN 1 ELSE 0 END) AS ComponentesActivos
FROM Perfil p
LEFT JOIN PerfilComponentesUI pc ON p.IdPerfil = pc.IdPerfil
WHERE p.IdPerfil = @IdPerfilDestino
GROUP BY p.CodigoPerfil, p.NombrePerfil;

PRINT '';
PRINT 'Últimos 20 componentes UI asignados al perfil:';
SELECT TOP 20
    pc.IdPerfilComponente,
    pc.IdComponenteUI,
    c.CodigoComponente,
    c.NombreComponente,
    pc.AccionesPermitidas,
    pc.Activo,
    pc.FechaCreacion
FROM PerfilComponentesUI pc
LEFT JOIN ComponentesUI c ON pc.IdComponenteUI = c.IdComponenteUI
WHERE pc.IdPerfil = @IdPerfilDestino
  AND pc.Activo = 1
ORDER BY pc.FechaCreacion DESC;
