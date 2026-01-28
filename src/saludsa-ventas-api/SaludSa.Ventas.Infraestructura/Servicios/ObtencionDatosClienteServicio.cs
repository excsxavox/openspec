using SaludSa.Ventas.Core.Certificado.Aplicacion.Contratos;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Servicios;
using SaludSa.Ventas.Infraestructura.Servicios.Dependencias;

namespace SaludSa.Ventas.Infraestructura.Servicios;

/// <summary>
/// Implementación del servicio para obtener datos de cliente
/// </summary>
public class ObtencionDatosClienteServicio : IObtencionDatosClienteServicio
{
    private readonly DependenciasRepositoriosVenta _repositorios;

    public ObtencionDatosClienteServicio(DependenciasRepositoriosVenta repositorios)
    {
        _repositorios = repositorios ?? throw new ArgumentNullException(nameof(repositorios));
    }

    public async Task<DatosCliente> ObtenerDatosClienteAsync(Guid idCliente, CancellationToken cancellationToken = default)
    {
        var cliente = await _repositorios.ClienteRepositorio.ObtenerPorIdAsync(idCliente, cancellationToken);
        if (cliente == null)
        {
            throw new InvalidOperationException($"No se encontró el cliente con ID {idCliente}");
        }

        var interviniente = await _repositorios.IntervinienteRepositorio.ObtenerPorIdAsync(
            cliente.IdIntervinientes, cancellationToken);
        if (interviniente == null)
        {
            throw new InvalidOperationException($"No se encontró el interviniente con ID {cliente.IdIntervinientes}");
        }

        var nombresCompletos = !string.IsNullOrWhiteSpace(interviniente.Nombres) ||
                              !string.IsNullOrWhiteSpace(interviniente.Apellidos)
            ? $"{interviniente.Nombres} {interviniente.Apellidos}".Trim()
            : interviniente.RazonSocial;

        return new DatosCliente
        {
            Nombres = interviniente.Nombres,
            Apellidos = interviniente.Apellidos,
            NombresCompletos = nombresCompletos,
            NumeroIdentificacion = interviniente.NumeroIdentificacion,
            TipoIdentificacion = interviniente.IdCatTipoIdentificacion,
            TipoIdentificacion2 = interviniente.IdCatTipoIdentificacion,
            FechaNacimiento = cliente.FechaNacimiento
        };
    }
}
