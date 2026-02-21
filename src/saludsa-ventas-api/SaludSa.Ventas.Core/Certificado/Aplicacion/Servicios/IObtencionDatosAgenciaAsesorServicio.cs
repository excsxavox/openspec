using SaludSa.Ventas.Core.Certificado.Entidades;

namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Servicios;

/// <summary>
/// Servicio para obtener datos de agencia, asesor y tipo de estructura del inmueble asociados a una venta
/// </summary>
public interface IObtencionDatosAgenciaAsesorServicio
{
    /// <summary>
    /// Obtiene la ciudad de la agencia, el nombre del asesor y el tipo de estructura del inmueble.
    /// Las 3 consultas se ejecutan en paralelo.
    /// </summary>
    /// <param name="venta">Venta de la cual se extraen IdLugar, UsuarioCreacion e IdVentas</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Tupla con ciudad de agencia, nombre del asesor y tipo de estructura</returns>
    Task<(string? CiudadAgencia, string? NombreAsesor, string? TipoEstructura)> ObtenerDatosAgenciaAsesorInmuebleAsync(
        Venta venta,
        CancellationToken cancellationToken);
}
