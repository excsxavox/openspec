using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using SaludSa.Ventas.Core.Cliente.Aplicacion.MetodosPago;
using SaludSa.Ventas.Core.Cliente.Aplicacion.Puertos;
using SaludSa.Ventas.Core.Cliente.Dominio.Repositorios;
using SaludSa.Compartido.Dominio.Resultados;
using SaludSa.Compartido.Grpc.Clientes;
using SaludSa.Ventas.Core.Shared.Aplicacion.Helpers;
using static SaludSa.Ventas.Core.Shared.Aplicacion.Helpers.MetodoPagoDeserializacionHelper;

namespace SaludSa.Ventas.Core.Cliente.Aplicacion.CasosDeUso;

public class ConsultarMetodosPagoClienteCasoDeUso : IConsultarMetodosPagoClienteCasoDeUso
{
    private readonly IMetodoPagoClienteRepositorio _repositorio;
    private readonly ISeguridadGrpcClient _seguridadGrpcClient;
    private readonly ILogger<ConsultarMetodosPagoClienteCasoDeUso> _logger;


    public ConsultarMetodosPagoClienteCasoDeUso(
        IMetodoPagoClienteRepositorio repositorio,
        ISeguridadGrpcClient seguridadGrpcClient,
        ILogger<ConsultarMetodosPagoClienteCasoDeUso> logger)
    {
        _repositorio = repositorio ?? throw new System.ArgumentNullException(nameof(repositorio));
        _seguridadGrpcClient = seguridadGrpcClient ?? throw new System.ArgumentNullException(nameof(seguridadGrpcClient));
        _logger = logger ?? throw new System.ArgumentNullException(nameof(logger));
    }

    public async Task<Resultado<ConsultarMetodosPagoClienteResponse>> EjecutarAsync(
        ConsultarMetodosPagoClienteRequest request,
        CancellationToken cancellationToken = default)
    {
        var filtros = new ConsultarMetodosPagoClienteFiltros
        {
            IdClientes = request.IdClientes,
            IdCatTipoMetodoPago = request.IdCatTipoMetodoPago,
            Activo = request.Activo
        };

        var metodosPago = await _repositorio.ConsultarTodosAsync(filtros, cancellationToken);

        // Mapear a DTOs con deserialización de información (async para descifrar números si es necesario)
        var metodosPagoDto = new List<MetodoPagoClienteDto>();
        foreach (var mp in metodosPago)
        {
            var (tarjetaCredito, transferenciaBancaria) = await DeserializarInformacionMetodoPagoAsync(
                mp, _seguridadGrpcClient, _logger, cancellationToken);

            metodosPagoDto.Add(new MetodoPagoClienteDto
            {
                IdMetodosPago = mp.IdMetodosPago,
                IdClientes = mp.IdClientes,
                IdCatTipoMetodoPago = mp.IdCatTipoMetodoPago,
                InformacionMetodoPago = mp.InformacionMetodoPago,
                Observaciones = mp.Observaciones,
                Activo = mp.Activo,
                FechaCreacion = mp.FechaCreacion,
                TarjetaCredito = tarjetaCredito,
                TransferenciaBancaria = transferenciaBancaria
            });
        }

        var response = new ConsultarMetodosPagoClienteResponse
        {
            MetodosPago = metodosPagoDto
        };

        return Resultado<ConsultarMetodosPagoClienteResponse>.Exito(response);
    }

}
