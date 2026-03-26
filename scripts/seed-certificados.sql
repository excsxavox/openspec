-- ========================================
-- Script para crear/actualizar el catálogo CERTIFICADOS
-- Variables que coinciden con el HTML de Affinity
-- SOLO INSERTA SI NO EXISTE (no duplica)
-- ========================================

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
        NULL,
        'CERTIFICADOS',
        'Variables para generación de certificados PDF/HTML',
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
END

-- ========================================
-- VARIABLES DEL CERTIFICADO (MERGE - solo inserta si no existe)
-- ========================================

PRINT 'Verificando e insertando variables del catálogo...';

-- Tabla temporal con las variables a insertar
DECLARE @Variables TABLE (
    Codigo VARCHAR(100),
    Valor VARCHAR(500),
    Orden INT
);

INSERT INTO @Variables (Codigo, Valor, Orden) VALUES
-- DATOS DEL CLIENTE/ASEGURADO
('[@prmNombres]', 'Nombres completos del titular', 1),
('[@prmSoloNombres]', 'Solo nombres (sin apellidos)', 2),
('[@prmSoloApellidos]', 'Solo apellidos (sin nombres)', 3),
('[@prmApellidos]', 'Apellidos del titular', 4),
('[@prmIdentificacion]', 'Número de identificación (cédula/RUC/pasaporte)', 5),
('[@prmNumeroIdentificacion]', 'Número de identificación (alternativo)', 6),
('[@prmTipoIdentificacion]', 'Tipo de identificación (CEDULA, RUC, PASAPORTE)', 7),
('[@prmTipoIdentificacion2]', 'Tipo de identificación (segunda instancia)', 8),
('[@prmNumeroIdentificacion2]', 'Número de identificación (segunda instancia)', 9),
('[@prmIdentificacion2]', 'Identificación 2 (alias)', 10),
('[@prmTipoidentificacion]', 'Tipo de identificación (minúscula)', 11),
('[@prmFechaNacimiento]', 'Fecha de nacimiento (DD/MM/YYYY)', 12),
('[@prmGenero]', 'Género del asegurado', 13),
('[@prmEmail]', 'Correo electrónico', 14),
('[@prmTelefono]', 'Teléfono de contacto', 15),
('[@prmDireccion]', 'Dirección completa', 16),
('[@prmDireccionAsegurada]', 'Dirección asegurada del inmueble (CallePrincipal, CalleSecundaria, Sector) - planes bienes', 17),
('[@prmCiudad]', 'Ciudad', 18),
('[@prmProvincia]', 'Provincia', 19),
-- PLAN Y PÓLIZA
('[@prmPlan]', 'Nombre del plan', 20),
('[@prmNombreEmpresa]', 'Nombre de la empresa/sponsor', 21),
('[@prmCoberturas]', 'HTML de tabla de coberturas', 22),
('[@prmNPoliza]', 'Número de póliza (formato corto)', 23),
('[@prmNumeroPoliza]', 'Número de póliza (formato largo)', 24),
('[@prmNumeroCertificado]', 'Número del certificado', 25),
('[@imgxplan]', 'Código/imagen del plan', 26),
-- CUENTA BANCARIA Y PAGO
('[@prmTipoCuenta]', 'Tipo de cuenta bancaria (AHORROS, CORRIENTE)', 30),
('[@prmNCuenta]', 'Número de cuenta bancaria', 31),
('[@prmFormaPago]', 'Forma de pago', 32),
('[@prmPrecio]', 'Precio/prima mensual (formato corto)', 33),
('[@prmValorPrima]', 'Valor de la prima (formato largo)', 34),
-- FECHAS
('[@prmFechaEmision]', 'Fecha de emisión del certificado', 40),
('[@prmFechaInicioVigencia]', 'Fecha de inicio de vigencia', 41),
('[@prmFechaFinVigencia]', 'Fecha de fin de vigencia', 42),
('[@prmFecha]', 'Fecha actual (automática)', 43),
-- RECURSOS Y OTROS
('[@directorio]', 'URL base del CDN para imágenes', 50),
('[@prmFirma]', 'URL de firma digital del asegurado', 51),
('[@prmAsesor]', 'Nombre del asesor', 52);

-- Insertar solo las que NO existen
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
SELECT 
    NEWID(),
    @IdCatalogos,
    v.Valor,
    v.Orden,
    1,
    GETDATE(),
    GETDATE(),
    NULL,
    v.Codigo,
    NULL,
    @UsuarioSistema,
    NULL,
    @UsuarioSistema
FROM @Variables v
WHERE NOT EXISTS (
    SELECT 1 
    FROM [Sistema].[CatalogoDetalles] cd 
    WHERE cd.IdCatalogos = @IdCatalogos 
    AND cd.Codigo = v.Codigo
);

DECLARE @Insertadas INT = @@ROWCOUNT;
PRINT 'Variables nuevas insertadas: ' + CAST(@Insertadas AS VARCHAR(10));

-- ========================================
-- RESUMEN
-- ========================================

PRINT '';
PRINT '===========================================';
PRINT 'Resumen:';
PRINT '===========================================';

SELECT 
    COUNT(*) as TotalVariables
FROM [Sistema].[CatalogoDetalles] 
WHERE IdCatalogos = @IdCatalogos;

PRINT '';
PRINT 'Variables del catálogo CERTIFICADOS:';
PRINT '===========================================';

SELECT Orden, Codigo, Valor 
FROM [Sistema].[CatalogoDetalles] 
WHERE IdCatalogos = @IdCatalogos 
ORDER BY Orden;

PRINT '';
PRINT 'Script completado exitosamente.';
