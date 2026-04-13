using SaludSa.Compartido.Aplicacion.Abstracciones;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.Puertos;
using SaludSa.Ventas.Core.ZonificacionVenta.Dominio.Repositorios;
using SaludSa.Ventas.Core.ZonificacionVenta.Entidades;

namespace SaludSa.Ventas.Infraestructura.Adaptadores;

/// <summary>
/// Adaptador que expone zonificación de venta y nombre de perfil como un único puerto para incentivos por agencia.
/// </summary>
public sealed class IncentivosPorAgenciaZonificacionNombrePerfilAdaptador : IIncentivosPorAgenciaZonificacionNombrePerfilPuerto
{
    private readonly IZonificacionVentaRepositorio _zonificacionVentaRepositorio;
    private readonly IObtenerNombrePerfilPorId _obtenerNombrePerfilPorId;

    /// <summary>
    /// Inicializa el adaptador con el repositorio de zonificación y el puerto de nombres de perfil.
    /// </summary>
    /// <param name="zonificacionVentaRepositorio">Repositorio de zonificación vendedor–lugar.</param>
    /// <param name="obtenerNombrePerfilPorId">Resolución de nombre de perfil (p. ej. gRPC Perfil).</param>
    public IncentivosPorAgenciaZonificacionNombrePerfilAdaptador(
        IZonificacionVentaRepositorio zonificacionVentaRepositorio,
        IObtenerNombrePerfilPorId obtenerNombrePerfilPorId)
    {
        _zonificacionVentaRepositorio = zonificacionVentaRepositorio
            ?? throw new ArgumentNullException(nameof(zonificacionVentaRepositorio));
        _obtenerNombrePerfilPorId = obtenerNombrePerfilPorId
            ?? throw new ArgumentNullException(nameof(obtenerNombrePerfilPorId));
    }

    /// <inheritdoc />
    public Task<List<global::SaludSa.Ventas.Core.ZonificacionVenta.Entidades.ZonificacionVenta>> ObtenerZonificacionesPorUsuarioAsync(
        Guid idUsuario,
        Guid idCompania,
        CancellationToken cancellationToken = default)
    {
        return _zonificacionVentaRepositorio.ObtenerPorUsuarioAsync(idUsuario, idCompania, cancellationToken);
    }

    /// <inheritdoc />
    public Task<string?> ObtenerNombrePerfilAsync(Guid idPerfil, CancellationToken cancellationToken = default)
    {
        return _obtenerNombrePerfilPorId.ObtenerNombrePerfilAsync(idPerfil, cancellationToken);
    }
}
