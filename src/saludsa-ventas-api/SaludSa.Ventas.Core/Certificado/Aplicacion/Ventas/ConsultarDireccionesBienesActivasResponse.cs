namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas;

/// <summary>
/// Response con las direcciones de bienes que tienen seguro activo
/// </summary>
public record ConsultarDireccionesBienesActivasResponse
{
    /// <summary>
    /// Lista de direcciones de bienes con seguro activo
    /// </summary>
    public List<string> Direcciones { get; init; } = new();

    /// <summary>
    /// Indica si el cliente es natural
    /// </summary>
    public bool EsClienteNatural { get; init; }

    /// <summary>
    /// Indica si hay direcciones con seguro activo
    /// </summary>
    public bool TieneDireccionesActivas => Direcciones.Count > 0;
}
