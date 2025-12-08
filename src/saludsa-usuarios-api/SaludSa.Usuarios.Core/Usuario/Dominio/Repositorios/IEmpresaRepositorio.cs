using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Entidades;

namespace SaludSa.Usuarios.Nucleo.Usuario.Dominio.Repositorios;

/// <summary>
/// Repositorio para la entidad Empresa
/// </summary>
public interface IEmpresaRepositorio
{
    /// <summary>
    /// Obtiene una empresa por su ID
    /// </summary>
    Task<Empresa?> ObtenerPorIdAsync(Guid idEmpresa, CancellationToken cancellationToken = default);

    /// <summary>
    /// Obtiene una empresa por su NIT
    /// </summary>
    Task<Empresa?> ObtenerPorNitAsync(string nit, CancellationToken cancellationToken = default);

    /// <summary>
    /// Obtiene todas las empresas activas
    /// </summary>
    Task<List<Empresa>> ObtenerActivasAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Obtiene empresas con paginación
    /// </summary>
    Task<(List<Empresa> Empresas, int Total)> ObtenerConPaginacionAsync(
        int numeroPagina,
        int tamanoPagina,
        string? terminoBusqueda = null,
        bool? soloActivas = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Agrega una nueva empresa
    /// </summary>
    Task AgregarAsync(Empresa empresa, CancellationToken cancellationToken = default);

    /// <summary>
    /// Actualiza una empresa existente
    /// </summary>
    Task ActualizarAsync(Empresa empresa, CancellationToken cancellationToken = default);

    /// <summary>
    /// Elimina una empresa
    /// </summary>
    Task EliminarAsync(Empresa empresa, CancellationToken cancellationToken = default);

    /// <summary>
    /// Verifica si existe una empresa con el NIT especificado
    /// </summary>
    Task<bool> ExistePorNitAsync(string nit, CancellationToken cancellationToken = default);

    /// <summary>
    /// Guarda los cambios pendientes
    /// </summary>
    Task<int> GuardarCambiosAsync(CancellationToken cancellationToken = default);
}
