using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Threading;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using SaludSa.Compartido.Dominio.Resultados;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Compartido.Grpc.Clientes;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Documentos;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Inmuebles;
using SaludSa.Ventas.Core.Certificado.Aplicacion.MetodosPago;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas;
using SaludSa.Ventas.Core.Certificado.Dominio.Servicios;
using SaludSa.Ventas.Core.Certificado.Entidades;
using SaludSa.Ventas.Core.Cliente.Dominio.Entidades;
using SaludSa.Ventas.Core.Shared.Aplicacion.Helpers;
using SaludSa.Ventas.Core.Shared.Aplicacion.UnidadTrabajo;

namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas.CasosDeUso;

/// <summary>
/// Caso de uso para guardar una venta completa con todas sus relaciones (crear o actualizar)
/// Maneja transacciones atómicas: si falla cualquier operación, se revierte la transacción completa
/// </summary>
public class GuardarVentaCompletaCasoDeUso
{
    private const string CLAVE_LOG_ID_VENTAS = "IdVentas";
    private const string CLAVE_LOG_ID_INMUEBLES = "IdInmuebles";
    private const string CLAVE_LOG_IDS_INMUEBLES_ADDED = "IdsInmueblesAdded";
    private const string CLAVE_LOG_IDS_INMUEBLES_MODIFIED = "IdsInmueblesModified";
    private const string CLAVE_LOG_CANTIDAD_INMUEBLES_ADDED = "CantidadInmueblesAdded";
    private const string CLAVE_LOG_CANTIDAD_INMUEBLES_MODIFIED = "CantidadInmueblesModified";

    private readonly IVentasUnidadTrabajo _unidadTrabajo;
    private readonly ILoggerPort _loggerEventGrid;
    private readonly IActualizarNumeroCertificadoReportesServicio _actualizarNumeroCertificadoServicio;
    private readonly ISeguridadGrpcClient _seguridadGrpcClient;
    private readonly ILogger<GuardarVentaCompletaCasoDeUso> _logger;

    public GuardarVentaCompletaCasoDeUso(
        IVentasUnidadTrabajo unidadTrabajo,
        ILoggerPort loggerEventGrid,
        IActualizarNumeroCertificadoReportesServicio actualizarNumeroCertificadoServicio,
        ISeguridadGrpcClient seguridadGrpcClient,
        ILogger<GuardarVentaCompletaCasoDeUso> logger)
    {
        _unidadTrabajo = unidadTrabajo ?? throw new ArgumentNullException(nameof(unidadTrabajo));
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
        _actualizarNumeroCertificadoServicio = actualizarNumeroCertificadoServicio ?? throw new ArgumentNullException(nameof(actualizarNumeroCertificadoServicio));
        _seguridadGrpcClient = seguridadGrpcClient ?? throw new ArgumentNullException(nameof(seguridadGrpcClient));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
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

        // Filtrar métodos de pago con tipo "OTRO" y idMetodosPago null (indica que no se envió método de pago)
        // Si después del filtro no quedan métodos válidos, se permite continuar sin métodos de pago
        var metodosPagoValidos = request.MetodosPago
            .Where(mp => !(mp.IdCatTipoMetodoPago == "OTRO" && 
                          (mp.IdMetodosPago == null || mp.IdMetodosPago == Guid.Empty)))
            .ToList();

        if (metodosPagoValidos.Count == 0)
        {
            // Si todos los métodos son "OTRO" con id null, se permite continuar sin métodos de pago
            // Esto significa que no se registró método de pago y se omite
            return null;
        }

        // Nota: La validación de inmuebles se hace en ValidarInmueblesSegunTipoProducto
        // basándose en si el producto es tipo BIENES (requiere inmuebles) o PERSONA (no requiere)

        return null;
    }

    /// <summary>
    /// Valida si los inmuebles son requeridos basándose en la venta padre.
    /// Si tiene venta padre con inmuebles, la venta hija también requiere inmuebles.
    /// Si no tiene venta padre, el frontend determina si envía inmuebles según el tipo de producto.
    /// La presencia de inmuebles indica que es un producto tipo BIENES.
    /// </summary>
    private async Task<Resultado<GuardarVentaCompletaResponse>?> ValidarInmueblesSegunTipoProductoAsync(
        GuardarVentaCompletaRequest request,
        CancellationToken cancellationToken)
    {
        // Si tiene venta padre, verificar si el padre tiene inmuebles (hereda el requerimiento)
        if (request.IdVentasPadre.HasValue && request.IdVentasPadre.Value != Guid.Empty)
        {
            var padreConInmuebles = await _unidadTrabajo.Inmuebles
                .AsNoTracking()
                .AnyAsync(i => i.IdVentas == request.IdVentasPadre.Value && i.Activo, cancellationToken);

            // Si el padre tiene inmuebles, la venta hija también debe tenerlos
            if (padreConInmuebles && (request.Inmuebles == null || request.Inmuebles.Count == 0))
            {
                return Resultado<GuardarVentaCompletaResponse>.Fallo(
                    "Los inmuebles son obligatorios para ventas hijas de productos tipo BIENES");
            }
        }

        // Si no tiene venta padre, el frontend es responsable de enviar inmuebles
        // según el tipo de producto seleccionado (BIENES requiere inmuebles, PERSONA no)
        // No validamos aquí porque la lógica de qué productos requieren inmuebles
        // está en el catálogo de planes y el frontend ya lo maneja

        return null;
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
            IdIntervinienteEmpresa = request.IdIntervinienteEmpresa,
            IdGrupoProducto = request.IdGrupoProducto,
            IdProducto = request.IdProducto,
            IdPlan = request.IdPlan,
            IdCatPeriodicidadPago = request.IdCatPeriodicidadPago,
            Monto = request.Monto,
            // IdMetodosPago se llena después de procesar los métodos de pago (ver línea 762)
            // Inicializar con array JSON vacío para evitar NULL en la base de datos
            IdMetodosPago = "[]", // Se actualizará con los IDs reales después de guardar los métodos de pago
            IdCatEtapa = request.IdCatEtapa,
            IdCatEstado = estadoVenta,
            IdCatTipoVenta = request.IdCatTipoVenta,
            IdVendedor = request.IdVendedor,
            IdJerarquiaZona = request.IdJerarquiaZona,
            IdLugar = request.IdLugar,
            FechaVenta = request.FechaVenta,
            Activo = true,
            FechaCreacion = DateTime.UtcNow,
            UsuarioCreacion = usuarioAuditoria
        };

        // Solo agregar al contexto, NO guardar aún.
        // El SaveChangesAsync se hará al final de la transacción para garantizar atomicidad.
        await _unidadTrabajo.Ventas.AddAsync(venta, cancellationToken);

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
        // IMPORTANTE: Cargar la venta sin incluir relaciones de navegación para evitar conflictos con el ChangeTracker
        var venta = await _unidadTrabajo.Ventas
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
        
        // CRÍTICO: Desasociar cualquier inmueble que pueda estar en la propiedad de navegación
        // Esto previene que EF agregue automáticamente el inmueble al ChangeTracker cuando se actualice la venta
        if (venta.Inmueble != null)
        {
            var entryInmueble = _unidadTrabajo.ChangeTracker.Entries<Inmueble>()
                .FirstOrDefault(e => e.Entity.IdInmuebles == venta.Inmueble.IdInmuebles);
            
            if (entryInmueble != null)
            {
                _loggerEventGrid.Info(
                    "Desasociando inmueble de la propiedad de navegación de Venta",
                    new Dictionary<string, string>
                    {
                        { CLAVE_LOG_ID_VENTAS, venta.IdVentas.ToString() },
                        { CLAVE_LOG_ID_INMUEBLES, venta.Inmueble.IdInmuebles.ToString() },
                        { "EstadoEnChangeTracker", entryInmueble.State.ToString() }
                    });
                entryInmueble.State = EntityState.Detached;
            }
            
            // Limpiar la propiedad de navegación
            venta.Inmueble = null;
        }

        venta.IdVentasPadre = request.IdVentasPadre;
        venta.IdClienteTipoContratante = request.IdClienteTipoContratante;
        venta.IdClienteTipoTitular = request.IdClienteTipoTitular;
        venta.IdIntervinienteTipoFacturacion = request.IdIntervinienteTipoFacturacion;
        venta.IdIntervinienteEmpresa = request.IdIntervinienteEmpresa;
        venta.IdGrupoProducto = request.IdGrupoProducto;
        venta.IdProducto = request.IdProducto;
        venta.IdPlan = request.IdPlan;
        venta.IdCatPeriodicidadPago = request.IdCatPeriodicidadPago;
        venta.Monto = request.Monto;
        // IdMetodosPago se actualiza después de procesar los métodos de pago (ver línea 762)
        // No se actualiza aquí porque viene como List<Guid>? y necesita serializarse a JSON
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

        // Filtrar métodos de pago con tipo "OTRO" y idMetodosPago null (indica que no se envió método de pago)
        var metodosPagoValidos = metodosPagoRequest
            .Where(mp => !(mp.IdCatTipoMetodoPago == "OTRO" && 
                          (mp.IdMetodosPago == null || mp.IdMetodosPago == Guid.Empty)))
            .ToList();

        if (metodosPagoValidos.Count == 0)
        {
            _loggerEventGrid.Info(
                "Todos los métodos de pago fueron filtrados (tipo OTRO con id null). No se procesarán métodos de pago.",
                new Dictionary<string, string>
                {
                    { CLAVE_LOG_ID_VENTAS, venta.IdVentas.ToString() },
                    { "CantidadMetodosPagoOriginal", metodosPagoRequest.Count.ToString() }
                });
            return Resultado<List<MetodoPagoDto>>.Exito(metodosPagoDto);
        }

        _loggerEventGrid.Info(
            "Métodos de pago después del filtro",
            new Dictionary<string, string>
            {
                { "CantidadMetodosPagoValidos", metodosPagoValidos.Count.ToString() },
                { "CantidadMetodosPagoOriginal", metodosPagoRequest.Count.ToString() },
                { CLAVE_LOG_ID_VENTAS, venta.IdVentas.ToString() }
            });

        var idCliente = venta.IdClienteTipoContratante;

        foreach (var metodoPagoRequest in metodosPagoValidos)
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

            var resultadoMetodoPago = await ObtenerOCrearMetodoPagoClienteAsync(
                metodoPagoRequest,
                venta,
                idCliente,
                usuarioAuditoria,
                cancellationToken);

            if (!resultadoMetodoPago.EsExitoso)
            {
                return Resultado<List<MetodoPagoDto>>.Fallo(resultadoMetodoPago.Error);
            }

            var metodoPagoCliente = resultadoMetodoPago.Valor!;
            var metodoPagoDto = CrearMetodoPagoDto(metodoPagoCliente, venta.IdVentas);
            metodosPagoDto.Add(metodoPagoDto);
        }

        return Resultado<List<MetodoPagoDto>>.Exito(metodosPagoDto);
    }

    private async Task<Resultado<MetodoPagoCliente>> ObtenerOCrearMetodoPagoClienteAsync(
        MetodoPagoCompletoRequest metodoPagoRequest,
        Venta venta,
        Guid idCliente,
        string usuarioAuditoria,
        CancellationToken cancellationToken)
    {
        if (metodoPagoRequest.IdMetodosPago == null || metodoPagoRequest.IdMetodosPago == Guid.Empty)
        {
            return await CrearNuevoMetodoPagoClienteAsync(
                metodoPagoRequest,
                idCliente,
                usuarioAuditoria,
                cancellationToken);
        }

        return await ActualizarMetodoPagoClienteAsync(
            metodoPagoRequest,
            venta,
            usuarioAuditoria,
            cancellationToken);
    }

    private async Task<Resultado<MetodoPagoCliente>> CrearNuevoMetodoPagoClienteAsync(
        MetodoPagoCompletoRequest metodoPagoRequest,
        Guid idCliente,
        string usuarioAuditoria,
        CancellationToken cancellationToken)
    {
        // Procesar y serializar método de pago usando helper compartido
        var informacionJson = await MetodoPagoProcesamientoHelper.ProcesarYSerializarMetodoPagoAsync(
            metodoPagoRequest.TarjetaCredito,
            metodoPagoRequest.TransferenciaBancaria,
            metodoPagoRequest.IdCatTipoMetodoPago,
            _seguridadGrpcClient,
            _logger,
            cancellationToken);

        var metodoPagoCliente = new MetodoPagoCliente
        {
            IdMetodosPago = Guid.NewGuid(),
            IdClientes = idCliente,
            IdCatTipoMetodoPago = metodoPagoRequest.IdCatTipoMetodoPago,
            InformacionMetodoPago = informacionJson,
            Observaciones = metodoPagoRequest.Observaciones,
            Activo = true,
            FechaCreacion = DateTime.UtcNow,
            UsuarioCreacion = usuarioAuditoria
        };

        await _unidadTrabajo.MetodosPagoClientes.AddAsync(metodoPagoCliente, cancellationToken);
        return Resultado<MetodoPagoCliente>.Exito(metodoPagoCliente);
    }

    private async Task<Resultado<MetodoPagoCliente>> ActualizarMetodoPagoClienteAsync(
        MetodoPagoCompletoRequest metodoPagoRequest,
        Venta venta,
        string usuarioAuditoria,
        CancellationToken cancellationToken)
    {
        var resultadoBusqueda = await BuscarMetodoPagoClienteAsync(
            metodoPagoRequest.IdMetodosPago!.Value,
            venta,
            cancellationToken);

        if (!resultadoBusqueda.EsExitoso)
        {
            return Resultado<MetodoPagoCliente>.Fallo(resultadoBusqueda.Error);
        }

        var metodoPagoCliente = resultadoBusqueda.Valor!;
        
        // Procesar y serializar método de pago usando helper compartido
        var informacionJson = await MetodoPagoProcesamientoHelper.ProcesarYSerializarMetodoPagoAsync(
            metodoPagoRequest.TarjetaCredito,
            metodoPagoRequest.TransferenciaBancaria,
            metodoPagoRequest.IdCatTipoMetodoPago,
            _seguridadGrpcClient,
            _logger,
            cancellationToken);

        metodoPagoCliente.IdCatTipoMetodoPago = metodoPagoRequest.IdCatTipoMetodoPago;
        metodoPagoCliente.InformacionMetodoPago = informacionJson;
        metodoPagoCliente.Observaciones = metodoPagoRequest.Observaciones;
        metodoPagoCliente.FechaModificacion = DateTime.UtcNow;
        metodoPagoCliente.UsuarioModificacion = usuarioAuditoria;

        return Resultado<MetodoPagoCliente>.Exito(metodoPagoCliente);
    }

    private async Task<Resultado<MetodoPagoCliente>> BuscarMetodoPagoClienteAsync(
        Guid idMetodosPago,
        Venta venta,
        CancellationToken cancellationToken)
    {
        var metodoPagoEncontrado = await _unidadTrabajo.MetodosPagoClientes
            .FirstOrDefaultAsync(mp => mp.IdMetodosPago == idMetodosPago &&
                (mp.IdClientes == venta.IdClienteTipoContratante || mp.IdClientes == venta.IdClienteTipoTitular) &&
                mp.Activo, cancellationToken);

        if (metodoPagoEncontrado == null)
        {
            return Resultado<MetodoPagoCliente>.Fallo(
                $"No se encontró el método de pago con ID {idMetodosPago} asociado al cliente de la venta");
        }

        if (metodoPagoEncontrado.IdClientes != venta.IdClienteTipoContratante &&
            metodoPagoEncontrado.IdClientes != venta.IdClienteTipoTitular)
        {
            return Resultado<MetodoPagoCliente>.Fallo(
                "El método de pago no pertenece al cliente asociado a esta venta");
        }

        return Resultado<MetodoPagoCliente>.Exito(metodoPagoEncontrado);
    }

    private static MetodoPagoDto CrearMetodoPagoDto(MetodoPagoCliente metodoPagoCliente, Guid idVentas)
    {
        return new MetodoPagoDto
        {
            IdMetodosPago = metodoPagoCliente.IdMetodosPago,
            IdVentas = idVentas,
            IdCatTipoMetodoPago = metodoPagoCliente.IdCatTipoMetodoPago,
            InformacionMetodoPago = metodoPagoCliente.InformacionMetodoPago,
            Observaciones = metodoPagoCliente.Observaciones,
            Activo = metodoPagoCliente.Activo,
            FechaCreacion = metodoPagoCliente.FechaCreacion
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
            IdContratoAffinity = documentoRequest.IdContratoAffinity,
            CodigoDigitalizacion = documentoRequest.CodigoDigitalizacion,
            Activo = true,
            FechaCreacion = DateTime.UtcNow,
            UsuarioCreacion = usuarioAuditoria
        };

        await _unidadTrabajo.Documentos.AddAsync(documento, cancellationToken);
        return Resultado<Documento>.Exito(documento);
    }

    private async Task<Resultado<Documento>> ActualizarDocumentoExistenteAsync(
        DocumentoCompletoRequest documentoRequest,
        Venta venta,
        string usuarioAuditoria,
        CancellationToken cancellationToken)
    {
        var idDocumento = documentoRequest.IdDocumentos!.Value;
        var documento = await _unidadTrabajo.Documentos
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
        documento.IdContratoAffinity = documentoRequest.IdContratoAffinity;
        documento.CodigoDigitalizacion = documentoRequest.CodigoDigitalizacion;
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
            IdContratoAffinity: documento.IdContratoAffinity,
            CodigoDigitalizacion: documento.CodigoDigitalizacion,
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

        DesasociarNavegacionInmuebleDeVenta(venta);

        if (inmueblesRequest.Count > 1)
        {
            _loggerEventGrid.Warning(
                "Se recibieron múltiples inmuebles en el request, solo se procesará el primero",
                new Dictionary<string, string>
                {
                    { CLAVE_LOG_ID_VENTAS, venta.IdVentas.ToString() },
                    { "CantidadInmuebles", inmueblesRequest.Count.ToString() }
                });
        }

        var todasLasEntradasInmuebles = _unidadTrabajo.ChangeTracker.Entries<Inmueble>()
            .Where(e => e.Entity.IdVentas == venta.IdVentas)
            .ToList();
        DesasociarEntradasInmuebles(venta, todasLasEntradasInmuebles, "Desasociando entrada de inmueble del ChangeTracker antes de procesar");

        _loggerEventGrid.Info(
            "Iniciando procesamiento de inmuebles",
            new Dictionary<string, string>
            {
                { CLAVE_LOG_ID_VENTAS, venta.IdVentas.ToString() },
                { "CantidadInmueblesRequest", inmueblesRequest.Count.ToString() },
                { "EntradasDesasociadas", todasLasEntradasInmuebles.Count.ToString() }
            });

        var inmueblesAProcesar = inmueblesRequest.Take(1).ToList();
        foreach (var inmuebleRequest in inmueblesAProcesar)
        {
            var resultadoError = await ProcesarUnInmuebleAsync(inmuebleRequest, venta, inmueblesDto, usuarioAuditoria, cancellationToken);
            if (resultadoError != null)
            {
                return resultadoError;
            }
        }

        return Resultado<List<InmuebleDto>>.Exito(inmueblesDto);
    }

    private void DesasociarNavegacionInmuebleDeVenta(Venta venta)
    {
        if (venta.Inmueble == null)
        {
            return;
        }

        var entryInmuebleNav = _unidadTrabajo.ChangeTracker.Entries<Inmueble>()
            .FirstOrDefault(e => e.Entity.IdInmuebles == venta.Inmueble.IdInmuebles);
        if (entryInmuebleNav != null)
        {
            _loggerEventGrid.Warning(
                "Desasociando inmueble de la propiedad de navegación de Venta en ProcesarInmueblesAsync",
                new Dictionary<string, string>
                {
                    { CLAVE_LOG_ID_VENTAS, venta.IdVentas.ToString() },
                    { CLAVE_LOG_ID_INMUEBLES, venta.Inmueble.IdInmuebles.ToString() },
                    { "EstadoEnChangeTracker", entryInmuebleNav.State.ToString() }
                });
            entryInmuebleNav.State = EntityState.Detached;
        }

        venta.Inmueble = null;
    }

    private static void DesasociarEntradasInmuebles(
        Venta venta,
        List<Microsoft.EntityFrameworkCore.ChangeTracking.EntityEntry<Inmueble>> entradas,
        string mensajeLog)
    {
        foreach (var entrada in entradas)
        {
            entrada.State = EntityState.Detached;
        }
    }

    private async Task<Resultado<List<InmuebleDto>>?> ProcesarUnInmuebleAsync(
        InmuebleCompletoRequest inmuebleRequest,
        Venta venta,
        List<InmuebleDto> inmueblesDto,
        string usuarioAuditoria,
        CancellationToken cancellationToken)
    {
        var validacionInmueble = ValidarInmueble(inmuebleRequest);
        if (validacionInmueble != null)
        {
            return Resultado<List<InmuebleDto>>.Fallo(validacionInmueble);
        }

        var todasLasEntradasAntesDeBuscar = _unidadTrabajo.ChangeTracker.Entries<Inmueble>()
            .Where(e => e.Entity.IdVentas == venta.IdVentas)
            .ToList();
        foreach (var entrada in todasLasEntradasAntesDeBuscar)
        {
            _loggerEventGrid.Info(
                "Desasociando entrada de inmueble del ChangeTracker antes de buscar en BD",
                new Dictionary<string, string>
                {
                    { CLAVE_LOG_ID_VENTAS, venta.IdVentas.ToString() },
                    { CLAVE_LOG_ID_INMUEBLES, entrada.Entity.IdInmuebles.ToString() },
                    { "Estado", entrada.State.ToString() }
                });
            entrada.State = EntityState.Detached;
        }

        Inmueble? inmueble = await _unidadTrabajo.Inmuebles
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(i => i.IdVentas == venta.IdVentas, cancellationToken);

        if (inmueble != null)
            {
                // Existe un inmueble para esta venta, actualizarlo directamente
                _loggerEventGrid.Info(
                    "Inmueble existente encontrado en BD con tracking, actualizando propiedades directamente",
                    new Dictionary<string, string>
                    {
                        { CLAVE_LOG_ID_VENTAS, venta.IdVentas.ToString() },
                        { "IdInmueblesExistente", inmueble.IdInmuebles.ToString() },
                        { "IdInmueblesRequest", inmuebleRequest.IdInmuebles?.ToString() ?? "null" }
                    });
                
                // Si viene IdInmuebles en el request, verificar que coincida
                if (inmuebleRequest.IdInmuebles.HasValue && 
                    inmuebleRequest.IdInmuebles.Value != Guid.Empty &&
                    inmueble.IdInmuebles != inmuebleRequest.IdInmuebles.Value)
                {
                    return Resultado<List<InmuebleDto>>.Fallo(
                        $"El IdInmuebles del request ({inmuebleRequest.IdInmuebles.Value}) no coincide con el inmueble existente ({inmueble.IdInmuebles}) para esta venta");
                }
                
                // Verificar que no haya otras entradas conflictivas en el ChangeTracker
                var entradasConflictivas = _unidadTrabajo.ChangeTracker.Entries<Inmueble>()
                    .Where(e => e.Entity.IdVentas == venta.IdVentas && 
                               e.Entity.IdInmuebles != inmueble.IdInmuebles)
                    .ToList();
                
                foreach (var entrada in entradasConflictivas)
                {
                    _loggerEventGrid.Warning(
                        "Desasociando entrada conflictiva de inmueble antes de actualizar",
                        new Dictionary<string, string>
                        {
                            { CLAVE_LOG_ID_VENTAS, venta.IdVentas.ToString() },
                            { CLAVE_LOG_ID_INMUEBLES, entrada.Entity.IdInmuebles.ToString() },
                            { "Estado", entrada.State.ToString() }
                        });
                    entrada.State = EntityState.Detached;
                }
                
                // Actualizar todas las propiedades del inmueble directamente
                // Como la entidad ya está siendo rastreada, EF Core detectará los cambios automáticamente
                // y los marcará como Modified
                inmueble.Activo = true;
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
                inmueble.DetalleEstructura = DetalleEstructuraHelper.Serializar(inmuebleRequest.DetalleEstructura);
                inmueble.FechaModificacion = DateTime.UtcNow;
                inmueble.UsuarioModificacion = usuarioAuditoria;
                
                // Verificar que el estado sea Modified (debería serlo automáticamente al modificar propiedades)
                var entryFinal = _unidadTrabajo.ChangeTracker.Entries<Inmueble>()
                    .FirstOrDefault(e => e.Entity.IdInmuebles == inmueble.IdInmuebles);
                
                if (entryFinal != null)
                {
                    // Si el estado no es Modified, forzarlo explícitamente
                    if (entryFinal.State != EntityState.Modified && entryFinal.State != EntityState.Unchanged)
                    {
                        _loggerEventGrid.Warning(
                            "El estado del inmueble no es Modified o Unchanged, corrigiendo a Modified",
                            new Dictionary<string, string>
                            {
                                { CLAVE_LOG_ID_VENTAS, venta.IdVentas.ToString() },
                                { CLAVE_LOG_ID_INMUEBLES, inmueble.IdInmuebles.ToString() },
                                { "EstadoActual", entryFinal.State.ToString() }
                            });
                        entryFinal.State = EntityState.Modified;
                    }
                    
                    _loggerEventGrid.Info(
                        "Inmueble actualizado directamente, estado en ChangeTracker",
                        new Dictionary<string, string>
                        {
                            { CLAVE_LOG_ID_VENTAS, venta.IdVentas.ToString() },
                            { CLAVE_LOG_ID_INMUEBLES, inmueble.IdInmuebles.ToString() },
                            { "EstadoFinal", entryFinal.State.ToString() }
                        });
                }
                
                // Verificación final absoluta: eliminar CUALQUIER entrada con estado Added para esta venta
                var todasLasEntradasFinales = _unidadTrabajo.ChangeTracker.Entries<Inmueble>()
                    .Where(e => e.Entity.IdVentas == venta.IdVentas && 
                               e.Entity.IdInmuebles != inmueble.IdInmuebles &&
                               e.State == EntityState.Added)
                    .ToList();
                
                if (todasLasEntradasFinales.Count > 0)
                {
                    _loggerEventGrid.Error(
                        "Se encontraron entradas con estado Added después de actualizar, desasociándolas",
                        null,
                        new Dictionary<string, string>
                        {
                            { CLAVE_LOG_ID_VENTAS, venta.IdVentas.ToString() },
                            { "CantidadEntradasAdded", todasLasEntradasFinales.Count.ToString() },
                            { CLAVE_LOG_IDS_INMUEBLES_ADDED, string.Join(", ", todasLasEntradasFinales.Select(e => e.Entity.IdInmuebles.ToString())) },
                            { "IdInmueblesCorrecto", inmueble.IdInmuebles.ToString() }
                        });
                    
                    foreach (var entradaAdded in todasLasEntradasFinales)
                    {
                        entradaAdded.State = EntityState.Detached;
                    }
                }
            }
            else
            {
                // Al editar, el request puede traer IdInmuebles: buscar por IdInmuebles por si la búsqueda por IdVentas no lo encontró (ej. por filtros o contexto)
                if (inmuebleRequest.IdInmuebles.HasValue &&
                    inmuebleRequest.IdInmuebles.Value != Guid.Empty)
                {
                    inmueble = await _unidadTrabajo.Inmuebles
                        .IgnoreQueryFilters()
                        .FirstOrDefaultAsync(i => i.IdInmuebles == inmuebleRequest.IdInmuebles!.Value, cancellationToken);

                    if (inmueble != null)
                    {
                        if (inmueble.IdVentas != venta.IdVentas)
                        {
                            return Resultado<List<InmuebleDto>>.Fallo(
                                $"El inmueble {inmuebleRequest.IdInmuebles.Value} pertenece a otra venta y no puede asociarse a esta.");
                        }

                        _loggerEventGrid.Info(
                            "Inmueble existente encontrado por IdInmuebles (edición), actualizando",
                            new Dictionary<string, string>
                            {
                                { CLAVE_LOG_ID_VENTAS, venta.IdVentas.ToString() },
                                { CLAVE_LOG_ID_INMUEBLES, inmueble.IdInmuebles.ToString() }
                            });

                        inmueble.Activo = true;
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
                        inmueble.DetalleEstructura = DetalleEstructuraHelper.Serializar(inmuebleRequest.DetalleEstructura);
                        inmueble.FechaModificacion = DateTime.UtcNow;
                        inmueble.UsuarioModificacion = usuarioAuditoria;

                        var entryPorId = _unidadTrabajo.ChangeTracker.Entries<Inmueble>()
                            .FirstOrDefault(e => e.Entity.IdInmuebles == inmueble.IdInmuebles);
                        if (entryPorId != null && entryPorId.State != EntityState.Modified && entryPorId.State != EntityState.Unchanged)
                            entryPorId.State = EntityState.Modified;
                    }
                }

                if (inmueble == null)
                {
                    // No existe inmueble en BD y no viene IdInmuebles, crear uno nuevo (creación de venta nueva)
                    _loggerEventGrid.Info(
                        "Creando nuevo inmueble (no existe en BD y no viene IdInmuebles)",
                        new Dictionary<string, string>
                        {
                            { CLAVE_LOG_ID_VENTAS, venta.IdVentas.ToString() }
                        });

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
                        DetalleEstructura = DetalleEstructuraHelper.Serializar(inmuebleRequest.DetalleEstructura),
                        Activo = true,
                        FechaCreacion = DateTime.UtcNow,
                        UsuarioCreacion = usuarioAuditoria
                    };
                await _unidadTrabajo.Inmuebles.AddAsync(inmueble, cancellationToken);
                }
            }

            if (inmueble == null)
            {
                return Resultado<List<InmuebleDto>>.Fallo("Error interno: no se pudo resolver el inmueble para la venta.");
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
            DetalleEstructura: inmueble.DetalleEstructura,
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
            IdIntervinienteEmpresa: venta.IdIntervinienteEmpresa,
            IdGrupoProducto: venta.IdGrupoProducto,
            IdProducto: venta.IdProducto,
            IdPlan: venta.IdPlan,
            IdCatPeriodicidadPago: venta.IdCatPeriodicidadPago,
            Monto: venta.Monto,
            IdMetodosPago: ParsearIdMetodosPago(venta.IdMetodosPago), // Parsear JSON string a List<Guid>?
            IdCatEtapa: venta.IdCatEtapa,
            IdCatEstado: venta.IdCatEstado ?? string.Empty,
            IdCatTipoVenta: venta.IdCatTipoVenta,
            IdVendedor: venta.IdVendedor,
            IdJerarquiaZona: venta.IdJerarquiaZona,
            IdLugar: venta.IdLugar,
            FechaVenta: venta.FechaVenta,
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

        // Actualizar la venta con los IDs de los métodos de pago guardados
        var idsMetodosPago = resultadoMetodosPago.Valor!.Select(mp => mp.IdMetodosPago).ToList();
        venta.IdMetodosPago = JsonSerializer.Serialize(idsMetodosPago);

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
        var ventaPadre = await _unidadTrabajo.Ventas
            .FirstOrDefaultAsync(v => v.IdVentas == idVentasPadre, cancellationToken);

        if (ventaPadre == null)
        {
            return Resultado<bool>.Fallo($"No se encontró la venta padre con ID {idVentasPadre}");
        }

        // Desactivar la venta padre
        ventaPadre.Activo = false;
        ventaPadre.FechaModificacion = DateTime.UtcNow;
        ventaPadre.UsuarioModificacion = usuarioAuditoria;

        // Desactivar los métodos de pago del cliente asociado a la venta padre
        // Nota: Los métodos de pago están asociados al cliente, no directamente a la venta
        // Se desactivan los métodos de pago del cliente contratante o titular de la venta padre
        var metodosPagoClientePadre = await _unidadTrabajo.MetodosPagoClientes
            .Where(mp => (mp.IdClientes == ventaPadre.IdClienteTipoContratante ||
                         mp.IdClientes == ventaPadre.IdClienteTipoTitular) &&
                         mp.Activo)
            .ToListAsync(cancellationToken);

        foreach (var metodoPagoCliente in metodosPagoClientePadre)
        {
            metodoPagoCliente.Activo = false;
            metodoPagoCliente.FechaModificacion = DateTime.UtcNow;
            metodoPagoCliente.UsuarioModificacion = usuarioAuditoria;
        }

        var documentosPadre = await _unidadTrabajo.Documentos
            .Where(d => d.IdVentas == idVentasPadre && d.Activo)
            .ToListAsync(cancellationToken);

        foreach (var documento in documentosPadre)
        {
            documento.Activo = false;
            documento.FechaModificacion = DateTime.UtcNow;
            documento.UsuarioModificacion = usuarioAuditoria;
        }

        var inmueblesPadre = await _unidadTrabajo.Inmuebles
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
        await using var transaction = await _unidadTrabajo.BeginTransactionAsync(cancellationToken);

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
    /// Desasocia la propiedad de navegación Inmueble de la venta para evitar que EF la agregue al ChangeTracker al guardar.
    /// </summary>
    private void DesasociarNavegacionInmuebleDeVenta(Venta venta)
    {
        if (venta.Inmueble == null)
            return;

        var entryInmuebleNav = _unidadTrabajo.ChangeTracker.Entries<Inmueble>()
            .FirstOrDefault(e => e.Entity.IdInmuebles == venta.Inmueble.IdInmuebles);

        if (entryInmuebleNav != null)
        {
            _loggerEventGrid.Warning(
                "Desasociando inmueble de la propiedad de navegación de Venta antes de guardar",
                new Dictionary<string, string>
                {
                    { CLAVE_LOG_ID_VENTAS, venta.IdVentas.ToString() },
                    { CLAVE_LOG_ID_INMUEBLES, venta.Inmueble.IdInmuebles.ToString() },
                    { "EstadoEnChangeTracker", entryInmuebleNav.State.ToString() }
                });

            if (entryInmuebleNav.State == EntityState.Added)
                entryInmuebleNav.State = EntityState.Detached;
        }

        venta.Inmueble = null;
    }

    /// <summary>
    /// Obtiene las entradas de ChangeTracker para inmuebles de la venta (todas, Added y Modified).
    /// </summary>
    private static (List<Microsoft.EntityFrameworkCore.ChangeTracking.EntityEntry<Inmueble>> Todas,
        List<Microsoft.EntityFrameworkCore.ChangeTracking.EntityEntry<Inmueble>> Added,
        List<Microsoft.EntityFrameworkCore.ChangeTracking.EntityEntry<Inmueble>> Modified)
        ObtenerEntradasInmueblesPorVenta(
            IEnumerable<Microsoft.EntityFrameworkCore.ChangeTracking.EntityEntry<Inmueble>> entradasInmuebles,
            Guid idVentas)
    {
        var todas = entradasInmuebles.Where(e => e.Entity.IdVentas == idVentas).ToList();
        var added = todas.Where(e => e.State == EntityState.Added).ToList();
        var modified = todas.Where(e => e.State == EntityState.Modified).ToList();
        return (todas, added, modified);
    }

    /// <summary>
    /// Normaliza las entradas de inmuebles en el ChangeTracker: si hay Modified no puede haber Added;
    /// si hay varios Modified o varios Added, deja solo uno.
    /// </summary>
    private void NormalizarEntradasInmueblesEnChangeTracker(
        Venta venta,
        List<Microsoft.EntityFrameworkCore.ChangeTracking.EntityEntry<Inmueble>> inmueblesAdded,
        List<Microsoft.EntityFrameworkCore.ChangeTracking.EntityEntry<Inmueble>> inmueblesModified)
    {
        if (inmueblesModified.Count > 0 && inmueblesAdded.Count > 0)
        {
            _loggerEventGrid.Error(
                "ERROR CRÍTICO: Se encontraron inmuebles con estado Added cuando hay Modified, desasociando TODOS los Added",
                null,
                new Dictionary<string, string>
                {
                    { CLAVE_LOG_ID_VENTAS, venta.IdVentas.ToString() },
                    { CLAVE_LOG_CANTIDAD_INMUEBLES_ADDED, inmueblesAdded.Count.ToString() },
                    { CLAVE_LOG_CANTIDAD_INMUEBLES_MODIFIED, inmueblesModified.Count.ToString() },
                    { CLAVE_LOG_IDS_INMUEBLES_ADDED, string.Join(", ", inmueblesAdded.Select(e => e.Entity.IdInmuebles.ToString())) },
                    { CLAVE_LOG_IDS_INMUEBLES_MODIFIED, string.Join(", ", inmueblesModified.Select(e => e.Entity.IdInmuebles.ToString())) }
                });
            foreach (var e in inmueblesAdded)
                e.State = EntityState.Detached;
        }

        if (inmueblesModified.Count > 0)
        {
            if (inmueblesModified.Count > 1)
            {
                _loggerEventGrid.Warning(
                    "Se encontraron múltiples inmuebles con estado Modified, manteniendo solo el primero",
                    new Dictionary<string, string>
                    {
                        { CLAVE_LOG_ID_VENTAS, venta.IdVentas.ToString() },
                        { CLAVE_LOG_CANTIDAD_INMUEBLES_MODIFIED, inmueblesModified.Count.ToString() },
                        { CLAVE_LOG_IDS_INMUEBLES_MODIFIED, string.Join(", ", inmueblesModified.Select(e => e.Entity.IdInmuebles.ToString())) }
                    });
                foreach (var e in inmueblesModified.Skip(1))
                    e.State = EntityState.Detached;
            }
            return;
        }

        if (inmueblesAdded.Count > 1)
        {
            _loggerEventGrid.Warning(
                "Se encontraron múltiples inmuebles con estado Added para la misma venta, desasociando duplicados",
                new Dictionary<string, string>
                {
                    { CLAVE_LOG_ID_VENTAS, venta.IdVentas.ToString() },
                    { CLAVE_LOG_CANTIDAD_INMUEBLES_ADDED, inmueblesAdded.Count.ToString() },
                    { CLAVE_LOG_IDS_INMUEBLES_ADDED, string.Join(", ", inmueblesAdded.Select(e => e.Entity.IdInmuebles.ToString())) }
                });
            foreach (var e in inmueblesAdded.Skip(1))
                e.State = EntityState.Detached;
        }
    }

    /// <summary>
    /// Obtiene las listas finales de inmuebles Added/Modified y garantiza consistencia (existe en BD → sin Added;
    /// si hay Modified no puede haber Added).
    /// </summary>
    private async Task<(List<Microsoft.EntityFrameworkCore.ChangeTracking.EntityEntry<Inmueble>> Added,
        List<Microsoft.EntityFrameworkCore.ChangeTracking.EntityEntry<Inmueble>> Modified)>
        ObtenerListasFinalesYGarantizarConsistenciaAsync(Venta venta, CancellationToken cancellationToken)
    {
        var added = _unidadTrabajo.ChangeTracker.Entries<Inmueble>()
            .Where(e => e.Entity.IdVentas == venta.IdVentas && e.State == EntityState.Added)
            .ToList();
        var modified = _unidadTrabajo.ChangeTracker.Entries<Inmueble>()
            .Where(e => e.Entity.IdVentas == venta.IdVentas && e.State == EntityState.Modified)
            .ToList();

        var existeInmuebleEnBD = await _unidadTrabajo.Inmuebles
            .IgnoreQueryFilters()
            .AsNoTracking()
            .AnyAsync(i => i.IdVentas == venta.IdVentas, cancellationToken);

        if (existeInmuebleEnBD && added.Count > 0)
        {
            _loggerEventGrid.Error(
                "ERROR CRÍTICO: Existe inmueble en BD pero hay entradas con estado Added. Desasociando TODAS las Added",
                null,
                new Dictionary<string, string>
                {
                    { CLAVE_LOG_ID_VENTAS, venta.IdVentas.ToString() },
                    { CLAVE_LOG_CANTIDAD_INMUEBLES_ADDED, added.Count.ToString() },
                    { CLAVE_LOG_CANTIDAD_INMUEBLES_MODIFIED, modified.Count.ToString() },
                    { CLAVE_LOG_IDS_INMUEBLES_ADDED, string.Join(", ", added.Select(e => e.Entity.IdInmuebles.ToString())) },
                    { CLAVE_LOG_IDS_INMUEBLES_MODIFIED, string.Join(", ", modified.Select(e => e.Entity.IdInmuebles.ToString())) }
                });
            foreach (var e in added)
                e.State = EntityState.Detached;
            added = _unidadTrabajo.ChangeTracker.Entries<Inmueble>()
                .Where(e => e.Entity.IdVentas == venta.IdVentas && e.State == EntityState.Added)
                .ToList();
        }

        if (modified.Count > 0 && added.Count > 0)
        {
            _loggerEventGrid.Error(
                "ERROR CRÍTICO ANTES DE GUARDAR: Se encontraron inmuebles Added cuando hay Modified. Desasociando TODOS los Added",
                null,
                new Dictionary<string, string>
                {
                    { CLAVE_LOG_ID_VENTAS, venta.IdVentas.ToString() },
                    { CLAVE_LOG_CANTIDAD_INMUEBLES_ADDED, added.Count.ToString() },
                    { CLAVE_LOG_CANTIDAD_INMUEBLES_MODIFIED, modified.Count.ToString() },
                    { CLAVE_LOG_IDS_INMUEBLES_ADDED, string.Join(", ", added.Select(e => e.Entity.IdInmuebles.ToString())) },
                    { CLAVE_LOG_IDS_INMUEBLES_MODIFIED, string.Join(", ", modified.Select(e => e.Entity.IdInmuebles.ToString())) }
                });
            foreach (var e in added)
                e.State = EntityState.Detached;
            added = _unidadTrabajo.ChangeTracker.Entries<Inmueble>()
                .Where(e => e.Entity.IdVentas == venta.IdVentas && e.State == EntityState.Added)
                .ToList();
        }

        return (added, modified);
    }

    /// <summary>
    /// Ejecuta SaveChangesAsync, commit de la transacción y logging.
    /// </summary>
    private async Task EjecutarSaveChangesYCommitAsync(
        Venta venta,
        List<Microsoft.EntityFrameworkCore.ChangeTracking.EntityEntry<Inmueble>> inmueblesAddedFinal,
        List<Microsoft.EntityFrameworkCore.ChangeTracking.EntityEntry<Inmueble>> inmueblesModifiedFinal,
        Microsoft.EntityFrameworkCore.Storage.IDbContextTransaction transaction,
        CancellationToken cancellationToken)
    {
        var cambiosMetodosPago = _unidadTrabajo.ChangeTracker.Entries<MetodoPagoCliente>()
            .Where(e => e.State == EntityState.Added)
            .ToList();

        _loggerEventGrid.Info(
            "Guardando cambios en la base de datos",
            new Dictionary<string, string>
            {
                { CLAVE_LOG_ID_VENTAS, venta.IdVentas.ToString() },
                { "CantidadMetodosPagoEnContexto", cambiosMetodosPago.Count.ToString() },
                { "IdsMetodosPago", string.Join(", ", cambiosMetodosPago.Select(e => e.Entity.IdMetodosPago.ToString())) },
                { "CantidadInmueblesAddedFinal", inmueblesAddedFinal.Count.ToString() },
                { "CantidadInmueblesModifiedFinal", inmueblesModifiedFinal.Count.ToString() },
                { "IdsInmueblesAddedFinal", string.Join(", ", inmueblesAddedFinal.Select(e => e.Entity.IdInmuebles.ToString())) },
                { "IdsInmueblesModifiedFinal", string.Join(", ", inmueblesModifiedFinal.Select(e => e.Entity.IdInmuebles.ToString())) }
            });

        try
        {
            await _unidadTrabajo.SaveChangesAsync(cancellationToken);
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
    /// Guarda los cambios en la base de datos y confirma la transacción
    /// </summary>
    private async Task GuardarCambiosYConfirmarTransaccionAsync(
        Venta venta,
        Microsoft.EntityFrameworkCore.Storage.IDbContextTransaction transaction,
        CancellationToken cancellationToken)
    {
        DesasociarNavegacionInmuebleDeVenta(venta);

        var entradasInmuebles = _unidadTrabajo.ChangeTracker.Entries<Inmueble>();
        var (_, inmueblesAdded, inmueblesModified) = ObtenerEntradasInmueblesPorVenta(entradasInmuebles, venta.IdVentas);
        NormalizarEntradasInmueblesEnChangeTracker(venta, inmueblesAdded, inmueblesModified);

        var (inmueblesAddedFinal, inmueblesModifiedFinal) = await ObtenerListasFinalesYGarantizarConsistenciaAsync(venta, cancellationToken);

        await EjecutarSaveChangesYCommitAsync(venta, inmueblesAddedFinal, inmueblesModifiedFinal, transaction, cancellationToken);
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
        var strategy = _unidadTrabajo.Database.CreateExecutionStrategy();
        return await strategy.ExecuteAsync(() => EjecutarTransaccionAsync(request, idCompania, usuarioAuditoria, cancellationToken));
    }

    #region Métodos Privados de Validación

    private static string? ValidarVenta(GuardarVentaCompletaRequest request)
    {
        if (request.Monto <= 0)
        {
            return "El monto debe ser mayor a cero";
        }

        // IdClienteTipoContratante puede ser Guid.Empty si viene Empresa (sin cliente contratante)
        // En ese caso, se usa IdIntervinienteEmpresa en su lugar
        if (request.IdClienteTipoContratante == Guid.Empty && 
            (!request.IdIntervinienteEmpresa.HasValue || request.IdIntervinienteEmpresa.Value == Guid.Empty))
        {
            return "Debe proporcionarse IdClienteTipoContratante o IdIntervinienteEmpresa";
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
    /// Valida que un cliente no tenga una venta activa de bienes con la misma dirección del inmueble.
    /// La presencia de inmuebles en el request indica que es un producto tipo BIENES.
    /// </summary>
    private async Task<Resultado<GuardarVentaCompletaResponse>?> ValidarDireccionDuplicadaClienteNaturalAsync(
        GuardarVentaCompletaRequest request,
        Guid idCompania,
        CancellationToken cancellationToken)
    {
        // Solo validar si tiene inmuebles (indica que es producto tipo BIENES)
        if (request.Inmuebles == null || request.Inmuebles.Count == 0)
        {
            return null;
        }

        // Obtener el cliente contratante para verificar si es natural
        var clienteContratante = await _unidadTrabajo.Clientes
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
        var ventasActivasBienes = await _unidadTrabajo.Ventas
            .AsNoTracking()
            .Where(v => v.Activo &&
                       v.IdCompania == idCompania &&
                       v.IdGrupoProducto == request.IdGrupoProducto &&
                       (v.IdClienteTipoContratante == request.IdClienteTipoContratante ||
                        v.IdClienteTipoTitular == request.IdClienteTipoContratante) &&
                       (v.IdCatEstado == "ACTIVA" || v.IdCatEstado == "COMPLETADO" || v.IdCatEstado == "APROBADO"))
            .ToListAsync(cancellationToken);

        if (ventasActivasBienes.Count == 0)
        {
            return null; // No hay ventas activas de bienes para este cliente
        }

        // Obtener los IDs de las ventas activas
        var idsVentasActivas = ventasActivasBienes.Select(v => v.IdVentas).ToList();

        // Obtener todos los inmuebles de las ventas activas
        var inmueblesExistentes = await _unidadTrabajo.Inmuebles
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
            var ids = JsonSerializer.Deserialize<List<Guid>>(idMetodosPagoJson);
            return ids;
        }
        catch
        {
            // Si falla el parseo, retornar null
            return null;
        }
    }

    #endregion
}
