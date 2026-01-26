using System.Text.Json;
using SaludSa.Compartido.Dominio.Resultados;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Inmuebles;
using SaludSa.Ventas.Core.Certificado.Aplicacion.MetodosPago;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas.CasosDeUso;
using SaludSa.Ventas.Core.Shared.Aplicacion.MetodosPago;

namespace SaludSa.Ventas.Infraestructura.CasosDeUso;

/// <summary>
/// Caso de uso para renovar una venta (crear una copia con IdVentasPadre)
/// Reutiliza ConsultarVentasCompletasCasoDeUso y GuardarVentaCompletaCasoDeUso
/// </summary>
public class RenovarVentaCasoDeUso
{
    private readonly ConsultarVentasCompletasCasoDeUso _consultarVentasCompletasCasoDeUso;
    private readonly GuardarVentaCompletaCasoDeUso _guardarVentaCompletaCasoDeUso;
    private readonly ILoggerPort _loggerEventGrid;

    public RenovarVentaCasoDeUso(
        ConsultarVentasCompletasCasoDeUso consultarVentasCompletasCasoDeUso,
        GuardarVentaCompletaCasoDeUso guardarVentaCompletaCasoDeUso,
        ILoggerPort loggerEventGrid)
    {
        _consultarVentasCompletasCasoDeUso = consultarVentasCompletasCasoDeUso 
            ?? throw new ArgumentNullException(nameof(consultarVentasCompletasCasoDeUso));
        _guardarVentaCompletaCasoDeUso = guardarVentaCompletaCasoDeUso 
            ?? throw new ArgumentNullException(nameof(guardarVentaCompletaCasoDeUso));
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
    }

    /// <summary>
    /// Ejecuta la renovación de una venta
    /// </summary>
    public async Task<Resultado<GuardarVentaCompletaResponse>> EjecutarAsync(
        RenovarVentaRequest request,
        Guid idCompania,
        string usuarioAuditoria,
        CancellationToken cancellationToken = default)
    {
        try
        {
            // 1. Consultar la venta padre usando ConsultarVentasCompletasCasoDeUso
            var consultarRequest = new ConsultarVentasCompletasRequest(
                IdCompania: request.IdCompania ?? idCompania,
                IdVentas: request.IdVentasPadre);

            var respuestaConsulta = await _consultarVentasCompletasCasoDeUso.EjecutarAsync(
                consultarRequest,
                null,
                null,
                cancellationToken);

            // Verificar que se encontró la venta
            if (respuestaConsulta.Datos == null || respuestaConsulta.Datos.Count == 0)
            {
                return Resultado<GuardarVentaCompletaResponse>.Fallo(
                    $"No se encontró la venta con ID {request.IdVentasPadre} para renovar");
            }

            var ventaPadre = respuestaConsulta.Datos[0];

            // 2. Mapear VentaCompletaDto a GuardarVentaCompletaRequest
            var guardarRequest = MapearVentaCompletaDtoARequest(ventaPadre, request.IdVentasPadre);

            // 3. Crear la nueva venta usando GuardarVentaCompletaCasoDeUso
            var resultadoCreacion = await _guardarVentaCompletaCasoDeUso.EjecutarAsync(
                guardarRequest,
                request.IdCompania ?? idCompania,
                usuarioAuditoria,
                cancellationToken);

            if (resultadoCreacion.EsFallido)
            {
                return Resultado<GuardarVentaCompletaResponse>.Fallo(
                    $"Error al crear la renovación: {string.Join(", ", resultadoCreacion.Errores)}");
            }

            return resultadoCreacion;
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al renovar venta",
                ex,
                new Dictionary<string, string>
                {
                    { "IdVentasPadre", request.IdVentasPadre.ToString() },
                    { "Mensaje", ex.Message }
                });

            return Resultado<GuardarVentaCompletaResponse>.Fallo(
                $"Error al renovar venta: {ex.Message}");
        }
    }

    /// <summary>
    /// Mapea VentaCompletaDto a GuardarVentaCompletaRequest para crear la renovación
    /// </summary>
    private static GuardarVentaCompletaRequest MapearVentaCompletaDtoARequest(
        VentaCompletaDto ventaPadre,
        Guid idVentasPadre)
    {
        // Mapear MétodosPago (copiar sin IdMetodosPago)
        var metodosPagoRequest = ventaPadre.MetodosPago
            .Select(mp => MapearMetodoPagoDtoARequest(mp))
            .ToList();

        // Mapear Inmuebles (copiar sin IdInmuebles)
        var inmueblesRequest = ventaPadre.Inmuebles
            .Select(i => new InmuebleCompletoRequest(
                IdInmuebles: null,  // Nuevo inmueble
                IdCatTipoBien: i.IdCatTipoBien,
                IdCatProvincia: i.IdCatProvincia,
                IdCatCiudad: i.IdCatCiudad,
                CallePrincipal: i.CallePrincipal,
                CalleSecundaria: i.CalleSecundaria,
                Sector: i.Sector,
                NombreConjunto: i.NombreConjunto,
                NumeroManzana: i.NumeroManzana,
                NumeroCasa: i.NumeroCasa,
                AnioConstruccion: i.AnioConstruccion,
                NumeroPisos: i.NumeroPisos,
                DistanciaMarMetros: i.DistanciaMarMetros,
                EsRegionInsular: i.EsRegionInsular,
                EsZonaUrbana: i.EsZonaUrbana,
                CumpleValidaciones: i.CumpleValidaciones,
                Observaciones: i.Observaciones))
            .ToList();

        // Crear el request de guardado
        // IdVentas = null para indicar que es una nueva venta
        // IdVentasPadre = idVentasPadre (el ID de la venta original)
        // Documentos = null (no se copian en renovación)
        return new GuardarVentaCompletaRequest(
            IdVentas: null,  // Nueva venta
            IdCompania: ventaPadre.Venta.IdCompania,
            IdVentasPadre: idVentasPadre,  // ID de la venta original
            IdClienteTipoContratante: ventaPadre.Venta.IdClienteTipoContratante,
            IdClienteTipoTitular: ventaPadre.Venta.IdClienteTipoTitular,
            IdIntervinienteTipoFacturacion: ventaPadre.Venta.IdIntervinienteTipoFacturacion,
            IdIntervinienteEmpresa: ventaPadre.Venta.IdIntervinienteEmpresa,
            IdGrupoProducto: ventaPadre.Venta.IdGrupoProducto,
            IdProducto: ventaPadre.Venta.IdProducto,
            IdPlan: ventaPadre.Venta.IdPlan,
            IdCatPeriodicidadPago: ventaPadre.Venta.IdCatPeriodicidadPago,
            Monto: ventaPadre.Venta.Monto,
            IdMetodosPago: ParsearIdMetodosPago(ventaPadre.Venta.IdMetodosPago), // Parsear JSON string a List<Guid>?
            IdCatEtapa: ventaPadre.Venta.IdCatEtapa,
            IdCatEstado: ventaPadre.Venta.IdCatEstado,
            IdCatTipoVenta: ventaPadre.Venta.IdCatTipoVenta,
            IdVendedor: ventaPadre.Venta.IdVendedor,
            IdJerarquiaZona: ventaPadre.Venta.IdJerarquiaZona,
            IdLugar: ventaPadre.Venta.IdLugar,
            MetodosPago: metodosPagoRequest,
            Documentos: null,  // No se copian documentos en renovación
            Inmuebles: inmueblesRequest);
    }

    /// <summary>
    /// Mapea MetodoPagoDto a MetodoPagoCompletoRequest
    /// Deserializa InformacionMetodoPago para obtener TarjetaCredito o TransferenciaBancaria
    /// </summary>
    private static MetodoPagoCompletoRequest MapearMetodoPagoDtoARequest(MetodoPagoDto metodoPagoDto)
    {
        TarjetaCreditoRequest? tarjetaCredito = null;
        TransferenciaBancariaRequest? transferenciaBancaria = null;

        // Deserializar InformacionMetodoPago
        if (!string.IsNullOrWhiteSpace(metodoPagoDto.InformacionMetodoPago))
        {
            try
            {
                using var doc = JsonDocument.Parse(metodoPagoDto.InformacionMetodoPago);
                var root = doc.RootElement;

                // Verificar si es TarjetaCredito
                if (root.TryGetProperty("TarjetaCredito", out var tarjetaElement))
                {
                    tarjetaCredito = new TarjetaCreditoRequest
                    {
                        NumeroTarjeta = tarjetaElement.GetProperty("NumeroTarjeta").GetString() ?? string.Empty,
                        TitularTarjeta = tarjetaElement.GetProperty("TitularTarjeta").GetString() ?? string.Empty,
                        FechaExpiracion = tarjetaElement.GetProperty("FechaExpiracion").GetString() ?? string.Empty,
                        TipoTarjeta = tarjetaElement.GetProperty("TipoTarjeta").GetString() ?? string.Empty
                    };
                }
                // Verificar si es TransferenciaBancaria
                else if (root.TryGetProperty("TransferenciaBancaria", out var transferenciaElement))
                {
                    transferenciaBancaria = new TransferenciaBancariaRequest
                    {
                        NombreBanco = transferenciaElement.GetProperty("NombreBanco").GetString() ?? string.Empty,
                        NumeroCuenta = transferenciaElement.GetProperty("NumeroCuenta").GetString() ?? string.Empty,
                        TipoCuenta = transferenciaElement.GetProperty("TipoCuenta").GetString() ?? string.Empty
                    };
                }
                // Si viene directamente (sin wrapper)
                else if (root.TryGetProperty("NumeroTarjeta", out _))
                {
                    tarjetaCredito = new TarjetaCreditoRequest
                    {
                        NumeroTarjeta = root.GetProperty("NumeroTarjeta").GetString() ?? string.Empty,
                        TitularTarjeta = root.GetProperty("TitularTarjeta").GetString() ?? string.Empty,
                        FechaExpiracion = root.GetProperty("FechaExpiracion").GetString() ?? string.Empty,
                        TipoTarjeta = root.GetProperty("TipoTarjeta").GetString() ?? string.Empty
                    };
                }
                else if (root.TryGetProperty("NombreBanco", out _))
                {
                    transferenciaBancaria = new TransferenciaBancariaRequest
                    {
                        NombreBanco = root.GetProperty("NombreBanco").GetString() ?? string.Empty,
                        NumeroCuenta = root.GetProperty("NumeroCuenta").GetString() ?? string.Empty,
                        TipoCuenta = root.GetProperty("TipoCuenta").GetString() ?? string.Empty
                    };
                }
            }
            catch (JsonException)
            {
                // Error al deserializar, continuar sin la información adicional
            }
        }

        // Si el DTO ya tiene TarjetaCredito o TransferenciaBancaria, usarlos directamente
        if (metodoPagoDto.TarjetaCredito != null)
        {
            tarjetaCredito = new TarjetaCreditoRequest
            {
                NumeroTarjeta = metodoPagoDto.TarjetaCredito.NumeroTarjeta,
                TitularTarjeta = metodoPagoDto.TarjetaCredito.TitularTarjeta,
                FechaExpiracion = metodoPagoDto.TarjetaCredito.FechaExpiracion,
                TipoTarjeta = metodoPagoDto.TarjetaCredito.TipoTarjeta
            };
        }

        if (metodoPagoDto.TransferenciaBancaria != null)
        {
            transferenciaBancaria = new TransferenciaBancariaRequest
            {
                NombreBanco = metodoPagoDto.TransferenciaBancaria.NombreBanco,
                NumeroCuenta = metodoPagoDto.TransferenciaBancaria.NumeroCuenta,
                TipoCuenta = metodoPagoDto.TransferenciaBancaria.TipoCuenta
            };
        }

        return new MetodoPagoCompletoRequest(
            IdMetodosPago: null,  // Nuevo método de pago
            IdCatTipoMetodoPago: metodoPagoDto.IdCatTipoMetodoPago,
            TarjetaCredito: tarjetaCredito,
            TransferenciaBancaria: transferenciaBancaria,
            Observaciones: metodoPagoDto.Observaciones);
    }

    /// <summary>
    /// Parsea IdMetodosPago (JSON string) a List<Guid>?
    /// </summary>
    private static List<Guid>? ParsearIdMetodosPago(string? idMetodosPagoJson)
    {
        if (string.IsNullOrWhiteSpace(idMetodosPagoJson))
        {
            return null;
        }

        try
        {
            var guids = JsonSerializer.Deserialize<List<Guid>>(idMetodosPagoJson);
            return guids;
        }
        catch
        {
            // Si falla la deserialización, retornar null
            return null;
        }
    }
}
