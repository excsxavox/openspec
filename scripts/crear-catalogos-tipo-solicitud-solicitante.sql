-- ============================================
-- Script para crear catálogos de Requerimientos (Atención al Cliente)
-- Fecha: 2025-01-XX
-- Usuario: migración
-- ============================================
-- Este script crea:
-- 1. Catálogo TIPO_SOLICITUD con sus detalles (Notificación, Queja)
-- 2. Catálogo TIPO_SOLICITANTE con sus detalles (Titular, Otro)
-- 3. Catálogo TIPO_TELEFONO con sus detalles (Fijo, Celular)
-- 4. Catálogo RELACION_TITULAR con sus detalles (Esposo/a, Hijo/a, Abuelo/a, Tio/a)
-- ============================================

-- Verificar acceso a la base de datos antes de comenzar
BEGIN TRY
    -- Intentar acceder a las tablas para verificar permisos
    DECLARE @TestAccess INT;
    SELECT @TestAccess = COUNT(*) FROM [DB-catalogos-nexsa].[Sistema].[Catalogo] WHERE 1=0;
END TRY
BEGIN CATCH
    DECLARE @ErrMsg NVARCHAR(4000) = ERROR_MESSAGE();
    RAISERROR('Error al acceder a la base de datos: %s', 16, 1, @ErrMsg);
    RETURN;
END CATCH

BEGIN TRANSACTION;

DECLARE @FechaActual DATETIME = GETUTCDATE();
DECLARE @UsuarioMigracion NVARCHAR(100) = 'migración';
DECLARE @IdTipoSolicitud UNIQUEIDENTIFIER;
DECLARE @IdTipoSolicitante UNIQUEIDENTIFIER;
DECLARE @IdTipoTelefono UNIQUEIDENTIFIER;
DECLARE @IdRelacionTitular UNIQUEIDENTIFIER;

-- ============================================
-- 1. CATÁLOGO: TIPO_SOLICITUD
-- ============================================
BEGIN TRY
    IF NOT EXISTS (SELECT 1 FROM [DB-catalogos-nexsa].[Sistema].[Catalogo] WHERE [Codigo] = 'TIPO_SOLICITUD')
    BEGIN
        SET @IdTipoSolicitud = NEWID();
        
        INSERT INTO [DB-catalogos-nexsa].[Sistema].[Catalogo] (
            [IdCatalogos], [IdCompanias], [Codigo], [Valor], [Activo], 
            [FechaCreacion], [FechaModificacion], [UsuarioCreacion], [UsuarioModificacion]
        )
        VALUES (
            @IdTipoSolicitud, NULL, 'TIPO_SOLICITUD', 'Tipo de solicitud', 1,
            @FechaActual, @FechaActual, @UsuarioMigracion, @UsuarioMigracion
        );
        
        INSERT INTO [DB-catalogos-nexsa].[Sistema].[CatalogoDetalles] (
            [IdCatalogoDetalles], [IdCatalogos], [Codigo], [Valor], [Orden], 
            [Activo], [FechaCreacion], [FechaModificacion], [UsuarioCreacion], [UsuarioModificacion]
        )
        VALUES
            (NEWID(), @IdTipoSolicitud, 'T_STUD_NOTIFICACION', 'Notificación', 1, 1, @FechaActual, @FechaActual, @UsuarioMigracion, @UsuarioMigracion),
            (NEWID(), @IdTipoSolicitud, 'T_STUD_QUEJA', 'Queja', 2, 1, @FechaActual, @FechaActual, @UsuarioMigracion, @UsuarioMigracion);
    END
    ELSE
    BEGIN
        SELECT @IdTipoSolicitud = [IdCatalogos] 
        FROM [DB-catalogos-nexsa].[Sistema].[Catalogo] 
        WHERE [Codigo] = 'TIPO_SOLICITUD';
        
        IF NOT EXISTS (SELECT 1 FROM [DB-catalogos-nexsa].[Sistema].[CatalogoDetalles] WHERE [IdCatalogos] = @IdTipoSolicitud AND [Codigo] = 'T_STUD_NOTIFICACION')
        BEGIN
            INSERT INTO [DB-catalogos-nexsa].[Sistema].[CatalogoDetalles] (
                [IdCatalogoDetalles], [IdCatalogos], [Codigo], [Valor], [Orden], 
                [Activo], [FechaCreacion], [FechaModificacion], [UsuarioCreacion], [UsuarioModificacion]
            )
            VALUES (NEWID(), @IdTipoSolicitud, 'T_STUD_NOTIFICACION', 'Notificación', 1, 1, @FechaActual, @FechaActual, @UsuarioMigracion, @UsuarioMigracion);
        END
        
        IF NOT EXISTS (SELECT 1 FROM [DB-catalogos-nexsa].[Sistema].[CatalogoDetalles] WHERE [IdCatalogos] = @IdTipoSolicitud AND [Codigo] = 'T_STUD_QUEJA')
        BEGIN
            INSERT INTO [DB-catalogos-nexsa].[Sistema].[CatalogoDetalles] (
                [IdCatalogoDetalles], [IdCatalogos], [Codigo], [Valor], [Orden], 
                [Activo], [FechaCreacion], [FechaModificacion], [UsuarioCreacion], [UsuarioModificacion]
            )
            VALUES (NEWID(), @IdTipoSolicitud, 'T_STUD_QUEJA', 'Queja', 2, 1, @FechaActual, @FechaActual, @UsuarioMigracion, @UsuarioMigracion);
        END
    END
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0
        ROLLBACK TRANSACTION;
    DECLARE @ErrMsg1 NVARCHAR(4000) = ERROR_MESSAGE();
    RAISERROR('Error al procesar TIPO_SOLICITUD: %s', 16, 1, @ErrMsg1);
    RETURN;
END CATCH

-- ============================================
-- 2. CATÁLOGO: TIPO_SOLICITANTE
-- ============================================
BEGIN TRY
    IF NOT EXISTS (SELECT 1 FROM [DB-catalogos-nexsa].[Sistema].[Catalogo] WHERE [Codigo] = 'TIPO_SOLICITANTE')
    BEGIN
        SET @IdTipoSolicitante = NEWID();
        
        INSERT INTO [DB-catalogos-nexsa].[Sistema].[Catalogo] (
            [IdCatalogos], [IdCompanias], [Codigo], [Valor], [Activo], 
            [FechaCreacion], [FechaModificacion], [UsuarioCreacion], [UsuarioModificacion]
        )
        VALUES (
            @IdTipoSolicitante, NULL, 'TIPO_SOLICITANTE', 'Tipo de solicitante', 1,
            @FechaActual, @FechaActual, @UsuarioMigracion, @UsuarioMigracion
        );
        
        INSERT INTO [DB-catalogos-nexsa].[Sistema].[CatalogoDetalles] (
            [IdCatalogoDetalles], [IdCatalogos], [Codigo], [Valor], [Orden], 
            [Activo], [FechaCreacion], [FechaModificacion], [UsuarioCreacion], [UsuarioModificacion]
        )
        VALUES
            (NEWID(), @IdTipoSolicitante, 'T_STNTE_TITULAR', 'Titular', 1, 1, @FechaActual, @FechaActual, @UsuarioMigracion, @UsuarioMigracion),
            (NEWID(), @IdTipoSolicitante, 'T_STNTE_OTRO', 'Otro', 2, 1, @FechaActual, @FechaActual, @UsuarioMigracion, @UsuarioMigracion);
    END
    ELSE
    BEGIN
        SELECT @IdTipoSolicitante = [IdCatalogos] 
        FROM [DB-catalogos-nexsa].[Sistema].[Catalogo] 
        WHERE [Codigo] = 'TIPO_SOLICITANTE';
        
        IF NOT EXISTS (SELECT 1 FROM [DB-catalogos-nexsa].[Sistema].[CatalogoDetalles] WHERE [IdCatalogos] = @IdTipoSolicitante AND [Codigo] = 'T_STNTE_TITULAR')
        BEGIN
            INSERT INTO [DB-catalogos-nexsa].[Sistema].[CatalogoDetalles] (
                [IdCatalogoDetalles], [IdCatalogos], [Codigo], [Valor], [Orden], 
                [Activo], [FechaCreacion], [FechaModificacion], [UsuarioCreacion], [UsuarioModificacion]
            )
            VALUES (NEWID(), @IdTipoSolicitante, 'T_STNTE_TITULAR', 'Titular', 1, 1, @FechaActual, @FechaActual, @UsuarioMigracion, @UsuarioMigracion);
        END
        
        IF NOT EXISTS (SELECT 1 FROM [DB-catalogos-nexsa].[Sistema].[CatalogoDetalles] WHERE [IdCatalogos] = @IdTipoSolicitante AND [Codigo] = 'T_STNTE_OTRO')
        BEGIN
            INSERT INTO [DB-catalogos-nexsa].[Sistema].[CatalogoDetalles] (
                [IdCatalogoDetalles], [IdCatalogos], [Codigo], [Valor], [Orden], 
                [Activo], [FechaCreacion], [FechaModificacion], [UsuarioCreacion], [UsuarioModificacion]
            )
            VALUES (NEWID(), @IdTipoSolicitante, 'T_STNTE_OTRO', 'Otro', 2, 1, @FechaActual, @FechaActual, @UsuarioMigracion, @UsuarioMigracion);
        END
    END
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0
        ROLLBACK TRANSACTION;
    DECLARE @ErrMsg2 NVARCHAR(4000) = ERROR_MESSAGE();
    RAISERROR('Error al procesar TIPO_SOLICITANTE: %s', 16, 1, @ErrMsg2);
    RETURN;
END CATCH

-- ============================================
-- 3. CATÁLOGO: TIPO_TELEFONO
-- ============================================
BEGIN TRY
    IF NOT EXISTS (SELECT 1 FROM [DB-catalogos-nexsa].[Sistema].[Catalogo] WHERE [Codigo] = 'TIPO_TELEFONO')
    BEGIN
        SET @IdTipoTelefono = NEWID();
        
        INSERT INTO [DB-catalogos-nexsa].[Sistema].[Catalogo] (
            [IdCatalogos], [IdCompanias], [Codigo], [Valor], [Activo], 
            [FechaCreacion], [FechaModificacion], [UsuarioCreacion], [UsuarioModificacion]
        )
        VALUES (
            @IdTipoTelefono, NULL, 'TIPO_TELEFONO', 'Tipo de teléfono', 1,
            @FechaActual, @FechaActual, @UsuarioMigracion, @UsuarioMigracion
        );
        
        INSERT INTO [DB-catalogos-nexsa].[Sistema].[CatalogoDetalles] (
            [IdCatalogoDetalles], [IdCatalogos], [Codigo], [Valor], [Orden], 
            [Activo], [FechaCreacion], [FechaModificacion], [UsuarioCreacion], [UsuarioModificacion]
        )
        VALUES
            (NEWID(), @IdTipoTelefono, 'T_TFONO_FIJO', 'Fijo', 1, 1, @FechaActual, @FechaActual, @UsuarioMigracion, @UsuarioMigracion),
            (NEWID(), @IdTipoTelefono, 'T_TFONO_CELULAR', 'Celular', 2, 1, @FechaActual, @FechaActual, @UsuarioMigracion, @UsuarioMigracion);
    END
    ELSE
    BEGIN
        SELECT @IdTipoTelefono = [IdCatalogos] 
        FROM [DB-catalogos-nexsa].[Sistema].[Catalogo] 
        WHERE [Codigo] = 'TIPO_TELEFONO';
        
        IF NOT EXISTS (SELECT 1 FROM [DB-catalogos-nexsa].[Sistema].[CatalogoDetalles] WHERE [IdCatalogos] = @IdTipoTelefono AND [Codigo] = 'T_TFONO_FIJO')
        BEGIN
            INSERT INTO [DB-catalogos-nexsa].[Sistema].[CatalogoDetalles] (
                [IdCatalogoDetalles], [IdCatalogos], [Codigo], [Valor], [Orden], 
                [Activo], [FechaCreacion], [FechaModificacion], [UsuarioCreacion], [UsuarioModificacion]
            )
            VALUES (NEWID(), @IdTipoTelefono, 'T_TFONO_FIJO', 'Fijo', 1, 1, @FechaActual, @FechaActual, @UsuarioMigracion, @UsuarioMigracion);
        END
        
        IF NOT EXISTS (SELECT 1 FROM [DB-catalogos-nexsa].[Sistema].[CatalogoDetalles] WHERE [IdCatalogos] = @IdTipoTelefono AND [Codigo] = 'T_TFONO_CELULAR')
        BEGIN
            INSERT INTO [DB-catalogos-nexsa].[Sistema].[CatalogoDetalles] (
                [IdCatalogoDetalles], [IdCatalogos], [Codigo], [Valor], [Orden], 
                [Activo], [FechaCreacion], [FechaModificacion], [UsuarioCreacion], [UsuarioModificacion]
            )
            VALUES (NEWID(), @IdTipoTelefono, 'T_TFONO_CELULAR', 'Celular', 2, 1, @FechaActual, @FechaActual, @UsuarioMigracion, @UsuarioMigracion);
        END
    END
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0
        ROLLBACK TRANSACTION;
    DECLARE @ErrMsg3 NVARCHAR(4000) = ERROR_MESSAGE();
    RAISERROR('Error al procesar TIPO_TELEFONO: %s', 16, 1, @ErrMsg3);
    RETURN;
END CATCH

-- ============================================
-- 4. CATÁLOGO: RELACION_TITULAR
-- ============================================
BEGIN TRY
    IF NOT EXISTS (SELECT 1 FROM [DB-catalogos-nexsa].[Sistema].[Catalogo] WHERE [Codigo] = 'RELACION_TITULAR')
    BEGIN
        SET @IdRelacionTitular = NEWID();
        
        INSERT INTO [DB-catalogos-nexsa].[Sistema].[Catalogo] (
            [IdCatalogos], [IdCompanias], [Codigo], [Valor], [Activo], 
            [FechaCreacion], [FechaModificacion], [UsuarioCreacion], [UsuarioModificacion]
        )
        VALUES (
            @IdRelacionTitular, NULL, 'RELACION_TITULAR', 'Relación con titular', 1,
            @FechaActual, @FechaActual, @UsuarioMigracion, @UsuarioMigracion
        );
        
        INSERT INTO [DB-catalogos-nexsa].[Sistema].[CatalogoDetalles] (
            [IdCatalogoDetalles], [IdCatalogos], [Codigo], [Valor], [Orden], 
            [Activo], [FechaCreacion], [FechaModificacion], [UsuarioCreacion], [UsuarioModificacion]
        )
        VALUES
            (NEWID(), @IdRelacionTitular, 'R_TTLAR_ESPOSOA', 'Esposo/a', 1, 1, @FechaActual, @FechaActual, @UsuarioMigracion, @UsuarioMigracion),
            (NEWID(), @IdRelacionTitular, 'R_TTLAR_HIJOA', 'Hijo/a', 2, 1, @FechaActual, @FechaActual, @UsuarioMigracion, @UsuarioMigracion),
            (NEWID(), @IdRelacionTitular, 'R_TTLAR_ABUELOA', 'Abuelo/a', 3, 1, @FechaActual, @FechaActual, @UsuarioMigracion, @UsuarioMigracion),
            (NEWID(), @IdRelacionTitular, 'R_TTLAR_TIOA', 'Tio/a', 4, 1, @FechaActual, @FechaActual, @UsuarioMigracion, @UsuarioMigracion);
    END
    ELSE
    BEGIN
        SELECT @IdRelacionTitular = [IdCatalogos] 
        FROM [DB-catalogos-nexsa].[Sistema].[Catalogo] 
        WHERE [Codigo] = 'RELACION_TITULAR';
        
        IF NOT EXISTS (SELECT 1 FROM [DB-catalogos-nexsa].[Sistema].[CatalogoDetalles] WHERE [IdCatalogos] = @IdRelacionTitular AND [Codigo] = 'R_TTLAR_ESPOSOA')
        BEGIN
            INSERT INTO [DB-catalogos-nexsa].[Sistema].[CatalogoDetalles] (
                [IdCatalogoDetalles], [IdCatalogos], [Codigo], [Valor], [Orden], 
                [Activo], [FechaCreacion], [FechaModificacion], [UsuarioCreacion], [UsuarioModificacion]
            )
            VALUES (NEWID(), @IdRelacionTitular, 'R_TTLAR_ESPOSOA', 'Esposo/a', 1, 1, @FechaActual, @FechaActual, @UsuarioMigracion, @UsuarioMigracion);
        END
        
        IF NOT EXISTS (SELECT 1 FROM [DB-catalogos-nexsa].[Sistema].[CatalogoDetalles] WHERE [IdCatalogos] = @IdRelacionTitular AND [Codigo] = 'R_TTLAR_HIJOA')
        BEGIN
            INSERT INTO [DB-catalogos-nexsa].[Sistema].[CatalogoDetalles] (
                [IdCatalogoDetalles], [IdCatalogos], [Codigo], [Valor], [Orden], 
                [Activo], [FechaCreacion], [FechaModificacion], [UsuarioCreacion], [UsuarioModificacion]
            )
            VALUES (NEWID(), @IdRelacionTitular, 'R_TTLAR_HIJOA', 'Hijo/a', 2, 1, @FechaActual, @FechaActual, @UsuarioMigracion, @UsuarioMigracion);
        END
        
        IF NOT EXISTS (SELECT 1 FROM [DB-catalogos-nexsa].[Sistema].[CatalogoDetalles] WHERE [IdCatalogos] = @IdRelacionTitular AND [Codigo] = 'R_TTLAR_ABUELOA')
        BEGIN
            INSERT INTO [DB-catalogos-nexsa].[Sistema].[CatalogoDetalles] (
                [IdCatalogoDetalles], [IdCatalogos], [Codigo], [Valor], [Orden], 
                [Activo], [FechaCreacion], [FechaModificacion], [UsuarioCreacion], [UsuarioModificacion]
            )
            VALUES (NEWID(), @IdRelacionTitular, 'R_TTLAR_ABUELOA', 'Abuelo/a', 3, 1, @FechaActual, @FechaActual, @UsuarioMigracion, @UsuarioMigracion);
        END
        
        IF NOT EXISTS (SELECT 1 FROM [DB-catalogos-nexsa].[Sistema].[CatalogoDetalles] WHERE [IdCatalogos] = @IdRelacionTitular AND [Codigo] = 'R_TTLAR_TIOA')
        BEGIN
            INSERT INTO [DB-catalogos-nexsa].[Sistema].[CatalogoDetalles] (
                [IdCatalogoDetalles], [IdCatalogos], [Codigo], [Valor], [Orden], 
                [Activo], [FechaCreacion], [FechaModificacion], [UsuarioCreacion], [UsuarioModificacion]
            )
            VALUES (NEWID(), @IdRelacionTitular, 'R_TTLAR_TIOA', 'Tio/a', 4, 1, @FechaActual, @FechaActual, @UsuarioMigracion, @UsuarioMigracion);
        END
    END
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0
        ROLLBACK TRANSACTION;
    DECLARE @ErrMsg4 NVARCHAR(4000) = ERROR_MESSAGE();
    RAISERROR('Error al procesar RELACION_TITULAR: %s', 16, 1, @ErrMsg4);
    RETURN;
END CATCH

-- Si llegamos aquí, todo fue exitoso
IF @@TRANCOUNT > 0
BEGIN
    COMMIT TRANSACTION;
END
