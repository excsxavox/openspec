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
-- Referencia: CATALOGO_CERTIFICADOS_VARIABLES.md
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
-- Datos del Cliente (1-7)
(NEWID(), @IdCatalogos, 'BD: Tabla CLIENTES - Concatenar nombres + apellidos', 1, 1, GETDATE(), GETDATE(), NULL, '@prmNombres', NULL, @UsuarioSistema, NULL, @UsuarioSistema),
(NEWID(), @IdCatalogos, 'BD: Tabla CLIENTES - Campo nombres', 2, 1, GETDATE(), GETDATE(), NULL, '@prmSoloNombres', NULL, @UsuarioSistema, NULL, @UsuarioSistema),
(NEWID(), @IdCatalogos, 'BD: Tabla CLIENTES - Campo apellidos', 3, 1, GETDATE(), GETDATE(), NULL, '@prmSoloApellidos', NULL, @UsuarioSistema, NULL, @UsuarioSistema),
(NEWID(), @IdCatalogos, 'BD: Tabla CLIENTES - Campo identificacion', 4, 1, GETDATE(), GETDATE(), NULL, '@prmIdentificacion', NULL, @UsuarioSistema, NULL, @UsuarioSistema),
(NEWID(), @IdCatalogos, 'Catálogo Affinity: tiposIdentificacion - Campo description', 5, 1, GETDATE(), GETDATE(), NULL, '@prmTipoIdentificacion', NULL, @UsuarioSistema, NULL, @UsuarioSistema),
(NEWID(), @IdCatalogos, 'Catálogo Affinity: tiposIdentificacion - Campo description (duplicado)', 6, 1, GETDATE(), GETDATE(), NULL, '@prmTipoIdentificacion2', NULL, @UsuarioSistema, NULL, @UsuarioSistema),
(NEWID(), @IdCatalogos, 'BD: Tabla CLIENTES - Campo fecha_nacimiento (Formato: DD/MM/YYYY)', 7, 1, GETDATE(), GETDATE(), NULL, '@prmFechaNacimiento', NULL, @UsuarioSistema, NULL, @UsuarioSistema),

-- Plan y Póliza (8-12)
(NEWID(), @IdCatalogos, 'Catálogo Affinity: planes - Campo name', 8, 1, GETDATE(), GETDATE(), NULL, '@prmPlan', NULL, @UsuarioSistema, NULL, @UsuarioSistema),
(NEWID(), @IdCatalogos, 'BD: Tabla POLIZAS - Campo numero_poliza', 9, 1, GETDATE(), GETDATE(), NULL, '@prmNPoliza', NULL, @UsuarioSistema, NULL, @UsuarioSistema),
(NEWID(), @IdCatalogos, 'Catálogo Affinity: planes - Campo price (Formato: XX.XX)', 10, 1, GETDATE(), GETDATE(), NULL, '@prmPrecio', NULL, @UsuarioSistema, NULL, @UsuarioSistema),
(NEWID(), @IdCatalogos, 'Catálogo Affinity: planes - Campo coverages (Convertir JSON a HTML)', 11, 1, GETDATE(), GETDATE(), NULL, '@prmCoberturas', NULL, @UsuarioSistema, NULL, @UsuarioSistema),
(NEWID(), @IdCatalogos, 'Catálogo Affinity: planes - Campo image_code o code', 12, 1, GETDATE(), GETDATE(), NULL, '@imgxplan', NULL, @UsuarioSistema, NULL, @UsuarioSistema),

-- Cuenta Bancaria (13-14)
(NEWID(), @IdCatalogos, 'Catálogo Affinity: tiposCuenta - Campo name (AHORROS, CORRIENTE)', 13, 1, GETDATE(), GETDATE(), NULL, '@prmTipoCuenta', NULL, @UsuarioSistema, NULL, @UsuarioSistema),
(NEWID(), @IdCatalogos, 'BD: Tabla CLIENTES o CUENTAS_BANCARIAS - Campo numero_cuenta', 14, 1, GETDATE(), GETDATE(), NULL, '@prmNCuenta', NULL, @UsuarioSistema, NULL, @UsuarioSistema),

-- Recursos (15)
(NEWID(), @IdCatalogos, 'Configuración: appsettings.json - CDN.BaseUrl', 15, 1, GETDATE(), GETDATE(), NULL, '@directorio', NULL, @UsuarioSistema, NULL, @UsuarioSistema),

-- Opcionales (16)
(NEWID(), @IdCatalogos, 'BD: Tabla CLIENTES - Campo url_firma (OPCIONAL - puede ser NULL)', 16, 1, GETDATE(), GETDATE(), NULL, '@prmFirma', NULL, @UsuarioSistema, NULL, @UsuarioSistema);

PRINT '16 variables insertadas correctamente';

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

PRINT '===========================================';
PRINT 'Variables del catálogo (16 variables):';
PRINT '===========================================';
SELECT Orden, Codigo, Valor FROM [Sistema].[CatalogoDetalles] WHERE IdCatalogos = @IdCatalogos ORDER BY Orden;
PRINT '';
PRINT 'Nota: Las variables usan formato @prmVariable (sin corchetes) según estándar de Affinity.';
PRINT 'Referencia completa en: scripts/CATALOGO_CERTIFICADOS_VARIABLES.md';

