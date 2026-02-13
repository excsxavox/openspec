-- Script para agregar la columna LogoUrl a la tabla Companias
-- Ejecutar contra la base de datos del API de Usuarios

IF NOT EXISTS (
    SELECT 1
    FROM sys.columns c
    INNER JOIN sys.tables t ON c.object_id = t.object_id
    WHERE t.name = 'Companias'
      AND c.name = 'LogoUrl'
)
BEGIN
    ALTER TABLE dbo.Companias
    ADD LogoUrl nvarchar(500) NULL;
END
GO
