using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using SaludSa.Compartido.Grpc.Clientes;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Servicios;
using SaludSa.Ventas.Core.Certificado.Entidades;
using SaludSa.Ventas.Core.Cliente.Dominio.Entidades;
using SaludSa.Ventas.Core.Cliente.Dominio.Repositorios;
using SaludSa.Ventas.Core.Shared.Aplicacion.MetodosPago;
using SaludSa.Ventas.Infraestructura.Servicios.Dependencias;
using AffinityDtos = SaludSa.Ventas.Infraestructura.Clientes.AffinityDtos;
using ClavesLoggingInfra = SaludSa.Ventas.Infraestructura.Constantes.ClavesLogging;
using ClavesJsonInfra = SaludSa.Ventas.Infraestructura.Constantes.ClavesJson;

namespace SaludSa.Ventas.Infraestructura.Servicios;

/// <summary>
/// Implementación del servicio para obtener y procesar métodos de pago
/// </summary>
public class ObtencionMetodosPagoServicio : IObtencionMetodosPagoServicio
{
    private readonly DependenciasRepositoriosVenta _repositorios;
    private readonly ISeguridadGrpcClient _seguridadGrpcClient;
    private readonly ICatalogosGrpcClient _catalogosGrpcClient;
    private readonly ILoggerPort _loggerEventGrid;

    /// <summary>
    /// Inicializa una nueva instancia del servicio de obtención de métodos de pago
    /// </summary>
    /// <param name="repositorios">Dependencias de repositorios de venta</param>
    /// <param name="seguridadGrpcClient">Cliente gRPC de seguridad para desencriptar datos</param>
    /// <param name="catalogosGrpcClient">Cliente gRPC de catálogos para resolver tipos de cuenta</param>
    /// <param name="loggerEventGrid">Logger para registrar excepciones</param>
    public ObtencionMetodosPagoServicio(
        DependenciasRepositoriosVenta repositorios,
        ISeguridadGrpcClient seguridadGrpcClient,
        ICatalogosGrpcClient catalogosGrpcClient,
        ILoggerPort loggerEventGrid)
    {
        _repositorios = repositorios ?? throw new ArgumentNullException(nameof(repositorios));
        _seguridadGrpcClient = seguridadGrpcClient ?? throw new ArgumentNullException(nameof(seguridadGrpcClient));
        _catalogosGrpcClient = catalogosGrpcClient ?? throw new ArgumentNullException(nameof(catalogosGrpcClient));
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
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

    public async Task<(long idTipoPago, string? tipoCuenta, string? numeroCuenta, int? idAffinity)> ExtraerDatosMetodoPagoAsync(MetodoPagoCliente? metodoPago, CancellationToken cancellationToken = default)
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
            var (tipoCuenta, numeroCuentaEncriptado) = ExtraerDatosCuenta(elementoParaExtraer);
            var idAffinity = ExtraerIdAffinity(elementoParaExtraer);

            // Desencriptar el número de cuenta solo si está encriptado
            // Verificar si está encriptado: los números encriptados RSA suelen ser strings largos con caracteres especiales
            // Los números de cuenta normales son típicamente numéricos y más cortos
            string? numeroCuenta = numeroCuentaEncriptado;
            if (!string.IsNullOrWhiteSpace(numeroCuentaEncriptado))
            {
                bool pareceEncriptado = EsNumeroCuentaEncriptado(numeroCuentaEncriptado);
                Console.WriteLine($"[DEBUG] Número de cuenta parece encriptado: {pareceEncriptado}");
                
                if (pareceEncriptado)
                {
                    try
                    {
                        Console.WriteLine($"[DEBUG] Desencriptando número de cuenta...");
                        numeroCuenta = await _seguridadGrpcClient.DesencriptarRSAAsync(numeroCuentaEncriptado, cancellationToken);
                        Console.WriteLine($"[DEBUG] Número de cuenta desencriptado exitosamente");
                    }
                    catch (Exception ex)
                    {
                        Console.WriteLine($"[DEBUG] ERROR al desencriptar número de cuenta: {ex.GetType().Name} - {ex.Message}");
                        Console.WriteLine($"[DEBUG] Usando número de cuenta encriptado tal cual");
                        _loggerEventGrid.Warning(
                            "No se pudo desencriptar el número de cuenta, usando valor encriptado",
                            new Dictionary<string, string>
                            {
                                { "TipoExcepcion", ex.GetType().Name },
                                { "Mensaje", ex.Message }
                            });
                        // Continuar con el valor encriptado si falla la desencriptación
                    }
                }
                else
                {
                    Console.WriteLine($"[DEBUG] Número de cuenta no está encriptado, usando tal cual");
                    // El número de cuenta ya está desencriptado, usarlo directamente
                    numeroCuenta = numeroCuentaEncriptado;
                }
            }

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

    /// <summary>
    /// Determina si un número de cuenta está encriptado basándose en sus características
    /// Los números encriptados RSA suelen ser strings largos con caracteres especiales (+, /, =)
    /// Los números de cuenta normales son típicamente numéricos y más cortos
    /// </summary>
    private static bool EsNumeroCuentaEncriptado(string numeroCuenta)
    {
        if (string.IsNullOrWhiteSpace(numeroCuenta))
        {
            return false;
        }

        // Los números encriptados RSA suelen tener estas características:
        // 1. Son muy largos (más de 100 caracteres típicamente)
        // 2. Contienen caracteres especiales como +, /, = (base64)
        // 3. Pueden contener caracteres Unicode escapados como \u002B
        // 4. No son puramente numéricos

        // Si es muy largo, probablemente está encriptado
        if (numeroCuenta.Length > 100)
        {
            return true;
        }

        // Si contiene caracteres especiales de base64 o Unicode escapado, probablemente está encriptado
        bool tieneCaracteresEspeciales = numeroCuenta.Contains('+') || 
                                         numeroCuenta.Contains('/') || 
                                         numeroCuenta.Contains('=') ||
                                         numeroCuenta.Contains("\\u") ||
                                         numeroCuenta.Contains('-') ||
                                         numeroCuenta.Contains('_');

        if (tieneCaracteresEspeciales && numeroCuenta.Length > 50)
        {
            return true;
        }

        // Si es puramente numérico y corto, probablemente NO está encriptado
        bool esPuramenteNumerico = numeroCuenta.All(c => char.IsDigit(c) || char.IsWhiteSpace(c) || c == '-');
        if (esPuramenteNumerico && numeroCuenta.Length <= 30)
        {
            return false;
        }

        // Por defecto, si tiene caracteres especiales y es de longitud media, asumir que está encriptado
        return tieneCaracteresEspeciales;
    }

    /// <inheritdoc />
    public async Task<string?> ResolverDescripcionTipoCuentaAsync(
        string? tipoCuentaIdOCodigo,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(tipoCuentaIdOCodigo))
            return tipoCuentaIdOCodigo;

        var valorNormalizado = tipoCuentaIdOCodigo.Trim();

        if (!long.TryParse(valorNormalizado, out var idTipoCuenta))
            return tipoCuentaIdOCodigo;

        try
        {
            var respuesta = await _catalogosGrpcClient
                .ObtenerTiposCuentaAsync<AffinityDtos.TipoCuentaDto>(cancellationToken);

            if (!respuesta.Exito || respuesta.Datos == null || respuesta.Datos.Count == 0)
                return tipoCuentaIdOCodigo;

            var tipoCuentaEncontrado = respuesta.Datos
                .FirstOrDefault(tc => tc.AccountTypeId == idTipoCuenta);

            if (tipoCuentaEncontrado == null)
                return tipoCuentaIdOCodigo;

            var categoria = tipoCuentaEncontrado.AccountTypeCategoryName?.Trim();
            var nombre = tipoCuentaEncontrado.AccountTypeName?.Trim();

            if (!string.IsNullOrWhiteSpace(categoria) && !string.IsNullOrWhiteSpace(nombre))
                return $"{categoria} {nombre}";

            return nombre ?? categoria ?? tipoCuentaIdOCodigo;
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al resolver descripción del tipo de cuenta desde catálogo",
                ex,
                new Dictionary<string, string>
                {
                    { ClavesLoggingInfra.CodigoTipoCuenta, tipoCuentaIdOCodigo }
                });
            return tipoCuentaIdOCodigo;
        }
    }
}
