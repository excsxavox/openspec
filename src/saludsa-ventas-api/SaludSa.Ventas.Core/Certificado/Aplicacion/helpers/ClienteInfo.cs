using SaludSa.Ventas.Core.Cliente.Dominio.Entidades;

namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Helpers;

public class ClienteInfo
{
    public Guid IdCliente { get; set; }
    public Guid IdInterviniente { get; set; }  // Renombrado de IdPersona para mejor entendimiento de negocio
    public bool ClienteCreado { get; set; }
    public bool EsActualizacion { get; set; }
    public Interviniente? IntervinienteExistente { get; set; }
    public TipoCliente Tipo { get; set; }
}

public enum TipoCliente
{
    Contratante = 1,
    Titular = 2,
    Facturacion = 3
}
