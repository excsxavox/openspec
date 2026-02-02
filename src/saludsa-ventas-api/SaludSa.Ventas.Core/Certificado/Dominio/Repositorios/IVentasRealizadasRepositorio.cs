using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace SaludSa.Ventas.Core.Certificado.Dominio.Repositorios;

/// <summary>
/// Repositorio para operaciones de ventas realizadas
/// </summary>
public interface IVentasRealizadasRepositorio
{
    /// <summary>
    /// Obtiene las ventas realizadas de un usuario
    /// </summary>
    Task<IEnumerable<object>> ObtenerRealizadasAsync(
        int usuarioId,
        CancellationToken cancellationToken);
}