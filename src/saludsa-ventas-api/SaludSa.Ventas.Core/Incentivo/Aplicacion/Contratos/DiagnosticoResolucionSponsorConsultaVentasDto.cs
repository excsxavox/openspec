namespace SaludSa.Ventas.Core.Incentivo.Aplicacion.Contratos;

/// <summary>
/// Diagnóstico opcional al mapear el sponsor del front al <c>IdCompania</c> usado en consultas de <c>Ventas</c>
/// (directo desde la solicitud o vía Usuarios cuando aplica).
/// </summary>
public class DiagnosticoResolucionSponsorConsultaVentasDto
{
    /// <summary>Campo de la solicitud que aportó el identificador (p. ej. IdTenant, IdCompania).</summary>
    public string? OrigenIdentificadorSponsor { get; set; }

    /// <summary>GUID enviado a <c>ObtenerIdAffinityPorCompania</c> cuando aplica.</summary>
    public Guid? GuidEnviadoUsuariosObtenerIdAffinityPorCompania { get; set; }

    /// <summary>Indica si Usuarios encontró un negocio activo en la consulta aplicable.</summary>
    public bool UsuariosEncontroNegocio { get; set; }

    /// <summary>Si no se pudo obtener <c>IdTenant</c> alineado con persistencia en Ventas.</summary>
    public bool SeRechazoPorFaltaDeMapeoTenantUsuarios { get; set; }

    /// <summary>
    /// Si es <c>true</c>, el GUID proviene de <c>IdCompania</c> o <c>CompaniaId</c> y se usa tal cual como <c>Ventas.IdCompania</c> sin llamar a Usuarios.
    /// </summary>
    public bool EsIdCompaniaPersistidoVentasDirecto { get; set; }
}
