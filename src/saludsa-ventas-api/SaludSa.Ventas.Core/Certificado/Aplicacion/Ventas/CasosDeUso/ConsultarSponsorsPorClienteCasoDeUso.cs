using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Helpers;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Puertos;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas;
using SaludSa.Ventas.Core.Certificado.Dominio.Repositorios;
using SaludSa.Ventas.Core.Certificado.Dominio.Servicios;
using ClienteEntity = SaludSa.Ventas.Core.Cliente.Dominio.Entidades.Cliente;
using SaludSa.Ventas.Core.Cliente.Dominio.Repositorios;
using Venta = SaludSa.Ventas.Core.Certificado.Entidades.Venta;

namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas.CasosDeUso;

/// <summary>
/// Caso de uso para consultar los sponsors (compañías) asociados a un cliente por su ID (client_id) o por número de identificación.
/// Incluye el sponsor del interviniente del cliente y los sponsors de las ventas donde participa.
/// </summary>
public class ConsultarSponsorsPorClienteCasoDeUso : IConsultarSponsorsPorClienteCasoDeUso
{
    private readonly IClienteRepositorio _clienteRepositorio;
    private readonly IIntervinienteRepositorio _intervinienteRepositorio;
    private readonly IVentaRepositorio _ventaRepositorio;
    private readonly IServicioCompania _servicioCompania;
    private readonly ILoggerPort _logger;

    /// <summary>
    /// Inicializa una nueva instancia de <see cref="ConsultarSponsorsPorClienteCasoDeUso"/>.
    /// </summary>
    public ConsultarSponsorsPorClienteCasoDeUso(
        IClienteRepositorio clienteRepositorio,
        IIntervinienteRepositorio intervinienteRepositorio,
        IVentaRepositorio ventaRepositorio,
        IServicioCompania servicioCompania,
        ILoggerPort logger)
    {
        _clienteRepositorio = clienteRepositorio ?? throw new ArgumentNullException(nameof(clienteRepositorio));
        _intervinienteRepositorio = intervinienteRepositorio ?? throw new ArgumentNullException(nameof(intervinienteRepositorio));
        _ventaRepositorio = ventaRepositorio ?? throw new ArgumentNullException(nameof(ventaRepositorio));
        _servicioCompania = servicioCompania ?? throw new ArgumentNullException(nameof(servicioCompania));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <inheritdoc />
    public async Task<ConsultarSponsorsPorClienteResponse> EjecutarAsync(
        ConsultarSponsorsPorClienteRequest request,
        CancellationToken cancellationToken = default)
    {
        var idsClientes = await ResolverIdsClientesAsync(request, cancellationToken).ConfigureAwait(false);
        if (idsClientes == null || idsClientes.Count == 0)
        {
            return new ConsultarSponsorsPorClienteResponse { Sponsors = new List<SponsorSimpleDto>() };
        }

        var idsClientesSet = idsClientes.ToHashSet();
        var (idsCompania, clientesConInterviniente, ventas) = await RecolectarIdsCompaniaYVentasAsync(
            idsClientes, cancellationToken).ConfigureAwait(false);

        if (idsCompania.Count == 0)
        {
            return new ConsultarSponsorsPorClienteResponse { Sponsors = new List<SponsorSimpleDto>() };
        }

        var nombresPorCompania = await ObtenerNombresPorCompaniaAsync(idsCompania, cancellationToken).ConfigureAwait(false);
        var sponsors = ConstruirListaSponsors(
            idsCompania, ventas, idsClientesSet, clientesConInterviniente, nombresPorCompania);

        return new ConsultarSponsorsPorClienteResponse { Sponsors = sponsors };
    }

    private async Task<(HashSet<Guid> IdsCompania, IReadOnlyList<ClienteEntity> ClientesConInterviniente, IReadOnlyList<Venta> Ventas)> RecolectarIdsCompaniaYVentasAsync(
        List<Guid> idsClientes,
        CancellationToken cancellationToken)
    {
        var idsCompania = new HashSet<Guid>();
        var clientesConInterviniente = await _clienteRepositorio.ObtenerPorIdsConIntervinienteAsync(
            idsClientes, cancellationToken).ConfigureAwait(false);

        foreach (var c in clientesConInterviniente)
        {
            if (c?.Interviniente != null)
            {
                idsCompania.Add(c.Interviniente.IdCompania);
            }
        }

        var filtrosVentas = new ConsultarVentasFiltros(IdsClientes: idsClientes);
        var ventas = await _ventaRepositorio.ConsultarTodosAsync(filtrosVentas, cancellationToken)
            ?? new List<Venta>();
        foreach (var v in ventas)
        {
            idsCompania.Add(v.IdCompania);
        }

        return (idsCompania, clientesConInterviniente, ventas);
    }

    private async Task<IReadOnlyDictionary<Guid, string>> ObtenerNombresPorCompaniaAsync(
        HashSet<Guid> idsCompania,
        CancellationToken cancellationToken)
    {
        var tareasNombres = idsCompania.Select(async idCompania =>
        {
            var nombre = await ObtenerNombreSponsorAsync(idCompania, cancellationToken);
            return (idCompania, nombre);
        });
        return (await Task.WhenAll(tareasNombres)).ToDictionary(x => x.idCompania, x => x.nombre);
    }

    private static List<SponsorSimpleDto> ConstruirListaSponsors(
        HashSet<Guid> idsCompania,
        IReadOnlyList<Venta> ventas,
        HashSet<Guid> idsClientesSet,
        IReadOnlyList<ClienteEntity> clientesConInterviniente,
        IReadOnlyDictionary<Guid, string> nombresPorCompania)
    {
        return idsCompania.Select(idCompania =>
        {
            var ventasSponsor = ventas.Where(v => v.IdCompania == idCompania).ToList();
            var titular = ventasSponsor.Count(v => idsClientesSet.Contains(v.IdClienteTipoTitular));
            var contratante = ventasSponsor.Count(v => idsClientesSet.Contains(v.IdClienteTipoContratante));
            var nombre = nombresPorCompania.GetValueOrDefault(idCompania)
                ?? $"Sponsor {idCompania.ToString().Substring(0, 8)}";
            var idCliente = ResolverIdClienteParaSponsor(
                idCompania, ventasSponsor, idsClientesSet, clientesConInterviniente);

            return new SponsorSimpleDto
            {
                Id = idCompania.ToString(),
                Nombre = nombre,
                Titular = titular,
                Contratante = contratante,
                Total = titular + contratante,
                IdCliente = idCliente is { } g && g != Guid.Empty ? g : null
            };
        }).ToList();
    }

    private static Guid? ResolverIdClienteParaSponsor(
        Guid idCompania,
        List<Venta> ventasSponsor,
        HashSet<Guid> idsClientesSet,
        IReadOnlyList<ClienteEntity> clientesConInterviniente)
    {
        var idClienteFromVenta = ventasSponsor
            .Select(v => idsClientesSet.Contains(v.IdClienteTipoTitular) ? (Guid?)v.IdClienteTipoTitular : null)
            .FirstOrDefault(id => id.HasValue) ?? ventasSponsor
            .Select(v => idsClientesSet.Contains(v.IdClienteTipoContratante) ? (Guid?)v.IdClienteTipoContratante : null)
            .FirstOrDefault(id => id.HasValue);
        var idClienteFromInterviniente = clientesConInterviniente
            .Where(c => c?.Interviniente != null && c.Interviniente.IdCompania == idCompania)
            .Select(c => c!.IdClientes)
            .FirstOrDefault();
        return idClienteFromVenta ?? (idClienteFromInterviniente != Guid.Empty ? idClienteFromInterviniente : (Guid?)null);
    }

    /// <summary>
    /// Resuelve todos los IdClientes a partir de NumeroIdentificacion (vía todos los Intervinientes con esa cédula) o del IdCliente del request.
    /// Por número de identificación: busca en tabla Interviniente por NumeroIdentificacion, obtiene todos los IdIntervinientes,
    /// y para cada uno obtiene los Clientes asociados (IdClientes), para devolver la unión de todos.
    /// </summary>
    private async Task<List<Guid>?> ResolverIdsClientesAsync(
        ConsultarSponsorsPorClienteRequest request,
        CancellationToken cancellationToken)
    {
        if (!string.IsNullOrWhiteSpace(request.NumeroIdentificacion))
        {
            var cedula = request.NumeroIdentificacion.Trim();
            var filtrosIntervinientes = new ConsultarIntervinientesFiltros(NumeroIdentificacion: cedula);
            var intervinientes = await _intervinienteRepositorio.ConsultarTodosAsync(
                filtrosIntervinientes,
                cancellationToken).ConfigureAwait(false);

            var idsClientes = new List<Guid>();
            foreach (var interviniente in intervinientes.Where(i => i != null && i.Activo))
            {
                var filtrosCliente = new ConsultarClientesFiltros(IdInterviniente: interviniente!.IdIntervinientes);
                var clientes = await _clienteRepositorio.ConsultarTodosAsync(filtrosCliente, cancellationToken)
                    .ConfigureAwait(false);
                idsClientes.AddRange(VentaConsultaHelper.ObtenerIdsClientesActivos(clientes));
            }

            return idsClientes.Distinct().ToList();
        }

        if (request.IdCliente.HasValue && request.IdCliente.Value != Guid.Empty)
        {
            return new List<Guid> { request.IdCliente.Value };
        }

        return null;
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
