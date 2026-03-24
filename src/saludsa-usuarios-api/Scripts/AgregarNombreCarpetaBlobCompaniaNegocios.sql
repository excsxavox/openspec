-- Agrega columna para nombre de carpeta lógica en Azure Blob Storage por tenant (CompaniaNegocios).
-- Ejecutar manualmente contra la base de datos del API de Usuarios cuando corresponda.
-- La migración EF AgregarNombreCarpetaBlobCompaniaNegocios (20260323175400) queda en el repo para un futuro
-- `dotnet ef database update`; no se aplica sola al arrancar la API.
--
-- Si aplicas este script ANTES de ejecutar EF sobre esa BD, registra la migración para evitar que EF intente
-- volver a crear la columna:
-- INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
-- VALUES (N'20260323175400_AgregarNombreCarpetaBlobCompaniaNegocios', N'10.0.0');
-- (El valor de MigrationId debe coincidir exactamente con el atributo [Migration(...)] del archivo de migración EF.)

IF NOT EXISTS (
    SELECT 1
    FROM sys.columns c
    INNER JOIN sys.tables t ON c.object_id = t.object_id
    INNER JOIN sys.schemas s ON t.schema_id = s.schema_id
    WHERE s.name = N'dbo'
      AND t.name = N'CompaniaNegocios'
      AND c.name = N'NombreCarpetaBlob'
)
BEGIN
    ALTER TABLE [dbo].[CompaniaNegocios]
    ADD [NombreCarpetaBlob] NVARCHAR(500) NULL;
END
GO
