using SaludSa.Ventas.Core.Cliente.Dominio.Entidades;

namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas.Helpers;

public class ClienteInfo
{
    public Guid IdCliente { get; set; }
    public Guid IdInterviniente { get; set; }  // Renombrado de IdPersona para mejor entendimiento de negocio
    public bool ClienteCreado { get; set; }
    public bool EsActualizacion { get; set; }
    public Interviniente? IntervinienteExistente { get; set; }  // Renombrado de PersonaExistente
    
    
    // Nuevo: tipo de cliente
    public TipoCliente Tipo { get; set; }
}

public enum TipoCliente
{
    Contratante,
    Titular,
    Facturacion
}