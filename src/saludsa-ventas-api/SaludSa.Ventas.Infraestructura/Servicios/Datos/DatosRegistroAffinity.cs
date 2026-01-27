using SaludSa.Ventas.Core.Cliente.Dominio.Entidades;

namespace SaludSa.Ventas.Infraestructura.Servicios.Datos;

/// <summary>
/// Clase auxiliar para agrupar datos necesarios para el registro en Affinity
/// </summary>
internal sealed class DatosRegistroAffinity
{
    public DatosCliente DatosTitular { get; set; } = null!;
    public Interviniente? IntervinienteFacturacion { get; set; }
    public MetodoPagoCliente? MetodoPagoActivo { get; set; }
    public long IdTipoPago { get; set; }
    public string? TipoCuentaValor { get; set; }
    public string? NumeroCuentaValor { get; set; }
    public int IdTipoCliente { get; set; }
    public Cliente? ClienteTitular { get; set; }
}
