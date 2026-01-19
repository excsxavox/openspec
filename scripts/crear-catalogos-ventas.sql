-- ============================================
-- Script para crear catálogos necesarios para campos IdCat*
-- Fecha: 2025-01-10
-- Usuario: migración
-- ============================================
-- NOTA: Este script SOLO crea los catálogos nuevos que no existen
-- Los siguientes catálogos YA EXISTEN y se reutilizan:
-- - TIPOS_IDENTIFICACION (CED, PAS, RUC)
-- - PROVINCIAS (PICH, GUAY, AUZ, MANA, TUNG)
-- - CIUDADES (UIO, GYE, CUE, MAN, AMB)
-- - GENEROS (M, F)
-- - ESTADOS_CIVILES (SOL, CAS, DIV, VIU, UL)
-- - NACIONALIDADES (EC, CO, PE, VE, OT)
-- - TIPO_ESTRUCTURAS (MIX_MAD, MIX_LOZ, MIX_EST, GALPON) - se usa para TIPO_BIEN
-- Los códigos de detalle NO incluyen el prefijo del catálogo padre

BEGIN TRANSACTION;

DECLARE @FechaActual DATETIME = GETUTCDATE();
DECLARE @UsuarioMigracion NVARCHAR(100) = 'migración';

-- Variables para almacenar IDs de catálogos creados
DECLARE @IdOcupacion UNIQUEIDENTIFIER;
DECLARE @IdPeriodicidadPago UNIQUEIDENTIFIER;
DECLARE @IdFormaPago UNIQUEIDENTIFIER;
DECLARE @IdEtapa UNIQUEIDENTIFIER;
DECLARE @IdEstado UNIQUEIDENTIFIER;
DECLARE @IdTipoVenta UNIQUEIDENTIFIER;
DECLARE @IdTipoDocumento UNIQUEIDENTIFIER;
DECLARE @IdEstadoDocumento UNIQUEIDENTIFIER;
DECLARE @IdTipoMetodoPago UNIQUEIDENTIFIER;
DECLARE @IdTipoContacto UNIQUEIDENTIFIER;

-- ============================================
-- 1. CATÁLOGO: Ocupacion
-- ============================================
SET @IdOcupacion = NEWID();
INSERT INTO [Sistema].[Catalogo] (
    [IdCatalogos], [IdCompanias], [Codigo], [Valor], [Activo], 
    [FechaCreacion], [FechaModificacion], [UsuarioCreacion], [UsuarioModificacion]
)
VALUES (
    @IdOcupacion, NULL, 'OCUPACION', 'Ocupación', 1,
    @FechaActual, @FechaActual, @UsuarioMigracion, @UsuarioMigracion
);

INSERT INTO [Sistema].[CatalogoDetalles] (
    [IdCatalogoDetalles], [IdCatalogos], [Codigo], [Valor], [Orden], 
    [Activo], [FechaCreacion], [FechaModificacion], [UsuarioCreacion], [UsuarioModificacion]
)
VALUES
    (NEWID(), @IdOcupacion, 'EMPLEADO', 'Empleado', 1, 1, @FechaActual, @FechaActual, @UsuarioMigracion, @UsuarioMigracion),
    (NEWID(), @IdOcupacion, 'INDEPENDIENTE', 'Independiente', 2, 1, @FechaActual, @FechaActual, @UsuarioMigracion, @UsuarioMigracion),
    (NEWID(), @IdOcupacion, 'EMPLEADOR', 'Empleador', 3, 1, @FechaActual, @FechaActual, @UsuarioMigracion, @UsuarioMigracion),
    (NEWID(), @IdOcupacion, 'JUBILADO', 'Jubilado', 4, 1, @FechaActual, @FechaActual, @UsuarioMigracion, @UsuarioMigracion),
    (NEWID(), @IdOcupacion, 'ESTUDIANTE', 'Estudiante', 5, 1, @FechaActual, @FechaActual, @UsuarioMigracion, @UsuarioMigracion),
    (NEWID(), @IdOcupacion, 'AMA_DE_CASA', 'Ama de Casa', 6, 1, @FechaActual, @FechaActual, @UsuarioMigracion, @UsuarioMigracion),
    (NEWID(), @IdOcupacion, 'DESEMPLEADO', 'Desempleado', 7, 1, @FechaActual, @FechaActual, @UsuarioMigracion, @UsuarioMigracion),
    (NEWID(), @IdOcupacion, 'OTRO', 'Otro', 8, 1, @FechaActual, @FechaActual, @UsuarioMigracion, @UsuarioMigracion);

-- ============================================
-- 2. CATÁLOGO: PeriodicidadPago
-- ============================================
SET @IdPeriodicidadPago = NEWID();
INSERT INTO [Sistema].[Catalogo] (
    [IdCatalogos], [IdCompanias], [Codigo], [Valor], [Activo], 
    [FechaCreacion], [FechaModificacion], [UsuarioCreacion], [UsuarioModificacion]
)
VALUES (
    @IdPeriodicidadPago, NULL, 'PERIODICIDAD_PAGO', 'Periodicidad de Pago', 1,
    @FechaActual, @FechaActual, @UsuarioMigracion, @UsuarioMigracion
);

INSERT INTO [Sistema].[CatalogoDetalles] (
    [IdCatalogoDetalles], [IdCatalogos], [Codigo], [Valor], [Orden], 
    [Activo], [FechaCreacion], [FechaModificacion], [UsuarioCreacion], [UsuarioModificacion]
)
VALUES
    (NEWID(), @IdPeriodicidadPago, 'MENSUAL', 'Mensual', 1, 1, @FechaActual, @FechaActual, @UsuarioMigracion, @UsuarioMigracion),
    (NEWID(), @IdPeriodicidadPago, 'TRIMESTRAL', 'Trimestral', 2, 1, @FechaActual, @FechaActual, @UsuarioMigracion, @UsuarioMigracion),
    (NEWID(), @IdPeriodicidadPago, 'SEMESTRAL', 'Semestral', 3, 1, @FechaActual, @FechaActual, @UsuarioMigracion, @UsuarioMigracion),
    (NEWID(), @IdPeriodicidadPago, 'ANUAL', 'Anual', 4, 1, @FechaActual, @FechaActual, @UsuarioMigracion, @UsuarioMigracion),
    (NEWID(), @IdPeriodicidadPago, 'UNICA', 'Única', 5, 1, @FechaActual, @FechaActual, @UsuarioMigracion, @UsuarioMigracion);

-- ============================================
-- 3. CATÁLOGO: FormaPago
-- ============================================
SET @IdFormaPago = NEWID();
INSERT INTO [Sistema].[Catalogo] (
    [IdCatalogos], [IdCompanias], [Codigo], [Valor], [Activo], 
    [FechaCreacion], [FechaModificacion], [UsuarioCreacion], [UsuarioModificacion]
)
VALUES (
    @IdFormaPago, NULL, 'FORMA_PAGO', 'Forma de Pago', 1,
    @FechaActual, @FechaActual, @UsuarioMigracion, @UsuarioMigracion
);

INSERT INTO [Sistema].[CatalogoDetalles] (
    [IdCatalogoDetalles], [IdCatalogos], [Codigo], [Valor], [Orden], 
    [Activo], [FechaCreacion], [FechaModificacion], [UsuarioCreacion], [UsuarioModificacion]
)
VALUES
    (NEWID(), @IdFormaPago, 'CONTADO', 'Contado', 1, 1, @FechaActual, @FechaActual, @UsuarioMigracion, @UsuarioMigracion),
    (NEWID(), @IdFormaPago, 'CREDITO', 'Crédito', 2, 1, @FechaActual, @FechaActual, @UsuarioMigracion, @UsuarioMigracion),
    (NEWID(), @IdFormaPago, 'FINANCIADO', 'Financiado', 3, 1, @FechaActual, @FechaActual, @UsuarioMigracion, @UsuarioMigracion),
    (NEWID(), @IdFormaPago, 'MIXTO', 'Mixto', 4, 1, @FechaActual, @FechaActual, @UsuarioMigracion, @UsuarioMigracion);

-- ============================================
-- 4. CATÁLOGO: Etapa
-- ============================================
SET @IdEtapa = NEWID();
INSERT INTO [Sistema].[Catalogo] (
    [IdCatalogos], [IdCompanias], [Codigo], [Valor], [Activo], 
    [FechaCreacion], [FechaModificacion], [UsuarioCreacion], [UsuarioModificacion]
)
VALUES (
    @IdEtapa, NULL, 'ETAPA', 'Etapa de Venta', 1,
    @FechaActual, @FechaActual, @UsuarioMigracion, @UsuarioMigracion
);

INSERT INTO [Sistema].[CatalogoDetalles] (
    [IdCatalogoDetalles], [IdCatalogos], [Codigo], [Valor], [Orden], 
    [Activo], [FechaCreacion], [FechaModificacion], [UsuarioCreacion], [UsuarioModificacion]
)
VALUES
    (NEWID(), @IdEtapa, 'PREVENTA', 'Preventa', 1, 1, @FechaActual, @FechaActual, @UsuarioMigracion, @UsuarioMigracion),
    (NEWID(), @IdEtapa, 'CIERRE_VENTA', 'Cierre de Venta', 2, 1, @FechaActual, @FechaActual, @UsuarioMigracion, @UsuarioMigracion),
    (NEWID(), @IdEtapa, 'POSTVENTA', 'Postventa', 3, 1, @FechaActual, @FechaActual, @UsuarioMigracion, @UsuarioMigracion),
    (NEWID(), @IdEtapa, 'RENOVACION', 'Renovación', 4, 1, @FechaActual, @FechaActual, @UsuarioMigracion, @UsuarioMigracion),
    (NEWID(), @IdEtapa, 'CANCELACION', 'Cancelación', 5, 1, @FechaActual, @FechaActual, @UsuarioMigracion, @UsuarioMigracion);

-- ============================================
-- 5. CATÁLOGO: Estado
-- ============================================
SET @IdEstado = NEWID();
INSERT INTO [Sistema].[Catalogo] (
    [IdCatalogos], [IdCompanias], [Codigo], [Valor], [Activo], 
    [FechaCreacion], [FechaModificacion], [UsuarioCreacion], [UsuarioModificacion]
)
VALUES (
    @IdEstado, NULL, 'ESTADO', 'Estado de Venta', 1,
    @FechaActual, @FechaActual, @UsuarioMigracion, @UsuarioMigracion
);

INSERT INTO [Sistema].[CatalogoDetalles] (
    [IdCatalogoDetalles], [IdCatalogos], [Codigo], [Valor], [Orden], 
    [Activo], [FechaCreacion], [FechaModificacion], [UsuarioCreacion], [UsuarioModificacion]
)
VALUES
    (NEWID(), @IdEstado, 'PENDIENTE', 'Pendiente', 1, 1, @FechaActual, @FechaActual, @UsuarioMigracion, @UsuarioMigracion),
    (NEWID(), @IdEstado, 'EN_PROCESO', 'En Proceso', 2, 1, @FechaActual, @FechaActual, @UsuarioMigracion, @UsuarioMigracion),
    (NEWID(), @IdEstado, 'APROBADO', 'Aprobado', 3, 1, @FechaActual, @FechaActual, @UsuarioMigracion, @UsuarioMigracion),
    (NEWID(), @IdEstado, 'RECHAZADO', 'Rechazado', 4, 1, @FechaActual, @FechaActual, @UsuarioMigracion, @UsuarioMigracion),
    (NEWID(), @IdEstado, 'CANCELADO', 'Cancelado', 5, 1, @FechaActual, @FechaActual, @UsuarioMigracion, @UsuarioMigracion),
    (NEWID(), @IdEstado, 'COMPLETADO', 'Completado', 6, 1, @FechaActual, @FechaActual, @UsuarioMigracion, @UsuarioMigracion),
    (NEWID(), @IdEstado, 'VIGENTE', 'Vigente', 7, 1, @FechaActual, @FechaActual, @UsuarioMigracion, @UsuarioMigracion),
    (NEWID(), @IdEstado, 'VENCIDO', 'Vencido', 8, 1, @FechaActual, @FechaActual, @UsuarioMigracion, @UsuarioMigracion);

-- ============================================
-- 6. CATÁLOGO: TipoVenta
-- ============================================
SET @IdTipoVenta = NEWID();
INSERT INTO [Sistema].[Catalogo] (
    [IdCatalogos], [IdCompanias], [Codigo], [Valor], [Activo], 
    [FechaCreacion], [FechaModificacion], [UsuarioCreacion], [UsuarioModificacion]
)
VALUES (
    @IdTipoVenta, NULL, 'TIPO_VENTA', 'Tipo de Venta', 1,
    @FechaActual, @FechaActual, @UsuarioMigracion, @UsuarioMigracion
);

INSERT INTO [Sistema].[CatalogoDetalles] (
    [IdCatalogoDetalles], [IdCatalogos], [Codigo], [Valor], [Orden], 
    [Activo], [FechaCreacion], [FechaModificacion], [UsuarioCreacion], [UsuarioModificacion]
)
VALUES
    (NEWID(), @IdTipoVenta, 'NUEVA', 'Venta Nueva', 1, 1, @FechaActual, @FechaActual, @UsuarioMigracion, @UsuarioMigracion),
    (NEWID(), @IdTipoVenta, 'RENOVACION', 'Renovación', 2, 1, @FechaActual, @FechaActual, @UsuarioMigracion, @UsuarioMigracion),
    (NEWID(), @IdTipoVenta, 'UPGRADE', 'Upgrade', 3, 1, @FechaActual, @FechaActual, @UsuarioMigracion, @UsuarioMigracion),
    (NEWID(), @IdTipoVenta, 'DOWNGRADE', 'Downgrade', 4, 1, @FechaActual, @FechaActual, @UsuarioMigracion, @UsuarioMigracion),
    (NEWID(), @IdTipoVenta, 'CAMBIO_PLAN', 'Cambio de Plan', 5, 1, @FechaActual, @FechaActual, @UsuarioMigracion, @UsuarioMigracion);

-- ============================================
-- 7. CATÁLOGO: TipoDocumento
-- ============================================
SET @IdTipoDocumento = NEWID();
INSERT INTO [Sistema].[Catalogo] (
    [IdCatalogos], [IdCompanias], [Codigo], [Valor], [Activo], 
    [FechaCreacion], [FechaModificacion], [UsuarioCreacion], [UsuarioModificacion]
)
VALUES (
    @IdTipoDocumento, NULL, 'TIPO_DOCUMENTO', 'Tipo de Documento', 1,
    @FechaActual, @FechaActual, @UsuarioMigracion, @UsuarioMigracion
);

INSERT INTO [Sistema].[CatalogoDetalles] (
    [IdCatalogoDetalles], [IdCatalogos], [Codigo], [Valor], [Orden], 
    [Activo], [FechaCreacion], [FechaModificacion], [UsuarioCreacion], [UsuarioModificacion]
)
VALUES
    (NEWID(), @IdTipoDocumento, 'CERTIFICADO', 'Certificado', 1, 1, @FechaActual, @FechaActual, @UsuarioMigracion, @UsuarioMigracion),
    (NEWID(), @IdTipoDocumento, 'POLIZA', 'Póliza', 2, 1, @FechaActual, @FechaActual, @UsuarioMigracion, @UsuarioMigracion),
    (NEWID(), @IdTipoDocumento, 'ENDOSO', 'Endoso', 3, 1, @FechaActual, @FechaActual, @UsuarioMigracion, @UsuarioMigracion),
    (NEWID(), @IdTipoDocumento, 'ANEXO', 'Anexo', 4, 1, @FechaActual, @FechaActual, @UsuarioMigracion, @UsuarioMigracion),
    (NEWID(), @IdTipoDocumento, 'OTRO', 'Otro', 5, 1, @FechaActual, @FechaActual, @UsuarioMigracion, @UsuarioMigracion);

-- ============================================
-- 8. CATÁLOGO: EstadoDocumento
-- ============================================
SET @IdEstadoDocumento = NEWID();
INSERT INTO [Sistema].[Catalogo] (
    [IdCatalogos], [IdCompanias], [Codigo], [Valor], [Activo], 
    [FechaCreacion], [FechaModificacion], [UsuarioCreacion], [UsuarioModificacion]
)
VALUES (
    @IdEstadoDocumento, NULL, 'ESTADO_DOCUMENTO', 'Estado de Documento', 1,
    @FechaActual, @FechaActual, @UsuarioMigracion, @UsuarioMigracion
);

INSERT INTO [Sistema].[CatalogoDetalles] (
    [IdCatalogoDetalles], [IdCatalogos], [Codigo], [Valor], [Orden], 
    [Activo], [FechaCreacion], [FechaModificacion], [UsuarioCreacion], [UsuarioModificacion]
)
VALUES
    (NEWID(), @IdEstadoDocumento, 'GENERADO', 'Generado', 1, 1, @FechaActual, @FechaActual, @UsuarioMigracion, @UsuarioMigracion),
    (NEWID(), @IdEstadoDocumento, 'EN_REVISION', 'En Revisión', 2, 1, @FechaActual, @FechaActual, @UsuarioMigracion, @UsuarioMigracion),
    (NEWID(), @IdEstadoDocumento, 'APROBADO', 'Aprobado', 3, 1, @FechaActual, @FechaActual, @UsuarioMigracion, @UsuarioMigracion),
    (NEWID(), @IdEstadoDocumento, 'RECHAZADO', 'Rechazado', 4, 1, @FechaActual, @FechaActual, @UsuarioMigracion, @UsuarioMigracion),
    (NEWID(), @IdEstadoDocumento, 'FIRMADO', 'Firmado', 5, 1, @FechaActual, @FechaActual, @UsuarioMigracion, @UsuarioMigracion),
    (NEWID(), @IdEstadoDocumento, 'ENVIADO', 'Enviado', 6, 1, @FechaActual, @FechaActual, @UsuarioMigracion, @UsuarioMigracion),
    (NEWID(), @IdEstadoDocumento, 'ANULADO', 'Anulado', 7, 1, @FechaActual, @FechaActual, @UsuarioMigracion, @UsuarioMigracion);

-- ============================================
-- 9. CATÁLOGO: TipoMetodoPago
-- ============================================
SET @IdTipoMetodoPago = NEWID();
INSERT INTO [Sistema].[Catalogo] (
    [IdCatalogos], [IdCompanias], [Codigo], [Valor], [Activo], 
    [FechaCreacion], [FechaModificacion], [UsuarioCreacion], [UsuarioModificacion]
)
VALUES (
    @IdTipoMetodoPago, NULL, 'TIPO_METODO_PAGO', 'Tipo de Método de Pago', 1,
    @FechaActual, @FechaActual, @UsuarioMigracion, @UsuarioMigracion
);

INSERT INTO [Sistema].[CatalogoDetalles] (
    [IdCatalogoDetalles], [IdCatalogos], [Codigo], [Valor], [Orden], 
    [Activo], [FechaCreacion], [FechaModificacion], [UsuarioCreacion], [UsuarioModificacion]
)
VALUES
    (NEWID(), @IdTipoMetodoPago, 'TARJETA_CREDITO', 'Tarjeta de Crédito', 1, 1, @FechaActual, @FechaActual, @UsuarioMigracion, @UsuarioMigracion),
    (NEWID(), @IdTipoMetodoPago, 'TARJETA_DEBITO', 'Tarjeta de Débito', 2, 1, @FechaActual, @FechaActual, @UsuarioMigracion, @UsuarioMigracion),
    (NEWID(), @IdTipoMetodoPago, 'TRANSFERENCIA', 'Transferencia Bancaria', 3, 1, @FechaActual, @FechaActual, @UsuarioMigracion, @UsuarioMigracion),
    (NEWID(), @IdTipoMetodoPago, 'CHEQUE', 'Cheque', 4, 1, @FechaActual, @FechaActual, @UsuarioMigracion, @UsuarioMigracion),
    (NEWID(), @IdTipoMetodoPago, 'EFECTIVO', 'Efectivo', 5, 1, @FechaActual, @FechaActual, @UsuarioMigracion, @UsuarioMigracion),
    (NEWID(), @IdTipoMetodoPago, 'DEPOSITO', 'Depósito', 6, 1, @FechaActual, @FechaActual, @UsuarioMigracion, @UsuarioMigracion),
    (NEWID(), @IdTipoMetodoPago, 'OTRO', 'Otro', 7, 1, @FechaActual, @FechaActual, @UsuarioMigracion, @UsuarioMigracion);

-- ============================================
-- 10. CATÁLOGO: TipoContacto
-- ============================================
SET @IdTipoContacto = NEWID();
INSERT INTO [Sistema].[Catalogo] (
    [IdCatalogos], [IdCompanias], [Codigo], [Valor], [Activo], 
    [FechaCreacion], [FechaModificacion], [UsuarioCreacion], [UsuarioModificacion]
)
VALUES (
    @IdTipoContacto, NULL, 'TIPO_CONTACTO', 'Tipo de Contacto', 1,
    @FechaActual, @FechaActual, @UsuarioMigracion, @UsuarioMigracion
);

INSERT INTO [Sistema].[CatalogoDetalles] (
    [IdCatalogoDetalles], [IdCatalogos], [Codigo], [Valor], [Orden], 
    [Activo], [FechaCreacion], [FechaModificacion], [UsuarioCreacion], [UsuarioModificacion]
)
VALUES
    (NEWID(), @IdTipoContacto, 'CONTACTO', 'Contacto', 1, 1, @FechaActual, @FechaActual, @UsuarioMigracion, @UsuarioMigracion),
    (NEWID(), @IdTipoContacto, 'REPRESENTANTE_LEGAL', 'Representante Legal', 2, 1, @FechaActual, @FechaActual, @UsuarioMigracion, @UsuarioMigracion);

COMMIT TRANSACTION;

-- ============================================
-- RESUMEN DE CATÁLOGOS CREADOS
-- ============================================
-- Catálogos NUEVOS creados (10):
-- 1. OCUPACION (8 detalles)
-- 2. PERIODICIDAD_PAGO (5 detalles)
-- 3. FORMA_PAGO (4 detalles)
-- 4. ETAPA (5 detalles)
-- 5. ESTADO (8 detalles)
-- 6. TIPO_VENTA (5 detalles)
-- 7. TIPO_DOCUMENTO (5 detalles)
-- 8. ESTADO_DOCUMENTO (7 detalles)
-- 9. TIPO_METODO_PAGO (7 detalles)
-- 10. TIPO_CONTACTO (2 detalles)
-- 
-- Total: 10 catálogos nuevos con 56 detalles
-- 
-- Catálogos REUTILIZADOS (no se modifican):
-- - TIPOS_IDENTIFICACION (CED, PAS, RUC)
-- - PROVINCIAS (PICH, GUAY, AUZ, MANA, TUNG)
-- - CIUDADES (UIO, GYE, CUE, MAN, AMB)
-- - GENEROS (M, F)
-- - ESTADOS_CIVILES (SOL, CAS, DIV, VIU, UL)
-- - NACIONALIDADES (EC, CO, PE, VE, OT)
-- - TIPO_ESTRUCTURAS (MIX_MAD, MIX_LOZ, MIX_EST, GALPON) - usado para TIPO_BIEN
