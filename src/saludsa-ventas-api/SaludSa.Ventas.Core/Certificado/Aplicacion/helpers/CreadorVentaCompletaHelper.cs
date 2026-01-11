using System.Linq;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using SaludSa.Compartido.Dominio.Resultados;
using SaludSa.Ventas.Core.Certificado.Aplicacion.MetodosPago;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas.Helpers;
using SaludSa.Ventas.Core.Certificado.Dominio.Repositorios;
using SaludSa.Ventas.Core.Certificado.Entidades;

namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas.Helpers;

/// <summary>
/// Helper para crear una venta completa con todas sus relaciones
/// </summary>
public class CreadorVentaCompletaHelper
{
    private readonly IVentaRepositorio _ventaRepositorio;
    private readonly IMetodoPagoRepositorio _metodoPagoRepositorio;
    private readonly IDocumentoRepositorio _documentoRepositorio;
    private readonly IInmuebleRepositorio _inmuebleRepositorio;
    private readonly ILogger<CreadorVentaCompletaHelper> _logger;

    public CreadorVentaCompletaHelper(
        IVentaRepositorio ventaRepositorio,
        IMetodoPagoRepositorio metodoPagoRepositorio,
        IDocumentoRepositorio documentoRepositorio,
        IInmuebleRepositorio inmuebleRepositorio,
        ILogger<CreadorVentaCompletaHelper> logger)
    {
        _ventaRepositorio = ventaRepositorio ?? throw new ArgumentNullException(nameof(ventaRepositorio));
        _metodoPagoRepositorio = metodoPagoRepositorio ?? throw new ArgumentNullException(nameof(metodoPagoRepositorio));
        _documentoRepositorio = documentoRepositorio ?? throw new ArgumentNullException(nameof(documentoRepositorio));
        _inmuebleRepositorio = inmuebleRepositorio ?? throw new ArgumentNullException(nameof(inmuebleRepositorio));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    public async Task<Resultado<VentaDto>> CrearVentaCompletaAsync(
        CrearVentaConClienteRequest request,
        ClienteInfo clienteInfo,
        Guid idCompania,
        string usuarioAuditoria,
        CancellationToken cancellationToken)
    {
        try
        {
            // 1. Crear venta
            var venta = new Venta
            {
                IdVentas = Guid.NewGuid(),
                IdVentasPadre = request.IdVentasPadre,
                IdCompania = idCompania,
                IdClienteTipoContratante = clienteInfo.IdCliente,
                IdClienteTipoTitular = clienteInfo.IdCliente,
                IdPersonaTipoFacturacion = clienteInfo.IdPersona,
                IdGrupoProducto = request.IdGrupoProducto!.Value,
                IdProducto = request.IdProducto!.Value,
                IdPlan = request.IdPlan!.Value,
                IdCatPeriodicidadPago = request.IdCatPeriodicidadPago!.Value,
                Monto = request.Monto!.Value,
                IdCatFormaPago = request.IdCatFormaPago!.Value,
                IdCatEtapa = request.IdCatEtapa!.Value,
                IdCatEstado = request.IdCatEstado!.Value,
                IdCatTipoVenta = request.IdCatTipoVenta!.Value,
                IdVendedor = request.IdVendedor!.Value,
                IdJerarquiaZona = request.IdJerarquiaZona!.Value,
                IdLugar = request.IdLugar!.Value,
                Activo = true,
                FechaCreacion = DateTime.UtcNow,
                UsuarioCreacion = usuarioAuditoria
            };

            var ventaGuardada = await _ventaRepositorio.CrearAsync(venta, cancellationToken);

            // 2. Crear métodos de pago
            if (request.MetodosPago != null && request.MetodosPago.Any())
            {
                foreach (var metodoPagoRequest in request.MetodosPago)
                {
                    var informacionJson = SerializarInformacionMetodoPago(metodoPagoRequest);
                    var metodoPago = new MetodoPago
                    {
                        IdMetodosPago = Guid.NewGuid(),
                        IdVentas = ventaGuardada.IdVentas,
                        IdCatTipoMetodoPago = metodoPagoRequest.IdCatTipoMetodoPago,
                        InformacionMetodoPago = informacionJson,
                        Observaciones = metodoPagoRequest.Observaciones,
                        Activo = true,
                        FechaCreacion = DateTime.UtcNow,
                        UsuarioCreacion = usuarioAuditoria
                    };

                    await _metodoPagoRepositorio.AgregarAsync(metodoPago, cancellationToken);
                }
            }

            // 3. Crear documentos
            if (request.Documentos != null && request.Documentos.Any())
            {
                foreach (var documentoRequest in request.Documentos)
                {
                    var documento = new Documento
                    {
                        IdDocumentos = Guid.NewGuid(),
                        IdVentas = ventaGuardada.IdVentas,
                        IdCatTipoDocumento = documentoRequest.IdCatTipoDocumento,
                        NumeroCertificado = documentoRequest.NumeroCertificado,
                        Repositorio = documentoRequest.Repositorio,
                        NombreArchivo = documentoRequest.NombreArchivo,
                        Extension = documentoRequest.Extension,
                        Tamanio = documentoRequest.Tamanio,
                        IdCatEstadoDocumento = documentoRequest.IdCatEstadoDocumento,
                        IdGeneradoPorUsuario = documentoRequest.IdGeneradoPorUsuario,
                        FechaGeneracion = documentoRequest.FechaGeneracion ?? DateTime.UtcNow,
                        ReferenciaExterna = documentoRequest.ReferenciaExterna,
                        Activo = true,
                        FechaCreacion = DateTime.UtcNow,
                        UsuarioCreacion = usuarioAuditoria
                    };

                    await _documentoRepositorio.CrearAsync(documento, cancellationToken);
                }
            }

            // 4. Crear inmuebles
            if (request.Inmuebles != null && request.Inmuebles.Any())
            {
                foreach (var inmuebleRequest in request.Inmuebles)
                {
                    var inmueble = new Inmueble
                    {
                        IdInmuebles = Guid.NewGuid(),
                        IdVentas = ventaGuardada.IdVentas,
                        IdCatTipoBien = inmuebleRequest.IdCatTipoBien,
                        IdCatProvincia = inmuebleRequest.IdCatProvincia,
                        IdCatCiudad = inmuebleRequest.IdCatCiudad,
                        CallePrincipal = inmuebleRequest.CallePrincipal,
                        CalleSecundaria = inmuebleRequest.CalleSecundaria,
                        Sector = inmuebleRequest.Sector,
                        NombreConjunto = inmuebleRequest.NombreConjunto,
                        NumeroManzana = inmuebleRequest.NumeroManzana,
                        NumeroCasa = inmuebleRequest.NumeroCasa,
                        AnioConstruccion = inmuebleRequest.AnioConstruccion,
                        NumeroPisos = inmuebleRequest.NumeroPisos,
                        DistanciaMarMetros = inmuebleRequest.DistanciaMarMetros,
                        EsRegionInsular = inmuebleRequest.EsRegionInsular,
                        EsZonaUrbana = inmuebleRequest.EsZonaUrbana,
                        CumpleValidaciones = inmuebleRequest.CumpleValidaciones,
                        Observaciones = inmuebleRequest.Observaciones,
                        Activo = true,
                        FechaCreacion = DateTime.UtcNow,
                        UsuarioCreacion = usuarioAuditoria
                    };

                    await _inmuebleRepositorio.CrearAsync(inmueble, cancellationToken);
                }
            }

            // 5. Mapear a DTO
            var ventaDto = new VentaDto(
                IdVentas: ventaGuardada.IdVentas,
                IdVentasPadre: ventaGuardada.IdVentasPadre,
                IdCompania: ventaGuardada.IdCompania,
                IdClienteTipoContratante: ventaGuardada.IdClienteTipoContratante,
                IdClienteTipoTitular: ventaGuardada.IdClienteTipoTitular,
                IdPersonaTipoFacturacion: ventaGuardada.IdPersonaTipoFacturacion,
                IdGrupoProducto: ventaGuardada.IdGrupoProducto,
                IdProducto: ventaGuardada.IdProducto,
                IdPlan: ventaGuardada.IdPlan,
                IdCatPeriodicidadPago: ventaGuardada.IdCatPeriodicidadPago,
                Monto: ventaGuardada.Monto,
                IdCatFormaPago: ventaGuardada.IdCatFormaPago,
                IdCatEtapa: ventaGuardada.IdCatEtapa,
                IdCatEstado: ventaGuardada.IdCatEstado,
                IdCatTipoVenta: ventaGuardada.IdCatTipoVenta,
                IdVendedor: ventaGuardada.IdVendedor,
                IdJerarquiaZona: ventaGuardada.IdJerarquiaZona,
                IdLugar: ventaGuardada.IdLugar,
                Activo: ventaGuardada.Activo,
                FechaCreacion: ventaGuardada.FechaCreacion,
                FechaModificacion: ventaGuardada.FechaModificacion,
                FechaEliminacion: ventaGuardada.FechaEliminacion,
                UsuarioCreacion: ventaGuardada.UsuarioCreacion,
                UsuarioModificacion: ventaGuardada.UsuarioModificacion,
                UsuarioEliminacion: ventaGuardada.UsuarioEliminacion);

            _logger.LogInformation(
                "Venta completa creada exitosamente. IdVentas: {IdVentas}",
                ventaGuardada.IdVentas);

            return Resultado<VentaDto>.Exito(ventaDto);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al crear venta completa: {Mensaje}", ex.Message);
            return Resultado<VentaDto>.Fallo($"Error al crear venta completa: {ex.Message}");
        }
    }

    private string SerializarInformacionMetodoPago(MetodoPagoCompletoRequest request)
    {
        if (request.TarjetaCredito != null)
        {
            var tarjetaInfo = new
            {
                NumeroTarjeta = request.TarjetaCredito.NumeroTarjeta,
                TitularTarjeta = request.TarjetaCredito.TitularTarjeta,
                FechaExpiracion = request.TarjetaCredito.FechaExpiracion,
                TipoTarjeta = request.TarjetaCredito.TipoTarjeta
            };
            return JsonSerializer.Serialize(tarjetaInfo);
        }
        else if (request.TransferenciaBancaria != null)
        {
            var transferenciaInfo = new
            {
                NombreBanco = request.TransferenciaBancaria.NombreBanco,
                NumeroCuenta = request.TransferenciaBancaria.NumeroCuenta,
                TipoCuenta = request.TransferenciaBancaria.TipoCuenta
            };
            return JsonSerializer.Serialize(transferenciaInfo);
        }

        return string.Empty;
    }
}