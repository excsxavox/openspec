using SaludSa.Compartido.Grpc.Contratos;

namespace SaludSa.Compartido.Grpc.Clientes;

/// <summary>
/// Interface del cliente gRPC para consumir el servicio de Usuarios
/// </summary>
public interface IUsuariosGrpcClient
{
    /// <summary>
    /// Obtiene el IdAffinity, nombre y logo de CompaniaNegocio por IdCompania (IdTenant) mediante gRPC.
    /// </summary>
    /// <param name="idCompania">IdCompania/IdTenant (viene del token o de la venta)</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Tupla con (IdAffinity, Encontrado, NombreCompania, LogoUrl, NombreCarpetaBlob, IdTenant). IdTenant es CompaniaNegocios.IdTenant para alinear con Ventas.ZonificacionVenta.</returns>
    Task<(int? IdAffinity, bool Encontrado, string? NombreCompania, string? LogoUrl, string? NombreCarpetaBlob, Guid? IdTenant)> ObtenerIdAffinityPorCompaniaAsync(
        Guid idCompania,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Persiste <c>NombreCarpetaBlob</c> en Usuarios para el IdTenant indicado (solo si aún estaba vacío en servidor).
    /// </summary>
    /// <param name="idTenant">IdTenant de <c>CompaniaNegocio</c>.</param>
    /// <param name="nombreCarpetaBlob">Nombre de carpeta raíz (p. ej. el devuelto por digitalización tras sanitizar).</param>
    /// <param name="cancellationToken">Token de cancelación.</param>
    /// <returns><c>Exito</c> y mensaje de error si aplica.</returns>
    Task<(bool Exito, string? Mensaje)> ActualizarNombreCarpetaBlobPorIdTenantAsync(
        Guid idTenant,
        string nombreCarpetaBlob,
        CancellationToken cancellationToken = default);
    
    /// <summary>
    /// Obtiene el LogoUrl y NombreCompania de CompaniaNegocio por IdAffinity (búsqueda inversa) mediante gRPC.
    /// Busca CompaniaNegocio con IdAffinity y rol SPONSOR, retorna el LogoUrl desde la tabla Companias.
    /// </summary>
    /// <param name="idAffinity">IdAffinity de CompaniaNegocio (ID_SPONSOR numérico)</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Tupla con (Encontrado, NombreCompania, LogoUrl, IdTenant). NombreCompania y LogoUrl provienen de la tabla Companias; IdTenant es el tenant del sponsor en CompaniaNegocio.</returns>
    Task<(bool Encontrado, string? NombreCompania, string? LogoUrl, Guid? IdTenant)> ObtenerLogoUrlPorIdAffinityAsync(
        int idAffinity,
        CancellationToken cancellationToken = default);
    
    /// <summary>
    /// Obtiene un lugar por su ID
    /// </summary>
    Task<LugarRespuestaDto> ObtenerLugarPorIdAsync(Guid idLugar, CancellationToken cancellationToken = default);

    /// <summary>
    /// Obtiene el detalle de un lugar por su IdAffinity (tabla Lugares). Retorna null si no existe (NotFound).
    /// </summary>
    Task<LugarRespuestaDto?> ObtenerLugarPorIdAffinityCompletoAsync(int idAffinity, CancellationToken cancellationToken = default);

    /// <summary>
    /// Obtiene un usuario (vendedor/asesor) por su IdAffinity para mostrar nombre en reportes.
    /// </summary>
    /// <param name="idAffinity">IdAffinity del usuario.</param>
    /// <param name="cancellationToken">Token de cancelación.</param>
    /// <returns>Nombre completo del usuario (Nombre + Apellido) o null si no se encuentra.</returns>
    Task<string?> ObtenerNombreUsuarioPorIdAffinityAsync(int idAffinity, CancellationToken cancellationToken = default);

    /// <summary>
    /// Obtiene el nombre completo de un usuario por su identificador (GUID) mediante el RPC <c>ObtenerPorId</c> del servicio Usuarios.
    /// </summary>
    /// <param name="idUsuario">Identificador del usuario en el microservicio Usuarios.</param>
    /// <param name="cancellationToken">Token de cancelación.</param>
    /// <returns>Nombre y apellido concatenados, o null si no existe o la respuesta no trae nombre.</returns>
    Task<string?> ObtenerNombreUsuarioPorIdAsync(Guid idUsuario, CancellationToken cancellationToken = default);

    /// <summary>
    /// Obtiene un lugar por su IdAffinity (tabla Lugares).
    /// El IdAffinity coincide con el valor que envía el frontend en filtros de zonificación.
    /// </summary>
    /// <param name="idAffinity">IdAffinity del lugar.</param>
    /// <param name="cancellationToken">Token de cancelación.</param>
    /// <returns>Nombre del lugar o null si no se encuentra.</returns>
    Task<string?> ObtenerNombreLugarPorIdAffinityAsync(int idAffinity, CancellationToken cancellationToken = default);

    /// <summary>
    /// Obtiene una zona por su ID
    /// </summary>
    Task<ZonaRespuestaDto> ObtenerZonaPorIdAsync(Guid idZona, CancellationToken cancellationToken = default);

    /// <summary>
    /// Obtiene una zona por su IdAffinity (tabla JerarquiaZonas).
    /// El IdAffinity coincide con el valor que envía el frontend en filtros de zonificación (region, zona).
    /// </summary>
    /// <param name="idAffinity">IdAffinity de la zona.</param>
    /// <param name="cancellationToken">Token de cancelación.</param>
    /// <returns>Nombre de la zona o null si no se encuentra.</returns>
    Task<string?> ObtenerNombreZonaPorIdAffinityAsync(int idAffinity, CancellationToken cancellationToken = default);

    /// <summary>
    /// Obtiene el contexto de zona del usuario para filtrar ventas por jerarquía.
    /// Retorna IdZona, EsUltimoNivel (true = solo sus ventas) e IdsZonasVisibles (zona + hijas).
    /// </summary>
    /// <param name="idUsuario">ID del usuario.</param>
    /// <param name="cancellationToken">Token de cancelación.</param>
    /// <returns>Contexto con IdZona, EsUltimoNivel e IdsZonasVisibles.</returns>
    Task<ContextoZonaUsuarioDto> ObtenerContextoZonaUsuarioAsync(Guid idUsuario, CancellationToken cancellationToken = default);

    /// <summary>
    /// Obtiene el ID del lugar y todos los IDs de sus descendientes (para filtro "lugar y sucursales hijas" en ventas).
    /// </summary>
    /// <param name="idLugar">ID del lugar raíz.</param>
    /// <param name="idCompania">IdTenant de CompaniaNegocio (opcional); si se envía, se valida que el lugar pertenezca a la compañía.</param>
    /// <param name="cancellationToken">Token de cancelación.</param>
    /// <returns>Lista con idLugar y todos los descendientes activos; vacía si el lugar no existe o no pertenece a la compañía.</returns>
    Task<IReadOnlyList<Guid>> ObtenerIdsLugaresIncluyendoHijosAsync(
        Guid idLugar,
        Guid? idCompania,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Expande lugares con sus hijos: recibe ids de lugares y retorna esos IDs más todos los descendientes en la jerarquía (para filtrar ventas por lugar).
    /// </summary>
    /// <param name="idTenant">IdTenant de CompaniaNegocio (compañía).</param>
    /// <param name="idLugares">Lista de IDs de lugares raíz.</param>
    /// <param name="cancellationToken">Token de cancelación.</param>
    /// <returns>Lista de IDs de lugares (los enviados más sus hijos en la jerarquía).</returns>
    Task<IReadOnlyList<Guid>> FiltrarUsuariosPorCompaniaYZonificacionAsync(
        Guid idTenant,
        IReadOnlyList<Guid> idLugares,
        CancellationToken cancellationToken = default);
}
