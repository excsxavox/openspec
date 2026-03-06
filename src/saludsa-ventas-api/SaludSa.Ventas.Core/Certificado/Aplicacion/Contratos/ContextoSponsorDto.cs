namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Contratos;

/// <summary>
/// DTO de respuesta para el endpoint contexto-sponsor (logo y nombre de la compañía según idAffinity o idCompania).
/// Los datos provienen de la tabla Companias (LogoUrl, RazonSocial) vía gRPC Usuarios.
/// El logo se obtiene en Base64 mediante gRPC de Digitalización (Blob), para usar en img src sin exponer URL.
/// </summary>
public class ContextoSponsorDto
{
    /// <summary>
    /// Logo en formato data URI (data:image/...;base64,...) obtenido vía gRPC Blob/Digitalización. Vacío si no existe o no es blob.
    /// </summary>
    public string? LogoUrl { get; set; }

    /// <summary>
    /// Nombre del sponsor/compañía (tabla Companias). Vacío si no existe.
    /// </summary>
    public string? NombreSponsor { get; set; }
}
