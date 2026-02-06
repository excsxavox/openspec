using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using SaludSa.Compartido.Grpc.Clientes;
using SaludSa.Compartido.Dominio.Resultados;
using SaludSa.Ventas.Core.Cliente.Aplicacion.MetodosPago;
using SaludSa.Ventas.Core.Cliente.Aplicacion.Puertos;
using SaludSa.Ventas.Core.Cliente.Dominio.Repositorios;
using SaludSa.Ventas.Core.Shared.Aplicacion.Helpers;
using static SaludSa.Ventas.Core.Shared.Aplicacion.Helpers.MetodoPagoDesencriptacionHelper;
using static SaludSa.Ventas.Core.Shared.Aplicacion.Helpers.MetodoPagoValidacionHelper;

namespace SaludSa.Ventas.Core.Cliente.Aplicacion.CasosDeUso;

public class ActualizarMetodoPagoClienteCasoDeUso : IActualizarMetodoPagoClienteCasoDeUso
{
    private readonly IMetodoPagoClienteRepositorio _repositorio;
    private readonly ISeguridadGrpcClient _seguridadGrpcClient;
    private readonly ILogger<ActualizarMetodoPagoClienteCasoDeUso> _logger;

    public ActualizarMetodoPagoClienteCasoDeUso(
        IMetodoPagoClienteRepositorio repositorio,
        ISeguridadGrpcClient seguridadGrpcClient,
        ILogger<ActualizarMetodoPagoClienteCasoDeUso> logger)
    {
        _repositorio = repositorio ?? throw new ArgumentNullException(nameof(repositorio));
        _seguridadGrpcClient = seguridadGrpcClient ?? throw new ArgumentNullException(nameof(seguridadGrpcClient));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    public async Task<Resultado<ActualizarMetodoPagoClienteResponse>> EjecutarAsync(
        ActualizarMetodoPagoClienteRequest request,
        string usuarioAuditoria,
        CancellationToken cancellationToken = default)
    {
        try
        {
            return await ProcesarActualizacionAsync(request, usuarioAuditoria, cancellationToken);
        }
        catch (Exception ex)
        {
            return ManejarError(ex);
        }
    }

    /// <summary>
    /// Procesa la actualización del método de pago
    /// </summary>
    private async Task<Resultado<ActualizarMetodoPagoClienteResponse>> ProcesarActualizacionAsync(
        ActualizarMetodoPagoClienteRequest request,
        string usuarioAuditoria,
        CancellationToken cancellationToken)
    {
        // Validaciones
        var errorValidacion = ValidarRequestActualizar(request);
        if (errorValidacion != null)
        {
            return Resultado<ActualizarMetodoPagoClienteResponse>.Fallo(errorValidacion);
        }

        // Validar existencia y obtener método de pago
        var resultadoValidacion = await ValidarYObtenerMetodoPagoAsync(request, cancellationToken);
        if (resultadoValidacion.EsFallido)
        {
            return Resultado<ActualizarMetodoPagoClienteResponse>.Fallo(resultadoValidacion.Errores);
        }

        var metodoPagoParaActualizar = resultadoValidacion.Valor!;

        // Extraer últimos 4 dígitos desencriptando si es necesario
        var ultimos4Digitos = await ExtraerUltimos4DigitosAsync(
            request.TarjetaCredito,
            request.TransferenciaBancaria,
            _seguridadGrpcClient,
            _logger,
            cancellationToken);

        // Serializar información específica a JSON usando helper compartido con los últimos 4 dígitos
        string informacionMetodoPagoJson = MetodoPagoJsonHelper.SerializarInformacionMetodoPago(
            request.TarjetaCredito,
            request.TransferenciaBancaria,
            request.IdCatTipoMetodoPago,
            ultimos4Digitos.Tarjeta,
            ultimos4Digitos.Cuenta);

        // Actualizar propiedades
        ActualizarPropiedadesMetodoPago(metodoPagoParaActualizar, request, informacionMetodoPagoJson, usuarioAuditoria);

        // Guardar cambios
        var metodoPagoActualizado = await _repositorio.ActualizarAsync(metodoPagoParaActualizar, cancellationToken);

        return CrearRespuestaExito(metodoPagoActualizado);
    }

    /// <summary>
    /// Maneja los errores durante la actualización
    /// </summary>
    private Resultado<ActualizarMetodoPagoClienteResponse> ManejarError(Exception ex)
    {
        if (_logger.IsEnabled(LogLevel.Error))
        {
            _logger.LogError(ex, "Error al actualizar método de pago de cliente: {Mensaje}", ex.Message);
        }
        return Resultado<ActualizarMetodoPagoClienteResponse>.Fallo(
            $"Error al actualizar método de pago de cliente: {ex.Message}");
    }

    /// <summary>
    /// Crea la respuesta exitosa con los datos del método de pago actualizado
    /// </summary>
    private static Resultado<ActualizarMetodoPagoClienteResponse> CrearRespuestaExito(
        Dominio.Entidades.MetodoPagoCliente metodoPagoActualizado)
    {
        var response = new ActualizarMetodoPagoClienteResponse
        {
            IdMetodosPago = metodoPagoActualizado.IdMetodosPago,
            FechaModificacion = metodoPagoActualizado.FechaModificacion ?? DateTime.UtcNow
        };

        return Resultado<ActualizarMetodoPagoClienteResponse>.Exito(response);
    }


    /// <summary>
    /// Valida la existencia del método de pago y lo obtiene con tracking
    /// </summary>
    private async Task<Resultado<Dominio.Entidades.MetodoPagoCliente>> ValidarYObtenerMetodoPagoAsync(
        ActualizarMetodoPagoClienteRequest request,
        CancellationToken cancellationToken)
    {
        // Validar existencia primero (sin tracking)
        var metodoPagoExistente = await _repositorio.ObtenerPorIdAsync(
            request.IdMetodosPago,
            cancellationToken);

        if (metodoPagoExistente == null)
        {
            return Resultado<Dominio.Entidades.MetodoPagoCliente>.Fallo(
                $"No se encontró el método de pago con ID {request.IdMetodosPago}");
        }

        if (!metodoPagoExistente.Activo)
        {
            return Resultado<Dominio.Entidades.MetodoPagoCliente>.Fallo(
                "No se puede actualizar un método de pago inactivo");
        }

        // Obtener con tracking para actualizar
        var metodoPagoParaActualizar = await _repositorio.ObtenerPorIdConTrackingAsync(
            request.IdMetodosPago,
            cancellationToken);

        if (metodoPagoParaActualizar == null)
        {
            return Resultado<Dominio.Entidades.MetodoPagoCliente>.Fallo(
                $"No se encontró el método de pago con ID {request.IdMetodosPago}");
        }

        return Resultado<Dominio.Entidades.MetodoPagoCliente>.Exito(metodoPagoParaActualizar);
    }


    /// <summary>
    /// Actualiza las propiedades del método de pago
    /// </summary>
    private static void ActualizarPropiedadesMetodoPago(
        Dominio.Entidades.MetodoPagoCliente metodoPago,
        ActualizarMetodoPagoClienteRequest request,
        string informacionMetodoPagoJson,
        string usuarioAuditoria)
    {
        metodoPago.IdCatTipoMetodoPago = request.IdCatTipoMetodoPago;
        metodoPago.InformacionMetodoPago = informacionMetodoPagoJson;
        metodoPago.Observaciones = request.Observaciones;
        metodoPago.FechaModificacion = DateTime.UtcNow;
        metodoPago.UsuarioModificacion = usuarioAuditoria;
    }
}
