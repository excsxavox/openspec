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
        var validacion = ValidarRequest(request);
        if (validacion != null)
        {
            return validacion;
        }

        // Validar existencia y obtener método de pago
        var resultadoValidacion = await ValidarYObtenerMetodoPagoAsync(request, cancellationToken);
        if (resultadoValidacion.EsFallido)
        {
            return Resultado<ActualizarMetodoPagoClienteResponse>.Fallo(resultadoValidacion.Errores);
        }

        var metodoPagoParaActualizar = resultadoValidacion.Valor!;

        // Extraer últimos 4 dígitos desencriptando si es necesario
        var ultimos4Digitos = await ExtraerUltimos4DigitosAsync(request, cancellationToken);

        // Serializar información específica a JSON usando helper compartido con los últimos 4 dígitos
        string informacionMetodoPagoJson = MetodoPagoJsonHelper.SerializarInformacionMetodoPago(
            request.TarjetaCredito,
            request.TransferenciaBancaria,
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
            FechaModificacion = metodoPagoActualizado.FechaModificacion!.Value
        };

        return Resultado<ActualizarMetodoPagoClienteResponse>.Exito(response);
    }

    /// <summary>
    /// Valida los campos requeridos del request
    /// </summary>
    private static Resultado<ActualizarMetodoPagoClienteResponse>? ValidarRequest(ActualizarMetodoPagoClienteRequest request)
    {
        if (request.IdClientes == Guid.Empty)
        {
            return Resultado<ActualizarMetodoPagoClienteResponse>.Fallo(
                "El ID de cliente es requerido");
        }

        if (string.IsNullOrWhiteSpace(request.IdCatTipoMetodoPago))
        {
            return Resultado<ActualizarMetodoPagoClienteResponse>.Fallo(
                "El tipo de método de pago es requerido");
        }

        return null;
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
    /// Extrae los últimos 4 dígitos de tarjeta y cuenta desencriptando si es necesario
    /// </summary>
    private async Task<(string? Tarjeta, string? Cuenta)> ExtraerUltimos4DigitosAsync(
        ActualizarMetodoPagoClienteRequest request,
        CancellationToken cancellationToken)
    {
        string? ultimos4DigitosTarjeta = null;
        string? ultimos4DigitosCuenta = null;

        if (request.TarjetaCredito != null && !string.IsNullOrWhiteSpace(request.TarjetaCredito.NumeroTarjeta))
        {
            ultimos4DigitosTarjeta = await ExtraerUltimos4DigitosTarjetaAsync(
                request.TarjetaCredito.NumeroTarjeta, cancellationToken);
        }

        if (request.TransferenciaBancaria != null && !string.IsNullOrWhiteSpace(request.TransferenciaBancaria.NumeroCuenta))
        {
            ultimos4DigitosCuenta = await ExtraerUltimos4DigitosCuentaAsync(
                request.TransferenciaBancaria.NumeroCuenta, cancellationToken);
        }

        return (ultimos4DigitosTarjeta, ultimos4DigitosCuenta);
    }

    /// <summary>
    /// Extrae los últimos 4 dígitos de una tarjeta de crédito
    /// </summary>
    private async Task<string?> ExtraerUltimos4DigitosTarjetaAsync(
        string numeroTarjeta,
        CancellationToken cancellationToken)
    {
        try
        {
            // Desencriptar el número de tarjeta cifrado con RSA
            var numeroPlano = await _seguridadGrpcClient.DesencriptarRSAAsync(
                numeroTarjeta, cancellationToken);
            
            // Extraer los últimos 4 dígitos del número desencriptado
            return MetodoPagoJsonHelper.ExtraerUltimos4Digitos(numeroPlano);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, 
                "No se pudo desencriptar el número de tarjeta para extraer los últimos 4 dígitos. " +
                "Se intentará extraer del número cifrado directamente.");
            // Si falla la desencriptación, intentar extraer del número cifrado (puede no funcionar correctamente)
            return MetodoPagoJsonHelper.ExtraerUltimos4Digitos(numeroTarjeta);
        }
    }

    /// <summary>
    /// Extrae los últimos 4 dígitos de una cuenta bancaria
    /// </summary>
    private async Task<string?> ExtraerUltimos4DigitosCuentaAsync(
        string numeroCuenta,
        CancellationToken cancellationToken)
    {
        try
        {
            // Desencriptar el número de cuenta cifrado con RSA
            var numeroPlano = await _seguridadGrpcClient.DesencriptarRSAAsync(
                numeroCuenta, cancellationToken);
            
            // Extraer los últimos 4 dígitos del número desencriptado
            return MetodoPagoJsonHelper.ExtraerUltimos4Digitos(numeroPlano);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, 
                "No se pudo desencriptar el número de cuenta para extraer los últimos 4 dígitos. " +
                "Se intentará extraer del número cifrado directamente.");
            // Si falla la desencriptación, intentar extraer del número cifrado (puede no funcionar correctamente)
            return MetodoPagoJsonHelper.ExtraerUltimos4Digitos(numeroCuenta);
        }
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
