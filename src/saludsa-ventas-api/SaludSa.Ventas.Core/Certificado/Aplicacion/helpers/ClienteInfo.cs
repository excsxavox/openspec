using SaludSa.Ventas.Core.Cliente.Dominio.Entidades;

namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas.Helpers;

public class ClienteInfo
{
    public Guid IdCliente { get; set; }
    public Guid IdPersona { get; set; }
    public bool ClienteCreado { get; set; }
    public bool EsActualizacion { get; set; }
    public Persona? PersonaExistente { get; set; }
    
    // Nuevo: tipo de cliente
    public TipoCliente Tipo { get; set; }
}

public enum TipoCliente
{
    Contratante,
    Titular,
    Facturacion
}