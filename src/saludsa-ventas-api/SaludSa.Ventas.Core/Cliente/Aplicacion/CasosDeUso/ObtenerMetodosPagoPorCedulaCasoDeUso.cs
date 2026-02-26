using System.Linq;
using Microsoft.Extensions.Logging;
using SaludSa.Compartido.Dominio.Resultados;
using SaludSa.Compartido.Grpc.Clientes;
using SaludSa.Ventas.Core.Cliente.Aplicacion.MetodosPago;
using SaludSa.Ventas.Core.Cliente.Aplicacion.Puertos;
using SaludSa.Ventas.Core.Cliente.Dominio.Entidades;
using SaludSa.Ventas.Core.Cliente.Dominio.Repositorios;
using SaludSa.Ventas.Core.Shared.Aplicacion.Helpers;
using static SaludSa.Ventas.Core.Shared.Aplicacion.Helpers.MetodoPagoDeserializacionHelper;

namespace SaludSa.Ventas.Core.Cliente.Aplicacion.CasosDeUso;

/// <summary>
/// Caso de uso para obtener métodos de pago de un cliente por número de identificación (cédula)
/// </summary>
public class ObtenerMetodosPagoPorCedulaCasoDeUso : IObtenerMetodosPagoPorCedulaCasoDeUso
{
    private readonly IIntervinienteRepositorio _intervinienteRepositorio;
    private readonly IClienteRepositorio _clienteRepositorio;
    private readonly IMetodoPagoClienteRepositorio _metodoPagoClienteRepositorio;
    private readonly ISeguridadGrpcClient _seguridadGrpcClient;
    private readonly ILogger<ObtenerMetodosPagoPorCedulaCasoDeUso> _logger;


    public ObtenerMetodosPagoPorCedulaCasoDeUso(
        IIntervinienteRepositorio intervinienteRepositorio,
        IClienteRepositorio clienteRepositorio,
        IMetodoPagoClienteRepositorio metodoPagoClienteRepositorio,
        ISeguridadGrpcClient seguridadGrpcClient,
        ILogger<ObtenerMetodosPagoPorCedulaCasoDeUso> logger)
    {
        _intervinienteRepositorio = intervinienteRepositorio ?? throw new ArgumentNullException(nameof(intervinienteRepositorio));
        _clienteRepositorio = clienteRepositorio ?? throw new ArgumentNullException(nameof(clienteRepositorio));
        _metodoPagoClienteRepositorio = metodoPagoClienteRepositorio ?? throw new ArgumentNullException(nameof(metodoPagoClienteRepositorio));
        _seguridadGrpcClient = seguridadGrpcClient ?? throw new ArgumentNullException(nameof(seguridadGrpcClient));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    public async Task<Resultado<ConsultarMetodosPagoClienteResponse>> EjecutarAsync(
        ObtenerMetodosPagoPorCedulaRequest request,
        CancellationToken cancellationToken = default)
    {
        if (request == null)
        {
            return Resultado<ConsultarMetodosPagoClienteResponse>.Fallo(
                "La solicitud es requerida");
        }

        if (string.IsNullOrWhiteSpace(request.NumeroIdentificacion))
        {
            return Resultado<ConsultarMetodosPagoClienteResponse>.Fallo(
                "El número de identificación es requerido");
        }

        if (request.IdCompania == Guid.Empty)
        {
            return Resultado<ConsultarMetodosPagoClienteResponse>.Fallo(
                "El ID de compañía es requerido");
        }

        try
        {
            // 1. Buscar interviniente por número de identificación y compañía (solo de esa compañía)
            var interviniente = await _intervinienteRepositorio
                .ObtenerPorNumeroIdentificacionYCompaniaIncluyendoInactivosAsync(
                    request.NumeroIdentificacion.Trim(),
                    request.IdCompania,
                    cancellationToken);

            if (interviniente == null || !interviniente.Activo)
            {
                return Resultado<ConsultarMetodosPagoClienteResponse>.Fallo(
                    $"No se encontró un interviniente activo con el número de identificación {request.NumeroIdentificacion} en la compañía indicada");
            }

            // 2. Buscar todos los clientes activos del interviniente (puede haber más de uno)
            var filtrosCliente = new ConsultarClientesFiltros(IdInterviniente: interviniente.IdIntervinientes);
            var clientes = await _clienteRepositorio.ConsultarTodosAsync(filtrosCliente, cancellationToken);

            if (clientes == null || clientes.Count == 0)
            {
                return Resultado<ConsultarMetodosPagoClienteResponse>.Fallo(
                    $"No se encontró un cliente activo para la persona con cédula {request.NumeroIdentificacion} en la compañía indicada");
            }

            // 3. Obtener métodos de pago de todos los clientes del interviniente
            var metodosPago = new List<MetodoPagoCliente>();
            foreach (var cliente in clientes)
            {
                var filtrosMetodoPago = new ConsultarMetodosPagoClienteFiltros
                {
                    IdClientes = cliente.IdClientes,
                    Activo = true // Solo métodos de pago activos
                };
                var metodosDeEsteCliente = await _metodoPagoClienteRepositorio.ConsultarTodosAsync(
                    filtrosMetodoPago, cancellationToken);
                metodosPago.AddRange(metodosDeEsteCliente);
            }

            // Ordenar por fecha de creación descendente (más recientes primero)
            metodosPago = metodosPago.OrderByDescending(mp => mp.FechaCreacion).ToList();

            // 4. Mapear a DTOs con deserialización de información (async para descifrar números si es necesario)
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
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al obtener métodos de pago por cédula {Cedula}: {Mensaje}",
                request.NumeroIdentificacion, ex.Message);
            return Resultado<ConsultarMetodosPagoClienteResponse>.Fallo(
                $"Error al obtener métodos de pago: {ex.Message}");
        }
    }

}
