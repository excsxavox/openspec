using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using SaludSa.Compartido.Dominio.Resultados;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Documentos;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Inmuebles;
using SaludSa.Ventas.Core.Certificado.Aplicacion.MetodosPago;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas;
using SaludSa.Ventas.Core.Certificado.Dominio.Servicios;
using SaludSa.Ventas.Core.Certificado.Entidades;
using SaludSa.Ventas.Core.Cliente.Aplicacion.MetodosPago;
using SaludSa.Ventas.Core.Cliente.Aplicacion.Puertos;
using SaludSa.Ventas.Core.Cliente.Dominio.Repositorios;
using SaludSa.Ventas.Core.Shared.Aplicacion.Helpers;
using SaludSa.Ventas.Infraestructura.DbContext;

namespace SaludSa.Ventas.Infraestructura.CasosDeUso;

/// <summary>
/// Caso de uso para guardar una venta completa con todas sus relaciones (crear o actualizar)
/// Maneja transacciones atómicas: si falla cualquier operación, se revierte la transacción completa
/// </summary>
public class GuardarVentaCompletaCasoDeUso
{
    private const string CLAVE_LOG_ID_VENTAS = "IdVentas";
    
    private readonly VentasDbContext _context;
    private readonly ILoggerPort _loggerEventGrid;
    private readonly IMetodoPagoClienteRepositorio _metodoPagoClienteRepositorio;
    private readonly IActualizarNumeroCertificadoReportesServicio _actualizarNumeroCertificadoServicio;

    public GuardarVentaCompletaCasoDeUso(
        VentasDbContext context,
        ILoggerPort loggerEventGrid,
        IMetodoPagoClienteRepositorio metodoPagoClienteRepositorio,
        IActualizarNumeroCertificadoReportesServicio actualizarNumeroCertificadoServicio)
    {
        _context = context ?? throw new ArgumentNullException(nameof(context));
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
        _metodoPagoClienteRepositorio = metodoPagoClienteRepositorio ?? throw new ArgumentNullException(nameof(metodoPagoClienteRepositorio));
        _actualizarNumeroCertificadoServicio = actualizarNumeroCertificadoServicio ?? throw new ArgumentNullException(nameof(actualizarNumeroCertificadoServicio));
    }

    #region Métodos Auxiliares para Refactorización

    /// <summary>
    /// Valida los campos obligatorios básicos para la creación de una venta
    /// La validación de inmuebles se hace por separado basándose en el tipo de producto
    /// </summary>
    private static Resultado<GuardarVentaCompletaResponse>? ValidarCreacionRequestBasico(GuardarVentaCompletaRequest request)
    {
        if (request.MetodosPago == null || request.MetodosPago.Count == 0)
        {
            return Resultado<GuardarVentaCompletaResponse>.Fallo(
                "Los métodos de pago son obligatorios en la creación");
        }

        // Nota: La validación de inmuebles se hace en ValidarInmueblesSegunTipoProducto
        // basándose en si el producto es tipo BIENES (requiere inmuebles) o PERSONA (no requiere)

        return null;
    }

    /// <summary>
    /// Valida si los inmuebles son requeridos basándose en el tipo de producto.
    /// Si tiene venta padre, hereda el requerimiento del padre.
    /// Los productos tipo BIENES (hogar) requieren inmuebles.
    /// Los productos tipo PERSONA (salud, dental, accidentes) no requieren inmuebles.
    /// </summary>
    private async Task<Resultado<GuardarVentaCompletaResponse>?> ValidarInmueblesSegunTipoProductoAsync(
        GuardarVentaCompletaRequest request,
        CancellationToken cancellationToken)
    {
        var requiereInmuebles = false;

        // Si tiene venta padre, verificar si el padre tiene inmuebles
        if (request.IdVentasPadre.HasValue && request.IdVentasPadre.Value != Guid.Empty)
        {
            var ventaPadre = await _context.Ventas
                .AsNoTracking()
                .FirstOrDefaultAsync(v => v.IdVentas == request.IdVentasPadre.Value, cancellationToken);

            if (ventaPadre != null)
            {
                // Verificar si el padre tiene inmuebles
                var padreConInmuebles = await _context.Inmuebles
                    .AsNoTracking()
                    .AnyAsync(i => i.IdVentas == request.IdVentasPadre.Value && i.Activo, cancellationToken);

                requiereInmuebles = padreConInmuebles;
            }
        }
        else
        {
            // Sin venta padre: determinar por grupo de producto
            // Los grupos de producto tipo BIENES típicamente son: Hogar (IdGrupoProducto = 2)
            // Esta lógica puede ajustarse según la configuración del catálogo
            requiereInmuebles = EsProductoTipoBienes(request.IdGrupoProducto);
        }

        // Validar inmuebles solo si es requerido
        if (requiereInmuebles && (request.Inmuebles == null || request.Inmuebles.Count == 0))
        {
            return Resultado<GuardarVentaCompletaResponse>.Fallo(
                "Los inmuebles son obligatorios para productos tipo BIENES (hogar)");
        }

        return null;
    }

    /// <summary>
    /// Determina si un grupo de producto es de tipo BIENES (requiere inmuebles)
    /// Los grupos de tipo BIENES típicamente incluyen: Hogar
    /// Los grupos de tipo PERSONA incluyen: Salud, Dental, Accidentes, Vida
    /// </summary>
    /// <remarks>
    /// Nota: Esta lógica se basa en la configuración del catálogo.
    /// El IdGrupoProducto = 2 corresponde típicamente a Hogar.
    /// Si se agregan más productos tipo BIENES, agregar sus IDs aquí.
    /// </remarks>
    private static bool EsProductoTipoBienes(int idGrupoProducto)
    {
        // IDs de grupos de producto que son tipo BIENES y requieren inmuebles
        // Estos IDs deben coincidir con la configuración del catálogo
        var gruposTipoBienes = new HashSet<int>
        {
            2  // Hogar (típicamente)
        };

        return gruposTipoBienes.Contains(idGrupoProducto);
    }

    private async Task<Venta> CrearVentaAsync(
        GuardarVentaCompletaRequest request,
        Guid idCompania,
        string usuarioAuditoria,
        CancellationToken cancellationToken)
    {
        var estadoVenta = string.IsNullOrWhiteSpace(request.IdCatEstado) ? "PENDIENTE" : request.IdCatEstado;

        var venta = new Venta
        {
            IdVentas = Guid.NewGuid(),
            IdVentasPadre = request.IdVentasPadre,
            IdCompania = idCompania,
            IdClienteTipoContratante = request.IdClienteTipoContratante,
            IdClienteTipoTitular = request.IdClienteTipoTitular,
            IdIntervinienteTipoFacturacion = request.IdIntervinienteTipoFacturacion,
            IdGrupoProducto = request.IdGrupoProducto,
            IdProducto = request.IdProducto,
            IdPlan = request.IdPlan,
            IdCatPeriodicidadPago = request.IdCatPeriodicidadPago,
            Monto = request.Monto,
            IdCatFormaPago = request.IdCatFormaPago,
            IdCatEtapa = request.IdCatEtapa,
            IdCatEstado = estadoVenta,
            IdCatTipoVenta = request.IdCatTipoVenta,
            IdVendedor = request.IdVendedor,
            IdJerarquiaZona = request.IdJerarquiaZona,
            IdLugar = request.IdLugar,
            Activo = true,
            FechaCreacion = DateTime.UtcNow,
            UsuarioCreacion = usuarioAuditoria
        };

        // Solo agregar al contexto, NO guardar aún.
        // El SaveChangesAsync se hará al final de la transacción para garantizar atomicidad.
        await _context.Ventas.AddAsync(venta, cancellationToken);

        return venta;
    }

    private async Task<Resultado<Venta>> ActualizarVentaAsync(
        GuardarVentaCompletaRequest request,
        Guid idCompania,
        string usuarioAuditoria,
        CancellationToken cancellationToken)
    {
        if (!request.IdVentas.HasValue || request.IdVentas.Value == Guid.Empty)
        {
            return Resultado<Venta>.Fallo(
                "El IdVentas es requerido para actualizar una venta");
        }

        var idVenta = request.IdVentas!.Value;
        var venta = await _context.Ventas
            .FirstOrDefaultAsync(v => v.IdVentas == idVenta && v.Activo, cancellationToken);

        if (venta == null)
        {
            return Resultado<Venta>.Fallo(
                $"No se encontró la venta con ID {idVenta}");
        }

        if (venta.IdCompania != idCompania)
        {
            return Resultado<Venta>.Fallo(
                "La venta no pertenece a la compañía especificada");
        }

        venta.IdVentasPadre = request.IdVentasPadre;
        venta.IdClienteTipoContratante = request.IdClienteTipoContratante;
        venta.IdClienteTipoTitular = request.IdClienteTipoTitular;
        venta.IdIntervinienteTipoFacturacion = request.IdIntervinienteTipoFacturacion;
        venta.IdGrupoProducto = request.IdGrupoProducto;
        venta.IdProducto = request.IdProducto;
        venta.IdPlan = request.IdPlan;
        venta.IdCatPeriodicidadPago = request.IdCatPeriodicidadPago;
        venta.Monto = request.Monto;
        venta.IdCatFormaPago = request.IdCatFormaPago;
        venta.IdCatEtapa = request.IdCatEtapa;
        venta.IdCatEstado = request.IdCatEstado ?? "PENDIENTE";
        venta.IdCatTipoVenta = request.IdCatTipoVenta;
        venta.IdVendedor = request.IdVendedor;
        venta.IdJerarquiaZona = request.IdJerarquiaZona;
        venta.IdLugar = request.IdLugar;
        venta.FechaModificacion = DateTime.UtcNow;
        venta.UsuarioModificacion = usuarioAuditoria;

        return Resultado<Venta>.Exito(venta);
    }

    private async Task<Resultado<List<MetodoPagoDto>>> ProcesarMetodosPagoAsync(
        List<MetodoPagoCompletoRequest>? metodosPagoRequest,
        Venta venta,
        string usuarioAuditoria,
        CancellationToken cancellationToken)
    {
        var metodosPagoDto = new List<MetodoPagoDto>();

        _loggerEventGrid.Info(
            "Procesando métodos de pago",
            new Dictionary<string, string>
            {
                { "CantidadMetodosPago", metodosPagoRequest?.Count.ToString() ?? "null" },
                { CLAVE_LOG_ID_VENTAS, venta.IdVentas.ToString() },
                { "IdClienteTipoContratante", venta.IdClienteTipoContratante.ToString() }
            });

        if (metodosPagoRequest == null || metodosPagoRequest.Count == 0)
        {
            _loggerEventGrid.Info("No hay métodos de pago para procesar");
            return Resultado<List<MetodoPagoDto>>.Exito(metodosPagoDto);
        }

        foreach (var metodoPagoRequest in metodosPagoRequest)
        {
            _loggerEventGrid.Info(
                "Procesando método de pago individual",
                new Dictionary<string, string>
                {
                    { "IdMetodosPagoCliente", metodoPagoRequest.IdMetodosPagoCliente?.ToString() ?? "null" },
                    { "IdCatTipoMetodoPago", metodoPagoRequest.IdCatTipoMetodoPago ?? "null" },
                    { "TieneTarjetaCredito", (metodoPagoRequest.TarjetaCredito != null).ToString() },
                    { "TieneTransferenciaBancaria", (metodoPagoRequest.TransferenciaBancaria != null).ToString() }
                });

            var validacionMetodoPago = ValidarMetodoPago(metodoPagoRequest);
            if (validacionMetodoPago != null)
            {
                _loggerEventGrid.Error(
                    "Validación de método de pago falló",
                    null,
                    new Dictionary<string, string>
                    {
                        { "Error", validacionMetodoPago }
                    });
                return Resultado<List<MetodoPagoDto>>.Fallo(validacionMetodoPago);
            }

            var resultadoMetodoPago = await ProcesarMetodoPagoIndividualAsync(
                metodoPagoRequest, venta, usuarioAuditoria, cancellationToken);

            if (!resultadoMetodoPago.EsExitoso)
            {
                return Resultado<List<MetodoPagoDto>>.Fallo(resultadoMetodoPago.Error);
            }

            var metodoPagoClienteDto = resultadoMetodoPago.Valor!;
            var metodoPagoDto = MapearMetodoPagoClienteDtoAMetodoPagoDto(metodoPagoClienteDto, venta.IdVentas);
            metodosPagoDto.Add(metodoPagoDto);
        }

        return Resultado<List<MetodoPagoDto>>.Exito(metodosPagoDto);
    }

    private async Task<Resultado<MetodoPagoClienteDto>> ProcesarMetodoPagoIndividualAsync(
        MetodoPagoCompletoRequest metodoPagoRequest,
        Venta venta,
        string usuarioAuditoria,
        CancellationToken cancellationToken)
    {
        if (metodoPagoRequest.IdMetodosPagoCliente.HasValue &&
            metodoPagoRequest.IdMetodosPagoCliente.Value != Guid.Empty)
        {
            return await ProcesarMetodoPagoExistenteAsync(metodoPagoRequest, venta, cancellationToken);
        }

        if (metodoPagoRequest.TarjetaCredito != null || metodoPagoRequest.TransferenciaBancaria != null)
        {
            return await CrearNuevoMetodoPagoAsync(metodoPagoRequest, venta, usuarioAuditoria, cancellationToken);
        }

        return Resultado<MetodoPagoClienteDto>.Fallo(
            "Debe proporcionar IdMetodosPagoCliente o información de TarjetaCredito/TransferenciaBancaria");
    }

    private async Task<Resultado<MetodoPagoClienteDto>> ProcesarMetodoPagoExistenteAsync(
        MetodoPagoCompletoRequest metodoPagoRequest,
        Venta venta,
        CancellationToken cancellationToken)
    {
        var metodoPagoCliente = await _metodoPagoClienteRepositorio.ObtenerPorIdAsync(
            metodoPagoRequest.IdMetodosPagoCliente!.Value, cancellationToken);

        if (metodoPagoCliente == null || !metodoPagoCliente.Activo)
        {
            return Resultado<MetodoPagoClienteDto>.Fallo(
                $"No se encontró el método de pago del cliente con ID {metodoPagoRequest.IdMetodosPagoCliente}");
        }

        if (metodoPagoCliente.IdClientes != venta.IdClienteTipoContratante &&
            metodoPagoCliente.IdClientes != venta.IdClienteTipoTitular)
        {
            return Resultado<MetodoPagoClienteDto>.Fallo(
                "El método de pago del cliente no pertenece al cliente contratante ni al titular de esta venta");
        }

        var metodoPagoClienteDto = MapearMetodoPagoClienteADto(metodoPagoCliente);
        return Resultado<MetodoPagoClienteDto>.Exito(metodoPagoClienteDto);
    }

    private async Task<Resultado<MetodoPagoClienteDto>> CrearNuevoMetodoPagoAsync(
        MetodoPagoCompletoRequest metodoPagoRequest,
        Venta venta,
        string usuarioAuditoria,
        CancellationToken cancellationToken)
    {
        if (venta.IdClienteTipoContratante == Guid.Empty)
        {
            return Resultado<MetodoPagoClienteDto>.Fallo(
                "No se puede crear un método de pago del cliente porque el ID del cliente contratante no está disponible");
        }

        string informacionMetodoPagoJson = MetodoPagoJsonHelper.SerializarInformacionMetodoPago(
            metodoPagoRequest.TarjetaCredito,
            metodoPagoRequest.TransferenciaBancaria);

        var metodoPagoCliente = new SaludSa.Ventas.Core.Cliente.Dominio.Entidades.MetodoPagoCliente
        {
            IdMetodosPago = Guid.NewGuid(),
            IdClientes = venta.IdClienteTipoContratante,
            IdCatTipoMetodoPago = metodoPagoRequest.IdCatTipoMetodoPago,
            InformacionMetodoPago = informacionMetodoPagoJson,
            Observaciones = metodoPagoRequest.Observaciones,
            Activo = true,
            FechaCreacion = DateTime.UtcNow,
            UsuarioCreacion = usuarioAuditoria
        };

        await _context.MetodosPagoClientes.AddAsync(metodoPagoCliente, cancellationToken);

        _loggerEventGrid.Info(
            "Método de pago agregado al contexto",
            new Dictionary<string, string>
            {
                { "IdMetodosPago", metodoPagoCliente.IdMetodosPago.ToString() },
                { "IdClientes", metodoPagoCliente.IdClientes.ToString() },
                { "IdCatTipoMetodoPago", metodoPagoCliente.IdCatTipoMetodoPago ?? string.Empty }
            });

        var metodoPagoClienteDto = MapearMetodoPagoClienteADto(metodoPagoCliente);
        return Resultado<MetodoPagoClienteDto>.Exito(metodoPagoClienteDto);
    }

    private static MetodoPagoDto MapearMetodoPagoClienteDtoAMetodoPagoDto(
        MetodoPagoClienteDto metodoPagoClienteDto,
        Guid idVentas)
    {
        return new MetodoPagoDto
        {
            IdMetodosPago = metodoPagoClienteDto.IdMetodosPago,
            IdVentas = idVentas, // Asociar con la venta para compatibilidad
            IdCatTipoMetodoPago = metodoPagoClienteDto.IdCatTipoMetodoPago,
            InformacionMetodoPago = metodoPagoClienteDto.InformacionMetodoPago,
            Observaciones = metodoPagoClienteDto.Observaciones,
            Activo = metodoPagoClienteDto.Activo,
            FechaCreacion = metodoPagoClienteDto.FechaCreacion,
            TarjetaCredito = metodoPagoClienteDto.TarjetaCredito != null ? new TarjetaCreditoDto
            {
                NumeroTarjeta = metodoPagoClienteDto.TarjetaCredito.NumeroTarjeta,
                TitularTarjeta = metodoPagoClienteDto.TarjetaCredito.TitularTarjeta,
                FechaExpiracion = metodoPagoClienteDto.TarjetaCredito.FechaExpiracion,
                TipoTarjeta = metodoPagoClienteDto.TarjetaCredito.TipoTarjeta
            } : null,
            TransferenciaBancaria = metodoPagoClienteDto.TransferenciaBancaria != null ? new TransferenciaBancariaDto
            {
                NombreBanco = metodoPagoClienteDto.TransferenciaBancaria.NombreBanco,
                NumeroCuenta = metodoPagoClienteDto.TransferenciaBancaria.NumeroCuenta,
                TipoCuenta = metodoPagoClienteDto.TransferenciaBancaria.TipoCuenta
            } : null
        };
    }

    private static MetodoPagoClienteDto MapearMetodoPagoClienteADto(
        SaludSa.Ventas.Core.Cliente.Dominio.Entidades.MetodoPagoCliente metodoPago)
    {
        TarjetaCreditoClienteDto? tarjetaCredito = null;
        TransferenciaBancariaClienteDto? transferenciaBancaria = null;

        if (!string.IsNullOrWhiteSpace(metodoPago.InformacionMetodoPago))
        {
            try
            {
                var informacion = JsonSerializer.Deserialize<JsonElement>(metodoPago.InformacionMetodoPago);
                
                if (informacion.TryGetProperty("NumeroTarjeta", out _))
                {
                    var tarjetaData = JsonSerializer.Deserialize<JsonElement>(metodoPago.InformacionMetodoPago);
                    tarjetaCredito = new TarjetaCreditoClienteDto
                    {
                        NumeroTarjeta = tarjetaData.GetProperty("NumeroTarjeta").GetString() ?? string.Empty,
                        TitularTarjeta = tarjetaData.GetProperty("TitularTarjeta").GetString() ?? string.Empty,
                        FechaExpiracion = tarjetaData.GetProperty("FechaExpiracion").GetString() ?? string.Empty,
                        TipoTarjeta = tarjetaData.GetProperty("TipoTarjeta").GetString() ?? string.Empty,
                        Ultimos4Digitos = tarjetaData.TryGetProperty("Ultimos4Digitos", out var ultimos4Prop)
                            ? ultimos4Prop.GetString() ?? string.Empty
                            : string.Empty
                    };
                }
                else if (informacion.TryGetProperty("NombreBanco", out _))
                {
                    var transferenciaData = JsonSerializer.Deserialize<JsonElement>(metodoPago.InformacionMetodoPago);
                    transferenciaBancaria = new TransferenciaBancariaClienteDto
                    {
                        NombreBanco = transferenciaData.GetProperty("NombreBanco").GetString() ?? string.Empty,
                        NumeroCuenta = transferenciaData.GetProperty("NumeroCuenta").GetString() ?? string.Empty,
                        TipoCuenta = transferenciaData.GetProperty("TipoCuenta").GetString() ?? string.Empty,
                        Ultimos4Digitos = transferenciaData.TryGetProperty("Ultimos4Digitos", out var ultimos4Prop)
                            ? ultimos4Prop.GetString() ?? string.Empty
                            : string.Empty
                    };
                }
            }
            catch
            {
                // Si falla la deserialización, se dejan como null
            }
        }

        return new MetodoPagoClienteDto
        {
            IdMetodosPago = metodoPago.IdMetodosPago,
            IdClientes = metodoPago.IdClientes,
            IdCatTipoMetodoPago = metodoPago.IdCatTipoMetodoPago,
            InformacionMetodoPago = metodoPago.InformacionMetodoPago,
            Observaciones = metodoPago.Observaciones,
            Activo = metodoPago.Activo,
            FechaCreacion = metodoPago.FechaCreacion,
            TarjetaCredito = tarjetaCredito,
            TransferenciaBancaria = transferenciaBancaria
        };
    }

    private async Task<Resultado<List<DocumentoDto>>> ProcesarDocumentosAsync(
        List<DocumentoCompletoRequest>? documentosRequest,
        Venta venta,
        string usuarioAuditoria,
        CancellationToken cancellationToken)
    {
        var documentosDto = new List<DocumentoDto>();

        if (documentosRequest == null || documentosRequest.Count == 0)
        {
            return Resultado<List<DocumentoDto>>.Exito(documentosDto);
        }

        foreach (var documentoRequest in documentosRequest)
        {
            var resultadoDocumento = await ProcesarDocumentoIndividualAsync(
                documentoRequest, venta, usuarioAuditoria, cancellationToken);

            if (!resultadoDocumento.EsExitoso)
            {
                return Resultado<List<DocumentoDto>>.Fallo(resultadoDocumento.Error);
            }

            documentosDto.Add(resultadoDocumento.Valor!);
        }

        return Resultado<List<DocumentoDto>>.Exito(documentosDto);
    }

    private async Task<Resultado<DocumentoDto>> ProcesarDocumentoIndividualAsync(
        DocumentoCompletoRequest documentoRequest,
        Venta venta,
        string usuarioAuditoria,
        CancellationToken cancellationToken)
    {
        var validacionDocumento = ValidarDocumento(documentoRequest);
        if (validacionDocumento != null)
        {
            return Resultado<DocumentoDto>.Fallo(validacionDocumento);
        }

        var esNuevoDocumento = documentoRequest.IdDocumentos == null || documentoRequest.IdDocumentos == Guid.Empty;
        var resultadoDocumento = esNuevoDocumento
            ? await CrearDocumentoNuevoAsync(documentoRequest, venta, usuarioAuditoria, cancellationToken)
            : await ActualizarDocumentoExistenteAsync(documentoRequest, venta, usuarioAuditoria, cancellationToken);

        if (!resultadoDocumento.EsExitoso)
        {
            return Resultado<DocumentoDto>.Fallo(resultadoDocumento.Error);
        }

        var documento = resultadoDocumento.Valor!;

        await ActualizarNumeroCertificadoEnReportesAsync(documento, cancellationToken);

        return Resultado<DocumentoDto>.Exito(MapearDocumentoADto(documento));
    }

    private async Task<Resultado<Documento>> CrearDocumentoNuevoAsync(
        DocumentoCompletoRequest documentoRequest,
        Venta venta,
        string usuarioAuditoria,
        CancellationToken cancellationToken)
    {
        var documento = new Documento
        {
            IdDocumentos = Guid.NewGuid(),
            IdVentas = venta.IdVentas,
            IdCatTipoDocumento = documentoRequest.IdCatTipoDocumento,
            NumeroCertificado = documentoRequest.NumeroCertificado,
            Repositorio = documentoRequest.Repositorio,
            NombreArchivo = documentoRequest.NombreArchivo,
            Extension = documentoRequest.Extension,
            Tamanio = documentoRequest.Tamanio,
            IdCatEstadoDocumento = documentoRequest.IdCatEstadoDocumento,
            IdGeneradoPorUsuario = documentoRequest.IdGeneradoPorUsuario,
            FechaGeneracion = documentoRequest.FechaGeneracion,
            ReferenciaExterna = documentoRequest.ReferenciaExterna ?? string.Empty,
            Activo = true,
            FechaCreacion = DateTime.UtcNow,
            UsuarioCreacion = usuarioAuditoria
        };

        await _context.Documentos.AddAsync(documento, cancellationToken);
        return Resultado<Documento>.Exito(documento);
    }

    private async Task<Resultado<Documento>> ActualizarDocumentoExistenteAsync(
        DocumentoCompletoRequest documentoRequest,
        Venta venta,
        string usuarioAuditoria,
        CancellationToken cancellationToken)
    {
        var idDocumento = documentoRequest.IdDocumentos!.Value;
        var documento = await _context.Documentos
            .FirstOrDefaultAsync(d => d.IdDocumentos == idDocumento, cancellationToken);

        if (documento == null)
        {
            return Resultado<Documento>.Fallo($"No se encontró el documento con ID {idDocumento}");
        }

        if (documento.IdVentas != venta.IdVentas)
        {
            return Resultado<Documento>.Fallo("El documento no pertenece a esta venta");
        }

        documento.IdCatTipoDocumento = documentoRequest.IdCatTipoDocumento;
        documento.NumeroCertificado = documentoRequest.NumeroCertificado;
        documento.Repositorio = documentoRequest.Repositorio;
        documento.NombreArchivo = documentoRequest.NombreArchivo;
        documento.Extension = documentoRequest.Extension;
        documento.Tamanio = documentoRequest.Tamanio;
        documento.IdCatEstadoDocumento = documentoRequest.IdCatEstadoDocumento;
        documento.IdGeneradoPorUsuario = documentoRequest.IdGeneradoPorUsuario;
        documento.FechaGeneracion = documentoRequest.FechaGeneracion;
        documento.ReferenciaExterna = documentoRequest.ReferenciaExterna ?? string.Empty;
        documento.FechaModificacion = DateTime.UtcNow;
        documento.UsuarioModificacion = usuarioAuditoria;

        return Resultado<Documento>.Exito(documento);
    }

    private async Task ActualizarNumeroCertificadoEnReportesAsync(
        Documento documento,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(documento.NumeroCertificado))
        {
            return;
        }

        try
        {
            await _actualizarNumeroCertificadoServicio.ActualizarNumeroCertificadoAsync(
                documento.IdVentas,
                documento.NumeroCertificado,
                cancellationToken);
        }
        catch (Exception ex)
        {
            // Log del error pero no fallar el proceso de guardado del documento
            // El número de certificado se guarda en Ventas.Documentos aunque falle la actualización en reportes
            _loggerEventGrid.Warning(
                $"No se pudo actualizar el número de certificado en tablas de reportes para venta {documento.IdVentas}: {ex.Message}");
        }
    }

    private static DocumentoDto MapearDocumentoADto(Documento documento)
    {
        return new DocumentoDto(
            IdDocumentos: documento.IdDocumentos,
            IdVentas: documento.IdVentas,
            IdCatTipoDocumento: documento.IdCatTipoDocumento,
            NumeroCertificado: documento.NumeroCertificado,
            Repositorio: documento.Repositorio,
            NombreArchivo: documento.NombreArchivo,
            Extension: documento.Extension,
            Tamanio: documento.Tamanio,
            IdCatEstadoDocumento: documento.IdCatEstadoDocumento,
            IdGeneradoPorUsuario: documento.IdGeneradoPorUsuario,
            FechaGeneracion: documento.FechaGeneracion,
            ReferenciaExterna: documento.ReferenciaExterna,
            Activo: documento.Activo,
            FechaCreacion: documento.FechaCreacion,
            FechaModificacion: documento.FechaModificacion,
            FechaEliminacion: documento.FechaEliminacion,
            UsuarioCreacion: documento.UsuarioCreacion,
            UsuarioModificacion: documento.UsuarioModificacion,
            UsuarioEliminacion: documento.UsuarioEliminacion);
    }

    private async Task<Resultado<List<InmuebleDto>>> ProcesarInmueblesAsync(
        List<InmuebleCompletoRequest>? inmueblesRequest,
        Venta venta,
        string usuarioAuditoria,
        CancellationToken cancellationToken)
    {
        var inmueblesDto = new List<InmuebleDto>();

        if (inmueblesRequest == null || inmueblesRequest.Count == 0)
        {
            return Resultado<List<InmuebleDto>>.Exito(inmueblesDto);
        }

        foreach (var inmuebleRequest in inmueblesRequest)
        {
            var validacionInmueble = ValidarInmueble(inmuebleRequest);
            if (validacionInmueble != null)
            {
                return Resultado<List<InmuebleDto>>.Fallo(validacionInmueble);
            }

            Inmueble inmueble;
            if (inmuebleRequest.IdInmuebles == null || inmuebleRequest.IdInmuebles == Guid.Empty)
            {
                inmueble = new Inmueble
                {
                    IdInmuebles = Guid.NewGuid(),
                    IdVentas = venta.IdVentas,
                    IdCatTipoBien = inmuebleRequest.IdCatTipoBien,
                    IdCatProvincia = inmuebleRequest.IdCatProvincia,
                    IdCatCiudad = inmuebleRequest.IdCatCiudad,
                    CallePrincipal = inmuebleRequest.CallePrincipal ?? string.Empty,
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
                await _context.Inmuebles.AddAsync(inmueble, cancellationToken);
            }
            else
            {
                var idInmueble = inmuebleRequest.IdInmuebles!.Value;
                var inmuebleEncontrado = await _context.Inmuebles
                    .FirstOrDefaultAsync(i => i.IdInmuebles == idInmueble, cancellationToken);

                if (inmuebleEncontrado == null)
                {
                    return Resultado<List<InmuebleDto>>.Fallo(
                        $"No se encontró el inmueble con ID {idInmueble}");
                }

                inmueble = inmuebleEncontrado;

                if (inmueble.IdVentas != venta.IdVentas)
                {
                    return Resultado<List<InmuebleDto>>.Fallo(
                        "El inmueble no pertenece a esta venta");
                }

                inmueble.IdCatTipoBien = inmuebleRequest.IdCatTipoBien;
                inmueble.IdCatProvincia = inmuebleRequest.IdCatProvincia;
                inmueble.IdCatCiudad = inmuebleRequest.IdCatCiudad;
                inmueble.CallePrincipal = inmuebleRequest.CallePrincipal ?? string.Empty;
                inmueble.CalleSecundaria = inmuebleRequest.CalleSecundaria;
                inmueble.Sector = inmuebleRequest.Sector;
                inmueble.NombreConjunto = inmuebleRequest.NombreConjunto;
                inmueble.NumeroManzana = inmuebleRequest.NumeroManzana;
                inmueble.NumeroCasa = inmuebleRequest.NumeroCasa;
                inmueble.AnioConstruccion = inmuebleRequest.AnioConstruccion;
                inmueble.NumeroPisos = inmuebleRequest.NumeroPisos;
                inmueble.DistanciaMarMetros = inmuebleRequest.DistanciaMarMetros;
                inmueble.EsRegionInsular = inmuebleRequest.EsRegionInsular;
                inmueble.EsZonaUrbana = inmuebleRequest.EsZonaUrbana;
                inmueble.CumpleValidaciones = inmuebleRequest.CumpleValidaciones;
                inmueble.Observaciones = inmuebleRequest.Observaciones;
                inmueble.FechaModificacion = DateTime.UtcNow;
                inmueble.UsuarioModificacion = usuarioAuditoria;
            }

            inmueblesDto.Add(new InmuebleDto(
                IdInmuebles: inmueble.IdInmuebles,
                IdVentas: inmueble.IdVentas,
                IdCatTipoBien: inmueble.IdCatTipoBien,
                IdCatProvincia: inmueble.IdCatProvincia,
                IdCatCiudad: inmueble.IdCatCiudad,
                CallePrincipal: inmueble.CallePrincipal,
                CalleSecundaria: inmueble.CalleSecundaria,
                Sector: inmueble.Sector,
                NombreConjunto: inmueble.NombreConjunto,
                NumeroManzana: inmueble.NumeroManzana,
                NumeroCasa: inmueble.NumeroCasa,
                AnioConstruccion: inmueble.AnioConstruccion,
                NumeroPisos: inmueble.NumeroPisos,
                DistanciaMarMetros: inmueble.DistanciaMarMetros,
                EsRegionInsular: inmueble.EsRegionInsular,
                EsZonaUrbana: inmueble.EsZonaUrbana,
                CumpleValidaciones: inmueble.CumpleValidaciones,
                Observaciones: inmueble.Observaciones,
                Activo: inmueble.Activo,
                FechaCreacion: inmueble.FechaCreacion,
                FechaModificacion: inmueble.FechaModificacion,
                FechaEliminacion: inmueble.FechaEliminacion,
                UsuarioCreacion: inmueble.UsuarioCreacion,
                UsuarioModificacion: inmueble.UsuarioModificacion,
                UsuarioEliminacion: inmueble.UsuarioEliminacion));
        }

        return Resultado<List<InmuebleDto>>.Exito(inmueblesDto);
    }

    private static VentaDto CrearVentaDto(Venta venta)
    {
        return new VentaDto(
            IdVentas: venta.IdVentas,
            IdVentasPadre: venta.IdVentasPadre,
            IdCompania: venta.IdCompania,
            IdClienteTipoContratante: venta.IdClienteTipoContratante,
            IdClienteTipoTitular: venta.IdClienteTipoTitular,
            IdIntervinienteTipoFacturacion: venta.IdIntervinienteTipoFacturacion,
            IdGrupoProducto: venta.IdGrupoProducto,
            IdProducto: venta.IdProducto,
            IdPlan: venta.IdPlan,
            IdCatPeriodicidadPago: venta.IdCatPeriodicidadPago,
            Monto: venta.Monto,
            IdCatFormaPago: venta.IdCatFormaPago,
            IdCatEtapa: venta.IdCatEtapa,
            IdCatEstado: venta.IdCatEstado ?? string.Empty,
            IdCatTipoVenta: venta.IdCatTipoVenta,
            IdVendedor: venta.IdVendedor,
            IdJerarquiaZona: venta.IdJerarquiaZona,
            IdLugar: venta.IdLugar,
            Activo: venta.Activo,
            FechaCreacion: venta.FechaCreacion,
            FechaModificacion: venta.FechaModificacion,
            FechaEliminacion: venta.FechaEliminacion,
            UsuarioCreacion: venta.UsuarioCreacion,
            UsuarioModificacion: venta.UsuarioModificacion,
            UsuarioEliminacion: venta.UsuarioEliminacion);
    }

    private static Resultado<GuardarVentaCompletaResponse>? ValidarRequestInicial(
        GuardarVentaCompletaRequest request,
        Guid idCompania,
        bool esCreacion)
    {
        if (idCompania == Guid.Empty)
        {
            return Resultado<GuardarVentaCompletaResponse>.Fallo("El IdCompania es requerido");
        }

        if (esCreacion)
        {
            // Validación básica (métodos de pago)
            // La validación de inmuebles se hace por separado de forma asíncrona
            return ValidarCreacionRequestBasico(request);
        }

        return null;
    }

    private async Task<Resultado<Venta>> ObtenerOCrearVentaAsync(
        GuardarVentaCompletaRequest request,
        Guid idCompania,
        string usuarioAuditoria,
        bool esCreacion,
        CancellationToken cancellationToken)
    {
        if (esCreacion)
        {
            var venta = await CrearVentaAsync(request, idCompania, usuarioAuditoria, cancellationToken);
            return Resultado<Venta>.Exito(venta);
        }

        return await ActualizarVentaAsync(request, idCompania, usuarioAuditoria, cancellationToken);
    }

    private async Task<Resultado<(List<MetodoPagoDto> metodosPago, List<DocumentoDto> documentos, List<InmuebleDto> inmuebles)>> ProcesarRelacionesAsync(
        GuardarVentaCompletaRequest request,
        Venta venta,
        string usuarioAuditoria,
        CancellationToken cancellationToken)
    {
        var resultadoMetodosPago = await ProcesarMetodosPagoAsync(request.MetodosPago, venta, usuarioAuditoria, cancellationToken);
        if (!resultadoMetodosPago.EsExitoso)
        {
            return Resultado<(List<MetodoPagoDto>, List<DocumentoDto>, List<InmuebleDto>)>.Fallo(resultadoMetodosPago.Error);
        }

        var resultadoDocumentos = await ProcesarDocumentosAsync(request.Documentos, venta, usuarioAuditoria, cancellationToken);
        if (!resultadoDocumentos.EsExitoso)
        {
            return Resultado<(List<MetodoPagoDto>, List<DocumentoDto>, List<InmuebleDto>)>.Fallo(resultadoDocumentos.Error);
        }

        var resultadoInmuebles = await ProcesarInmueblesAsync(request.Inmuebles, venta, usuarioAuditoria, cancellationToken);
        if (!resultadoInmuebles.EsExitoso)
        {
            return Resultado<(List<MetodoPagoDto>, List<DocumentoDto>, List<InmuebleDto>)>.Fallo(resultadoInmuebles.Error);
        }

        return Resultado<(List<MetodoPagoDto>, List<DocumentoDto>, List<InmuebleDto>)>.Exito(
            (resultadoMetodosPago.Valor!, resultadoDocumentos.Valor!, resultadoInmuebles.Valor!));
    }

    private static GuardarVentaCompletaResponse ConstruirResponse(
        Venta venta,
        List<MetodoPagoDto> metodosPago,
        List<DocumentoDto> documentos,
        List<InmuebleDto> inmuebles)
    {
        var ventaDto = CrearVentaDto(venta);
        return new GuardarVentaCompletaResponse(
            Venta: ventaDto,
            MetodosPago: metodosPago,
            Documentos: documentos,
            Inmuebles: inmuebles);
    }

    /// <summary>
    /// Desactiva la venta padre cuando se crea una nueva venta con IdVentasPadre.
    /// Esto es parte del flujo de cambio de plan: la venta original se marca como inactiva
    /// y la nueva venta toma su lugar.
    /// </summary>
    private async Task<Resultado<bool>> DesactivarVentaPadreAsync(
        Guid idVentasPadre,
        string usuarioAuditoria,
        CancellationToken cancellationToken)
    {
        var ventaPadre = await _context.Ventas
            .FirstOrDefaultAsync(v => v.IdVentas == idVentasPadre, cancellationToken);

        if (ventaPadre == null)
        {
            return Resultado<bool>.Fallo($"No se encontró la venta padre con ID {idVentasPadre}");
        }

        // Desactivar la venta padre
        ventaPadre.Activo = false;
        ventaPadre.FechaModificacion = DateTime.UtcNow;
        ventaPadre.UsuarioModificacion = usuarioAuditoria;

        // NOTA: Los métodos de pago ahora están en Clientes.MetodosPago y no se desactivan
        // cuando se desactiva una venta padre, ya que pertenecen al cliente, no a la venta.

        var documentosPadre = await _context.Documentos
            .Where(d => d.IdVentas == idVentasPadre && d.Activo)
            .ToListAsync(cancellationToken);
        
        foreach (var documento in documentosPadre)
        {
            documento.Activo = false;
            documento.FechaModificacion = DateTime.UtcNow;
            documento.UsuarioModificacion = usuarioAuditoria;
        }

        var inmueblesPadre = await _context.Inmuebles
            .Where(i => i.IdVentas == idVentasPadre && i.Activo)
            .ToListAsync(cancellationToken);
        
        foreach (var inmueble in inmueblesPadre)
        {
            inmueble.Activo = false;
            inmueble.FechaModificacion = DateTime.UtcNow;
            inmueble.UsuarioModificacion = usuarioAuditoria;
        }

        return Resultado<bool>.Exito(true);
    }

    private async Task<Resultado<GuardarVentaCompletaResponse>> EjecutarTransaccionAsync(
        GuardarVentaCompletaRequest request,
        Guid idCompania,
        string usuarioAuditoria,
        CancellationToken cancellationToken)
    {
        await using var transaction = await _context.Database.BeginTransactionAsync(cancellationToken);

        try
        {
            return await ProcesarTransaccionAsync(request, idCompania, usuarioAuditoria, transaction, cancellationToken);
        }
        catch (Exception ex)
        {
            await transaction.RollbackAsync(cancellationToken);
            return ManejarErrorTransaccion(ex);
        }
    }

    /// <summary>
    /// Procesa la transacción de guardado de venta completa
    /// </summary>
    private async Task<Resultado<GuardarVentaCompletaResponse>> ProcesarTransaccionAsync(
        GuardarVentaCompletaRequest request,
        Guid idCompania,
        string usuarioAuditoria,
        Microsoft.EntityFrameworkCore.Storage.IDbContextTransaction transaction,
        CancellationToken cancellationToken)
    {
        var esCreacion = !request.IdVentas.HasValue || request.IdVentas.Value == Guid.Empty;

        // Validaciones ANTES de crear cualquier entidad (no necesitan rollback)
        var resultadoValidaciones = await EjecutarValidacionesAsync(request, idCompania, esCreacion, cancellationToken);
        if (resultadoValidaciones != null)
        {
            return resultadoValidaciones;
        }

        // Crear y procesar venta
        var resultadoProcesamiento = await CrearYProcesarVentaAsync(
            request, idCompania, usuarioAuditoria, esCreacion, transaction, cancellationToken);
        
        if (!resultadoProcesamiento.EsExitoso)
        {
            return ConvertirResultadoProcesamiento(resultadoProcesamiento);
        }

        var (venta, relaciones) = resultadoProcesamiento.Valor!;

        // Desactivar venta padre si es necesario
        var resultadoDesactivacion = await ProcesarDesactivacionVentaPadreAsync(
            request, esCreacion, usuarioAuditoria, transaction, cancellationToken);
        
        if (!resultadoDesactivacion.EsExitoso)
        {
            return resultadoDesactivacion;
        }

        // Guardar cambios y confirmar transacción
        await GuardarCambiosYConfirmarTransaccionAsync(venta, transaction, cancellationToken);

        return CrearRespuestaExito(venta, relaciones);
    }

    /// <summary>
    /// Convierte el resultado de procesamiento a resultado de respuesta
    /// </summary>
    private static Resultado<GuardarVentaCompletaResponse> ConvertirResultadoProcesamiento(
        Resultado<(Venta Venta, (List<MetodoPagoDto>, List<DocumentoDto>, List<InmuebleDto>) Relaciones)> resultado)
    {
        return Resultado<GuardarVentaCompletaResponse>.Fallo(resultado.Error);
    }

    /// <summary>
    /// Crea la respuesta exitosa con los datos procesados
    /// </summary>
    private static Resultado<GuardarVentaCompletaResponse> CrearRespuestaExito(
        Venta venta,
        (List<MetodoPagoDto> MetodosPago, List<DocumentoDto> Documentos, List<InmuebleDto> Inmuebles) relaciones)
    {
        var (metodosPago, documentos, inmuebles) = relaciones;
        var response = ConstruirResponse(venta, metodosPago, documentos, inmuebles);
        return Resultado<GuardarVentaCompletaResponse>.Exito(response);
    }

    /// <summary>
    /// Ejecuta todas las validaciones necesarias antes de crear entidades
    /// </summary>
    private async Task<Resultado<GuardarVentaCompletaResponse>?> EjecutarValidacionesAsync(
        GuardarVentaCompletaRequest request,
        Guid idCompania,
        bool esCreacion,
        CancellationToken cancellationToken)
    {
        var validacionInicial = ValidarRequestInicial(request, idCompania, esCreacion);
        if (validacionInicial != null)
        {
            return validacionInicial;
        }

        var validacionVenta = ValidarVenta(request);
        if (validacionVenta != null)
        {
            return Resultado<GuardarVentaCompletaResponse>.Fallo(validacionVenta);
        }

        // Validar inmuebles según tipo de producto (solo en creación)
        if (esCreacion)
        {
            var validacionInmuebles = await ValidarInmueblesSegunTipoProductoAsync(request, cancellationToken);
            if (validacionInmuebles != null)
            {
                return validacionInmuebles;
            }

            // Validar que cliente natural no tenga venta activa de bienes con la misma dirección
            var validacionDireccionDuplicada = await ValidarDireccionDuplicadaClienteNaturalAsync(request, idCompania, cancellationToken);
            if (validacionDireccionDuplicada != null)
            {
                return validacionDireccionDuplicada;
            }
        }

        return null;
    }

    /// <summary>
    /// Crea la venta y procesa sus relaciones
    /// </summary>
    private async Task<Resultado<(Venta Venta, (List<MetodoPagoDto>, List<DocumentoDto>, List<InmuebleDto>) Relaciones)>> CrearYProcesarVentaAsync(
        GuardarVentaCompletaRequest request,
        Guid idCompania,
        string usuarioAuditoria,
        bool esCreacion,
        Microsoft.EntityFrameworkCore.Storage.IDbContextTransaction transaction,
        CancellationToken cancellationToken)
    {
        var resultadoVenta = await ObtenerOCrearVentaAsync(request, idCompania, usuarioAuditoria, esCreacion, cancellationToken);
        if (!resultadoVenta.EsExitoso)
        {
            await transaction.RollbackAsync(cancellationToken);
            return Resultado<(Venta, (List<MetodoPagoDto>, List<DocumentoDto>, List<InmuebleDto>))>.Fallo(resultadoVenta.Error);
        }

        var venta = resultadoVenta.Valor!;
        var resultadoRelaciones = await ProcesarRelacionesAsync(request, venta, usuarioAuditoria, cancellationToken);
        if (!resultadoRelaciones.EsExitoso)
        {
            await transaction.RollbackAsync(cancellationToken);
            return Resultado<(Venta, (List<MetodoPagoDto>, List<DocumentoDto>, List<InmuebleDto>))>.Fallo(resultadoRelaciones.Error);
        }

        return Resultado<(Venta, (List<MetodoPagoDto>, List<DocumentoDto>, List<InmuebleDto>))>.Exito((venta, resultadoRelaciones.Valor!));
    }

    /// <summary>
    /// Procesa la desactivación de la venta padre si es necesario
    /// </summary>
    private async Task<Resultado<GuardarVentaCompletaResponse>> ProcesarDesactivacionVentaPadreAsync(
        GuardarVentaCompletaRequest request,
        bool esCreacion,
        string usuarioAuditoria,
        Microsoft.EntityFrameworkCore.Storage.IDbContextTransaction transaction,
        CancellationToken cancellationToken)
    {
        if (!esCreacion || !request.IdVentasPadre.HasValue || request.IdVentasPadre.Value == Guid.Empty)
        {
            return Resultado<GuardarVentaCompletaResponse>.Exito(null!);
        }

        var resultadoDesactivacion = await DesactivarVentaPadreAsync(
            request.IdVentasPadre.Value,
            usuarioAuditoria,
            cancellationToken);
        
        if (!resultadoDesactivacion.EsExitoso)
        {
            await transaction.RollbackAsync(cancellationToken);
            return Resultado<GuardarVentaCompletaResponse>.Fallo(resultadoDesactivacion.Error);
        }

        return Resultado<GuardarVentaCompletaResponse>.Exito(null!);
    }

    /// <summary>
    /// Guarda los cambios en la base de datos y confirma la transacción
    /// </summary>
    private async Task GuardarCambiosYConfirmarTransaccionAsync(
        Venta venta,
        Microsoft.EntityFrameworkCore.Storage.IDbContextTransaction transaction,
        CancellationToken cancellationToken)
    {
        // Solo aquí se persisten todos los cambios de forma atómica
        var cambiosMetodosPago = _context.ChangeTracker.Entries<SaludSa.Ventas.Core.Cliente.Dominio.Entidades.MetodoPagoCliente>()
            .Where(e => e.State == Microsoft.EntityFrameworkCore.EntityState.Added)
            .ToList();
        
        _loggerEventGrid.Info(
            "Guardando cambios en la base de datos",
            new Dictionary<string, string>
            {
                { CLAVE_LOG_ID_VENTAS, venta.IdVentas.ToString() },
                { "CantidadMetodosPagoEnContexto", cambiosMetodosPago.Count.ToString() },
                { "IdsMetodosPago", string.Join(", ", cambiosMetodosPago.Select(e => e.Entity.IdMetodosPago.ToString())) }
            });

        try
        {
            await _context.SaveChangesAsync(cancellationToken);
            _loggerEventGrid.Info(
                "SaveChangesAsync completado exitosamente",
                new Dictionary<string, string>
                {
                    { CLAVE_LOG_ID_VENTAS, venta.IdVentas.ToString() }
                });
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al guardar cambios en SaveChangesAsync",
                ex,
                new Dictionary<string, string>
                {
                    { CLAVE_LOG_ID_VENTAS, venta.IdVentas.ToString() },
                    { "Mensaje", ex.Message },
                    { "InnerException", ex.InnerException?.Message ?? string.Empty }
                });
            throw;
        }

        await transaction.CommitAsync(cancellationToken);

        _loggerEventGrid.Info(
            "Transacción completada exitosamente",
            new Dictionary<string, string>
            {
                { CLAVE_LOG_ID_VENTAS, venta.IdVentas.ToString() }
            });
    }

    /// <summary>
    /// Maneja los errores durante la transacción
    /// </summary>
    private Resultado<GuardarVentaCompletaResponse> ManejarErrorTransaccion(Exception ex)
    {
        _loggerEventGrid.Error(
            "Error en transacción de GuardarVentaCompleta",
            ex,
            new Dictionary<string, string>
            {
                { "Mensaje", ex.Message },
                { "InnerException", ex.InnerException?.Message ?? string.Empty }
            });

        return Resultado<GuardarVentaCompletaResponse>.Fallo(
            $"Error al guardar venta completa: {ex.Message}");
    }

    #endregion

    /// <summary>
    /// Ejecuta el guardado de una venta completa con todas sus relaciones
    /// </summary>
    public async Task<Resultado<GuardarVentaCompletaResponse>> EjecutarAsync(
        GuardarVentaCompletaRequest request,
        Guid idCompania,
        string usuarioAuditoria,
        CancellationToken cancellationToken = default)
    {
        var strategy = _context.Database.CreateExecutionStrategy();
        return await strategy.ExecuteAsync(() => EjecutarTransaccionAsync(request, idCompania, usuarioAuditoria, cancellationToken));
    }

    #region Métodos Privados de Validación

    private static string? ValidarVenta(GuardarVentaCompletaRequest request)
    {
        if (request.Monto <= 0)
        {
            return "El monto debe ser mayor a cero";
        }

        if (request.IdClienteTipoContratante == Guid.Empty)
        {
            return "El IdClienteTipoContratante es requerido";
        }

        if (request.IdClienteTipoTitular == Guid.Empty)
        {
            return "El IdClienteTipoTitular es requerido";
        }

        if (request.IdVendedor == Guid.Empty)
        {
            return "El IdVendedor es requerido";
        }

        return null;
    }

    private static string? ValidarMetodoPago(MetodoPagoCompletoRequest request)
    {
        // Si viene IdMetodosPagoCliente, no se requiere validar TarjetaCredito/TransferenciaBancaria
        if (request.IdMetodosPagoCliente.HasValue && request.IdMetodosPagoCliente.Value != Guid.Empty)
        {
            // Solo validar que tenga el tipo de método de pago
            if (string.IsNullOrWhiteSpace(request.IdCatTipoMetodoPago))
            {
                return "El tipo de método de pago es requerido";
            }
            return null;
        }

        if (string.IsNullOrWhiteSpace(request.IdCatTipoMetodoPago))
        {
            return "El tipo de método de pago es requerido";
        }

        // Validar que según el tipo, venga la información correspondiente
        // Nota: Aquí asumimos que hay constantes o catálogos que definen los tipos
        // Por ahora, validamos que al menos venga uno de los dos
        if (request.TarjetaCredito == null && request.TransferenciaBancaria == null)
        {
            return "Debe proporcionar información de TarjetaCredito o TransferenciaBancaria según el tipo de método de pago";
        }

        if (request.TarjetaCredito != null && request.TransferenciaBancaria != null)
        {
            return "No puede proporcionar tanto TarjetaCredito como TransferenciaBancaria al mismo tiempo";
        }

        return null;
    }

    private static string? ValidarDocumento(DocumentoCompletoRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.NumeroCertificado))
        {
            return "El número de certificado es requerido";
        }

        if (string.IsNullOrWhiteSpace(request.Repositorio))
        {
            return "El repositorio es requerido";
        }

        if (string.IsNullOrWhiteSpace(request.NombreArchivo))
        {
            return "El nombre del archivo es requerido";
        }

        if (request.Tamanio <= 0)
        {
            return "El tamaño del archivo debe ser mayor a cero";
        }

        return null;
    }

    private static string? ValidarInmueble(InmuebleCompletoRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.CallePrincipal))
        {
            return "La calle principal es requerida";
        }

        if (string.IsNullOrWhiteSpace(request.NumeroCasa))
        {
            return "El número de casa es requerido";
        }

        return null;
    }

    /// <summary>
    /// Valida que un cliente natural no tenga una venta activa de bienes con la misma dirección del inmueble
    /// </summary>
    private async Task<Resultado<GuardarVentaCompletaResponse>?> ValidarDireccionDuplicadaClienteNaturalAsync(
        GuardarVentaCompletaRequest request,
        Guid idCompania,
        CancellationToken cancellationToken)
    {
        // Solo validar si es producto tipo bienes (IdGrupoProducto = 2)
        if (!EsProductoTipoBienes(request.IdGrupoProducto))
        {
            return null;
        }

        // Verificar que tenga inmuebles para validar
        if (request.Inmuebles == null || request.Inmuebles.Count == 0)
        {
            return null;
        }

        // Obtener el cliente contratante para verificar si es natural
        var clienteContratante = await _context.Clientes
            .AsNoTracking()
            .Include(c => c.Interviniente)
            .FirstOrDefaultAsync(c => c.IdClientes == request.IdClienteTipoContratante && c.Activo, cancellationToken);

        if (clienteContratante == null || clienteContratante.Interviniente == null)
        {
            return null; // No se puede validar si no existe el cliente o interviniente
        }

        // Verificar si es cliente natural (sin razón social)
        var esClienteNatural = string.IsNullOrWhiteSpace(clienteContratante.Interviniente.RazonSocial);
        if (!esClienteNatural)
        {
            return null; // Solo validar para clientes naturales
        }

        // Consultar ventas activas del cliente que sean de tipo bienes
        var ventasActivasBienes = await _context.Ventas
            .AsNoTracking()
            .Where(v => v.Activo &&
                       v.IdCompania == idCompania &&
                       v.IdGrupoProducto == request.IdGrupoProducto &&
                       (v.IdClienteTipoContratante == request.IdClienteTipoContratante ||
                        v.IdClienteTipoTitular == request.IdClienteTipoContratante) &&
                       (v.IdCatEstado == "ACTIVA" || v.IdCatEstado == "COMPLETADA" || v.IdCatEstado == "APROBADA"))
            .ToListAsync(cancellationToken);

        if (ventasActivasBienes.Count == 0)
        {
            return null; // No hay ventas activas de bienes para este cliente
        }

        // Obtener los IDs de las ventas activas
        var idsVentasActivas = ventasActivasBienes.Select(v => v.IdVentas).ToList();

        // Obtener todos los inmuebles de las ventas activas
        var inmueblesExistentes = await _context.Inmuebles
            .AsNoTracking()
            .Where(i => i.Activo && idsVentasActivas.Contains(i.IdVentas))
            .ToListAsync(cancellationToken);

        // Comparar cada inmueble nuevo con los existentes
        foreach (var inmuebleNuevo in request.Inmuebles)
        {
            var inmuebleDuplicado = inmueblesExistentes
                .FirstOrDefault(i => SonDireccionesIguales(inmuebleNuevo, i));

            if (inmuebleDuplicado != null)
            {
                // Construir la dirección completa para el mensaje de error
                var direccionCompleta = ConstruirDireccionCompleta(inmuebleDuplicado);
                
                return Resultado<GuardarVentaCompletaResponse>.Fallo(
                    $"El cliente ya dispone de un plan activo para el bien en la dirección: {direccionCompleta}. No puede continuar con la venta.");
            }
        }

        return null;
    }

    /// <summary>
    /// Compara si dos inmuebles tienen la misma dirección
    /// </summary>
    private static bool SonDireccionesIguales(
        InmuebleCompletoRequest inmueble1,
        Inmueble inmueble2)
    {
        // Normalizar y comparar los campos principales de la dirección
        var callePrincipal1 = NormalizarTexto(inmueble1.CallePrincipal ?? string.Empty);
        var callePrincipal2 = NormalizarTexto(inmueble2.CallePrincipal ?? string.Empty);

        var numeroCasa1 = NormalizarTexto(inmueble1.NumeroCasa ?? string.Empty);
        var numeroCasa2 = NormalizarTexto(inmueble2.NumeroCasa ?? string.Empty);

        var sector1 = NormalizarTexto(inmueble1.Sector ?? string.Empty);
        var sector2 = NormalizarTexto(inmueble2.Sector ?? string.Empty);

        // Comparar provincia y ciudad
        var mismaProvincia = inmueble1.IdCatProvincia == inmueble2.IdCatProvincia;
        var mismaCiudad = inmueble1.IdCatCiudad == inmueble2.IdCatCiudad;

        // Dos direcciones son iguales si:
        // - Misma provincia y ciudad
        // - Misma calle principal
        // - Mismo número de casa
        // - Mismo sector (si ambos tienen sector)
        return mismaProvincia &&
               mismaCiudad &&
               callePrincipal1 == callePrincipal2 &&
               numeroCasa1 == numeroCasa2 &&
               (string.IsNullOrWhiteSpace(sector1) || string.IsNullOrWhiteSpace(sector2) || sector1 == sector2);
    }

    /// <summary>
    /// Normaliza un texto para comparación (mayúsculas, sin espacios extra)
    /// </summary>
    private static string NormalizarTexto(string texto)
    {
        if (string.IsNullOrWhiteSpace(texto))
            return string.Empty;

        return texto.Trim().ToUpperInvariant();
    }

    /// <summary>
    /// Construye la dirección completa del inmueble para mostrar en el mensaje de error
    /// </summary>
    private static string ConstruirDireccionCompleta(Inmueble inmueble)
    {
        var partes = new List<string>();

        if (!string.IsNullOrWhiteSpace(inmueble.CallePrincipal))
            partes.Add(inmueble.CallePrincipal.ToUpperInvariant());

        if (!string.IsNullOrWhiteSpace(inmueble.NumeroCasa))
            partes.Add(inmueble.NumeroCasa.ToUpperInvariant());

        if (!string.IsNullOrWhiteSpace(inmueble.Sector))
            partes.Add(inmueble.Sector.ToUpperInvariant());

        if (!string.IsNullOrWhiteSpace(inmueble.CalleSecundaria))
            partes.Add(inmueble.CalleSecundaria.ToUpperInvariant());

        var direccion = string.Join(" Y ", partes);
        
        if (string.IsNullOrWhiteSpace(direccion))
        {
            direccion = "DIRECCIÓN NO ESPECIFICADA";
        }

        return direccion;
    }

    #endregion
}
