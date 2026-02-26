using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas;

namespace SaludSa.Ventas.Core.Certificado.Dominio.Servicios;

/// <summary>
/// Servicio para obtener información de zonas y lugares del microservicio de Usuarios
/// </summary>
public interface IServicioUsuarios
{
    /// <summary>
    /// Obtiene el nombre de una zona jerárquica por su ID
    /// </summary>
    Task<string?> ObtenerNombreZonaAsync(
        Guid idZona,
        Guid? idCompania,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Obtiene el nombre de un lugar por su ID
    /// </summary>
    Task<string?> ObtenerNombreLugarAsync(
        Guid idLugar,
        Guid? idCompania,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Obtiene los nombres de múltiples zonas por sus IDs (optimizado)
    /// </summary>
    Task<Dictionary<Guid, string>> ObtenerNombresZonasAsync(
        IEnumerable<Guid> idsZonas,
        Guid? idCompania,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Obtiene nombres y ruta de jerarquía de múltiples zonas por sus IDs.
    /// La ruta de jerarquía es la cadena completa (ej. "Región > Zona > Agencia") desde el servicio de usuarios.
    /// </summary>
    Task<Dictionary<Guid, (string? Nombre, string? RutaJerarquia)>> ObtenerZonasConRutaAsync(
        IEnumerable<Guid> idsZonas,
        Guid? idCompania,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Obtiene los nombres de múltiples lugares por sus IDs (optimizado)
    /// </summary>
    Task<Dictionary<Guid, string>> ObtenerNombresLugaresAsync(
        IEnumerable<Guid> idsLugares,
        Guid? idCompania,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Obtiene el IdAffinity (idSponsor) de CompaniaNegocio por IdCompania mediante gRPC
    /// </summary>
    Task<(int? IdAffinity, bool Encontrado)> ObtenerIdAffinityPorCompaniaAsync(
        Guid idCompania,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Obtiene información de múltiples usuarios/vendedores por sus IDs vía gRPC de Usuarios.
    /// Retorna un diccionario con IdUsuario como clave y tupla (NombreCompleto, NumeroIdentificacion, Usuario) como valor.
    /// Usuario es el correo electrónico del vendedor (para detalle en reportes e integraciones).
    /// </summary>
    Task<Dictionary<Guid, (string? NombreCompleto, string? NumeroIdentificacion, string? Usuario)>> ObtenerInformacionUsuariosAsync(
        IEnumerable<Guid> idsUsuarios,
        Guid? idCompania,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Obtiene el contexto de zona del usuario para filtrar ventas por jerarquía.
    /// Si EsUltimoNivel es true, el usuario solo ve sus ventas (filtrar por IdVendedor).
    /// Si es false, ve ventas de IdsZonasVisibles (su zona y zonas hijas).
    /// </summary>
    Task<ContextoZonaUsuarioDto> ObtenerContextoZonaUsuarioAsync(
        Guid idUsuario,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Obtiene el ID del lugar y todos los IDs de sus descendientes (para filtro "lugar y sucursales hijas" en ventas).
    /// </summary>
    /// <param name="idLugar">ID del lugar raíz.</param>
    /// <param name="idCompania">IdTenant de CompaniaNegocio (opcional).</param>
    /// <param name="cancellationToken">Token de cancelación.</param>
    /// <returns>Lista con idLugar y todos los descendientes activos.</returns>
    Task<IReadOnlyList<Guid>> ObtenerIdsLugaresIncluyendoHijosAsync(
        Guid idLugar,
        Guid? idCompania,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Filtra usuarios por compañía (idTenant) y zonificación (lugares + jerarquía) vía gRPC Usuarios.
    /// Retorna los IdUsuario de los vendedores que tienen los lugares enviados o lugares bajo su jerarquía (para WHERE IdVendedor IN).
    /// </summary>
    /// <param name="idTenant">IdTenant de CompaniaNegocio (compañía).</param>
    /// <param name="idLugares">Lista de IDs de lugares; se incluyen usuarios con estos lugares o con lugares descendientes.</param>
    /// <param name="cancellationToken">Token de cancelación.</param>
    /// <returns>Lista de IdUsuario (vendedores) de la compañía que tienen al menos un lugar en la lista expandida.</returns>
    Task<IReadOnlyList<Guid>> FiltrarUsuariosPorCompaniaYLugaresAsync(
        Guid idTenant,
        IReadOnlyList<Guid> idLugares,
        CancellationToken cancellationToken = default);
}
