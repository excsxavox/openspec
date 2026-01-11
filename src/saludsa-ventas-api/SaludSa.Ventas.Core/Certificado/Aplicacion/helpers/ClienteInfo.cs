// SaludSa.Ventas.Core/Certificado/Aplicacion/Ventas/Helpers/ClienteInfo.cs
using SaludSa.Ventas.Core.Cliente.Dominio.Entidades;

namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas.Helpers;

/// <summary>
/// Información del cliente procesado
/// </summary>
public class ClienteInfo
{
    public Guid IdCliente { get; set; }
    public Guid IdPersona { get; set; }
    public bool ClienteCreado { get; set; }
    public bool EsActualizacion { get; set; }
    public Persona? PersonaExistente { get; set; }
}