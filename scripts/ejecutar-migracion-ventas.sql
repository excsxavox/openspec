-- ============================================
-- Script SQL para crear esquema Ventas
-- Extraído de la migración 20250115000000_EsquemaVentasNuevo
-- ============================================

USE [DB-ventas-nexsa];
GO

-- Crear esquema Ventas
IF NOT EXISTS (SELECT * FROM sys.schemas WHERE name = 'Ventas')
BEGIN
    EXEC('CREATE SCHEMA [Ventas]');
    PRINT 'Esquema Ventas creado.';
END
ELSE
BEGIN
    PRINT 'El esquema Ventas ya existe.';
END
GO

-- Crear tabla Ventas
IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'Ventas' AND schema_id = SCHEMA_ID('Ventas'))
BEGIN
    CREATE TABLE [Ventas].[Ventas] (
        [IdVentas] int IDENTITY(1,1) NOT NULL,
        [IdVentasPadre] int NULL,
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
        CONSTRAINT [PK_Ventas] PRIMARY KEY ([IdVentas]),
        CONSTRAINT [FK_Ventas_Ventas_IdVentasPadre] FOREIGN KEY ([IdVentasPadre]) REFERENCES [Ventas].[Ventas] ([IdVentas])
    );
    PRINT 'Tabla Ventas.Ventas creada.';
END
GO

-- Crear tabla Documentos
IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'Documentos' AND schema_id = SCHEMA_ID('Ventas'))
BEGIN
    CREATE TABLE [Ventas].[Documentos] (
        [IdDocumentos] uniqueidentifier NOT NULL,
        [IdVentas] int NOT NULL,
        [IdCatTipoDocumento] uniqueidentifier NOT NULL,
        [NumeroCertificado] nvarchar(200) NOT NULL,
        [Repositorio] nvarchar(500) NOT NULL,
        [NombreArchivo] nvarchar(500) NOT NULL,
        [Extension] nvarchar(50) NOT NULL,
        [Tamanio] int NOT NULL,
        [IdCatEstadoDocumento] uniqueidentifier NOT NULL,
        [IdGeneradoPorUsuario] uniqueidentifier NOT NULL,
        [FechaGeneracion] datetime2 NOT NULL,
        [ReferenciaExterna] nvarchar(500) NULL,
        [Activo] bit NOT NULL DEFAULT 1,
        [FechaCreacion] datetime2 NOT NULL,
        [FechaModificacion] datetime2 NULL,
        [FechaEliminacion] datetime2 NULL,
        [UsuarioCreacion] nvarchar(100) NOT NULL,
        [UsuarioModificacion] nvarchar(100) NULL,
        [UsuarioEliminacion] nvarchar(100) NULL,
        CONSTRAINT [PK_Documentos] PRIMARY KEY ([IdDocumentos]),
        CONSTRAINT [FK_Documentos_Ventas_IdVentas] FOREIGN KEY ([IdVentas]) REFERENCES [Ventas].[Ventas] ([IdVentas])
    );
    PRINT 'Tabla Ventas.Documentos creada.';
END
GO

-- Crear tabla MetodosPago
IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'MetodosPago' AND schema_id = SCHEMA_ID('Ventas'))
BEGIN
    CREATE TABLE [Ventas].[MetodosPago] (
        [IdMetodosPago] uniqueidentifier NOT NULL,
        [IdVentas] int NOT NULL,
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
        CONSTRAINT [PK_MetodosPago] PRIMARY KEY ([IdMetodosPago]),
        CONSTRAINT [FK_MetodosPago_Ventas_IdVentas] FOREIGN KEY ([IdVentas]) REFERENCES [Ventas].[Ventas] ([IdVentas])
    );
    PRINT 'Tabla Ventas.MetodosPago creada.';
END
GO

-- Crear tabla Inmuebles
IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'Inmuebles' AND schema_id = SCHEMA_ID('Ventas'))
BEGIN
    CREATE TABLE [Ventas].[Inmuebles] (
        [IdInmuebles] uniqueidentifier NOT NULL,
        [IdVentas] int NOT NULL,
        [IdCatTipoBien] uniqueidentifier NOT NULL,
        [IdCatProvincia] uniqueidentifier NOT NULL,
        [IdCatCiudad] uniqueidentifier NOT NULL,
        [CallePrincipal] nvarchar(200) NOT NULL,
        [CalleSecundaria] nvarchar(200) NULL,
        [Sector] nvarchar(100) NULL,
        [NombreConjunto] nvarchar(200) NULL,
        [NumeroManzana] nvarchar(50) NULL,
        [NumeroCasa] nvarchar(50) NULL,
        [AnioConstruccion] int NULL,
        [NumeroPisos] int NULL,
        [DetalleEstructura] nvarchar(max) NULL,
        [DistanciaMarMetros] decimal(18,2) NULL,
        [EsRegionInsular] bit NOT NULL DEFAULT 0,
        [EsZonaUrbana] bit NOT NULL DEFAULT 0,
        [CumpleValidaciones] bit NOT NULL DEFAULT 0,
        [Observaciones] nvarchar(1000) NULL,
        [Activo] bit NOT NULL DEFAULT 1,
        [FechaCreacion] datetime2 NOT NULL,
        [FechaModificacion] datetime2 NULL,
        [FechaEliminacion] datetime2 NULL,
        [UsuarioCreacion] nvarchar(100) NOT NULL,
        [UsuarioModificacion] nvarchar(100) NULL,
        [UsuarioEliminacion] nvarchar(100) NULL,
        CONSTRAINT [PK_Inmuebles] PRIMARY KEY ([IdInmuebles]),
        CONSTRAINT [FK_Inmuebles_Ventas_IdVentas] FOREIGN KEY ([IdVentas]) REFERENCES [Ventas].[Ventas] ([IdVentas])
    );
    PRINT 'Tabla Ventas.Inmuebles creada.';
END
GO

-- Crear índices
IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_Ventas_IdVentasPadre' AND object_id = OBJECT_ID('Ventas.Ventas'))
BEGIN
    CREATE INDEX [IX_Ventas_IdVentasPadre] ON [Ventas].[Ventas] ([IdVentasPadre]);
END

IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_Documentos_IdVentas' AND object_id = OBJECT_ID('Ventas.Documentos'))
BEGIN
    CREATE INDEX [IX_Documentos_IdVentas] ON [Ventas].[Documentos] ([IdVentas]);
END

IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_Documentos_NumeroCertificado' AND object_id = OBJECT_ID('Ventas.Documentos'))
BEGIN
    CREATE UNIQUE INDEX [IX_Documentos_NumeroCertificado] ON [Ventas].[Documentos] ([NumeroCertificado]);
END

IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_MetodosPago_IdVentas' AND object_id = OBJECT_ID('Ventas.MetodosPago'))
BEGIN
    CREATE INDEX [IX_MetodosPago_IdVentas] ON [Ventas].[MetodosPago] ([IdVentas]);
END

IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_Inmuebles_IdVentas' AND object_id = OBJECT_ID('Ventas.Inmuebles'))
BEGIN
    CREATE UNIQUE INDEX [IX_Inmuebles_IdVentas] ON [Ventas].[Inmuebles] ([IdVentas]);
END

PRINT '';
PRINT '============================================';
PRINT 'Migración del esquema Ventas completada.';
PRINT '============================================';
GO
