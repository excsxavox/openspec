-- ============================================
-- MIGRACIÓN: Cambiar IdVentas de INT a GUID
-- ============================================
-- IMPORTANTE: Esta migración elimina todas las tablas y las recrea con GUIDs
-- Si hay datos importantes, hacer backup primero

USE [DB-ventas-nexsa]
GO

-- Eliminar foreign keys primero
IF EXISTS (SELECT * FROM sys.foreign_keys WHERE name = 'FK_Documentos_Ventas_IdVentas')
    ALTER TABLE [Ventas].[Documentos] DROP CONSTRAINT FK_Documentos_Ventas_IdVentas;
GO

IF EXISTS (SELECT * FROM sys.foreign_keys WHERE name = 'FK_MetodosPago_Ventas_IdVentas')
    ALTER TABLE [Ventas].[MetodosPago] DROP CONSTRAINT FK_MetodosPago_Ventas_IdVentas;
GO

IF EXISTS (SELECT * FROM sys.foreign_keys WHERE name = 'FK_Inmuebles_Ventas_IdVentas')
    ALTER TABLE [Ventas].[Inmuebles] DROP CONSTRAINT FK_Inmuebles_Ventas_IdVentas;
GO

IF EXISTS (SELECT * FROM sys.foreign_keys WHERE name = 'FK_Ventas_Ventas_IdVentasPadre')
    ALTER TABLE [Ventas].[Ventas] DROP CONSTRAINT FK_Ventas_Ventas_IdVentasPadre;
GO

-- Eliminar índices
IF EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_Documentos_IdVentas' AND object_id = OBJECT_ID('[Ventas].[Documentos]'))
    DROP INDEX IX_Documentos_IdVentas ON [Ventas].[Documentos];
GO

IF EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_MetodosPago_IdVentas' AND object_id = OBJECT_ID('[Ventas].[MetodosPago]'))
    DROP INDEX IX_MetodosPago_IdVentas ON [Ventas].[MetodosPago];
GO

IF EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_Inmuebles_IdVentas' AND object_id = OBJECT_ID('[Ventas].[Inmuebles]'))
    DROP INDEX IX_Inmuebles_IdVentas ON [Ventas].[Inmuebles];
GO

IF EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_Ventas_IdVentasPadre' AND object_id = OBJECT_ID('[Ventas].[Ventas]'))
    DROP INDEX IX_Ventas_IdVentasPadre ON [Ventas].[Ventas];
GO

-- Eliminar primary keys
IF EXISTS (SELECT * FROM sys.key_constraints WHERE name = 'PK_Ventas' AND parent_object_id = OBJECT_ID('[Ventas].[Ventas]'))
    ALTER TABLE [Ventas].[Ventas] DROP CONSTRAINT PK_Ventas;
GO

-- Eliminar tablas dependientes primero
IF OBJECT_ID('[Ventas].[Documentos]', 'U') IS NOT NULL
    DROP TABLE [Ventas].[Documentos];
GO

IF OBJECT_ID('[Ventas].[MetodosPago]', 'U') IS NOT NULL
    DROP TABLE [Ventas].[MetodosPago];
GO

IF OBJECT_ID('[Ventas].[Inmuebles]', 'U') IS NOT NULL
    DROP TABLE [Ventas].[Inmuebles];
GO

-- Eliminar tabla principal
IF OBJECT_ID('[Ventas].[Ventas]', 'U') IS NOT NULL
    DROP TABLE [Ventas].[Ventas];
GO

-- Recrear tabla Ventas con GUID
IF NOT EXISTS (SELECT * FROM sys.schemas WHERE name = 'Ventas')
    EXEC('CREATE SCHEMA [Ventas]');
GO

CREATE TABLE [Ventas].[Ventas] (
    [IdVentas] uniqueidentifier NOT NULL,
    [IdVentasPadre] uniqueidentifier NULL,
    [IdCompania] uniqueidentifier NOT NULL,
    [IdClienteTipoContratante] uniqueidentifier NOT NULL,
    [IdClienteTipoTitular] uniqueidentifier NOT NULL,
    [IdPersonaTipoFacturacion] uniqueidentifier NOT NULL,
    [IdGrupoProducto] int NOT NULL,
    [IdProducto] int NOT NULL,
    [IdPlan] int NOT NULL,
    [IdCatPeriodicidadPago] uniqueidentifier NOT NULL,
    [Monto] decimal(18,2) NOT NULL,
    [IdCatFormaPago] uniqueidentifier NOT NULL,
    [IdCatEtapa] uniqueidentifier NOT NULL,
    [IdCatEstado] uniqueidentifier NOT NULL,
    [IdCatTipoVenta] uniqueidentifier NOT NULL,
    [Activo] bit NOT NULL DEFAULT 1,
    [IdVendedor] uniqueidentifier NOT NULL,
    [IdJerarquiaZona] uniqueidentifier NOT NULL,
    [IdLugar] uniqueidentifier NOT NULL,
    [FechaCreacion] datetime2 NOT NULL,
    [FechaModificacion] datetime2 NULL,
    [FechaEliminacion] datetime2 NULL,
    [UsuarioCreacion] nvarchar(100) NOT NULL,
    [UsuarioModificacion] nvarchar(100) NULL,
    [UsuarioEliminacion] nvarchar(100) NULL,
    CONSTRAINT [PK_Ventas] PRIMARY KEY ([IdVentas])
);
GO

-- Crear índice para IdVentasPadre
CREATE INDEX [IX_Ventas_IdVentasPadre] ON [Ventas].[Ventas] ([IdVentasPadre]);
GO

-- Foreign key para IdVentasPadre
ALTER TABLE [Ventas].[Ventas]
    ADD CONSTRAINT [FK_Ventas_Ventas_IdVentasPadre] 
    FOREIGN KEY ([IdVentasPadre]) 
    REFERENCES [Ventas].[Ventas] ([IdVentas]) 
    ON DELETE NO ACTION;
GO

-- Recrear tabla Documentos con GUID
CREATE TABLE [Ventas].[Documentos] (
    [IdDocumentos] uniqueidentifier NOT NULL,
    [IdVentas] uniqueidentifier NOT NULL,
    [IdCatTipoDocumento] uniqueidentifier NOT NULL,
    [NumeroCertificado] nvarchar(200) NOT NULL,
    [Repositorio] nvarchar(500) NOT NULL,
    [NombreArchivo] nvarchar(500) NOT NULL,
    [Extension] nvarchar(50) NOT NULL,
    [Tamanio] int NOT NULL,
    [IdCatEstadoDocumento] uniqueidentifier NOT NULL,
    [IdGeneradoPorUsuario] uniqueidentifier NOT NULL,
    [FechaGeneracion] datetime2 NULL,
    [ReferenciaExterna] nvarchar(200) NULL,
    [Activo] bit NOT NULL DEFAULT 1,
    [FechaCreacion] datetime2 NOT NULL,
    [FechaModificacion] datetime2 NULL,
    [FechaEliminacion] datetime2 NULL,
    [UsuarioCreacion] nvarchar(100) NOT NULL,
    [UsuarioModificacion] nvarchar(100) NULL,
    [UsuarioEliminacion] nvarchar(100) NULL,
    CONSTRAINT [PK_Documentos] PRIMARY KEY ([IdDocumentos])
);
GO

CREATE INDEX [IX_Documentos_IdVentas] ON [Ventas].[Documentos] ([IdVentas]);
GO

CREATE UNIQUE INDEX [IX_Documentos_NumeroCertificado] ON [Ventas].[Documentos] ([NumeroCertificado]);
GO

ALTER TABLE [Ventas].[Documentos]
    ADD CONSTRAINT [FK_Documentos_Ventas_IdVentas] 
    FOREIGN KEY ([IdVentas]) 
    REFERENCES [Ventas].[Ventas] ([IdVentas]) 
    ON DELETE NO ACTION;
GO

-- Recrear tabla MetodosPago con GUID
CREATE TABLE [Ventas].[MetodosPago] (
    [IdMetodosPago] uniqueidentifier NOT NULL,
    [IdVentas] uniqueidentifier NOT NULL,
    [IdCatTipoMetodoPago] uniqueidentifier NOT NULL,
    [InformacionMetodoPago] nvarchar(max) NOT NULL,
    [Observaciones] nvarchar(1000) NULL,
    [Activo] bit NOT NULL DEFAULT 1,
    [FechaCreacion] datetime2 NOT NULL,
    [FechaModificacion] datetime2 NULL,
    [FechaEliminacion] datetime2 NULL,
    [UsuarioCreacion] nvarchar(100) NOT NULL,
    [UsuarioModificacion] nvarchar(100) NULL,
    [UsuarioEliminacion] nvarchar(100) NULL,
    CONSTRAINT [PK_MetodosPago] PRIMARY KEY ([IdMetodosPago])
);
GO

CREATE INDEX [IX_MetodosPago_IdVentas] ON [Ventas].[MetodosPago] ([IdVentas]);
GO

ALTER TABLE [Ventas].[MetodosPago]
    ADD CONSTRAINT [FK_MetodosPago_Ventas_IdVentas] 
    FOREIGN KEY ([IdVentas]) 
    REFERENCES [Ventas].[Ventas] ([IdVentas]) 
    ON DELETE NO ACTION;
GO

-- Recrear tabla Inmuebles con GUID
CREATE TABLE [Ventas].[Inmuebles] (
    [IdInmuebles] uniqueidentifier NOT NULL,
    [IdVentas] uniqueidentifier NOT NULL,
    [IdCatTipoBien] uniqueidentifier NOT NULL,
    [IdCatProvincia] uniqueidentifier NOT NULL,
    [IdCatCiudad] uniqueidentifier NOT NULL,
    [CallePrincipal] nvarchar(200) NOT NULL,
    [CalleSecundaria] nvarchar(200) NULL,
    [Sector] nvarchar(100) NOT NULL,
    [NombreConjunto] nvarchar(200) NULL,
    [NumeroManzana] nvarchar(50) NULL,
    [NumeroCasa] nvarchar(50) NOT NULL,
    [AnioConstruccion] int NULL,
    [NumeroPisos] int NULL,
    [DistanciaMarMetros] decimal(18,2) NULL,
    [EsRegionInsular] bit NULL,
    [EsZonaUrbana] bit NULL,
    [CumpleValidaciones] bit NOT NULL DEFAULT 0,
    [Observaciones] nvarchar(1000) NULL,
    [Activo] bit NOT NULL DEFAULT 1,
    [FechaCreacion] datetime2 NOT NULL,
    [FechaModificacion] datetime2 NULL,
    [FechaEliminacion] datetime2 NULL,
    [UsuarioCreacion] nvarchar(100) NOT NULL,
    [UsuarioModificacion] nvarchar(100) NULL,
    [UsuarioEliminacion] nvarchar(100) NULL,
    CONSTRAINT [PK_Inmuebles] PRIMARY KEY ([IdInmuebles])
);
GO

CREATE UNIQUE INDEX [IX_Inmuebles_IdVentas] ON [Ventas].[Inmuebles] ([IdVentas]);
GO

ALTER TABLE [Ventas].[Inmuebles]
    ADD CONSTRAINT [FK_Inmuebles_Ventas_IdVentas] 
    FOREIGN KEY ([IdVentas]) 
    REFERENCES [Ventas].[Ventas] ([IdVentas]) 
    ON DELETE NO ACTION;
GO

PRINT 'Migración completada: IdVentas cambiado de INT a GUID';
GO
