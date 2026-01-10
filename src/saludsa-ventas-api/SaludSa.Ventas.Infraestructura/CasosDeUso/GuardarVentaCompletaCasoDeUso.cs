using System.Linq;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using SaludSa.Compartido.Dominio.Resultados;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Documentos;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Inmuebles;
using SaludSa.Ventas.Core.Certificado.Aplicacion.MetodosPago;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas;
using SaludSa.Ventas.Core.Certificado.Entidades;
using SaludSa.Ventas.Infraestructura.DbContext;

namespace SaludSa.Ventas.Infraestructura.CasosDeUso;

/// <summary>
/// Caso de uso para guardar una venta completa con todas sus relaciones (crear o actualizar)
/// Maneja transacciones atómicas: si falla cualquier operación, se revierte todo
/// </summary>
public class GuardarVentaCompletaCasoDeUso
{
    private readonly VentasDbContext _context;
    private readonly ILogger<GuardarVentaCompletaCasoDeUso> _logger;

    public GuardarVentaCompletaCasoDeUso(
        VentasDbContext context,
        ILogger<GuardarVentaCompletaCasoDeUso> logger)
    {
        _context = context ?? throw new ArgumentNullException(nameof(context));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <summary>
    /// Ejecuta el guardado de una venta completa con todas sus relaciones
    /// </summary>
    public async Task<Resultado<GuardarVentaCompletaResponse>> EjecutarAsync(
        GuardarVentaCompletaRequest request,
        Guid idCompania,
        string usuarioAuditoria,
        CancellationToken cancellationToken = default)
    {
        // Validar IdCompania
        if (idCompania == Guid.Empty)
        {
            return Resultado<GuardarVentaCompletaResponse>.Fallo("El IdCompania es requerido");
        }

        // Validar que IdCompania del request coincida con el parámetro
        if (request.IdCompania != idCompania)
        {
            return Resultado<GuardarVentaCompletaResponse>.Fallo(
                "El IdCompania del request no coincide con el del token");
        }

        // Usar ExecutionStrategy para manejar errores transitorios y reintentos
        var strategy = _context.Database.CreateExecutionStrategy();

        return await strategy.ExecuteAsync(async () =>
        {
            await using var transaction = await _context.Database.BeginTransactionAsync(cancellationToken);

            try
            {
                // Determinar si es creación o actualización
                var esCreacion = !request.IdVentas.HasValue || request.IdVentas.Value == Guid.Empty;

                // Validaciones específicas para creación
                if (esCreacion)
                {
                    if (request.MetodosPago == null || !request.MetodosPago.Any())
                    {
                        return Resultado<GuardarVentaCompletaResponse>.Fallo(
                            "Los métodos de pago son obligatorios en la creación");
                    }

                    if (request.Documentos == null || !request.Documentos.Any())
                    {
                        return Resultado<GuardarVentaCompletaResponse>.Fallo(
                            "Los documentos son obligatorios en la creación");
                    }

                    if (request.Inmuebles == null || !request.Inmuebles.Any())
                    {
                        return Resultado<GuardarVentaCompletaResponse>.Fallo(
                            "Los inmuebles son obligatorios en la creación");
                    }
                }

                // 1. Crear/Actualizar Venta (padre)
                Venta venta;
                if (esCreacion)
                {
                    // Validaciones de negocio para creación
                    var validacionVenta = ValidarVenta(request);
                    if (validacionVenta != null)
                    {
                        return Resultado<GuardarVentaCompletaResponse>.Fallo(validacionVenta);
                    }

                    venta = new Venta
                    {
                        IdVentas = Guid.NewGuid(), // Generar GUID para nueva venta
                        IdVentasPadre = request.IdVentasPadre,
                        IdCompania = idCompania,
                        IdClienteTipoContratante = request.IdClienteTipoContratante,
                        IdClienteTipoTitular = request.IdClienteTipoTitular,
                        IdPersonaTipoFacturacion = request.IdPersonaTipoFacturacion,
                        IdGrupoProducto = request.IdGrupoProducto,
                        IdProducto = request.IdProducto,
                        IdPlan = request.IdPlan,
                        IdCatPeriodicidadPago = request.IdCatPeriodicidadPago,
                        Monto = request.Monto,
                        IdCatFormaPago = request.IdCatFormaPago,
                        IdCatEtapa = request.IdCatEtapa,
                        IdCatEstado = request.IdCatEstado,
                        IdCatTipoVenta = request.IdCatTipoVenta,
                        IdVendedor = request.IdVendedor,
                        IdJerarquiaZona = request.IdJerarquiaZona,
                        IdLugar = request.IdLugar,
                        Activo = true,
                        FechaCreacion = DateTime.UtcNow,
                        UsuarioCreacion = usuarioAuditoria
                    };

                    await _context.Ventas.AddAsync(venta, cancellationToken);
                    
                    // IMPORTANTE: Guardar la venta primero para que los registros hijos puedan usar la FK
                    // El IdVentas ya está generado como GUID, no necesita Identity
                    await _context.SaveChangesAsync(cancellationToken);
                    
                    _logger.LogInformation("Venta creada con IdVentas: {IdVentas}", venta.IdVentas);
                }
                else
                {
                    // Actualización: obtener venta existente con tracking
                    if (!request.IdVentas.HasValue || request.IdVentas.Value == Guid.Empty)
                    {
                        return Resultado<GuardarVentaCompletaResponse>.Fallo(
                            "El IdVentas es requerido para actualizar una venta");
                    }
                    
                    venta = await _context.Ventas
                        .FirstOrDefaultAsync(v => v.IdVentas == request.IdVentas.Value && v.Activo, cancellationToken);

                    if (venta == null)
                    {
                        return Resultado<GuardarVentaCompletaResponse>.Fallo(
                            $"No se encontró la venta con ID {request.IdVentas}");
                    }

                    // Validar que pertenece a la compañía correcta
                    if (venta.IdCompania != idCompania)
                    {
                        return Resultado<GuardarVentaCompletaResponse>.Fallo(
                            "La venta no pertenece a la compañía especificada");
                    }

                    // Validaciones de negocio para actualización
                    var validacionVenta = ValidarVenta(request);
                    if (validacionVenta != null)
                    {
                        return Resultado<GuardarVentaCompletaResponse>.Fallo(validacionVenta);
                    }

                    // Actualizar propiedades
                    venta.IdVentasPadre = request.IdVentasPadre;
                    venta.IdClienteTipoContratante = request.IdClienteTipoContratante;
                    venta.IdClienteTipoTitular = request.IdClienteTipoTitular;
                    venta.IdPersonaTipoFacturacion = request.IdPersonaTipoFacturacion;
                    venta.IdGrupoProducto = request.IdGrupoProducto;
                    venta.IdProducto = request.IdProducto;
                    venta.IdPlan = request.IdPlan;
                    venta.IdCatPeriodicidadPago = request.IdCatPeriodicidadPago;
                    venta.Monto = request.Monto;
                    venta.IdCatFormaPago = request.IdCatFormaPago;
                    venta.IdCatEtapa = request.IdCatEtapa;
                    venta.IdCatEstado = request.IdCatEstado;
                    venta.IdCatTipoVenta = request.IdCatTipoVenta;
                    venta.IdVendedor = request.IdVendedor;
                    venta.IdJerarquiaZona = request.IdJerarquiaZona;
                    venta.IdLugar = request.IdLugar;
                    venta.FechaModificacion = DateTime.UtcNow;
                    venta.UsuarioModificacion = usuarioAuditoria;
                }

                // 2. Crear/Actualizar MétodosPago (hijos)
                var metodosPagoDto = new List<MetodoPagoDto>();
                if (request.MetodosPago != null && request.MetodosPago.Any())
                {
                    foreach (var metodoPagoRequest in request.MetodosPago)
                    {
                        // Validar método de pago
                        var validacionMetodoPago = ValidarMetodoPago(metodoPagoRequest);
                        if (validacionMetodoPago != null)
                        {
                            return Resultado<GuardarVentaCompletaResponse>.Fallo(validacionMetodoPago);
                        }

                        MetodoPago metodoPago;
                        if (metodoPagoRequest.IdMetodosPago == null || metodoPagoRequest.IdMetodosPago == Guid.Empty)
                        {
                            // Crear nuevo
                            var informacionJson = SerializarInformacionMetodoPago(metodoPagoRequest);
                            metodoPago = new MetodoPago
                            {
                                IdMetodosPago = Guid.NewGuid(),
                                IdVentas = venta.IdVentas,
                                IdCatTipoMetodoPago = metodoPagoRequest.IdCatTipoMetodoPago,
                                InformacionMetodoPago = informacionJson,
                                Observaciones = metodoPagoRequest.Observaciones,
                                Activo = true,
                                FechaCreacion = DateTime.UtcNow,
                                UsuarioCreacion = usuarioAuditoria
                            };
                            await _context.MetodosPago.AddAsync(metodoPago, cancellationToken);
                        }
                        else
                        {
                            // Actualizar existente
                            metodoPago = await _context.MetodosPago
                                .FirstOrDefaultAsync(mp => mp.IdMetodosPago == metodoPagoRequest.IdMetodosPago.Value, cancellationToken);

                            if (metodoPago == null)
                            {
                                return Resultado<GuardarVentaCompletaResponse>.Fallo(
                                    $"No se encontró el método de pago con ID {metodoPagoRequest.IdMetodosPago}");
                            }

                            // Validar que pertenece a la venta correcta
                            if (metodoPago.IdVentas != venta.IdVentas)
                            {
                                return Resultado<GuardarVentaCompletaResponse>.Fallo(
                                    "El método de pago no pertenece a esta venta");
                            }

                            var informacionJson = SerializarInformacionMetodoPago(metodoPagoRequest);
                            metodoPago.IdCatTipoMetodoPago = metodoPagoRequest.IdCatTipoMetodoPago;
                            metodoPago.InformacionMetodoPago = informacionJson;
                            metodoPago.Observaciones = metodoPagoRequest.Observaciones;
                            metodoPago.FechaModificacion = DateTime.UtcNow;
                            metodoPago.UsuarioModificacion = usuarioAuditoria;
                        }

                        // Mapear a DTO para la respuesta (después del SaveChanges)
                        metodosPagoDto.Add(new MetodoPagoDto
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
                }

                // 3. Crear/Actualizar Documentos (hijos)
                var documentosDto = new List<DocumentoDto>();
                if (request.Documentos != null && request.Documentos.Any())
                {
                    foreach (var documentoRequest in request.Documentos)
                    {
                        // Validar documento
                        var validacionDocumento = ValidarDocumento(documentoRequest);
                        if (validacionDocumento != null)
                        {
                            return Resultado<GuardarVentaCompletaResponse>.Fallo(validacionDocumento);
                        }

                        Documento documento;
                        if (documentoRequest.IdDocumentos == null || documentoRequest.IdDocumentos == Guid.Empty)
                        {
                            // Crear nuevo
                            documento = new Documento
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
                                ReferenciaExterna = documentoRequest.ReferenciaExterna,
                                Activo = true,
                                FechaCreacion = DateTime.UtcNow,
                                UsuarioCreacion = usuarioAuditoria
                            };
                            await _context.Documentos.AddAsync(documento, cancellationToken);
                        }
                        else
                        {
                            // Actualizar existente
                            documento = await _context.Documentos
                                .FirstOrDefaultAsync(d => d.IdDocumentos == documentoRequest.IdDocumentos.Value, cancellationToken);

                            if (documento == null)
                            {
                                return Resultado<GuardarVentaCompletaResponse>.Fallo(
                                    $"No se encontró el documento con ID {documentoRequest.IdDocumentos}");
                            }

                            // Validar que pertenece a la venta correcta
                            if (documento.IdVentas != venta.IdVentas)
                            {
                                return Resultado<GuardarVentaCompletaResponse>.Fallo(
                                    "El documento no pertenece a esta venta");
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
                            documento.ReferenciaExterna = documentoRequest.ReferenciaExterna;
                            documento.FechaModificacion = DateTime.UtcNow;
                            documento.UsuarioModificacion = usuarioAuditoria;
                        }

                        // Mapear a DTO para la respuesta
                        documentosDto.Add(new DocumentoDto(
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
                }

                // 4. Crear/Actualizar Inmuebles (hijos - puede haber múltiples)
                var inmueblesDto = new List<InmuebleDto>();
                if (request.Inmuebles != null && request.Inmuebles.Any())
                {
                    foreach (var inmuebleRequest in request.Inmuebles)
                    {
                        // Validar inmueble
                        var validacionInmueble = ValidarInmueble(inmuebleRequest);
                        if (validacionInmueble != null)
                        {
                            return Resultado<GuardarVentaCompletaResponse>.Fallo(validacionInmueble);
                        }

                        Inmueble inmueble;
                        if (inmuebleRequest.IdInmuebles == null || inmuebleRequest.IdInmuebles == Guid.Empty)
                        {
                            // Crear nuevo
                            inmueble = new Inmueble
                            {
                                IdInmuebles = Guid.NewGuid(),
                                IdVentas = venta.IdVentas,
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
                            await _context.Inmuebles.AddAsync(inmueble, cancellationToken);
                        }
                        else
                        {
                            // Actualizar existente
                            inmueble = await _context.Inmuebles
                                .FirstOrDefaultAsync(i => i.IdInmuebles == inmuebleRequest.IdInmuebles.Value, cancellationToken);

                            if (inmueble == null)
                            {
                                return Resultado<GuardarVentaCompletaResponse>.Fallo(
                                    $"No se encontró el inmueble con ID {inmuebleRequest.IdInmuebles}");
                            }

                            // Validar que pertenece a la venta correcta
                            if (inmueble.IdVentas != venta.IdVentas)
                            {
                                return Resultado<GuardarVentaCompletaResponse>.Fallo(
                                    "El inmueble no pertenece a esta venta");
                            }

                            inmueble.IdCatTipoBien = inmuebleRequest.IdCatTipoBien;
                            inmueble.IdCatProvincia = inmuebleRequest.IdCatProvincia;
                            inmueble.IdCatCiudad = inmuebleRequest.IdCatCiudad;
                            inmueble.CallePrincipal = inmuebleRequest.CallePrincipal;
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

                        // Mapear a DTO para la respuesta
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
                }

                // 5. Guardar TODOS los cambios en una sola operación
                await _context.SaveChangesAsync(cancellationToken);

                // 6. Si llegamos aquí, TODO fue exitoso → Confirmar transacción
                await transaction.CommitAsync(cancellationToken);

                // 7. Mapear Venta a DTO para la respuesta
                var ventaDto = new VentaDto(
                    IdVentas: venta.IdVentas,
                    IdVentasPadre: venta.IdVentasPadre,
                    IdCompania: venta.IdCompania,
                    IdClienteTipoContratante: venta.IdClienteTipoContratante,
                    IdClienteTipoTitular: venta.IdClienteTipoTitular,
                    IdPersonaTipoFacturacion: venta.IdPersonaTipoFacturacion,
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

                // 8. Retornar respuesta exitosa
                var response = new GuardarVentaCompletaResponse(
                    Venta: ventaDto,
                    MetodosPago: metodosPagoDto,
                    Documentos: documentosDto,
                    Inmuebles: inmueblesDto);

                _logger.LogInformation(
                    "Venta completa guardada exitosamente. IdVentas: {IdVentas}, EsCreacion: {EsCreacion}",
                    venta.IdVentas,
                    esCreacion);

                return Resultado<GuardarVentaCompletaResponse>.Exito(response);
            }
            catch (Exception ex)
            {
                // Si CUALQUIER operación falla, hacer rollback automático
                await transaction.RollbackAsync(cancellationToken);

                // Obtener el mensaje completo incluyendo inner exceptions
                var mensajeError = ex.Message;
                if (ex.InnerException != null)
                {
                    mensajeError += $" | Inner: {ex.InnerException.Message}";
                }

                _logger.LogError(ex,
                    "Error en transacción de GuardarVentaCompleta: {Mensaje} | StackTrace: {StackTrace}",
                    mensajeError,
                    ex.StackTrace);

                return Resultado<GuardarVentaCompletaResponse>.Fallo(
                    $"Error al guardar venta completa: {mensajeError}");
            }
            // El 'await using' garantiza que si no se hace commit, se hace rollback automáticamente
        });
    }

    #region Métodos Privados de Validación

    private string? ValidarVenta(GuardarVentaCompletaRequest request)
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

    private string? ValidarMetodoPago(MetodoPagoCompletoRequest request)
    {
        if (request.IdCatTipoMetodoPago == Guid.Empty)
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

    private string? ValidarDocumento(DocumentoCompletoRequest request)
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

    private string? ValidarInmueble(InmuebleCompletoRequest request)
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

    #endregion
}
