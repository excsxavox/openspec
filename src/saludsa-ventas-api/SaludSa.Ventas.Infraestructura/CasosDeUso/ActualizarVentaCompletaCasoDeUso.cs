using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using SaludSa.Compartido.Dominio.Resultados;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Documentos;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Inmuebles;
using SaludSa.Ventas.Core.Certificado.Aplicacion.MetodosPago;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas;
using SaludSa.Ventas.Core.Certificado.Entidades;
using SaludSa.Ventas.Infraestructura.DbContext;
using ActualizarMetodoPagoRequest = SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas.ActualizarMetodoPagoRequest;
using ActualizarDocumentoRequest = SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas.ActualizarDocumentoRequest;
using ActualizarInmuebleRequest = SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas.ActualizarInmuebleRequest;

namespace SaludSa.Ventas.Infraestructura.CasosDeUso;

/// <summary>
/// Caso de uso para actualización parcial de una venta completa
/// Solo actualiza los campos que vengan en el request (no null)
/// Los campos que no vengan se mantienen como están en la base de datos
/// </summary>
public class ActualizarVentaCompletaCasoDeUso
{
    private readonly VentasDbContext _context;
    private readonly ILoggerPort _loggerEventGrid;

    public ActualizarVentaCompletaCasoDeUso(
        VentasDbContext context,
        ILoggerPort loggerEventGrid)
    {
        _context = context ?? throw new ArgumentNullException(nameof(context));
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
    }

    /// <summary>
    /// Ejecuta la actualización parcial de una venta completa
    /// </summary>
    public async Task<Resultado<GuardarVentaCompletaResponse>> EjecutarAsync(
        ActualizarVentaCompletaRequest request,
        Guid idCompania,
        string usuarioAuditoria,
        CancellationToken cancellationToken = default)
    {
        // Validar IdCompania
        if (idCompania == Guid.Empty)
        {
            return Resultado<GuardarVentaCompletaResponse>.Fallo("El IdCompania es requerido");
        }

        // Asignar IdCompania del token al request si no viene o es diferente
        if (request.IdCompania == Guid.Empty || request.IdCompania != idCompania)
        {
            request.IdCompania = idCompania;
        }

        // Usar ExecutionStrategy para manejar errores transitorios y reintentos
        var strategy = _context.Database.CreateExecutionStrategy();

        return await strategy.ExecuteAsync(async () =>
        {
            await using var transaction = await _context.Database.BeginTransactionAsync(cancellationToken);

            try
            {
                // 1. Obtener venta existente con tracking
                var venta = await _context.Ventas
                    .FirstOrDefaultAsync(v => v.IdVentas == request.IdVentas && v.Activo, cancellationToken);

                if (venta == null)
                {
                    return Resultado<GuardarVentaCompletaResponse>.Fallo(
                        $"No se encontró la venta con ID {request.IdVentas}");
                }

                // Validar que pertenece a la compañía correcta
                if (venta.IdCompania != request.IdCompania)
                {
                    return Resultado<GuardarVentaCompletaResponse>.Fallo(
                        "La venta no pertenece a la compañía especificada");
                }

                // 2. Actualizar campos de Venta (solo los que vengan en el request)
                ActualizarCamposVenta(venta, request, usuarioAuditoria);

                // 3. Actualizar/Crear MétodosPago (solo si viene la lista)
                var metodosPagoDto = new List<MetodoPagoDto>();
                if (request.MetodosPago != null && request.MetodosPago.Count > 0)
                {
                    foreach (var metodoPagoRequest in request.MetodosPago)
                    {
                        var resultadoMetodoPago = await ProcesarMetodoPagoAsync(
                            metodoPagoRequest,
                            venta.IdVentas,
                            usuarioAuditoria,
                            cancellationToken);

                        if (resultadoMetodoPago.EsFallido)
                        {
                            return Resultado<GuardarVentaCompletaResponse>.Fallo(resultadoMetodoPago.Errores);
                        }

                        metodosPagoDto.Add(resultadoMetodoPago.Valor!);
                    }
                }
                else
                {
                    // Si no viene la lista, cargar los existentes para la respuesta
                    var metodosPagoExistentes = await _context.MetodosPago
                        .Where(mp => mp.IdVentas == venta.IdVentas && mp.Activo)
                        .ToListAsync(cancellationToken);

                    metodosPagoDto = metodosPagoExistentes.Select(mp => new MetodoPagoDto
                    {
                        IdMetodosPago = mp.IdMetodosPago,
                        IdVentas = mp.IdVentas,
                        IdCatTipoMetodoPago = mp.IdCatTipoMetodoPago,
                        InformacionMetodoPago = mp.InformacionMetodoPago,
                        Observaciones = mp.Observaciones,
                        Activo = mp.Activo,
                        FechaCreacion = mp.FechaCreacion
                    }).ToList();
                }

                // 4. Actualizar/Crear Documentos (solo si viene la lista)
                var documentosDto = new List<DocumentoDto>();
                if (request.Documentos != null && request.Documentos.Count > 0)
                {
                    foreach (var documentoRequest in request.Documentos)
                    {
                        var resultadoDocumento = await ProcesarDocumentoAsync(
                            documentoRequest,
                            venta.IdVentas,
                            usuarioAuditoria,
                            cancellationToken);

                        if (resultadoDocumento.EsFallido)
                        {
                            return Resultado<GuardarVentaCompletaResponse>.Fallo(resultadoDocumento.Errores);
                        }

                        documentosDto.Add(resultadoDocumento.Valor!);
                    }
                }
                else
                {
                    // Si no viene la lista, cargar los existentes para la respuesta
                    var documentosExistentes = await _context.Documentos
                        .Where(d => d.IdVentas == venta.IdVentas && d.Activo)
                        .ToListAsync(cancellationToken);

                    documentosDto = documentosExistentes.Select(d => new DocumentoDto(
                        IdDocumentos: d.IdDocumentos,
                        IdVentas: d.IdVentas,
                        IdCatTipoDocumento: d.IdCatTipoDocumento,
                        NumeroCertificado: d.NumeroCertificado,
                        Repositorio: d.Repositorio,
                        NombreArchivo: d.NombreArchivo,
                        Extension: d.Extension,
                        Tamanio: d.Tamanio,
                        IdCatEstadoDocumento: d.IdCatEstadoDocumento,
                        IdGeneradoPorUsuario: d.IdGeneradoPorUsuario,
                        FechaGeneracion: d.FechaGeneracion,
                        ReferenciaExterna: d.ReferenciaExterna,
                        Activo: d.Activo,
                        FechaCreacion: d.FechaCreacion,
                        FechaModificacion: d.FechaModificacion,
                        FechaEliminacion: d.FechaEliminacion,
                        UsuarioCreacion: d.UsuarioCreacion,
                        UsuarioModificacion: d.UsuarioModificacion,
                        UsuarioEliminacion: d.UsuarioEliminacion)).ToList();
                }

                // 5. Actualizar/Crear Inmuebles (solo si viene la lista)
                var inmueblesDto = new List<InmuebleDto>();
                if (request.Inmuebles != null && request.Inmuebles.Count > 0)
                {
                    foreach (var inmuebleRequest in request.Inmuebles)
                    {
                        var resultadoInmueble = await ProcesarInmuebleAsync(
                            inmuebleRequest,
                            venta.IdVentas,
                            usuarioAuditoria,
                            cancellationToken);

                        if (resultadoInmueble.EsFallido)
                        {
                            return Resultado<GuardarVentaCompletaResponse>.Fallo(resultadoInmueble.Errores);
                        }

                        inmueblesDto.Add(resultadoInmueble.Valor!);
                    }
                }
                else
                {
                    // Si no viene la lista, cargar los existentes para la respuesta
                    var inmueblesExistentes = await _context.Inmuebles
                        .Where(i => i.IdVentas == venta.IdVentas && i.Activo)
                        .ToListAsync(cancellationToken);

                    inmueblesDto = inmueblesExistentes.Select(i => new InmuebleDto(
                        IdInmuebles: i.IdInmuebles,
                        IdVentas: i.IdVentas,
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
                        Observaciones: i.Observaciones,
                        Activo: i.Activo,
                        FechaCreacion: i.FechaCreacion,
                        FechaModificacion: i.FechaModificacion,
                        FechaEliminacion: i.FechaEliminacion,
                        UsuarioCreacion: i.UsuarioCreacion,
                        UsuarioModificacion: i.UsuarioModificacion,
                        UsuarioEliminacion: i.UsuarioEliminacion)).ToList();
                }

                // 6. Guardar TODOS los cambios en una sola operación
                await _context.SaveChangesAsync(cancellationToken);

                // 7. Si llegamos aquí, TODO fue exitoso → Confirmar transacción
                await transaction.CommitAsync(cancellationToken);

                // 8. Mapear Venta a DTO para la respuesta
                var ventaDto = new VentaDto(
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
                    IdCatEstado: venta.IdCatEstado,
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

                // 9. Retornar respuesta exitosa
                var response = new GuardarVentaCompletaResponse(
                    Venta: ventaDto,
                    MetodosPago: metodosPagoDto,
                    Documentos: documentosDto,
                    Inmuebles: inmueblesDto);

                return Resultado<GuardarVentaCompletaResponse>.Exito(response);
            }
            catch (Exception ex)
            {
                // Si CUALQUIER operación falla, hacer rollback automático
                await transaction.RollbackAsync(cancellationToken);

                _loggerEventGrid.Error(
                    "Error en transacción de ActualizarVentaCompleta",
                    ex,
                    new Dictionary<string, string>
                    {
                        { "Mensaje", ex.Message },
                        { "InnerException", ex.InnerException?.Message ?? string.Empty },
                        { "StackTrace", ex.StackTrace ?? string.Empty }
                    });

                var mensajeError = ex.InnerException != null 
                    ? $"{ex.Message} | Inner: {ex.InnerException.Message}"
                    : ex.Message;

                return Resultado<GuardarVentaCompletaResponse>.Fallo(
                    $"Error al actualizar venta: {mensajeError}");
            }
        });
    }

    /// <summary>
    /// Actualiza solo los campos de Venta que vengan en el request (no null)
    /// </summary>
    private static void ActualizarCamposVenta(
        Venta venta,
        ActualizarVentaCompletaRequest request,
        string usuarioAuditoria)
    {
        ActualizarCamposRelaciones(venta, request);
        ActualizarCamposProducto(venta, request);
        ActualizarCamposVentaBasicos(venta, request);
        ActualizarCamposAuditoria(venta, usuarioAuditoria);
    }

    private static void ActualizarCamposRelaciones(Venta venta, ActualizarVentaCompletaRequest request)
    {
        if (request.IdVentasPadre.HasValue)
            venta.IdVentasPadre = request.IdVentasPadre.Value;

        if (request.IdClienteTipoContratante.HasValue)
            venta.IdClienteTipoContratante = request.IdClienteTipoContratante.Value;

        if (request.IdClienteTipoTitular.HasValue)
            venta.IdClienteTipoTitular = request.IdClienteTipoTitular.Value;

        if (request.IdIntervinienteTipoFacturacion.HasValue)
            venta.IdIntervinienteTipoFacturacion = request.IdIntervinienteTipoFacturacion.Value;
    }

    private static void ActualizarCamposProducto(Venta venta, ActualizarVentaCompletaRequest request)
    {
        if (request.IdGrupoProducto.HasValue)
            venta.IdGrupoProducto = request.IdGrupoProducto.Value;

        if (request.IdProducto.HasValue)
            venta.IdProducto = request.IdProducto.Value;

        if (request.IdPlan.HasValue)
            venta.IdPlan = request.IdPlan.Value;

        if (!string.IsNullOrWhiteSpace(request.IdCatPeriodicidadPago))
            venta.IdCatPeriodicidadPago = request.IdCatPeriodicidadPago;
    }

    private static void ActualizarCamposVentaBasicos(Venta venta, ActualizarVentaCompletaRequest request)
    {
        if (request.Monto.HasValue)
            venta.Monto = request.Monto.Value;

        if (!string.IsNullOrWhiteSpace(request.IdCatFormaPago))
            venta.IdCatFormaPago = request.IdCatFormaPago;

        if (!string.IsNullOrWhiteSpace(request.IdCatEtapa))
            venta.IdCatEtapa = request.IdCatEtapa;

        if (!string.IsNullOrWhiteSpace(request.IdCatEstado))
            venta.IdCatEstado = request.IdCatEstado;

        if (!string.IsNullOrWhiteSpace(request.IdCatTipoVenta))
            venta.IdCatTipoVenta = request.IdCatTipoVenta;

        if (request.IdVendedor.HasValue)
            venta.IdVendedor = request.IdVendedor.Value;

        if (request.IdJerarquiaZona.HasValue)
            venta.IdJerarquiaZona = request.IdJerarquiaZona.Value;

        if (request.IdLugar.HasValue)
            venta.IdLugar = request.IdLugar.Value;
    }

    private static void ActualizarCamposAuditoria(Venta venta, string usuarioAuditoria)
    {
        venta.FechaModificacion = DateTime.UtcNow;
        venta.UsuarioModificacion = usuarioAuditoria;
    }

    /// <summary>
    /// Procesa un método de pago: actualiza si tiene ID, crea si no tiene
    /// </summary>
    private async Task<Resultado<MetodoPagoDto>> ProcesarMetodoPagoAsync(
        ActualizarMetodoPagoRequest request,
        Guid idVentas,
        string usuarioAuditoria,
        CancellationToken cancellationToken)
    {
        MetodoPago metodoPago;

        if (request.IdMetodosPago.HasValue && request.IdMetodosPago.Value != Guid.Empty)
        {
            // Actualizar existente
            metodoPago = await _context.MetodosPago
                .FirstOrDefaultAsync(mp => mp.IdMetodosPago == request.IdMetodosPago.Value, cancellationToken);

            if (metodoPago == null)
            {
                var idMetodoPago = request.IdMetodosPago!.Value;
                return Resultado<MetodoPagoDto>.Fallo(
                    $"No se encontró el método de pago con ID {idMetodoPago}");
            }

            // Validar que pertenece a la venta correcta
            if (metodoPago.IdVentas != idVentas)
            {
                return Resultado<MetodoPagoDto>.Fallo(
                    "El método de pago no pertenece a esta venta");
            }

            // Actualizar solo campos presentes
            if (!string.IsNullOrWhiteSpace(request.IdCatTipoMetodoPago))
                metodoPago.IdCatTipoMetodoPago = request.IdCatTipoMetodoPago;

            if (!string.IsNullOrWhiteSpace(request.InformacionMetodoPago))
            {
                // Si viene InformacionMetodoPago directamente, usarlo
                metodoPago.InformacionMetodoPago = request.InformacionMetodoPago;
            }
            else if (request.TarjetaCredito != null || request.TransferenciaBancaria != null)
            {
                // Si viene TarjetaCredito o TransferenciaBancaria, serializarlos
                var informacionJson = SerializarInformacionMetodoPago(request);
                metodoPago.InformacionMetodoPago = informacionJson;
            }

            if (request.Observaciones != null)
                metodoPago.Observaciones = request.Observaciones;

            metodoPago.FechaModificacion = DateTime.UtcNow;
            metodoPago.UsuarioModificacion = usuarioAuditoria;
        }
        else
        {
            // Crear nuevo - requiere campos obligatorios
            if (string.IsNullOrWhiteSpace(request.IdCatTipoMetodoPago))
            {
                return Resultado<MetodoPagoDto>.Fallo(
                    "El IdCatTipoMetodoPago es requerido para crear un nuevo método de pago");
            }

            string informacionJson;
            if (!string.IsNullOrWhiteSpace(request.InformacionMetodoPago))
            {
                informacionJson = request.InformacionMetodoPago;
            }
            else if (request.TarjetaCredito != null || request.TransferenciaBancaria != null)
            {
                informacionJson = SerializarInformacionMetodoPago(request);
            }
            else
            {
                return Resultado<MetodoPagoDto>.Fallo(
                    "Debe proporcionar InformacionMetodoPago, TarjetaCredito o TransferenciaBancaria para crear un nuevo método de pago");
            }

            metodoPago = new MetodoPago
            {
                IdMetodosPago = Guid.NewGuid(),
                IdVentas = idVentas,
                IdCatTipoMetodoPago = request.IdCatTipoMetodoPago!,
                InformacionMetodoPago = informacionJson,
                Observaciones = request.Observaciones,
                Activo = true,
                FechaCreacion = DateTime.UtcNow,
                UsuarioCreacion = usuarioAuditoria
            };

            await _context.MetodosPago.AddAsync(metodoPago, cancellationToken);
        }

        // Mapear a DTO
        return Resultado<MetodoPagoDto>.Exito(new MetodoPagoDto
        {
            IdMetodosPago = metodoPago.IdMetodosPago,
            IdVentas = metodoPago.IdVentas,
            IdCatTipoMetodoPago = metodoPago.IdCatTipoMetodoPago,
            InformacionMetodoPago = metodoPago.InformacionMetodoPago,
            Observaciones = metodoPago.Observaciones,
            Activo = metodoPago.Activo,
            FechaCreacion = metodoPago.FechaCreacion
        });
    }

    /// <summary>
    /// Procesa un documento: actualiza si tiene ID, crea si no tiene
    /// </summary>
    private async Task<Resultado<DocumentoDto>> ProcesarDocumentoAsync(
        ActualizarDocumentoRequest request,
        Guid idVentas,
        string usuarioAuditoria,
        CancellationToken cancellationToken)
    {
        var esActualizacion = request.IdDocumentos.HasValue && request.IdDocumentos.Value != Guid.Empty;

        if (esActualizacion)
        {
            return await ActualizarDocumentoExistenteAsync(request, idVentas, usuarioAuditoria, cancellationToken);
        }
        else
        {
            return await CrearNuevoDocumentoAsync(request, idVentas, usuarioAuditoria, cancellationToken);
        }
    }

    private async Task<Resultado<DocumentoDto>> ActualizarDocumentoExistenteAsync(
        ActualizarDocumentoRequest request,
        Guid idVentas,
        string usuarioAuditoria,
        CancellationToken cancellationToken)
    {
        var documento = await _context.Documentos
            .FirstOrDefaultAsync(d => d.IdDocumentos == request.IdDocumentos!.Value, cancellationToken);

        if (documento == null)
        {
            return Resultado<DocumentoDto>.Fallo($"No se encontró el documento con ID {request.IdDocumentos}");
        }

        if (documento.IdVentas != idVentas)
        {
            return Resultado<DocumentoDto>.Fallo("El documento no pertenece a esta venta");
        }

        AplicarActualizacionesDocumento(documento, request, usuarioAuditoria);
        return MapearDocumentoADto(documento);
    }

    private async Task<Resultado<DocumentoDto>> CrearNuevoDocumentoAsync(
        ActualizarDocumentoRequest request,
        Guid idVentas,
        string usuarioAuditoria,
        CancellationToken cancellationToken)
    {
        var validacion = ValidarCamposObligatoriosDocumento(request);
        if (validacion != null)
        {
            return Resultado<DocumentoDto>.Fallo(validacion);
        }

        var documento = new Documento
        {
            IdDocumentos = Guid.NewGuid(),
            IdVentas = idVentas,
            IdCatTipoDocumento = request.IdCatTipoDocumento!,
            NumeroCertificado = request.NumeroCertificado!,
            Repositorio = request.Repositorio!,
            NombreArchivo = request.NombreArchivo!,
            Extension = request.Extension!,
            Tamanio = request.Tamanio!.Value,
            IdCatEstadoDocumento = request.IdCatEstadoDocumento!,
            IdGeneradoPorUsuario = request.IdGeneradoPorUsuario!.Value,
            FechaGeneracion = request.FechaGeneracion,
            ReferenciaExterna = request.ReferenciaExterna,
            Activo = true,
            FechaCreacion = DateTime.UtcNow,
            UsuarioCreacion = usuarioAuditoria
        };

        await _context.Documentos.AddAsync(documento, cancellationToken);
        return MapearDocumentoADto(documento);
    }

    private static void AplicarActualizacionesDocumento(
        Documento documento,
        ActualizarDocumentoRequest request,
        string usuarioAuditoria)
    {
        if (!string.IsNullOrWhiteSpace(request.IdCatTipoDocumento))
            documento.IdCatTipoDocumento = request.IdCatTipoDocumento;

        if (!string.IsNullOrWhiteSpace(request.NumeroCertificado))
            documento.NumeroCertificado = request.NumeroCertificado;

        if (!string.IsNullOrWhiteSpace(request.Repositorio))
            documento.Repositorio = request.Repositorio;

        if (!string.IsNullOrWhiteSpace(request.NombreArchivo))
            documento.NombreArchivo = request.NombreArchivo;

        if (!string.IsNullOrWhiteSpace(request.Extension))
            documento.Extension = request.Extension;

        if (request.Tamanio.HasValue)
            documento.Tamanio = request.Tamanio.Value;

        if (!string.IsNullOrWhiteSpace(request.IdCatEstadoDocumento))
            documento.IdCatEstadoDocumento = request.IdCatEstadoDocumento;

        if (request.IdGeneradoPorUsuario.HasValue)
            documento.IdGeneradoPorUsuario = request.IdGeneradoPorUsuario.Value;

        if (request.FechaGeneracion.HasValue)
            documento.FechaGeneracion = request.FechaGeneracion.Value;

        if (request.ReferenciaExterna != null)
            documento.ReferenciaExterna = request.ReferenciaExterna;

        documento.FechaModificacion = DateTime.UtcNow;
        documento.UsuarioModificacion = usuarioAuditoria;
    }

    private static string? ValidarCamposObligatoriosDocumento(ActualizarDocumentoRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.IdCatTipoDocumento))
            return "El IdCatTipoDocumento es requerido para crear un nuevo documento";

        if (string.IsNullOrWhiteSpace(request.NumeroCertificado))
            return "El NumeroCertificado es requerido para crear un nuevo documento";

        if (string.IsNullOrWhiteSpace(request.Repositorio))
            return "El Repositorio es requerido para crear un nuevo documento";

        if (string.IsNullOrWhiteSpace(request.NombreArchivo))
            return "El NombreArchivo es requerido para crear un nuevo documento";

        if (string.IsNullOrWhiteSpace(request.Extension))
            return "La Extension es requerida para crear un nuevo documento";

        if (!request.Tamanio.HasValue || request.Tamanio.Value <= 0)
            return "El Tamanio es requerido y debe ser mayor a cero para crear un nuevo documento";

        if (string.IsNullOrWhiteSpace(request.IdCatEstadoDocumento))
            return "El IdCatEstadoDocumento es requerido para crear un nuevo documento";

        if (!request.IdGeneradoPorUsuario.HasValue)
            return "El IdGeneradoPorUsuario es requerido para crear un nuevo documento";

        return null;
    }

    private static Resultado<DocumentoDto> MapearDocumentoADto(Documento documento)
    {
        return Resultado<DocumentoDto>.Exito(new DocumentoDto(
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
            UsuarioEliminacion: documento.UsuarioEliminacion));
    }

    /// <summary>
    /// Procesa un inmueble: actualiza si tiene ID, crea si no tiene
    /// </summary>
    private async Task<Resultado<InmuebleDto>> ProcesarInmuebleAsync(
        ActualizarInmuebleRequest request,
        Guid idVentas,
        string usuarioAuditoria,
        CancellationToken cancellationToken)
    {
        var esActualizacion = request.IdInmuebles.HasValue && request.IdInmuebles.Value != Guid.Empty;

        if (esActualizacion)
        {
            return await ActualizarInmuebleExistenteAsync(request, idVentas, usuarioAuditoria, cancellationToken);
        }
        else
        {
            return await CrearNuevoInmuebleAsync(request, idVentas, usuarioAuditoria, cancellationToken);
        }
    }

    private async Task<Resultado<InmuebleDto>> ActualizarInmuebleExistenteAsync(
        ActualizarInmuebleRequest request,
        Guid idVentas,
        string usuarioAuditoria,
        CancellationToken cancellationToken)
    {
        var inmueble = await _context.Inmuebles
            .FirstOrDefaultAsync(i => i.IdInmuebles == request.IdInmuebles!.Value, cancellationToken);

        if (inmueble == null)
        {
            return Resultado<InmuebleDto>.Fallo($"No se encontró el inmueble con ID {request.IdInmuebles}");
        }

        if (inmueble.IdVentas != idVentas)
        {
            return Resultado<InmuebleDto>.Fallo("El inmueble no pertenece a esta venta");
        }

        AplicarActualizacionesInmueble(inmueble, request, usuarioAuditoria);
        return MapearInmuebleADto(inmueble);
    }

    private async Task<Resultado<InmuebleDto>> CrearNuevoInmuebleAsync(
        ActualizarInmuebleRequest request,
        Guid idVentas,
        string usuarioAuditoria,
        CancellationToken cancellationToken)
    {
        var validacion = ValidarCamposObligatoriosInmueble(request);
        if (validacion != null)
        {
            return Resultado<InmuebleDto>.Fallo(validacion);
        }

        var inmueble = new Inmueble
        {
            IdInmuebles = Guid.NewGuid(),
            IdVentas = idVentas,
            IdCatTipoBien = request.IdCatTipoBien!,
            IdCatProvincia = request.IdCatProvincia!,
            IdCatCiudad = request.IdCatCiudad!,
            CallePrincipal = request.CallePrincipal!,
            CalleSecundaria = request.CalleSecundaria,
            Sector = request.Sector ?? string.Empty,
            NombreConjunto = request.NombreConjunto,
            NumeroManzana = request.NumeroManzana,
            NumeroCasa = request.NumeroCasa!,
            AnioConstruccion = request.AnioConstruccion,
            NumeroPisos = request.NumeroPisos,
            DistanciaMarMetros = request.DistanciaMarMetros,
            EsRegionInsular = request.EsRegionInsular,
            EsZonaUrbana = request.EsZonaUrbana,
            CumpleValidaciones = request.CumpleValidaciones ?? false,
            Observaciones = request.Observaciones,
            Activo = true,
            FechaCreacion = DateTime.UtcNow,
            UsuarioCreacion = usuarioAuditoria
        };

        await _context.Inmuebles.AddAsync(inmueble, cancellationToken);
        return MapearInmuebleADto(inmueble);
    }

    private static void AplicarActualizacionesInmueble(
        Inmueble inmueble,
        ActualizarInmuebleRequest request,
        string usuarioAuditoria)
    {
        if (!string.IsNullOrWhiteSpace(request.IdCatTipoBien))
            inmueble.IdCatTipoBien = request.IdCatTipoBien;

        if (!string.IsNullOrWhiteSpace(request.IdCatProvincia))
            inmueble.IdCatProvincia = request.IdCatProvincia;

        if (!string.IsNullOrWhiteSpace(request.IdCatCiudad))
            inmueble.IdCatCiudad = request.IdCatCiudad;

        if (!string.IsNullOrWhiteSpace(request.CallePrincipal))
            inmueble.CallePrincipal = request.CallePrincipal;

        if (request.CalleSecundaria != null)
            inmueble.CalleSecundaria = request.CalleSecundaria;

        if (request.Sector != null)
            inmueble.Sector = request.Sector;

        if (request.NombreConjunto != null)
            inmueble.NombreConjunto = request.NombreConjunto;

        if (request.NumeroManzana != null)
            inmueble.NumeroManzana = request.NumeroManzana;

        if (!string.IsNullOrWhiteSpace(request.NumeroCasa))
            inmueble.NumeroCasa = request.NumeroCasa;

        if (request.AnioConstruccion.HasValue)
            inmueble.AnioConstruccion = request.AnioConstruccion.Value;

        if (request.NumeroPisos.HasValue)
            inmueble.NumeroPisos = request.NumeroPisos.Value;

        if (request.DistanciaMarMetros.HasValue)
            inmueble.DistanciaMarMetros = request.DistanciaMarMetros.Value;

        if (request.EsRegionInsular.HasValue)
            inmueble.EsRegionInsular = request.EsRegionInsular.Value;

        if (request.EsZonaUrbana.HasValue)
            inmueble.EsZonaUrbana = request.EsZonaUrbana.Value;

        if (request.CumpleValidaciones.HasValue)
            inmueble.CumpleValidaciones = request.CumpleValidaciones.Value;

        if (request.Observaciones != null)
            inmueble.Observaciones = request.Observaciones;

        inmueble.FechaModificacion = DateTime.UtcNow;
        inmueble.UsuarioModificacion = usuarioAuditoria;
    }

    private static string? ValidarCamposObligatoriosInmueble(ActualizarInmuebleRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.IdCatTipoBien))
            return "El IdCatTipoBien es requerido para crear un nuevo inmueble";

        if (string.IsNullOrWhiteSpace(request.IdCatProvincia))
            return "El IdCatProvincia es requerido para crear un nuevo inmueble";

        if (string.IsNullOrWhiteSpace(request.IdCatCiudad))
            return "El IdCatCiudad es requerido para crear un nuevo inmueble";

        if (string.IsNullOrWhiteSpace(request.CallePrincipal))
            return "La CallePrincipal es requerida para crear un nuevo inmueble";

        if (string.IsNullOrWhiteSpace(request.NumeroCasa))
            return "El NumeroCasa es requerido para crear un nuevo inmueble";

        return null;
    }

    private static Resultado<InmuebleDto> MapearInmuebleADto(Inmueble inmueble)
    {
        return Resultado<InmuebleDto>.Exito(new InmuebleDto(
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

    /// <summary>
    /// Serializa la información del método de pago a JSON usando helper compartido
    /// </summary>
    private static string SerializarInformacionMetodoPago(ActualizarMetodoPagoRequest request)
    {
        return SaludSa.Ventas.Core.Shared.Aplicacion.Helpers.MetodoPagoJsonHelper.SerializarInformacionMetodoPago(
            request.TarjetaCredito,
            request.TransferenciaBancaria);
    }
}
