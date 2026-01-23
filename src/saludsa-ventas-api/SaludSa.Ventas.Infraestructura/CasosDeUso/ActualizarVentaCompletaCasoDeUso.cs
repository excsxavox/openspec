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
using SaludSa.Ventas.Core.Cliente.Dominio.Entidades;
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
    private readonly IActualizarNumeroCertificadoReportesServicio _actualizarNumeroCertificadoServicio;

    public ActualizarVentaCompletaCasoDeUso(
        VentasDbContext context,
        ILoggerPort loggerEventGrid,
        IActualizarNumeroCertificadoReportesServicio actualizarNumeroCertificadoServicio)
    {
        _context = context ?? throw new ArgumentNullException(nameof(context));
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
        _actualizarNumeroCertificadoServicio = actualizarNumeroCertificadoServicio ?? throw new ArgumentNullException(nameof(actualizarNumeroCertificadoServicio));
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
                var venta = await ObtenerYValidarVentaAsync(request, cancellationToken);
                if (venta.EsFallido)
                    return Resultado<GuardarVentaCompletaResponse>.Fallo(venta.Errores);

                var ventaEntidad = venta.Valor!;
                ActualizarCamposVenta(ventaEntidad, request, usuarioAuditoria);

                var relacionesDto = await ProcesarRelacionesVentaAsync(request, ventaEntidad, usuarioAuditoria, cancellationToken);
                if (relacionesDto.EsFallido)
                    return Resultado<GuardarVentaCompletaResponse>.Fallo(relacionesDto.Errores);

                await _context.SaveChangesAsync(cancellationToken);
                await transaction.CommitAsync(cancellationToken);

                return CrearRespuestaExito(ventaEntidad, relacionesDto.Valor!);
            }
            catch (Exception ex)
            {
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

                return Resultado<GuardarVentaCompletaResponse>.Fallo($"Error al actualizar venta: {mensajeError}");
            }
        });
    }

    private async Task<Resultado<Venta>> ObtenerYValidarVentaAsync(
        ActualizarVentaCompletaRequest request,
        CancellationToken cancellationToken)
    {
        var venta = await _context.Ventas
            .FirstOrDefaultAsync(v => v.IdVentas == request.IdVentas && v.Activo, cancellationToken);

        if (venta == null)
        {
            return Resultado<Venta>.Fallo(
                $"No se encontró la venta con ID {request.IdVentas}");
        }

        if (venta.IdCompania != request.IdCompania)
        {
            return Resultado<Venta>.Fallo(
                "La venta no pertenece a la compañía especificada");
        }

        return Resultado<Venta>.Exito(venta);
    }

    private async Task<Resultado<(List<MetodoPagoDto> MetodosPago, List<DocumentoDto> Documentos, List<InmuebleDto> Inmuebles)>> ProcesarRelacionesVentaAsync(
        ActualizarVentaCompletaRequest request,
        Venta venta,
        string usuarioAuditoria,
        CancellationToken cancellationToken)
    {
        var metodosPagoDto = await ProcesarMetodosPagoAsync(request, venta, usuarioAuditoria, cancellationToken);
        if (metodosPagoDto.EsFallido)
            return Resultado<(List<MetodoPagoDto>, List<DocumentoDto>, List<InmuebleDto>)>.Fallo(metodosPagoDto.Errores);

        var documentosDto = await ProcesarDocumentosAsync(request, venta, usuarioAuditoria, cancellationToken);
        if (documentosDto.EsFallido)
            return Resultado<(List<MetodoPagoDto>, List<DocumentoDto>, List<InmuebleDto>)>.Fallo(documentosDto.Errores);

        var inmueblesDto = await ProcesarInmueblesAsync(request, venta, usuarioAuditoria, cancellationToken);
        if (inmueblesDto.EsFallido)
            return Resultado<(List<MetodoPagoDto>, List<DocumentoDto>, List<InmuebleDto>)>.Fallo(inmueblesDto.Errores);

        return Resultado<(List<MetodoPagoDto>, List<DocumentoDto>, List<InmuebleDto>)>.Exito(
            (metodosPagoDto.Valor!, documentosDto.Valor!, inmueblesDto.Valor!));
    }

    private async Task<Resultado<List<MetodoPagoDto>>> ProcesarMetodosPagoAsync(
        ActualizarVentaCompletaRequest request,
        Venta venta,
        string usuarioAuditoria,
        CancellationToken cancellationToken)
    {
        if (request.MetodosPago != null && request.MetodosPago.Count > 0)
        {
            return await ProcesarMetodosPagoNuevosAsync(request.MetodosPago, venta, usuarioAuditoria, cancellationToken);
        }
        else
        {
            return Resultado<List<MetodoPagoDto>>.Exito(await CargarMetodosPagoExistentesAsync(venta.IdVentas, cancellationToken));
        }
    }

    private async Task<Resultado<List<MetodoPagoDto>>> ProcesarMetodosPagoNuevosAsync(
        List<ActualizarMetodoPagoRequest> metodosPagoRequest,
        Venta venta,
        string usuarioAuditoria,
        CancellationToken cancellationToken)
    {
        var metodosPagoDto = new List<MetodoPagoDto>();

        foreach (var metodoPagoRequest in metodosPagoRequest)
        {
            var resultado = await ProcesarMetodoPagoAsync(metodoPagoRequest, venta.IdVentas, usuarioAuditoria, cancellationToken);
            if (resultado.EsFallido)
                return Resultado<List<MetodoPagoDto>>.Fallo(resultado.Errores);

            metodosPagoDto.Add(resultado.Valor!);
        }

        return Resultado<List<MetodoPagoDto>>.Exito(metodosPagoDto);
    }

    private async Task<List<MetodoPagoDto>> CargarMetodosPagoExistentesAsync(Guid idVentas, CancellationToken cancellationToken)
    {
        // Obtener la venta para acceder al ID del cliente asociado
        var venta = await _context.Ventas
            .AsNoTracking()
            .FirstOrDefaultAsync(v => v.IdVentas == idVentas, cancellationToken);

        if (venta == null)
        {
            return new List<MetodoPagoDto>();
        }

        // Obtener los métodos de pago del cliente contratante (quien generalmente paga)
        // Si no hay métodos de pago del contratante, se pueden obtener del titular
        var metodosPagoCliente = await _context.MetodosPagoClientes
            .AsNoTracking()
            .Where(mp => mp.IdClientes == venta.IdClienteTipoContratante && mp.Activo)
            .ToListAsync(cancellationToken);

        // Si no hay métodos de pago del contratante, intentar con el titular
        if (metodosPagoCliente.Count == 0 && venta.IdClienteTipoContratante != venta.IdClienteTipoTitular)
        {
            metodosPagoCliente = await _context.MetodosPagoClientes
                .AsNoTracking()
                .Where(mp => mp.IdClientes == venta.IdClienteTipoTitular && mp.Activo)
                .ToListAsync(cancellationToken);
        }

        // Mapear MetodoPagoCliente a MetodoPagoDto
        return metodosPagoCliente.Select(mp => new MetodoPagoDto
        {
            IdMetodosPago = mp.IdMetodosPago,
            IdVentas = idVentas, // Usar el idVentas del parámetro
            IdCatTipoMetodoPago = mp.IdCatTipoMetodoPago,
            InformacionMetodoPago = mp.InformacionMetodoPago,
            Observaciones = mp.Observaciones,
            Activo = mp.Activo,
            FechaCreacion = mp.FechaCreacion
        }).ToList();
    }

    private async Task<Resultado<List<DocumentoDto>>> ProcesarDocumentosAsync(
        ActualizarVentaCompletaRequest request,
        Venta venta,
        string usuarioAuditoria,
        CancellationToken cancellationToken)
    {
        if (request.Documentos != null && request.Documentos.Count > 0)
        {
            return await ProcesarDocumentosNuevosAsync(request.Documentos, venta, usuarioAuditoria, cancellationToken);
        }
        else
        {
            return Resultado<List<DocumentoDto>>.Exito(await CargarDocumentosExistentesAsync(venta.IdVentas, cancellationToken));
        }
    }

    private async Task<Resultado<List<DocumentoDto>>> ProcesarDocumentosNuevosAsync(
        List<ActualizarDocumentoRequest> documentosRequest,
        Venta venta,
        string usuarioAuditoria,
        CancellationToken cancellationToken)
    {
        var documentosDto = new List<DocumentoDto>();

        foreach (var documentoRequest in documentosRequest)
        {
            var resultado = await ProcesarDocumentoAsync(documentoRequest, venta.IdVentas, usuarioAuditoria, cancellationToken);
            if (resultado.EsFallido)
                return Resultado<List<DocumentoDto>>.Fallo(resultado.Errores);

            documentosDto.Add(resultado.Valor!);
        }

        return Resultado<List<DocumentoDto>>.Exito(documentosDto);
    }

    private async Task<List<DocumentoDto>> CargarDocumentosExistentesAsync(Guid idVentas, CancellationToken cancellationToken)
    {
        var documentosExistentes = await _context.Documentos
            .Where(d => d.IdVentas == idVentas && d.Activo)
            .ToListAsync(cancellationToken);

        return documentosExistentes.Select(d => new DocumentoDto(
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
            IdContratoAffinity: d.IdContratoAffinity,
            Activo: d.Activo,
            FechaCreacion: d.FechaCreacion,
            FechaModificacion: d.FechaModificacion,
            FechaEliminacion: d.FechaEliminacion,
            UsuarioCreacion: d.UsuarioCreacion,
            UsuarioModificacion: d.UsuarioModificacion,
            UsuarioEliminacion: d.UsuarioEliminacion)).ToList();
    }

    private async Task<Resultado<List<InmuebleDto>>> ProcesarInmueblesAsync(
        ActualizarVentaCompletaRequest request,
        Venta venta,
        string usuarioAuditoria,
        CancellationToken cancellationToken)
    {
        if (request.Inmuebles != null && request.Inmuebles.Count > 0)
        {
            return await ProcesarInmueblesNuevosAsync(request.Inmuebles, venta, usuarioAuditoria, cancellationToken);
        }
        else
        {
            return Resultado<List<InmuebleDto>>.Exito(await CargarInmueblesExistentesAsync(venta.IdVentas, cancellationToken));
        }
    }

    private async Task<Resultado<List<InmuebleDto>>> ProcesarInmueblesNuevosAsync(
        List<ActualizarInmuebleRequest> inmueblesRequest,
        Venta venta,
        string usuarioAuditoria,
        CancellationToken cancellationToken)
    {
        var inmueblesDto = new List<InmuebleDto>();

        foreach (var inmuebleRequest in inmueblesRequest)
        {
            var resultado = await ProcesarInmuebleAsync(inmuebleRequest, venta.IdVentas, usuarioAuditoria, cancellationToken);
            if (resultado.EsFallido)
                return Resultado<List<InmuebleDto>>.Fallo(resultado.Errores);

            inmueblesDto.Add(resultado.Valor!);
        }

        return Resultado<List<InmuebleDto>>.Exito(inmueblesDto);
    }

    private async Task<List<InmuebleDto>> CargarInmueblesExistentesAsync(Guid idVentas, CancellationToken cancellationToken)
    {
        var inmueblesExistentes = await _context.Inmuebles
            .Where(i => i.IdVentas == idVentas && i.Activo)
            .ToListAsync(cancellationToken);

        return inmueblesExistentes.Select(i => ConvertirInmuebleADto(i)).ToList();
    }

    private static InmuebleDto ConvertirInmuebleADto(Inmueble i)
    {
        return new InmuebleDto(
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
            DetalleEstructura: i.DetalleEstructura,
            Activo: i.Activo,
            FechaCreacion: i.FechaCreacion,
            FechaModificacion: i.FechaModificacion,
            FechaEliminacion: i.FechaEliminacion,
            UsuarioCreacion: i.UsuarioCreacion,
            UsuarioModificacion: i.UsuarioModificacion,
            UsuarioEliminacion: i.UsuarioEliminacion);
    }

    private static Resultado<GuardarVentaCompletaResponse> CrearRespuestaExito(
        Venta venta,
        (List<MetodoPagoDto> MetodosPago, List<DocumentoDto> Documentos, List<InmuebleDto> Inmuebles) relacionesDto)
    {
        var ventaDto = new VentaDto(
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
            IdCatFormaPago: venta.IdCatFormaPago,
            IdCatEtapa: venta.IdCatEtapa,
            IdCatEstado: venta.IdCatEstado,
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

        var response = new GuardarVentaCompletaResponse(
            Venta: ventaDto,
            MetodosPago: relacionesDto.MetodosPago,
            Documentos: relacionesDto.Documentos,
            Inmuebles: relacionesDto.Inmuebles);

        return Resultado<GuardarVentaCompletaResponse>.Exito(response);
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

        if (request.IdIntervinienteEmpresa.HasValue)
            venta.IdIntervinienteEmpresa = request.IdIntervinienteEmpresa.Value;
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
            venta.IdCatPeriodicidadPago = request.IdCatPeriodicidadPago!;
    }

    private static void ActualizarCamposVentaBasicos(Venta venta, ActualizarVentaCompletaRequest request)
    {
        if (request.Monto.HasValue)
            venta.Monto = request.Monto.Value;

        if (!string.IsNullOrWhiteSpace(request.IdCatFormaPago))
            venta.IdCatFormaPago = request.IdCatFormaPago!;

        if (!string.IsNullOrWhiteSpace(request.IdCatEtapa))
            venta.IdCatEtapa = request.IdCatEtapa!;

        if (!string.IsNullOrWhiteSpace(request.IdCatEstado))
            venta.IdCatEstado = request.IdCatEstado!;

        if (!string.IsNullOrWhiteSpace(request.IdCatTipoVenta))
            venta.IdCatTipoVenta = request.IdCatTipoVenta!;

        if (request.IdVendedor.HasValue)
            venta.IdVendedor = request.IdVendedor.Value;

        if (request.IdJerarquiaZona.HasValue)
            venta.IdJerarquiaZona = request.IdJerarquiaZona.Value;

        if (request.IdLugar.HasValue)
            venta.IdLugar = request.IdLugar.Value;

        if (request.FechaVenta.HasValue)
            venta.FechaVenta = request.FechaVenta.Value;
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
        var esActualizacion = request.IdMetodosPago.HasValue && request.IdMetodosPago.Value != Guid.Empty;

        if (esActualizacion)
        {
            return await ActualizarMetodoPagoExistenteAsync(request, idVentas, usuarioAuditoria, cancellationToken);
        }
        else
        {
            return await CrearNuevoMetodoPagoAsync(request, idVentas, usuarioAuditoria, cancellationToken);
        }
    }

    private async Task<Resultado<MetodoPagoDto>> ActualizarMetodoPagoExistenteAsync(
        ActualizarMetodoPagoRequest request,
        Guid idVentas,
        string usuarioAuditoria,
        CancellationToken cancellationToken)
    {
        var idMetodoPago = request.IdMetodosPago!.Value;

        // Obtener la venta para acceder al ID del cliente asociado
        var venta = await _context.Ventas
            .AsNoTracking()
            .FirstOrDefaultAsync(v => v.IdVentas == idVentas, cancellationToken);

        if (venta == null)
        {
            return Resultado<MetodoPagoDto>.Fallo($"No se encontró la venta con ID {idVentas}");
        }

        // Buscar el método de pago en Clientes.MetodosPago del cliente contratante o titular
        var metodoPagoCliente = await _context.MetodosPagoClientes
            .FirstOrDefaultAsync(mp => mp.IdMetodosPago == idMetodoPago && 
                (mp.IdClientes == venta.IdClienteTipoContratante || mp.IdClientes == venta.IdClienteTipoTitular) &&
                mp.Activo, cancellationToken);

        if (metodoPagoCliente == null)
        {
            return Resultado<MetodoPagoDto>.Fallo($"No se encontró el método de pago con ID {request.IdMetodosPago} asociado al cliente de la venta");
        }

        // Validar que el método de pago pertenezca al cliente de la venta
        if (metodoPagoCliente.IdClientes != venta.IdClienteTipoContratante && 
            metodoPagoCliente.IdClientes != venta.IdClienteTipoTitular)
        {
            return Resultado<MetodoPagoDto>.Fallo("El método de pago no pertenece al cliente asociado a esta venta");
        }

        AplicarActualizacionesMetodoPagoCliente(metodoPagoCliente, request, usuarioAuditoria);
        await _context.SaveChangesAsync(cancellationToken);
        
        return MapearMetodoPagoClienteADto(metodoPagoCliente, idVentas);
    }

    private async Task<Resultado<MetodoPagoDto>> CrearNuevoMetodoPagoAsync(
        ActualizarMetodoPagoRequest request,
        Guid idVentas,
        string usuarioAuditoria,
        CancellationToken cancellationToken)
    {
        var validacion = ValidarCamposObligatoriosMetodoPago(request);
        if (validacion != null)
        {
            return Resultado<MetodoPagoDto>.Fallo(validacion);
        }

        // Obtener la venta para acceder al ID del cliente asociado
        var venta = await _context.Ventas
            .AsNoTracking()
            .FirstOrDefaultAsync(v => v.IdVentas == idVentas, cancellationToken);

        if (venta == null)
        {
            return Resultado<MetodoPagoDto>.Fallo($"No se encontró la venta con ID {idVentas}");
        }

        // Usar el cliente contratante (quien generalmente paga)
        // Si es necesario, se puede usar el titular en casos específicos
        var idCliente = venta.IdClienteTipoContratante;

        var informacionJson = ObtenerInformacionMetodoPagoJson(request);
        var metodoPagoCliente = new MetodoPagoCliente
        {
            IdMetodosPago = Guid.NewGuid(),
            IdClientes = idCliente,
            IdCatTipoMetodoPago = request.IdCatTipoMetodoPago!,
            InformacionMetodoPago = informacionJson,
            Observaciones = request.Observaciones,
            Activo = true,
            FechaCreacion = DateTime.UtcNow,
            UsuarioCreacion = usuarioAuditoria
        };

        await _context.MetodosPagoClientes.AddAsync(metodoPagoCliente, cancellationToken);
        await _context.SaveChangesAsync(cancellationToken);

        return MapearMetodoPagoClienteADto(metodoPagoCliente, idVentas);
    }

    private static void AplicarActualizacionesMetodoPago(
        MetodoPago metodoPago,
        ActualizarMetodoPagoRequest request,
        string usuarioAuditoria)
    {
        if (!string.IsNullOrWhiteSpace(request.IdCatTipoMetodoPago))
            metodoPago.IdCatTipoMetodoPago = request.IdCatTipoMetodoPago;

        if (!string.IsNullOrWhiteSpace(request.InformacionMetodoPago))
        {
            metodoPago.InformacionMetodoPago = request.InformacionMetodoPago;
        }
        else if (request.TarjetaCredito != null || request.TransferenciaBancaria != null)
        {
            metodoPago.InformacionMetodoPago = SerializarInformacionMetodoPago(request);
        }

        if (request.Observaciones != null)
            metodoPago.Observaciones = request.Observaciones;

        metodoPago.FechaModificacion = DateTime.UtcNow;
        metodoPago.UsuarioModificacion = usuarioAuditoria;
    }

    private static string? ValidarCamposObligatoriosMetodoPago(ActualizarMetodoPagoRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.IdCatTipoMetodoPago))
            return "El IdCatTipoMetodoPago es requerido para crear un nuevo método de pago";

        if (string.IsNullOrWhiteSpace(request.InformacionMetodoPago) &&
            request.TarjetaCredito == null && request.TransferenciaBancaria == null)
        {
            return "Debe proporcionar InformacionMetodoPago, TarjetaCredito o TransferenciaBancaria para crear un nuevo método de pago";
        }

        return null;
    }

    private static string ObtenerInformacionMetodoPagoJson(ActualizarMetodoPagoRequest request)
    {
        if (!string.IsNullOrWhiteSpace(request.InformacionMetodoPago))
            return request.InformacionMetodoPago;

        if (request.TarjetaCredito != null || request.TransferenciaBancaria != null)
            return SerializarInformacionMetodoPago(request);

        return string.Empty;
    }

    private static Resultado<MetodoPagoDto> MapearMetodoPagoADto(MetodoPago metodoPago)
    {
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

    private static void AplicarActualizacionesMetodoPagoCliente(
        MetodoPagoCliente metodoPagoCliente,
        ActualizarMetodoPagoRequest request,
        string usuarioAuditoria)
    {
        if (!string.IsNullOrWhiteSpace(request.IdCatTipoMetodoPago))
            metodoPagoCliente.IdCatTipoMetodoPago = request.IdCatTipoMetodoPago;

        if (!string.IsNullOrWhiteSpace(request.InformacionMetodoPago))
        {
            metodoPagoCliente.InformacionMetodoPago = request.InformacionMetodoPago;
        }
        else if (request.TarjetaCredito != null || request.TransferenciaBancaria != null)
        {
            metodoPagoCliente.InformacionMetodoPago = SerializarInformacionMetodoPago(request);
        }

        if (request.Observaciones != null)
            metodoPagoCliente.Observaciones = request.Observaciones;

        metodoPagoCliente.FechaModificacion = DateTime.UtcNow;
        metodoPagoCliente.UsuarioModificacion = usuarioAuditoria;
    }

    private static Resultado<MetodoPagoDto> MapearMetodoPagoClienteADto(MetodoPagoCliente metodoPagoCliente, Guid idVentas)
    {
        return Resultado<MetodoPagoDto>.Exito(new MetodoPagoDto
        {
            IdMetodosPago = metodoPagoCliente.IdMetodosPago,
            IdVentas = idVentas, // Usar el idVentas del parámetro
            IdCatTipoMetodoPago = metodoPagoCliente.IdCatTipoMetodoPago,
            InformacionMetodoPago = metodoPagoCliente.InformacionMetodoPago,
            Observaciones = metodoPagoCliente.Observaciones,
            Activo = metodoPagoCliente.Activo,
            FechaCreacion = metodoPagoCliente.FechaCreacion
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
        var idDocumento = request.IdDocumentos!.Value;
        var documento = await _context.Documentos
            .FirstOrDefaultAsync(d => d.IdDocumentos == idDocumento, cancellationToken);

        if (documento == null)
        {
            return Resultado<DocumentoDto>.Fallo($"No se encontró el documento con ID {request.IdDocumentos}");
        }

        if (documento.IdVentas != idVentas)
        {
            return Resultado<DocumentoDto>.Fallo("El documento no pertenece a esta venta");
        }

        AplicarActualizacionesDocumento(documento, request, usuarioAuditoria);
        
        // Actualizar número de certificado en tablas de reportes si se proporcionó
        if (!string.IsNullOrWhiteSpace(documento.NumeroCertificado))
        {
            try
            {
                await _actualizarNumeroCertificadoServicio.ActualizarNumeroCertificadoAsync(
                    documento.IdVentas,
                    documento.NumeroCertificado,
                    cancellationToken);
            }
            catch (Exception ex)
            {
                // Log del error pero no fallar la actualización del documento
                _loggerEventGrid.Warning(
                    $"No se pudo actualizar el número de certificado en tablas de reportes para venta {documento.IdVentas}: {ex.Message}");
            }
        }
        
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
            IdContratoAffinity = request.IdContratoAffinity,
            Activo = true,
            FechaCreacion = DateTime.UtcNow,
            UsuarioCreacion = usuarioAuditoria
        };

        await _context.Documentos.AddAsync(documento, cancellationToken);
        
        // Actualizar número de certificado en tablas de reportes si se proporcionó
        if (!string.IsNullOrWhiteSpace(documento.NumeroCertificado))
        {
            try
            {
                await _actualizarNumeroCertificadoServicio.ActualizarNumeroCertificadoAsync(
                    documento.IdVentas,
                    documento.NumeroCertificado,
                    cancellationToken);
            }
            catch (Exception ex)
            {
                // Log del error pero no fallar la creación del documento
                _loggerEventGrid.Warning(
                    $"No se pudo actualizar el número de certificado en tablas de reportes para venta {documento.IdVentas}: {ex.Message}");
            }
        }
        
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

        if (request.IdContratoAffinity.HasValue)
            documento.IdContratoAffinity = request.IdContratoAffinity.Value;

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
            IdContratoAffinity: documento.IdContratoAffinity,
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
            DetalleEstructura = DetalleEstructuraHelper.Serializar(request.DetalleEstructura),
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
        AplicarActualizacionesUbicacionInmueble(inmueble, request);
        AplicarActualizacionesDireccionInmueble(inmueble, request);
        AplicarActualizacionesCaracteristicasInmueble(inmueble, request);
        AplicarActualizacionesValidacionesInmueble(inmueble, request);
        
        inmueble.FechaModificacion = DateTime.UtcNow;
        inmueble.UsuarioModificacion = usuarioAuditoria;
    }

    private static void AplicarActualizacionesUbicacionInmueble(Inmueble inmueble, ActualizarInmuebleRequest request)
    {
        if (!string.IsNullOrWhiteSpace(request.IdCatTipoBien))
            inmueble.IdCatTipoBien = request.IdCatTipoBien;

        if (!string.IsNullOrWhiteSpace(request.IdCatProvincia))
            inmueble.IdCatProvincia = request.IdCatProvincia;

        if (!string.IsNullOrWhiteSpace(request.IdCatCiudad))
            inmueble.IdCatCiudad = request.IdCatCiudad;
    }

    private static void AplicarActualizacionesDireccionInmueble(Inmueble inmueble, ActualizarInmuebleRequest request)
    {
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
    }

    private static void AplicarActualizacionesCaracteristicasInmueble(Inmueble inmueble, ActualizarInmuebleRequest request)
    {
        if (request.AnioConstruccion.HasValue)
            inmueble.AnioConstruccion = request.AnioConstruccion.Value;

        if (request.NumeroPisos.HasValue)
            inmueble.NumeroPisos = request.NumeroPisos.Value;

        if (request.DistanciaMarMetros.HasValue)
            inmueble.DistanciaMarMetros = request.DistanciaMarMetros.Value;

        if (request.Observaciones != null)
            inmueble.Observaciones = request.Observaciones;

        if (request.DetalleEstructura != null)
            inmueble.DetalleEstructura = DetalleEstructuraHelper.Serializar(request.DetalleEstructura);
    }

    private static void AplicarActualizacionesValidacionesInmueble(Inmueble inmueble, ActualizarInmuebleRequest request)
    {
        if (request.EsRegionInsular.HasValue)
            inmueble.EsRegionInsular = request.EsRegionInsular.Value;

        if (request.EsZonaUrbana.HasValue)
            inmueble.EsZonaUrbana = request.EsZonaUrbana.Value;

        if (request.CumpleValidaciones.HasValue)
            inmueble.CumpleValidaciones = request.CumpleValidaciones.Value;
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
            DetalleEstructura: inmueble.DetalleEstructura,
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
            request.TransferenciaBancaria,
            request.IdCatTipoMetodoPago);
    }
}
