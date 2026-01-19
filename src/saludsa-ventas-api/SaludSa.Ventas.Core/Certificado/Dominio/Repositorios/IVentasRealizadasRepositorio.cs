using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace SaludSa.Ventas.Core.Certificado.Dominio.Repositorios;

public interface IVentasRealizadasRepositorio
{
    Task<IEnumerable<object>> ObtenerRealizadasAsync(
        int usuarioId,
        CancellationToken cancellationToken);
}