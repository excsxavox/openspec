-- Tabla para registrar descargas de reportes y asignar secuencial en el nombre del archivo.
-- Ejemplo de nombre: RptVentas_NombreSponsor_usuario_20250212_0001.xlsx

IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'DescargasReportes' AND schema_id = SCHEMA_ID('dbo'))
BEGIN
    CREATE TABLE [dbo].[DescargasReportes] (
        [Id] INT IDENTITY(1,1) NOT NULL,
        [TipoReporte] NVARCHAR(100) NOT NULL,
        [Usuario] NVARCHAR(100) NOT NULL,
        [Secuencial] INT NOT NULL,
        [FechaDescarga] DATETIME2 NOT NULL,
        [FechaDesdeFiltro] DATE NULL,
        [FechaHastaFiltro] DATE NULL,
        CONSTRAINT [PK_DescargasReportes] PRIMARY KEY ([Id])
    );

    CREATE NONCLUSTERED INDEX [IX_DescargasReportes_TipoReporte]
        ON [dbo].[DescargasReportes] ([TipoReporte]);
END
GO
