using System.Text.Json;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Servicios;
using SaludSa.Ventas.Core.Certificado.Entidades;
using SaludSa.Ventas.Core.Cliente.Dominio.Entidades;
using SaludSa.Ventas.Core.Cliente.Dominio.Repositorios;
using SaludSa.Ventas.Core.Shared.Aplicacion.MetodosPago;
using SaludSa.Ventas.Infraestructura.Servicios.Dependencias;
using ClavesLoggingInfra = SaludSa.Ventas.Infraestructura.Constantes.ClavesLogging;
using ClavesJsonInfra = SaludSa.Ventas.Infraestructura.Constantes.ClavesJson;

namespace SaludSa.Ventas.Infraestructura.Servicios;

/// <summary>
/// Implementación del servicio para obtener y procesar métodos de pago
/// </summary>
public class ObtencionMetodosPagoServicio : IObtencionMetodosPagoServicio
{
    private readonly DependenciasRepositoriosVenta _repositorios;

    public ObtencionMetodosPagoServicio(DependenciasRepositoriosVenta repositorios)
    {
        _repositorios = repositorios ?? throw new ArgumentNullException(nameof(repositorios));
    }

    public async Task<List<MetodoPagoCliente>> ObtenerMetodosPagoAsync(Venta venta, CancellationToken cancellationToken = default)
    {
        var metodosPagoDesdeJson = await ObtenerMetodosPagoDesdeJsonAsync(venta, cancellationToken);
        if (metodosPagoDesdeJson != null && metodosPagoDesdeJson.Count > 0)
        {
            return metodosPagoDesdeJson;
        }

        return await ObtenerMetodosPagoDelClienteAsync(venta, cancellationToken);
    }

    public (long idTipoPago, string? tipoCuenta, string? numeroCuenta, int? idAffinity) ExtraerDatosMetodoPago(MetodoPagoCliente? metodoPago)
    {
        if (metodoPago == null || string.IsNullOrWhiteSpace(metodoPago.InformacionMetodoPago))
        {
            return (1, null, null, null);
        }

        try
        {
            using var doc = JsonDocument.Parse(metodoPago.InformacionMetodoPago);
            var root = doc.RootElement;

            // Si existe estructura con "payload", extraer datos desde ahí
            JsonElement elementoParaExtraer = root;
            if (root.TryGetProperty("payload", out var payloadElement) && payloadElement.ValueKind == JsonValueKind.Object)
            {
                elementoParaExtraer = payloadElement;
            }

            var idTipoPago = ExtraerIdTipoPago(elementoParaExtraer);
            var (tipoCuenta, numeroCuenta) = ExtraerDatosCuenta(elementoParaExtraer);
            var idAffinity = ExtraerIdAffinity(elementoParaExtraer);

            return (idTipoPago, tipoCuenta, numeroCuenta, idAffinity);
        }
        catch (JsonException)
        {
            return (1, null, null, null);
        }
    }

    private async Task<List<MetodoPagoCliente>?> ObtenerMetodosPagoDesdeJsonAsync(Venta venta, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(venta.IdMetodosPago))
        {
            return null;
        }

        try
        {
            var idsMetodosPago = JsonSerializer.Deserialize<List<Guid>>(venta.IdMetodosPago);
            if (idsMetodosPago == null || idsMetodosPago.Count == 0)
            {
                return null;
            }

            var metodosPagoEncontrados = new List<MetodoPagoCliente>();
            foreach (var idMetodoPago in idsMetodosPago)
            {
                var metodoPago = await _repositorios.MetodoPagoClienteRepositorio.ObtenerPorIdAsync(idMetodoPago, cancellationToken);
                
                if (EsMetodoPagoValido(metodoPago, venta))
                {
                    metodosPagoEncontrados.Add(metodoPago!);
                }
            }

            return metodosPagoEncontrados.Count > 0 ? metodosPagoEncontrados : null;
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private static bool EsMetodoPagoValido(MetodoPagoCliente? metodoPago, Venta venta)
    {
        return metodoPago != null && 
               (metodoPago.IdClientes == venta.IdClienteTipoContratante || 
                metodoPago.IdClientes == venta.IdClienteTipoTitular);
    }

    private async Task<List<MetodoPagoCliente>> ObtenerMetodosPagoDelClienteAsync(Venta venta, CancellationToken cancellationToken)
    {
        var metodosPago = await BuscarMetodosPagoPorClienteAsync(venta.IdClienteTipoContratante, cancellationToken);

        if (metodosPago.Count == 0 && venta.IdClienteTipoContratante != venta.IdClienteTipoTitular)
        {
            metodosPago = await BuscarMetodosPagoPorClienteAsync(venta.IdClienteTipoTitular, cancellationToken);
        }

        return metodosPago;
    }

    private async Task<List<MetodoPagoCliente>> BuscarMetodosPagoPorClienteAsync(Guid idCliente, CancellationToken cancellationToken)
    {
        var filtros = new ConsultarMetodosPagoClienteFiltros
        {
            IdClientes = idCliente,
            Activo = true
        };

        return (await _repositorios.MetodoPagoClienteRepositorio.ConsultarTodosAsync(filtros, cancellationToken)).ToList();
    }

    private static int? ExtraerIdAffinity(JsonElement root)
    {
        if (root.TryGetProperty(ClavesLoggingInfra.IdAffinity, out var idAffinityElement))
        {
            if (idAffinityElement.ValueKind == JsonValueKind.String)
            {
                var idAffinityStr = idAffinityElement.GetString();
                if (int.TryParse(idAffinityStr, out var idAffinity))
                {
                    return idAffinity;
                }
            }
            else if (idAffinityElement.ValueKind == JsonValueKind.Number)
            {
                return idAffinityElement.GetInt32();
            }
        }
        return null;
    }

    private static long ExtraerIdTipoPago(JsonElement root)
    {
        if (root.TryGetProperty(ClavesJsonInfra.IdTipoPago, out var idTipoPagoElement) &&
            idTipoPagoElement.ValueKind == JsonValueKind.Number)
        {
            return idTipoPagoElement.GetInt64();
        }
        return 1;
    }

    private static (string? tipoCuenta, string? numeroCuenta) ExtraerDatosCuenta(JsonElement root)
    {
        if (root.TryGetProperty(ClavesJsonInfra.NumeroTarjeta, out var numeroTarjetaElement))
        {
            var numeroCuenta = numeroTarjetaElement.GetString();
            var tipoCuenta = root.TryGetProperty(ClavesJsonInfra.TipoTarjeta, out var tipoTarjetaElement)
                ? tipoTarjetaElement.GetString()
                : null;
            return (tipoCuenta, numeroCuenta);
        }

        if (root.TryGetProperty(ClavesJsonInfra.NumeroCuenta, out var numeroCuentaBancariaElement))
        {
            var numeroCuenta = numeroCuentaBancariaElement.GetString();
            var tipoCuenta = root.TryGetProperty(ClavesJsonInfra.TipoCuenta, out var tipoCuentaBancariaElement)
                ? tipoCuentaBancariaElement.GetString()
                : null;
            return (tipoCuenta, numeroCuenta);
        }

        if (root.TryGetProperty(ClavesJsonInfra.TransferenciaBancaria, out var transferenciaElement))
        {
            var tipoCuenta = transferenciaElement.TryGetProperty(ClavesJsonInfra.TipoCuenta, out var tipoCuentaTransferenciaElement)
                ? tipoCuentaTransferenciaElement.GetString()
                : null;
            var numeroCuenta = transferenciaElement.TryGetProperty(ClavesJsonInfra.NumeroCuenta, out var numeroCuentaTransferenciaElement)
                ? numeroCuentaTransferenciaElement.GetString()
                : null;
            return (tipoCuenta, numeroCuenta);
        }

        if (root.TryGetProperty(ClavesJsonInfra.TipoCuenta, out var tipoCuentaDirecto))
        {
            var tipoCuenta = tipoCuentaDirecto.GetString();
            var numeroCuenta = root.TryGetProperty(ClavesJsonInfra.NumeroCuenta, out var numeroCuentaDirecto)
                ? numeroCuentaDirecto.GetString()
                : null;
            return (tipoCuenta, numeroCuenta);
        }

        return (null, null);
    }
}
