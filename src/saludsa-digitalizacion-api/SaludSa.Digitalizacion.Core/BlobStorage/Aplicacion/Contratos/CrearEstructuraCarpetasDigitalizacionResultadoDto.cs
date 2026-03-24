namespace SaludSa.Digitalizacion.Nucleo.BlobStorage.Aplicacion.Contratos;

/// <summary>
/// Resultado de crear la estructura virtual ACTUALIZADOS / DESTINO / ELIMINADOS.
/// </summary>
public class CrearEstructuraCarpetasDigitalizacionResultadoDto
{
    /// <summary>
    /// Nombre de carpeta raíz aplicado tras sanitizar.
    /// </summary>
    public string NombreCarpetaRaizSanitizado { get; set; } = string.Empty;

    /// <summary>
    /// Rutas relativas de marcadores creados en esta ejecución.
    /// </summary>
    public List<string> RutasMarcadoresCreadas { get; set; } = new();

    /// <summary>
    /// Rutas que ya existían.
    /// </summary>
    public List<string> RutasMarcadoresExistentes { get; set; } = new();
}
