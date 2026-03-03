using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Puertos;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas;
using SaludSa.Ventas.Core.Certificado.Dominio.Repositorios;
using SaludSa.Ventas.Core.Certificado.Dominio.Servicios;
using SaludSa.Ventas.Core.Cliente.Dominio.Repositorios;
using Venta = SaludSa.Ventas.Core.Certificado.Entidades.Venta;

namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas.CasosDeUso;

/// <summary>
/// Caso de uso para consultar los sponsors (compañías) asociados a un cliente por su ID (client_id).
/// Incluye el sponsor del interviniente del cliente y los sponsors de las ventas donde participa.
/// </summary>
public class ConsultarSponsorsPorClienteCasoDeUso : IConsultarSponsorsPorClienteCasoDeUso
{
    private readonly IClienteRepositorio _clienteRepositorio;
    private readonly IVentaRepositorio _ventaRepositorio;
    private readonly IServicioCompania _servicioCompania;
    private readonly ILoggerPort _logger;

    /// <summary>
    /// Inicializa una nueva instancia de <see cref="ConsultarSponsorsPorClienteCasoDeUso"/>.
    /// </summary>
    public ConsultarSponsorsPorClienteCasoDeUso(
        IClienteRepositorio clienteRepositorio,
        IVentaRepositorio ventaRepositorio,
        IServicioCompania servicioCompania,
        ILoggerPort logger)
    {
        _clienteRepositorio = clienteRepositorio ?? throw new ArgumentNullException(nameof(clienteRepositorio));
        _ventaRepositorio = ventaRepositorio ?? throw new ArgumentNullException(nameof(ventaRepositorio));
        _servicioCompania = servicioCompania ?? throw new ArgumentNullException(nameof(servicioCompania));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <inheritdoc />
    public async Task<ConsultarSponsorsPorClienteResponse> EjecutarAsync(
        ConsultarSponsorsPorClienteRequest request,
        CancellationToken cancellationToken = default)
    {
        var idCliente = request.IdCliente;
        var idsCompania = new HashSet<Guid>();

        var clientesConInterviniente = await _clienteRepositorio.ObtenerPorIdsConIntervinienteAsync(
            new[] { idCliente },
            cancellationToken);
        var cliente = clientesConInterviniente.FirstOrDefault();
        if (cliente?.Interviniente != null)
        {
            idsCompania.Add(cliente.Interviniente.IdCompania);
        }

        var filtrosVentas = new ConsultarVentasFiltros(IdsClientes: new[] { idCliente });
        var ventas = await _ventaRepositorio.ConsultarTodosAsync(filtrosVentas, cancellationToken)
            ?? new List<Venta>();
        foreach (var v in ventas)
        {
            idsCompania.Add(v.IdCompania);
        }

        if (idsCompania.Count == 0)
        {
            return new ConsultarSponsorsPorClienteResponse { Sponsors = new List<SponsorSimpleDto>() };
        }

        var tareasNombres = idsCompania.Select(async idCompania =>
        {
            var nombre = await ObtenerNombreSponsorAsync(idCompania, cancellationToken);
            return (idCompania, nombre);
        });
        var nombresPorCompania = (await Task.WhenAll(tareasNombres))
            .ToDictionary(x => x.idCompania, x => x.nombre);

        var sponsors = idsCompania.Select(idCompania =>
        {
            var ventasSponsor = ventas.Where(v => v.IdCompania == idCompania).ToList();
            var titular = ventasSponsor.Count(v => v.IdClienteTipoTitular == idCliente);
            var contratante = ventasSponsor.Count(v => v.IdClienteTipoContratante == idCliente);
            var nombre = nombresPorCompania.GetValueOrDefault(idCompania)
                ?? $"Sponsor {idCompania.ToString().Substring(0, 8)}";
            return new SponsorSimpleDto
            {
                Id = idCompania.ToString(),
                Nombre = nombre,
                Titular = titular,
                Contratante = contratante,
                Total = titular + contratante
            };
        }).ToList();

        return new ConsultarSponsorsPorClienteResponse { Sponsors = sponsors };
    }

    private async Task<string> ObtenerNombreSponsorAsync(Guid idCompania, CancellationToken cancellationToken)
    {
        try
        {
            var resultado = await _servicioCompania.ObtenerNombreCompaniaAsync(idCompania, cancellationToken);
            if (resultado.EsExitoso && !string.IsNullOrWhiteSpace(resultado.Valor))
            {
                return resultado.Valor;
            }
        }
        catch (Exception ex)
        {
            _logger.Error(
                "Error al obtener nombre de compañía para sponsor; se usará fallback.",
                ex,
                new Dictionary<string, string> { { "IdCompania", idCompania.ToString() } });
        }

        return $"Sponsor {idCompania.ToString().Substring(0, 8)}";
    }
}
