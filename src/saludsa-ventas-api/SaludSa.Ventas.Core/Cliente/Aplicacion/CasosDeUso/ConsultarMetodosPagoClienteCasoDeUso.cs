using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using SaludSa.Ventas.Core.Cliente.Aplicacion.MetodosPago;
using SaludSa.Ventas.Core.Cliente.Aplicacion.Puertos;
using SaludSa.Ventas.Core.Cliente.Dominio.Repositorios;
using SaludSa.Compartido.Dominio.Resultados;
using SaludSa.Compartido.Grpc.Clientes;
using SaludSa.Ventas.Core.Shared.Aplicacion.Helpers;

namespace SaludSa.Ventas.Core.Cliente.Aplicacion.CasosDeUso;

public class ConsultarMetodosPagoClienteCasoDeUso : IConsultarMetodosPagoClienteCasoDeUso
{
    private readonly IMetodoPagoClienteRepositorio _repositorio;
    private readonly ISeguridadGrpcClient _seguridadGrpcClient;
    private readonly ILogger<ConsultarMetodosPagoClienteCasoDeUso> _logger;

    private const string PROPOSITO_DATOS_FINANCIEROS = "SaludSa.DatosFinancieros";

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
                mp, cancellationToken);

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

    private async Task<(TarjetaCreditoClienteDto?, TransferenciaBancariaClienteDto?)> DeserializarInformacionMetodoPagoAsync(
        SaludSa.Ventas.Core.Cliente.Dominio.Entidades.MetodoPagoCliente metodoPago,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(metodoPago.InformacionMetodoPago))
        {
            return (null, null);
        }

        try
        {
            var tarjetaInfo = JsonSerializer.Deserialize<JsonElement>(metodoPago.InformacionMetodoPago);
            if (tarjetaInfo.TryGetProperty("NumeroTarjeta", out _))
            {
                var tarjetaCredito = await DeserializarTarjetaCreditoAsync(metodoPago.InformacionMetodoPago, cancellationToken);
                return (tarjetaCredito, null);
            }

            if (tarjetaInfo.TryGetProperty("NombreBanco", out _))
            {
                var transferenciaBancaria = await DeserializarTransferenciaBancariaAsync(metodoPago.InformacionMetodoPago, cancellationToken);
                return (null, transferenciaBancaria);
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Error al deserializar información de método de pago {IdMetodoPago}", metodoPago.IdMetodosPago);
        }

        return (null, null);
    }

    private async Task<TarjetaCreditoClienteDto> DeserializarTarjetaCreditoAsync(
        string informacionMetodoPago,
        CancellationToken cancellationToken)
    {
        var tarjetaData = JsonSerializer.Deserialize<JsonElement>(informacionMetodoPago);
        var numeroTarjetaCifrado = tarjetaData.GetProperty("NumeroTarjeta").GetString() ?? string.Empty;

        var ultimos4 = tarjetaData.TryGetProperty("Ultimos4Digitos", out var ultimos4Prop)
            ? ultimos4Prop.GetString() ?? string.Empty
            : string.Empty;

        if (string.IsNullOrEmpty(ultimos4) && !string.IsNullOrEmpty(numeroTarjetaCifrado))
        {
            ultimos4 = await ExtraerUltimos4DigitosDesdeNumeroCifradoAsync(numeroTarjetaCifrado, cancellationToken);
        }

        return new TarjetaCreditoClienteDto
        {
            NumeroTarjeta = numeroTarjetaCifrado,
            TitularTarjeta = tarjetaData.GetProperty("TitularTarjeta").GetString() ?? string.Empty,
            FechaExpiracion = tarjetaData.GetProperty("FechaExpiracion").GetString() ?? string.Empty,
            TipoTarjeta = tarjetaData.GetProperty("TipoTarjeta").GetString() ?? string.Empty,
            Ultimos4Digitos = ultimos4
        };
    }

    private async Task<TransferenciaBancariaClienteDto> DeserializarTransferenciaBancariaAsync(
        string informacionMetodoPago,
        CancellationToken cancellationToken)
    {
        var transferenciaData = JsonSerializer.Deserialize<JsonElement>(informacionMetodoPago);
        var numeroCuentaCifrado = transferenciaData.GetProperty("NumeroCuenta").GetString() ?? string.Empty;

        var ultimos4Cuenta = transferenciaData.TryGetProperty("Ultimos4Digitos", out var ultimos4CuentaProp)
            ? ultimos4CuentaProp.GetString() ?? string.Empty
            : string.Empty;

        if (string.IsNullOrEmpty(ultimos4Cuenta) && !string.IsNullOrEmpty(numeroCuentaCifrado))
        {
            ultimos4Cuenta = await ExtraerUltimos4DigitosDesdeNumeroCifradoAsync(numeroCuentaCifrado, cancellationToken);
        }

        return new TransferenciaBancariaClienteDto
        {
            NombreBanco = transferenciaData.GetProperty("NombreBanco").GetString() ?? string.Empty,
            NumeroCuenta = numeroCuentaCifrado,
            TipoCuenta = transferenciaData.GetProperty("TipoCuenta").GetString() ?? string.Empty,
            Ultimos4Digitos = ultimos4Cuenta
        };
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
