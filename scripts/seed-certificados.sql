-- ========================================
-- Script para crear el catálogo CERTIFICADOS
-- con las variables para generación de certificados
-- ========================================

-- Variables
DECLARE @IdCatalogos UNIQUEIDENTIFIER;
DECLARE @UsuarioSistema VARCHAR(100) = 'SYSTEM';

-- Verificar si ya existe el catálogo
SELECT @IdCatalogos = IdCatalogos FROM [Sistema].[Catalogo] WHERE Codigo = 'CERTIFICADOS';

-- Si no existe, crearlo
IF @IdCatalogos IS NULL
BEGIN
    SET @IdCatalogos = NEWID();
    
    INSERT INTO [Sistema].[Catalogo] (
        IdCatalogos,
        IdCompanias,
        Codigo,
        Valor,
        Activo,
        FechaCreacion,
        FechaModificacion,
        FechaEliminacion,
        UsuarioCreacion,
        UsuarioModificacion,
        UsuarioEliminacion
    )
    VALUES (
        @IdCatalogos,
        NULL,  -- NULL = catálogo global para todas las compañías
        'CERTIFICADOS',
        'Variables para generación de certificados',
        1,
        GETDATE(),
        GETDATE(),
        NULL,
        @UsuarioSistema,
        @UsuarioSistema,
        NULL
    );
    
    PRINT 'Catálogo CERTIFICADOS creado con ID: ' + CAST(@IdCatalogos AS VARCHAR(50));
END
ELSE
BEGIN
    PRINT 'El catálogo CERTIFICADOS ya existe con ID: ' + CAST(@IdCatalogos AS VARCHAR(50));
    -- Eliminar detalles existentes para reinsertarlos
    DELETE FROM [Sistema].[CatalogoDetalles] WHERE IdCatalogos = @IdCatalogos;
    PRINT 'Detalles existentes eliminados';
END

-- 2. Insertar las variables del certificado (detalles)
-- Cada variable corresponde a un campo reemplazable en las plantillas HTML
PRINT 'Insertando variables del catálogo...';

INSERT INTO [Sistema].[CatalogoDetalles] (
    IdCatalogoDetalles,
    IdCatalogos,
    Valor,
    Orden,
    Activo,
    FechaCreacion,
    FechaModificacion,
    FechaEliminacion,
    Codigo,
    IdCatalogoDetallePadre,
    UsuarioCreacion,
    UsuarioEliminacion,
    UsuarioModificacion
)
VALUES 
-- Datos personales
(NEWID(), @IdCatalogos, 'Nombres del titular', 1, 1, GETDATE(), GETDATE(), NULL, '[@prmNombres]', NULL, @UsuarioSistema, NULL, @UsuarioSistema),
(NEWID(), @IdCatalogos, 'Apellidos del titular', 2, 1, GETDATE(), GETDATE(), NULL, '[@prmApellidos]', NULL, @UsuarioSistema, NULL, @UsuarioSistema),
(NEWID(), @IdCatalogos, 'Tipo de identificación', 3, 1, GETDATE(), GETDATE(), NULL, '[@prmTipoIdentificacion]', NULL, @UsuarioSistema, NULL, @UsuarioSistema),
(NEWID(), @IdCatalogos, 'Número de identificación', 4, 1, GETDATE(), GETDATE(), NULL, '[@prmNumeroIdentificacion]', NULL, @UsuarioSistema, NULL, @UsuarioSistema),
(NEWID(), @IdCatalogos, 'Fecha de nacimiento', 5, 1, GETDATE(), GETDATE(), NULL, '[@prmFechaNacimiento]', NULL, @UsuarioSistema, NULL, @UsuarioSistema),
(NEWID(), @IdCatalogos, 'Género', 6, 1, GETDATE(), GETDATE(), NULL, '[@prmGenero]', NULL, @UsuarioSistema, NULL, @UsuarioSistema),
(NEWID(), @IdCatalogos, 'Correo electrónico', 7, 1, GETDATE(), GETDATE(), NULL, '[@prmEmail]', NULL, @UsuarioSistema, NULL, @UsuarioSistema),
(NEWID(), @IdCatalogos, 'Teléfono', 8, 1, GETDATE(), GETDATE(), NULL, '[@prmTelefono]', NULL, @UsuarioSistema, NULL, @UsuarioSistema),

-- Variables de dirección
(NEWID(), @IdCatalogos, 'Dirección completa', 10, 1, GETDATE(), GETDATE(), NULL, '[@prmDireccion]', NULL, @UsuarioSistema, NULL, @UsuarioSistema),
(NEWID(), @IdCatalogos, 'Ciudad', 11, 1, GETDATE(), GETDATE(), NULL, '[@prmCiudad]', NULL, @UsuarioSistema, NULL, @UsuarioSistema),
(NEWID(), @IdCatalogos, 'Provincia', 12, 1, GETDATE(), GETDATE(), NULL, '[@prmProvincia]', NULL, @UsuarioSistema, NULL, @UsuarioSistema),

-- Variables del plan/producto
(NEWID(), @IdCatalogos, 'Nombre del plan', 20, 1, GETDATE(), GETDATE(), NULL, '[@prmPlan]', NULL, @UsuarioSistema, NULL, @UsuarioSistema),
(NEWID(), @IdCatalogos, 'Nombre de la empresa/sponsor', 21, 1, GETDATE(), GETDATE(), NULL, '[@prmNombreEmpresa]', NULL, @UsuarioSistema, NULL, @UsuarioSistema),
(NEWID(), @IdCatalogos, 'HTML de tabla de coberturas', 22, 1, GETDATE(), GETDATE(), NULL, '[@prmCoberturas]', NULL, @UsuarioSistema, NULL, @UsuarioSistema),

-- Variables de facturación
(NEWID(), @IdCatalogos, 'Tipo de cuenta bancaria', 30, 1, GETDATE(), GETDATE(), NULL, '[@prmTipoCuenta]', NULL, @UsuarioSistema, NULL, @UsuarioSistema),
(NEWID(), @IdCatalogos, 'Número de cuenta bancaria', 31, 1, GETDATE(), GETDATE(), NULL, '[@prmNCuenta]', NULL, @UsuarioSistema, NULL, @UsuarioSistema),
(NEWID(), @IdCatalogos, 'Forma de pago', 32, 1, GETDATE(), GETDATE(), NULL, '[@prmFormaPago]', NULL, @UsuarioSistema, NULL, @UsuarioSistema),
(NEWID(), @IdCatalogos, 'Valor de la prima', 33, 1, GETDATE(), GETDATE(), NULL, '[@prmValorPrima]', NULL, @UsuarioSistema, NULL, @UsuarioSistema),

-- Variables de fechas
(NEWID(), @IdCatalogos, 'Fecha de emisión del certificado', 40, 1, GETDATE(), GETDATE(), NULL, '[@prmFechaEmision]', NULL, @UsuarioSistema, NULL, @UsuarioSistema),
(NEWID(), @IdCatalogos, 'Fecha de inicio de vigencia', 41, 1, GETDATE(), GETDATE(), NULL, '[@prmFechaInicioVigencia]', NULL, @UsuarioSistema, NULL, @UsuarioSistema),
(NEWID(), @IdCatalogos, 'Fecha de fin de vigencia', 42, 1, GETDATE(), GETDATE(), NULL, '[@prmFechaFinVigencia]', NULL, @UsuarioSistema, NULL, @UsuarioSistema),

-- Variables de imágenes y recursos
(NEWID(), @IdCatalogos, 'URL base del CDN para imágenes', 50, 1, GETDATE(), GETDATE(), NULL, '[@directorio]', NULL, @UsuarioSistema, NULL, @UsuarioSistema),

-- Variables adicionales
(NEWID(), @IdCatalogos, 'Número del certificado', 60, 1, GETDATE(), GETDATE(), NULL, '[@prmNumeroCertificado]', NULL, @UsuarioSistema, NULL, @UsuarioSistema),
(NEWID(), @IdCatalogos, 'Número de póliza', 61, 1, GETDATE(), GETDATE(), NULL, '[@prmNumeroPoliza]', NULL, @UsuarioSistema, NULL, @UsuarioSistema),
(NEWID(), @IdCatalogos, 'Nombre del asesor', 62, 1, GETDATE(), GETDATE(), NULL, '[@prmAsesor]', NULL, @UsuarioSistema, NULL, @UsuarioSistema);

PRINT '25 variables insertadas correctamente';

-- Verificar inserción
PRINT '===========================================';
PRINT 'Resumen de inserción:';
PRINT '===========================================';

SELECT 
    'Catálogo CERTIFICADOS' AS Tipo,
    COUNT(*) AS Registros
FROM [Sistema].[Catalogo] 
WHERE Codigo = 'CERTIFICADOS'

UNION ALL

SELECT 
    'Variables (Detalles)' AS Tipo,
    COUNT(*) AS Registros
FROM [Sistema].[CatalogoDetalles] 
WHERE IdCatalogos = @IdCatalogos;

PRINT '===========================================';
PRINT 'Catálogo maestro:';
SELECT * FROM [Sistema].[Catalogo] WHERE Codigo = 'CERTIFICADOS';

PRINT 'Variables del catálogo:';
SELECT Orden, Codigo, Valor FROM [Sistema].[CatalogoDetalles] WHERE IdCatalogos = @IdCatalogos ORDER BY Orden;

