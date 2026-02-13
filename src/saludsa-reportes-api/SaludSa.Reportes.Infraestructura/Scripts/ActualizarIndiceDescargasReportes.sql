-- Si la tabla ya existe con el índice anterior (Usuario, TipoReporte, FechaDescarga),
-- ejecutar este script para cambiar al índice por TipoReporte (secuencial por tipo de reporte).

IF EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_DescargasReportes_Usuario_Tipo_Fecha' AND object_id = OBJECT_ID('dbo.DescargasReportes'))
BEGIN
    DROP INDEX [IX_DescargasReportes_Usuario_Tipo_Fecha] ON [dbo].[DescargasReportes];
END
GO

IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_DescargasReportes_TipoReporte' AND object_id = OBJECT_ID('dbo.DescargasReportes'))
BEGIN
    CREATE NONCLUSTERED INDEX [IX_DescargasReportes_TipoReporte]
        ON [dbo].[DescargasReportes] ([TipoReporte]);
END
GO
