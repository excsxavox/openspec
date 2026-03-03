namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Contratos;

/// <summary>
/// DTO de respuesta para el endpoint contexto-sponsor (logo y nombre de la compañía según idAffinity o idCompania).
/// Los datos provienen de la tabla Companias (LogoUrl, RazonSocial) vía gRPC Usuarios.
/// </summary>
public class ContextoSponsorDto
{
    /// <summary>
    /// URL del logo de la compañía (tabla Companias.LogoUrl). Vacío si no existe.
    /// </summary>
    public string? LogoUrl { get; set; }

    /// <summary>
    /// Nombre del sponsor/compañía (tabla Companias). Vacío si no existe.
    /// </summary>
    public string? NombreSponsor { get; set; }
}
