using System.Linq;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using SaludSa.Compartido.Dominio.Resultados;
using SaludSa.Compartido.Grpc.Clientes;
using SaludSa.Ventas.Core.Cliente.Aplicacion.MetodosPago;
using SaludSa.Ventas.Core.Cliente.Aplicacion.Puertos;
using SaludSa.Ventas.Core.Cliente.Dominio.Repositorios;
using SaludSa.Ventas.Core.Shared.Aplicacion.Helpers;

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

    private const string PROPOSITO_DATOS_FINANCIEROS = "SaludSa.DatosFinancieros";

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
        string numeroIdentificacion,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(numeroIdentificacion))
        {
            return Resultado<ConsultarMetodosPagoClienteResponse>.Fallo(
                "El número de identificación es requerido");
        }

        try
        {
            // 1. Buscar interviniente por número de identificación
            var interviniente = await _intervinienteRepositorio.ObtenerPorNumeroIdentificacionAsync(
                numeroIdentificacion.Trim(), cancellationToken);

            if (interviniente == null || !interviniente.Activo)
            {
                return Resultado<ConsultarMetodosPagoClienteResponse>.Fallo(
                    $"No se encontró un interviniente activo con el número de identificación {numeroIdentificacion}");
            }

            // 2. Buscar cliente por ID de interviniente
            var cliente = await _clienteRepositorio.ObtenerPorIdIntervinienteAsync(
                interviniente.IdIntervinientes, cancellationToken);

            if (cliente == null || !cliente.Activo)
            {
                return Resultado<ConsultarMetodosPagoClienteResponse>.Fallo(
                    $"No se encontró un cliente activo para la persona con cédula {numeroIdentificacion}");
            }

            // 3. Obtener métodos de pago del cliente
            var filtros = new ConsultarMetodosPagoClienteFiltros
            {
                IdClientes = cliente.IdClientes,
                Activo = true // Solo métodos de pago activos
            };

            var metodosPago = await _metodoPagoClienteRepositorio.ConsultarTodosAsync(filtros, cancellationToken);

            // 4. Mapear a DTOs con deserialización de información (async para descifrar números si es necesario)
            var metodosPagoDto = new List<MetodoPagoClienteDto>();
            foreach (var mp in metodosPago)
            {
                TarjetaCreditoClienteDto? tarjetaCredito = null;
                TransferenciaBancariaClienteDto? transferenciaBancaria = null;

                // Intentar deserializar la información del método de pago
                if (!string.IsNullOrWhiteSpace(mp.InformacionMetodoPago))
                {
                    try
                    {
                        // Intentar deserializar como tarjeta de crédito
                        var tarjetaInfo = JsonSerializer.Deserialize<JsonElement>(mp.InformacionMetodoPago);
                        if (tarjetaInfo.TryGetProperty("NumeroTarjeta", out _))
                        {
                            var tarjetaData = JsonSerializer.Deserialize<JsonElement>(mp.InformacionMetodoPago);
                            var numeroTarjetaCifrado = tarjetaData.GetProperty("NumeroTarjeta").GetString() ?? string.Empty;
                            
                            // Intentar obtener Ultimos4Digitos del JSON
                            var ultimos4 = tarjetaData.TryGetProperty("Ultimos4Digitos", out var ultimos4Prop) 
                                ? ultimos4Prop.GetString() ?? string.Empty
                                : string.Empty;
                            
                            // Si no existe Ultimos4Digitos, descifrar el número y extraerlos
                            if (string.IsNullOrEmpty(ultimos4) && !string.IsNullOrEmpty(numeroTarjetaCifrado))
                            {
                                ultimos4 = await ExtraerUltimos4DigitosDesdeNumeroCifradoAsync(
                                    numeroTarjetaCifrado, cancellationToken);
                            }
                            
                            tarjetaCredito = new TarjetaCreditoClienteDto
                            {
                                NumeroTarjeta = numeroTarjetaCifrado,
                                TitularTarjeta = tarjetaData.GetProperty("TitularTarjeta").GetString() ?? string.Empty,
                                FechaExpiracion = tarjetaData.GetProperty("FechaExpiracion").GetString() ?? string.Empty,
                                TipoTarjeta = tarjetaData.GetProperty("TipoTarjeta").GetString() ?? string.Empty,
                                Ultimos4Digitos = ultimos4
                            };
                        }
                        // Intentar deserializar como transferencia bancaria
                        else if (tarjetaInfo.TryGetProperty("NombreBanco", out _))
                        {
                            var transferenciaData = JsonSerializer.Deserialize<JsonElement>(mp.InformacionMetodoPago);
                            var numeroCuentaCifrado = transferenciaData.GetProperty("NumeroCuenta").GetString() ?? string.Empty;
                            
                            // Intentar obtener Ultimos4Digitos del JSON
                            var ultimos4Cuenta = transferenciaData.TryGetProperty("Ultimos4Digitos", out var ultimos4CuentaProp)
                                ? ultimos4CuentaProp.GetString() ?? string.Empty
                                : string.Empty;
                            
                            // Si no existe Ultimos4Digitos, descifrar el número y extraerlos
                            if (string.IsNullOrEmpty(ultimos4Cuenta) && !string.IsNullOrEmpty(numeroCuentaCifrado))
                            {
                                ultimos4Cuenta = await ExtraerUltimos4DigitosDesdeNumeroCifradoAsync(
                                    numeroCuentaCifrado, cancellationToken);
                            }
                            
                            transferenciaBancaria = new TransferenciaBancariaClienteDto
                            {
                                NombreBanco = transferenciaData.GetProperty("NombreBanco").GetString() ?? string.Empty,
                                NumeroCuenta = numeroCuentaCifrado,
                                TipoCuenta = transferenciaData.GetProperty("TipoCuenta").GetString() ?? string.Empty,
                                Ultimos4Digitos = ultimos4Cuenta
                            };
                        }
                    }
                    catch (Exception ex)
                    {
                        // Si falla la deserialización, se dejan como null
                        _logger.LogWarning(ex, "Error al deserializar información de método de pago {IdMetodoPago}", mp.IdMetodosPago);
                    }
                }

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
                numeroIdentificacion, ex.Message);
            return Resultado<ConsultarMetodosPagoClienteResponse>.Fallo(
                $"Error al obtener métodos de pago: {ex.Message}");
        }
    }

    /// <summary>
    /// Extrae los últimos 4 dígitos de un número cifrado con Data Protection
    /// </summary>
    private async Task<string> ExtraerUltimos4DigitosDesdeNumeroCifradoAsync(
        string numeroCifrado, 
        CancellationToken cancellationToken)
    {
        try
        {
            // Descifrar el número usando Data Protection
            var numeroPlano = await _seguridadGrpcClient.DesencriptarAsync(
                numeroCifrado, PROPOSITO_DATOS_FINANCIEROS, cancellationToken);
            
            // Extraer los últimos 4 dígitos
            return MetodoPagoJsonHelper.ExtraerUltimos4Digitos(numeroPlano);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "No se pudo descifrar el número para extraer los últimos 4 dígitos");
            return string.Empty;
        }
    }
}
