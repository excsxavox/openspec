-- ============================================
-- Script SQL para crear esquema Clientes
-- Extraído de la migración 20250115000001_EsquemaClientesNuevo
-- ============================================

USE [DB-ventas-nexsa];
GO

-- Crear esquema Clientes
IF NOT EXISTS (SELECT * FROM sys.schemas WHERE name = 'Clientes')
BEGIN
    EXEC('CREATE SCHEMA [Clientes]');
    PRINT 'Esquema Clientes creado.';
END
ELSE
BEGIN
    PRINT 'El esquema Clientes ya existe.';
END
GO

-- Crear tabla Personas
IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'Personas' AND schema_id = SCHEMA_ID('Clientes'))
BEGIN
    CREATE TABLE [Clientes].[Personas] (
        [IdPersonas] uniqueidentifier NOT NULL,
        [IdCompania] uniqueidentifier NOT NULL,
        [IdCatTipoIdentificacion] uniqueidentifier NOT NULL,
        [NumeroIdentificacion] nvarchar(50) NOT NULL,
        [Nombres] nvarchar(200) NOT NULL,
        [Apellidos] nvarchar(200) NOT NULL,
        [IdCatProvincia] uniqueidentifier NULL,
        [IdCatCiudad] uniqueidentifier NULL,
        [Direccion] nvarchar(500) NULL,
        [Telefono] nvarchar(20) NULL,
        [Celular] nvarchar(20) NULL,
        [CorreoElectronico] nvarchar(200) NULL,
        [IdAffinity] nvarchar(100) NULL,
        [Activo] bit NOT NULL DEFAULT 1,
        [FechaCreacion] datetime2 NOT NULL,
        [FechaModificacion] datetime2 NULL,
        [FechaEliminacion] datetime2 NULL,
        [UsuarioCreacion] nvarchar(100) NOT NULL,
        [UsuarioModificacion] nvarchar(100) NULL,
        [UsuarioEliminacion] nvarchar(100) NULL,
        CONSTRAINT [PK_Personas] PRIMARY KEY ([IdPersonas])
    );
    PRINT 'Tabla Clientes.Personas creada.';
END
GO

-- Crear tabla Clientes
IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'Clientes' AND schema_id = SCHEMA_ID('Clientes'))
BEGIN
    CREATE TABLE [Clientes].[Clientes] (
        [IdClientes] uniqueidentifier NOT NULL,
        [IdPersonas] uniqueidentifier NOT NULL,
        [IdCatGenero] uniqueidentifier NOT NULL,
        [IdCatEstadoCivil] uniqueidentifier NOT NULL,
        [IdCatNacionalidad] uniqueidentifier NOT NULL,
        [IdCatProvinciaNacimiento] uniqueidentifier NOT NULL,
        [FechaNacimiento] date NULL,
        [IdCatProvinciaResidencia] uniqueidentifier NOT NULL,
        [IdCatCiudadResidencia] uniqueidentifier NOT NULL,
        [IdCatOcupacion] uniqueidentifier NOT NULL,
        [NombreEmpresaTrabajo] nvarchar(200) NULL,
        [IdCatProvinciaTrabajo] uniqueidentifier NULL,
        [IdCatCiudadTrabajo] uniqueidentifier NULL,
        [TelefonoTrabajo] nvarchar(20) NULL,
        [IdAffinity] nvarchar(100) NULL,
        [Activo] bit NOT NULL DEFAULT 1,
        [FechaCreacion] datetime2 NOT NULL,
        [FechaModificacion] datetime2 NULL,
        [FechaEliminacion] datetime2 NULL,
        [UsuarioCreacion] nvarchar(100) NOT NULL,
        [UsuarioModificacion] nvarchar(100) NULL,
        [UsuarioEliminacion] nvarchar(100) NULL,
        CONSTRAINT [PK_Clientes] PRIMARY KEY ([IdClientes]),
        CONSTRAINT [FK_Clientes_Personas_IdPersonas] FOREIGN KEY ([IdPersonas]) REFERENCES [Clientes].[Personas] ([IdPersonas])
    );
    PRINT 'Tabla Clientes.Clientes creada.';
END
GO

-- Crear tabla Contactos
IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'Contactos' AND schema_id = SCHEMA_ID('Clientes'))
BEGIN
    CREATE TABLE [Clientes].[Contactos] (
        [IdContactos] uniqueidentifier NOT NULL,
        [IdClientes] uniqueidentifier NOT NULL,
        [Identificacion] nvarchar(50) NOT NULL,
        [Nombres] nvarchar(200) NOT NULL,
        [Apellidos] nvarchar(200) NOT NULL,
        [Correo] nvarchar(200) NULL,
        [Telefono1] nvarchar(20) NULL,
        [Telefono2] nvarchar(20) NULL,
        [Telefono3] nvarchar(20) NULL,
        [IdAffinity] nvarchar(100) NULL,
        [Activo] bit NOT NULL DEFAULT 1,
        [FechaCreacion] datetime2 NOT NULL,
        [FechaModificacion] datetime2 NULL,
        [FechaEliminacion] datetime2 NULL,
        [UsuarioCreacion] nvarchar(100) NOT NULL,
        [UsuarioModificacion] nvarchar(100) NULL,
        [UsuarioEliminacion] nvarchar(100) NULL,
        CONSTRAINT [PK_Contactos] PRIMARY KEY ([IdContactos]),
        CONSTRAINT [FK_Contactos_Clientes_IdClientes] FOREIGN KEY ([IdClientes]) REFERENCES [Clientes].[Clientes] ([IdClientes])
    );
    PRINT 'Tabla Clientes.Contactos creada.';
END
GO

-- Crear índices
IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_Clientes_IdPersonas' AND object_id = OBJECT_ID('Clientes.Clientes'))
BEGIN
    CREATE UNIQUE INDEX [IX_Clientes_IdPersonas] ON [Clientes].[Clientes] ([IdPersonas]);
END

IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_Contactos_IdClientes' AND object_id = OBJECT_ID('Clientes.Contactos'))
BEGIN
    CREATE INDEX [IX_Contactos_IdClientes] ON [Clientes].[Contactos] ([IdClientes]);
END

PRINT '';
PRINT '============================================';
PRINT 'Migración del esquema Clientes completada.';
PRINT '============================================';
GO
