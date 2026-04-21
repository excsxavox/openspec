using SaludSa.Compartido.Aplicacion.Contratos;
using SaludSa.Perfil.Core.Aplicacion.Contratos;
using PerfilEntidad = SaludSa.Perfil.Core.Dominio.Entidades.Perfil;

namespace SaludSa.Perfil.Core.Puertos;

/// <summary>
/// Puerto para operaciones de repositorio relacionadas con Perfil
/// </summary>
public interface IRepositorioPerfil
{
    /// <summary>
    /// Consulta perfiles con paginación opcional y filtro por compañía
    /// </summary>
    /// <param name="idCompania">Filtro opcional por ID de compañía (si es null, retorna todos)</param>
    /// <param name="idComponenteUI">Filtro opcional por ID de componente UI. Si se proporciona, solo retorna perfiles que tengan este componente habilitado (activo)</param>
    /// <param name="pagina">Número de página (opcional, null si no hay paginación)</param>
    /// <param name="tamanoPagina">Tamaño de página (opcional, null si no hay paginación)</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Tupla con lista de perfiles y total de registros</returns>
    Task<(List<PerfilItemDto> datos, int totalRegistros)> ConsultarPerfilesAsync(
        Guid? idCompania = null,
        Guid? idComponenteUI = null,
        int? pagina = null,
        int? tamanoPagina = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Consulta todos los perfiles sin paginación (para exportación)
    /// </summary>
    /// <param name="idCompania">Filtro opcional por ID de compañía (si es null, retorna todos)</param>
    /// <param name="idComponenteUI">Filtro opcional por ID de componente UI. Si se proporciona, solo retorna perfiles que tengan este componente habilitado (activo)</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Lista completa de perfiles</returns>
    Task<List<PerfilItemDto>> ConsultarTodosLosPerfilesAsync(
        Guid? idCompania = null,
        Guid? idComponenteUI = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Busca perfiles con paginación opcional y filtros avanzados (compañía, nombre y estado activo)
    /// </summary>
    /// <param name="idCompania">Filtro opcional por ID de compañía (si es null, retorna todos)</param>
    /// <param name="nombre">Filtro opcional por nombre de perfil (búsqueda parcial, case-insensitive)</param>
    /// <param name="esActivo">Filtro opcional por estado activo (true = activos, false = inactivos, null = todos)</param>
    /// <param name="pagina">Número de página (opcional, null si no hay paginación)</param>
    /// <param name="tamanoPagina">Tamaño de página (opcional, null si no hay paginación)</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Tupla con lista de perfiles y total de registros</returns>
    Task<(List<PerfilItemDto> datos, int totalRegistros)> BuscarPerfilesAsync(
        Guid? idCompania = null,
        string? nombre = null,
        bool? esActivo = null,
        int? pagina = null,
        int? tamanoPagina = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Busca todos los perfiles sin paginación con filtros avanzados (compañía, nombre y estado activo)
    /// </summary>
    /// <param name="idCompania">Filtro opcional por ID de compañía (si es null, retorna todos)</param>
    /// <param name="nombre">Filtro opcional por nombre de perfil (búsqueda parcial, case-insensitive)</param>
    /// <param name="esActivo">Filtro opcional por estado activo (true = activos, false = inactivos, null = todos)</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Lista completa de perfiles</returns>
    Task<List<PerfilItemDto>> BuscarTodosLosPerfilesAsync(
        Guid? idCompania = null,
        string? nombre = null,
        bool? esActivo = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Obtiene un perfil por su ID incluyendo sus relaciones con ComponentesUI activos
    /// </summary>
    /// <param name="idPerfil">ID del perfil a obtener</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Perfil con sus componentes UI relacionados, o null si no existe</returns>
    Task<PerfilEntidad?> ObtenerPorIdConComponentesAsync(
        Guid idPerfil,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Verifica si existe un perfil con el código especificado
    /// </summary>
    /// <param name="codigoPerfil">Código del perfil a verificar</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>True si existe, False en caso contrario</returns>
    Task<bool> ExisteCodigoAsync(
        string codigoPerfil,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Verifica si existe un perfil con el nombre especificado para la compañía indicada
    /// </summary>
    /// <param name="nombrePerfil">Nombre del perfil a verificar (comparación case-insensitive)</param>
    /// <param name="idCompania">ID de la compañía para la cual verificar el nombre</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>True si existe, False en caso contrario</returns>
    Task<bool> ExisteNombreAsync(
        string nombrePerfil,
        Guid idCompania,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Verifica si existe otro perfil (diferente al especificado) con el nombre dado para una compañía.
    /// Útil para validar duplicados al actualizar un perfil.
    /// </summary>
    /// <param name="nombrePerfil">Nombre del perfil a verificar</param>
    /// <param name="idCompania">ID de la compañía a la que pertenece el perfil</param>
    /// <param name="idPerfilExcluir">ID del perfil a excluir de la búsqueda (el que se está actualizando)</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>True si existe otro perfil con el mismo nombre, False en caso contrario</returns>
    Task<bool> ExisteNombreParaOtroPerfilAsync(
        string nombrePerfil,
        Guid idCompania,
        Guid idPerfilExcluir,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Crea un nuevo perfil con sus componentes UI relacionados
    /// </summary>
    /// <param name="perfil">Perfil a crear</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Perfil creado</returns>
    Task<PerfilEntidad> CrearAsync(
        PerfilEntidad perfil,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Obtiene un perfil por su ID incluyendo TODOS sus componentes UI (activos e inactivos)
    /// </summary>
    /// <param name="idPerfil">ID del perfil a obtener</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Perfil con todos sus componentes UI relacionados, o null si no existe</returns>
    Task<PerfilEntidad?> ObtenerPorIdConTodosLosComponentesAsync(
        Guid idPerfil,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Actualiza solo las propiedades del perfil (sin relaciones)
    /// </summary>
    /// <param name="perfil">Perfil a actualizar</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Perfil actualizado</returns>
    Task<PerfilEntidad> ActualizarSoloPerfilAsync(
        PerfilEntidad perfil,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Guarda las relaciones PerfilComponenteUI (crea, actualiza o elimina según corresponda)
    /// </summary>
    /// <param name="perfil">Perfil con las relaciones a guardar</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    Task GuardarRelacionesComponentesAsync(
        PerfilEntidad perfil,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Actualiza el perfil y sus relaciones en una transacción de EF Core
    /// </summary>
    /// <param name="perfil">Perfil con las relaciones a guardar</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Perfil actualizado</returns>
    Task<PerfilEntidad> ActualizarConRelacionesEnTransaccionAsync(
        PerfilEntidad perfil,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Obtiene un perfil por su ID sin incluir relaciones (para evitar tracking de EF Core)
    /// </summary>
    /// <param name="idPerfil">ID del perfil a obtener</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Perfil sin relaciones, o null si no existe</returns>
    Task<PerfilEntidad?> ObtenerPorIdAsync(
        Guid idPerfil,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Obtiene el identificador y nombre de los perfiles indicados en una sola consulta (sin relaciones).
    /// </summary>
    /// <param name="idsPerfil">Identificadores de perfil (se ignoran vacíos; se deduplican en consulta).</param>
    /// <param name="cancellationToken">Token de cancelación.</param>
    /// <returns>Lista de pares id–nombre solo para filas existentes en base de datos.</returns>
    Task<List<(Guid IdPerfil, string NombrePerfil)>> ObtenerNombresPorIdsAsync(
        IReadOnlyList<Guid> idsPerfil,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Guarda solo el perfil (sin relaciones). Desvincula los componentes antes de guardar.
    /// </summary>
    /// <param name="perfil">Perfil a guardar</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    Task GuardarPerfilAsync(
        PerfilEntidad perfil,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Sincroniza los componentes UI del perfil comparando con la base de datos.
    /// Crea nuevos, actualiza existentes y elimina los que no están en la lista.
    /// </summary>
    /// <param name="perfil">Perfil con los componentes a sincronizar</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    Task SincronizarComponentesAsync(
        PerfilEntidad perfil,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Actualiza solo los datos básicos del perfil (nombre y descripción) sin modificar el IdCompania.
    /// </summary>
    /// <param name="idPerfil">ID del perfil a actualizar</param>
    /// <param name="nombrePerfil">Nuevo nombre del perfil</param>
    /// <param name="descripcionPerfil">Nueva descripción del perfil (puede ser null)</param>
    /// <param name="usuarioAuditoria">Usuario que realiza la actualización</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Perfil actualizado</returns>
    Task<PerfilEntidad> ActualizarDatosBasicosAsync(
        Guid idPerfil,
        string nombrePerfil,
        string? descripcionPerfil,
        string usuarioAuditoria,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Actualiza el estado del perfil (activo/inactivo) sin modificar otros campos.
    /// </summary>
    /// <param name="idPerfil">ID del perfil a actualizar</param>
    /// <param name="activo">True para activar, False para inactivar</param>
    /// <param name="usuarioAuditoria">Usuario que realiza la actualización</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Perfil actualizado</returns>
    Task<PerfilEntidad> ActualizarEstadoAsync(
        Guid idPerfil,
        bool activo,
        string usuarioAuditoria,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Actualiza el perfil completo: datos básicos, estado y componentes UI en una sola operación transaccional.
    /// </summary>
    /// <param name="idPerfil">ID del perfil a actualizar</param>
    /// <param name="nombrePerfil">Nuevo nombre del perfil</param>
    /// <param name="descripcionPerfil">Nueva descripción del perfil (puede ser null)</param>
    /// <param name="activo">Estado activo/inactivo</param>
    /// <param name="componentesUI">Lista de componentes UI con su visibilidad</param>
    /// <param name="usuarioAuditoria">Usuario que realiza la actualización</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Tupla con el perfil actualizado y estadísticas de componentes</returns>
    Task<(PerfilEntidad perfil, int componentesActivos, int componentesCreados, int componentesActualizados)> ActualizarPerfilCompletoAsync(
        Guid idPerfil,
        string nombrePerfil,
        string? descripcionPerfil,
        bool activo,
        List<(Guid idComponenteUI, bool esVisible)> componentesUI,
        string usuarioAuditoria,
        CancellationToken cancellationToken = default);
}

