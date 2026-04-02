using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Entidades;

namespace SaludSa.Usuarios.Nucleo.Usuario.Dominio.Repositorios;

/// <summary>
/// Repositorio para la entidad CompaniaNegocio
/// </summary>
public interface ICompaniaNegocioRepositorio
{
    /// <summary>
    /// Obtiene una relación de negocio por su IdTenant
    /// </summary>
    Task<CompaniaNegocio?> ObtenerPorIdAsync(Guid idTenant, CancellationToken cancellationToken = default);

    /// <summary>
    /// Obtiene CompaniaNegocio con Compania por IdTenant
    /// </summary>
    Task<(CompaniaNegocio Negocio, Compania Compania)?> ObtenerPorIdConCompaniaAsync(Guid idTenant, CancellationToken cancellationToken = default);

    /// <summary>
    /// Obtiene el primer negocio activo cuyo <see cref="CompaniaNegocio.IdCompania"/> coincide con el Id de la tabla <c>Companias</c>
    /// (cuando el cliente envía ese GUID en lugar de <see cref="CompaniaNegocio.IdTenant"/>).
    /// </summary>
    Task<(CompaniaNegocio Negocio, Compania Compania)?> ObtenerPrimeroActivoPorIdCompaniaTablaCompaniasAsync(
        Guid idCompaniaTablaCompanias,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Obtiene todas las relaciones de negocio de un tenant
    /// NOTA: El parámetro idCompania es realmente un IdTenant
    /// </summary>
    Task<List<CompaniaNegocio>> ObtenerPorCompaniaAsync(Guid idCompania, CancellationToken cancellationToken = default);

    /// <summary>
    /// Obtiene todas las relaciones de negocio donde un tenant (IdTenant) es el relacionado
    /// NOTA: idCompaniaRelacionada ahora representa IdTenant de otra CompaniaNegocio
    /// </summary>
    Task<List<CompaniaNegocio>> ObtenerPorCompaniaRelacionadaAsync(Guid idCompaniaRelacionada, CancellationToken cancellationToken = default);

    /// <summary>
    /// Obtiene todas las relaciones de negocio de un rol
    /// </summary>
    Task<List<CompaniaNegocio>> ObtenerPorRolAsync(Guid idCodigoRol, CancellationToken cancellationToken = default);

    /// <summary>
    /// Obtiene todas las relaciones de negocio activas de un rol con información de la compañía asociada
    /// </summary>
    Task<List<(CompaniaNegocio Negocio, Compania Compania)>> ObtenerPorRolConCompaniaAsync(
        Guid idCodigoRol, 
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Obtiene todas las relaciones de negocio activas con filtros opcionales (rol y Affinity) con información de la compañía asociada
    /// </summary>
    /// <param name="idCodigoRol">Filtro opcional por ID de código de rol</param>
    /// <param name="idAffinity">Filtro opcional por ID de Affinity</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Lista de relaciones de negocio activas con información de compañía</returns>
    Task<List<(CompaniaNegocio Negocio, Compania Compania)>> ObtenerConFiltrosOpcionalesAsync(
        Guid? idCodigoRol = null,
        int? idAffinity = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Obtiene una relación específica compañía-rol (sin compañía relacionada)
    /// </summary>
    Task<CompaniaNegocio?> ObtenerPorCompaniaYRolAsync(Guid idCompania, Guid idCodigoRol, CancellationToken cancellationToken = default);

    /// <summary>
    /// Obtiene una relación específica con tenant relacionado
    /// NOTA: idCompaniaRelacionada ahora representa IdTenant de otra CompaniaNegocio
    /// </summary>
    Task<CompaniaNegocio?> ObtenerPorCompaniaRelacionadaYRolAsync(
        Guid idCompania, 
        Guid idCompaniaRelacionada, 
        Guid idCodigoRol, 
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Obtiene todas las relaciones de negocio activas
    /// </summary>
    Task<List<CompaniaNegocio>> ObtenerActivasAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Agrega una nueva relación de negocio
    /// </summary>
    Task AgregarAsync(CompaniaNegocio companiaNegocio, CancellationToken cancellationToken = default);

    /// <summary>
    /// Actualiza una relación de negocio existente
    /// </summary>
    Task ActualizarAsync(CompaniaNegocio companiaNegocio, CancellationToken cancellationToken = default);

    /// <summary>
    /// Elimina una relación de negocio
    /// </summary>
    Task EliminarAsync(CompaniaNegocio companiaNegocio, CancellationToken cancellationToken = default);

    /// <summary>
    /// Verifica si existe una relación de negocio
    /// NOTA: El parámetro idCompania es realmente un IdTenant
    /// NOTA: idCompaniaRelacionada ahora representa IdTenant de otra CompaniaNegocio
    /// </summary>
    Task<bool> ExisteAsync(Guid idCompania, Guid idCodigoRol, Guid? idCompaniaRelacionada = null, CancellationToken cancellationToken = default);

    /// <summary>
    /// Obtiene toda la jerarquía de CompaniaNegocio y Compania desde un tenant raíz
    /// Carga todos los datos necesarios de una vez para evitar el problema N+1
    /// </summary>
    /// <param name="idTenantRaiz">IdTenant raíz desde donde comenzar la carga</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Diccionario con todos los CompaniaNegocio y Compania necesarios para construir la jerarquía</returns>
    Task<Dictionary<Guid, (CompaniaNegocio Negocio, Compania Compania)>> ObtenerJerarquiaCompletaAsync(
        Guid idTenantRaiz,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Obtiene toda la jerarquía usando LINQ con expansión en memoria
    /// Retorna los datos ordenados por nivel para facilitar la construcción del composite
    /// </summary>
    /// <param name="idTenantRaiz">IdTenant raíz desde donde comenzar la carga</param>
    /// <param name="idCodigoRol">Filtro opcional por ID de código de rol. Si se proporciona, solo se incluyen negocios con este rol en la jerarquía</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Lista de resultados ordenados por nivel con todos los datos necesarios</returns>
    Task<List<JerarquiaCompletaDto>> ObtenerJerarquiaCompletaRecursivaAsync(
        Guid idTenantRaiz,
        Guid? idCodigoRol = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Obtiene relaciones de negocio por rol con paginación usando LINQ
    /// Retorna solo los datos de la página solicitada y el total de registros
    /// La paginación se realiza en la base de datos usando Skip/Take
    /// </summary>
    /// <param name="opciones">Opciones de consulta con parámetros de paginación</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Tupla con lista de negocios paginados y total de registros</returns>
    Task<(List<JerarquiaCompletaDto> Negocios, int Total)> ObtenerJerarquiaPorRolConPaginacionAsync(
        ObtenerNegociosPorRolOpciones opciones,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Guarda los cambios pendientes
    /// </summary>
    Task<int> GuardarCambiosAsync(CancellationToken cancellationToken = default);
}
