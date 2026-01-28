using System.Text.Json;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Servicios;
using SaludSa.Ventas.Core.Certificado.Entidades;
using SaludSa.Ventas.Core.Cliente.Dominio.Entidades;
using SaludSa.Ventas.Core.Cliente.Dominio.Repositorios;
using SaludSa.Ventas.Core.Shared.Aplicacion.MetodosPago;
using SaludSa.Ventas.Infraestructura.Constantes;
using SaludSa.Ventas.Infraestructura.Servicios.Dependencias;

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

            var idTipoPago = ExtraerIdTipoPago(root);
            var (tipoCuenta, numeroCuenta) = ExtraerDatosCuenta(root);
            var idAffinity = ExtraerIdAffinity(root);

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
        if (root.TryGetProperty(ClavesLogging.IdAffinity, out var idAffinityElement))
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
        if (root.TryGetProperty(ClavesJson.IdTipoPago, out var idTipoPagoElement) &&
            idTipoPagoElement.ValueKind == JsonValueKind.Number)
        {
            return idTipoPagoElement.GetInt64();
        }
        return 1;
    }

    private static (string? tipoCuenta, string? numeroCuenta) ExtraerDatosCuenta(JsonElement root)
    {
        if (root.TryGetProperty(ClavesJson.NumeroTarjeta, out var numeroTarjetaElement))
        {
            var numeroCuenta = numeroTarjetaElement.GetString();
            var tipoCuenta = root.TryGetProperty(ClavesJson.TipoTarjeta, out var tipoTarjetaElement)
                ? tipoTarjetaElement.GetString()
                : null;
            return (tipoCuenta, numeroCuenta);
        }

        if (root.TryGetProperty(ClavesJson.NumeroCuenta, out var numeroCuentaBancariaElement))
        {
            var numeroCuenta = numeroCuentaBancariaElement.GetString();
            var tipoCuenta = root.TryGetProperty(ClavesJson.TipoCuenta, out var tipoCuentaBancariaElement)
                ? tipoCuentaBancariaElement.GetString()
                : null;
            return (tipoCuenta, numeroCuenta);
        }

        if (root.TryGetProperty(ClavesJson.TransferenciaBancaria, out var transferenciaElement))
        {
            var tipoCuenta = transferenciaElement.TryGetProperty(ClavesJson.TipoCuenta, out var tipoCuentaTransferenciaElement)
                ? tipoCuentaTransferenciaElement.GetString()
                : null;
            var numeroCuenta = transferenciaElement.TryGetProperty(ClavesJson.NumeroCuenta, out var numeroCuentaTransferenciaElement)
                ? numeroCuentaTransferenciaElement.GetString()
                : null;
            return (tipoCuenta, numeroCuenta);
        }

        if (root.TryGetProperty(ClavesJson.TipoCuenta, out var tipoCuentaDirecto))
        {
            var tipoCuenta = tipoCuentaDirecto.GetString();
            var numeroCuenta = root.TryGetProperty(ClavesJson.NumeroCuenta, out var numeroCuentaDirecto)
                ? numeroCuentaDirecto.GetString()
                : null;
            return (tipoCuenta, numeroCuenta);
        }

        return (null, null);
    }
}
