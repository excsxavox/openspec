using Microsoft.Extensions.Logging;
using SaludSa.Ventas.Core.Certificado.Dominio.Repositorios;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace SaludSa.Ventas.Infraestructura.Clientes;

public class VentaRealizadaApiCliente : IVentaRealizadaApiCliente
{
    private readonly IVentasRealizadasRepositorio _repositorio;
    private readonly ILogger<VentaRealizadaApiCliente> _logger;

    public VentaRealizadaApiCliente(
        IVentasRealizadasRepositorio repositorio,
        ILogger<VentaRealizadaApiCliente> logger)
    {
        _repositorio = repositorio;
        _logger = logger;
    }

    public Task<IEnumerable<VentaRealizadaApiDto>> ObtenerAsync(
        int usuarioId,
        CancellationToken cancellationToken)
    {
        _logger.LogInformation(
            "Obteniendo ventas realizadas para usuario {UsuarioId} desde repositorio",
            usuarioId);

        return _repositorio.ObtenerRealizadasAsync(usuarioId, cancellationToken);
    }
}
