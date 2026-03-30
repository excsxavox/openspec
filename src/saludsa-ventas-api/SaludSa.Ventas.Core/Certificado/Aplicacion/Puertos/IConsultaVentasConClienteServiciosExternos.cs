using SaludSa.Ventas.Core.Certificado.Dominio.Servicios;

namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Puertos;

/// <summary>
/// Agrupa los servicios externos de catálogos y usuarios requeridos por
/// <see cref="SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas.CasosDeUso.ConsultarVentasConClienteCasoDeUso"/>.
/// </summary>
public interface IConsultaVentasConClienteServiciosExternos
{
    /// <summary>
    /// Servicio de catálogos (HTTP/gRPC según infraestructura).
    /// </summary>
    IServicioCatalogos Catalogos { get; }

    /// <summary>
    /// Servicio de usuarios y zonificación vía API de usuarios.
    /// </summary>
    IServicioUsuarios Usuarios { get; }
}
