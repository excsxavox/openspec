using SaludSa.Ventas.Core.Certificado.Entidades;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace SaludSa.Ventas.Core.Certificado.Dominio.Repositorios;

public interface IMetodoPagoRepositorio
{
    Task<IEnumerable<MetodoPago>> ObtenerPorClienteAsync(
        int clienteId,
        CancellationToken cancellationToken);

    Task<MetodoPago> AgregarAsync(
        MetodoPago metodoPago,
        CancellationToken cancellationToken);
}
