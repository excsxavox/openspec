using SaludSa.Ventas.Core.ZonificacionVenta.Entidades;

namespace SaludSa.Ventas.Core.ZonificacionVenta.Dominio.Repositorios;

/// <summary>
/// Interfaz del repositorio para la gestión de zonificaciones de venta
/// </summary>
public interface IZonificacionVentaRepositorio
{
    /// <summary>
    /// Consulta zonificaciones con filtros y paginación
    /// </summary>
    Task<(List<Entidades.ZonificacionVenta> Datos, int TotalRegistros)> ConsultarAsync(
        ConsultarZonificacionVentaFiltros filtros,
        int pagina,
        int tamanoPagina,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Consulta todas las zonificaciones con filtros (sin paginación)
    /// </summary>
    Task<List<Entidades.ZonificacionVenta>> ConsultarTodosAsync(
        ConsultarZonificacionVentaFiltros filtros,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Obtiene una zonificación por su ID (sin tracking, para consultas)
    /// </summary>
    Task<Entidades.ZonificacionVenta?> ObtenerPorIdAsync(
        Guid idZonificacionVenta,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Obtiene una zonificación por su ID con tracking (para actualizaciones)
    /// </summary>
    Task<Entidades.ZonificacionVenta?> ObtenerPorIdConTrackingAsync(
        Guid idZonificacionVenta,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Crea una nueva zonificación de venta
    /// </summary>
    Task<Entidades.ZonificacionVenta> CrearAsync(
        Entidades.ZonificacionVenta zonificacionVenta,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Actualiza una zonificación existente
    /// </summary>
    Task<Entidades.ZonificacionVenta> ActualizarAsync(
        Entidades.ZonificacionVenta zonificacionVenta,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Cierra la vigencia de la fila en seguimiento (<see cref="Entidades.ZonificacionVenta.FechaFinCambio"/>, inactiva)
    /// e inserta una nueva fila activa con el esquema indicado e intervalo abierto.
    /// </summary>
    Task<Entidades.ZonificacionVenta> CerrarVigenciaYRegistrarNuevaPorCambioEsquemaAsync(
        Entidades.ZonificacionVenta zonaActualConTracking,
        Guid nuevoIdLugar,
        Guid nuevoIdUsuario,
        DateTime fechaCambioEsquemaUtc,
        Guid? idPerfil,
        string? codigoPerfil,
        string usuarioModificacion,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Elimina lógicamente una zonificación (marca como inactiva)
    /// </summary>
    Task<bool> EliminarAsync(
        Guid idZonificacionVenta,
        string usuarioEliminacion,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Obtiene las zonificaciones asignadas a un usuario
    /// </summary>
    Task<List<Entidades.ZonificacionVenta>> ObtenerPorUsuarioAsync(
        Guid idUsuario,
        Guid idCompania,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Obtiene las zonificaciones de un lugar específico
    /// </summary>
    Task<List<Entidades.ZonificacionVenta>> ObtenerPorLugarAsync(
        Guid idLugar,
        Guid idCompania,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Verifica si existe una zonificación para un usuario y lugar específicos
    /// </summary>
    Task<bool> ExisteAsync(
        Guid idUsuario,
        Guid idLugar,
        Guid idCompania,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Cuenta <see cref="Entidades.ZonificacionVenta.IdUsuario"/> distintos con zonificación activa cuyo intervalo de vigencia intersecta el mes indicado.
    /// Se incluyen filas con <see cref="Entidades.ZonificacionVenta.CodigoPerfil"/> vacío (p. ej. migración) y las que coinciden con <paramref name="codigosPerfilIncluidos"/> sin distinguir mayúsculas.
    /// </summary>
    /// <param name="idCompania">Compañía (tenant de negocio).</param>
    /// <param name="idsLugar">Lugares permitidos; debe contener al menos un id para obtener un resultado distinto de cero cuando aplique.</param>
    /// <param name="primerDiaMes">Primer día del mes (fecha, sin exigir kind).</param>
    /// <param name="ultimoDiaMes">Último día del mes (fecha, sin exigir kind).</param>
    /// <param name="codigosPerfilIncluidos">Códigos de perfil admitidos (ej. desde <c>IncentivoParametros</c>); no vacío.</param>
    /// <param name="cancellationToken">Token de cancelación.</param>
    /// <returns>Cantidad de <see cref="Entidades.ZonificacionVenta.IdUsuario"/> distintos.</returns>
    Task<int> ContarUsuariosDistintosConVigenciaEnMesAsync(
        Guid idCompania,
        IReadOnlyCollection<Guid> idsLugar,
        DateTime primerDiaMes,
        DateTime ultimoDiaMes,
        IReadOnlyCollection<string> codigosPerfilIncluidos,
        CancellationToken cancellationToken = default);
}

/// <summary>
/// Filtros para consultar zonificaciones de venta
/// </summary>
public record ConsultarZonificacionVentaFiltros(
    Guid? IdCompania = null,
    Guid? IdZonificacionVenta = null,
    Guid? IdUsuario = null,
    Guid? IdLugar = null,
    bool? Activo = null,
    DateTime? FechaCreacionDesde = null,
    DateTime? FechaCreacionHasta = null);
