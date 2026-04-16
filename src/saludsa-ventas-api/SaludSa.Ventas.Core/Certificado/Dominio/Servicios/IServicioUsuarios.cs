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
    /// Obtiene el nombre de una zona jerárquica por IdAffinity (mismo valor que envía el front en árbol de zonificación).
    /// </summary>
    Task<string?> ObtenerNombreZonaPorIdAffinityAsync(int idAffinity, CancellationToken cancellationToken = default);

    /// <summary>
    /// Obtiene el IdLugar (GUID) por IdAffinity del lugar en Usuarios.
    /// </summary>
    Task<Guid?> ObtenerIdLugarPorIdAffinityAsync(int idAffinity, CancellationToken cancellationToken = default);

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
    /// Obtiene por cada id de lugar el nombre del lugar y el id de su lugar padre en la jerarquía recursiva de Usuarios.
    /// Los lugares que fallen al consultar gRPC se omiten del diccionario.
    /// </summary>
    Task<Dictionary<Guid, (string NombreLugar, Guid? IdLugarPadre)>> ObtenerLugaresNombreEIdLugarPadreAsync(
        IEnumerable<Guid> idsLugares,
        Guid? idCompania,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Obtiene el identificador de zona jerárquica asociado a cada lugar (vía gRPC Usuarios). Los lugares que fallen se omiten del diccionario.
    /// </summary>
    /// <param name="idsLugares">Identificadores de lugar.</param>
    /// <param name="cancellationToken">Token de cancelación.</param>
    /// <returns>Mapa lugar → id de zona.</returns>
    Task<Dictionary<Guid, Guid>> ObtenerIdZonaPorIdsLugarAsync(
        IEnumerable<Guid> idsLugares,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Obtiene el IdAffinity de CompaniaNegocio y, si aplica, el IdTenant del negocio (mismo GUID que en Ventas.ZonificacionVenta).
    /// </summary>
    Task<(int? IdAffinity, bool Encontrado, Guid? IdTenant)> ObtenerIdAffinityPorCompaniaAsync(
        Guid idCompania,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Resuelve el IdTenant de CompaniaNegocio (mismo GUID que IdCompania en Ventas) a partir del IdAffinity numérico del sponsor, vía gRPC Usuarios (CompaniaNegocio / Companias).
    /// </summary>
    /// <param name="idAffinity">IdAffinity del sponsor en CompaniaNegocio.</param>
    /// <param name="cancellationToken">Token de cancelación.</param>
    /// <returns>Si se encontró negocio sponsor activo, el IdTenant; si no, valores indicando no encontrado.</returns>
    Task<(bool Encontrado, Guid? IdTenant)> ObtenerIdTenantPorIdAffinityAsync(
        int idAffinity,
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
    /// Expande lugares con sus hijos vía gRPC Usuarios: recibe IDs de lugares y retorna esos IDs más todos los descendientes en la jerarquía (para WHERE IdLugar IN).
    /// </summary>
    /// <param name="idTenant">IdTenant de CompaniaNegocio (compañía).</param>
    /// <param name="idLugares">Lista de IDs de lugares raíz.</param>
    /// <param name="cancellationToken">Token de cancelación.</param>
    /// <returns>Lista de IDs de lugares (los enviados más sus hijos en la jerarquía).</returns>
    Task<IReadOnlyList<Guid>> ObtenerIdsLugaresExpandidosConHijosAsync(
        Guid idTenant,
        IReadOnlyList<Guid> idLugares,
        CancellationToken cancellationToken = default);
}
