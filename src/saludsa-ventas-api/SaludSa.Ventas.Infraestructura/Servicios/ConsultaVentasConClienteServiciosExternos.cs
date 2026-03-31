using SaludSa.Ventas.Core.Certificado.Aplicacion.Puertos;
using SaludSa.Ventas.Core.Certificado.Dominio.Servicios;

namespace SaludSa.Ventas.Infraestructura.Servicios;

/// <summary>
/// Adaptador que expone catálogos y usuarios para el caso de uso de consulta de ventas con cliente.
/// </summary>
public sealed class ConsultaVentasConClienteServiciosExternos : IConsultaVentasConClienteServiciosExternos
{
    /// <inheritdoc />
    public IServicioCatalogos Catalogos { get; }

    /// <inheritdoc />
    public IServicioUsuarios Usuarios { get; }

    /// <summary>
    /// Inicializa una instancia con las implementaciones concretas registradas en DI.
    /// </summary>
    /// <param name="servicioCatalogos">Servicio de catálogos.</param>
    /// <param name="servicioUsuarios">Servicio de usuarios.</param>
    public ConsultaVentasConClienteServiciosExternos(
        IServicioCatalogos servicioCatalogos,
        IServicioUsuarios servicioUsuarios)
    {
        Catalogos = servicioCatalogos ?? throw new ArgumentNullException(nameof(servicioCatalogos));
        Usuarios = servicioUsuarios ?? throw new ArgumentNullException(nameof(servicioUsuarios));
    }
}
