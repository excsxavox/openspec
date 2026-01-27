using System.Linq;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using SaludSa.Compartido.Dominio.Resultados;
using SaludSa.Compartido.Grpc.Clientes;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Inmuebles;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas.Helpers;
using SaludSa.Ventas.Core.Certificado.Dominio.Repositorios;
using SaludSa.Ventas.Core.Certificado.Entidades;
using SaludSa.Ventas.Core.Cliente.Aplicacion.MetodosPago;
using SaludSa.Ventas.Core.Cliente.Aplicacion.Puertos;
using SaludSa.Ventas.Core.Cliente.Dominio.Repositorios;
using SaludSa.Ventas.Core.Shared.Aplicacion.MetodosPago;

namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas.Helpers;

/// <summary>
/// Contexto que encapsula las dependencias de CreadorVentaCompletaHelper
/// para reducir el número de parámetros del constructor
/// </summary>
public sealed record CreadorVentaCompletaContext(
    IVentaRepositorio VentaRepositorio,
    IMetodoPagoRepositorio MetodoPagoRepositorio,
    IDocumentoRepositorio DocumentoRepositorio,
    IInmuebleRepositorio InmuebleRepositorio,
    IMetodoPagoClienteRepositorio MetodoPagoClienteRepositorio,
    IAgregarMetodoPagoClienteCasoDeUso AgregarMetodoPagoClienteCasoDeUso,
    ISeguridadGrpcClient SeguridadGrpcClient,
    ILogger<CreadorVentaCompletaHelper> Logger);

/// <summary>
/// Helper para crear una venta completa con todas sus relaciones
/// Reutiliza GuardarVentaCompletaRequest para mantener consistencia
/// </summary>
public class CreadorVentaCompletaHelper
{
    private readonly IVentaRepositorio _ventaRepositorio;
    private readonly IDocumentoRepositorio _documentoRepositorio;
    private readonly IInmuebleRepositorio _inmuebleRepositorio;
    private readonly IMetodoPagoClienteRepositorio _metodoPagoClienteRepositorio;
    private readonly IAgregarMetodoPagoClienteCasoDeUso _agregarMetodoPagoClienteCasoDeUso;
    private readonly ILogger<CreadorVentaCompletaHelper> _logger;

    public CreadorVentaCompletaHelper(CreadorVentaCompletaContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        _ventaRepositorio = context.VentaRepositorio ?? throw new ArgumentNullException(nameof(context), $"El parámetro {nameof(context)}.{nameof(context.VentaRepositorio)} no puede ser null.");
        _documentoRepositorio = context.DocumentoRepositorio ?? throw new ArgumentNullException(nameof(context), $"El parámetro {nameof(context)}.{nameof(context.DocumentoRepositorio)} no puede ser null.");
        _inmuebleRepositorio = context.InmuebleRepositorio ?? throw new ArgumentNullException(nameof(context), $"El parámetro {nameof(context)}.{nameof(context.InmuebleRepositorio)} no puede ser null.");
        _metodoPagoClienteRepositorio = context.MetodoPagoClienteRepositorio ?? throw new ArgumentNullException(nameof(context), $"El parámetro {nameof(context)}.{nameof(context.MetodoPagoClienteRepositorio)} no puede ser null.");
        _agregarMetodoPagoClienteCasoDeUso = context.AgregarMetodoPagoClienteCasoDeUso ?? throw new ArgumentNullException(nameof(context), $"El parámetro {nameof(context)}.{nameof(context.AgregarMetodoPagoClienteCasoDeUso)} no puede ser null.");
        _logger = context.Logger ?? throw new ArgumentNullException(nameof(context), $"El parámetro {nameof(context)}.{nameof(context.Logger)} no puede ser null.");
    }

    public async Task<Resultado<VentaDto>> CrearVentaCompletaAsync(
        GuardarVentaCompletaRequest request,
        ClienteInfo? contratanteInfo,
        Guid idCompania,
        string usuarioAuditoria,
        CancellationToken cancellationToken)
    {
        try
        {
            var ventaGuardada = await CrearVentaAsync(request, idCompania, usuarioAuditoria, cancellationToken);
            
            // NOTA: La creación de métodos de pago en Ventas.MetodosPago fue eliminada porque la tabla fue eliminada.
            // Los métodos de pago ahora se gestionan a través de Clientes.MetodosPago (MetodosPagoCliente).
            // Los métodos de pago se procesan en CrearEntidadesRelacionadasAsync -> CrearMetodosPagoAsync

            // Crear documentos e inmuebles primero
            await CrearDocumentosAsync(request, ventaGuardada.IdVentas, usuarioAuditoria, cancellationToken);
            await CrearInmueblesAsync(request, ventaGuardada.IdVentas, usuarioAuditoria, cancellationToken);
            
            // Crear métodos de pago y obtener sus IDs
            var idsMetodosPago = await CrearMetodosPagoAsync(request, usuarioAuditoria, cancellationToken);
            
            // Actualizar la venta con los IDs de los métodos de pago guardados
            if (idsMetodosPago.Count > 0)
            {
                ventaGuardada.IdMetodosPago = JsonSerializer.Serialize(idsMetodosPago);
                ventaGuardada = await _ventaRepositorio.ActualizarAsync(ventaGuardada, cancellationToken);
            }

            var ventaDto = MapearAVentaDto(ventaGuardada);
            return Resultado<VentaDto>.Exito(ventaDto);
        }
        catch (Exception ex)
        {
            var mensajeError = ex.Message;
            var innerException = ex.InnerException?.Message ?? "No hay excepción interna";
            
            // Si es una DbUpdateException, incluir más detalles
            if (ex is Microsoft.EntityFrameworkCore.DbUpdateException dbEx)
            {
                mensajeError = $"Error al guardar en la base de datos: {dbEx.InnerException?.Message ?? dbEx.Message}";
            }
            else if (ex.InnerException != null)
            {
                mensajeError = $"{ex.Message} | Detalles: {ex.InnerException.Message}";
            }
            
            _logger.LogError(ex, "Error al crear venta completa. InnerException: {InnerException}", innerException);
            return Resultado<VentaDto>.Fallo($"Error al crear venta: {mensajeError}");
        }
    }

    #region Métodos Auxiliares para Refactorización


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
            // IdMetodosPago se inicializa como array JSON vacío y se actualizará después de procesar los métodos de pago
            IdMetodosPago = "[]",
            // IdCatFormaPago ya no se usa: los métodos de pago se manejan a través del array MetodosPago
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

        return await _ventaRepositorio.CrearAsync(venta, cancellationToken);
    }

    private async Task CrearDocumentosAsync(
        GuardarVentaCompletaRequest request,
        Guid idVentas,
        string usuarioAuditoria,
        CancellationToken cancellationToken)
    {
        if (request.Documentos == null || request.Documentos.Count == 0)
            return;

        foreach (var documentoRequest in request.Documentos)
        {
            var documento = new Documento
            {
                IdDocumentos = Guid.NewGuid(),
                IdVentas = idVentas,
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
                IdContratoAffinity = documentoRequest.IdContratoAffinity,
                Activo = true,
                FechaCreacion = DateTime.UtcNow,
                UsuarioCreacion = usuarioAuditoria
            };

            await _documentoRepositorio.CrearAsync(documento, cancellationToken);
        }
    }

    private async Task CrearInmueblesAsync(
        GuardarVentaCompletaRequest request,
        Guid idVentas,
        string usuarioAuditoria,
        CancellationToken cancellationToken)
    {
        if (request.Inmuebles == null || request.Inmuebles.Count == 0)
            return;

        foreach (var inmuebleRequest in request.Inmuebles)
        {
            var inmueble = new Inmueble
            {
                IdInmuebles = Guid.NewGuid(),
                IdVentas = idVentas,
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
                DetalleEstructura = DetalleEstructuraHelper.Serializar(inmuebleRequest.DetalleEstructura),
                Activo = true,
                FechaCreacion = DateTime.UtcNow,
                UsuarioCreacion = usuarioAuditoria
            };

            await _inmuebleRepositorio.CrearAsync(inmueble, cancellationToken);
        }
    }

    private async Task<List<Guid>> CrearMetodosPagoAsync(
        GuardarVentaCompletaRequest request,
        string usuarioAuditoria,
        CancellationToken cancellationToken)
    {
        var idsMetodosPago = new List<Guid>();

        if (!ValidarMetodosPagoRequest(request, out var metodosPago))
        {
            return idsMetodosPago;
        }

        foreach (var metodoPagoRequest in metodosPago)
        {
            try
            {
                var idMetodoPago = await ProcesarMetodoPagoAsync(
                    metodoPagoRequest,
                    request,
                    usuarioAuditoria,
                    cancellationToken);
                
                if (idMetodoPago.HasValue)
                {
                    idsMetodosPago.Add(idMetodoPago.Value);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex,
                    "Error al procesar método de pago. Continuando con el siguiente.");
            }
        }

        return idsMetodosPago;
    }

    /// <summary>
    /// Valida el request de métodos de pago y retorna la lista si es válida
    /// </summary>
    private bool ValidarMetodosPagoRequest(
        GuardarVentaCompletaRequest request,
        out List<MetodoPagoCompletoRequest> metodosPago)
    {
        metodosPago = request.MetodosPago ?? new List<MetodoPagoCompletoRequest>();

        if (metodosPago.Count == 0)
        {
            return false;
        }

        // Validar que el ID del cliente contratante o titular esté disponible
        // Si viene Empresa (IdClienteTipoContratante = Guid.Empty), usar el titular para métodos de pago
        if (request.IdClienteTipoContratante == Guid.Empty && request.IdClienteTipoTitular == Guid.Empty)
        {
            _logger.LogWarning(
                "No se puede crear métodos de pago porque no hay cliente contratante ni titular disponible");
            return false;
        }

        return true;
    }

    /// <summary>
    /// Procesa un método de pago individual y retorna su ID
    /// </summary>
    private async Task<Guid?> ProcesarMetodoPagoAsync(
        MetodoPagoCompletoRequest metodoPagoRequest,
        GuardarVentaCompletaRequest request,
        string usuarioAuditoria,
        CancellationToken cancellationToken)
    {
        // Si ya tiene IdMetodosPago (método existente), retornar el ID
        if (EsMetodoPagoExistente(metodoPagoRequest, out var idMetodoPagoExistente))
        {
            return idMetodoPagoExistente;
        }

        // Si tiene IdMetodosPagoCliente (método del cliente existente), obtener el ID
        if (metodoPagoRequest.IdMetodosPagoCliente.HasValue &&
            metodoPagoRequest.IdMetodosPagoCliente.Value != Guid.Empty)
        {
            return await ObtenerIdMetodoPagoClienteAsync(
                metodoPagoRequest.IdMetodosPagoCliente.Value,
                cancellationToken);
        }

        // Si es un método nuevo, crearlo y retornar su ID
        if (EsMetodoPagoNuevo(metodoPagoRequest))
        {
            return await CrearNuevoMetodoPagoAsync(
                metodoPagoRequest,
                request,
                usuarioAuditoria,
                cancellationToken);
        }

        return null;
    }

    /// <summary>
    /// Verifica si el método de pago ya existe y retorna su ID
    /// </summary>
    private static bool EsMetodoPagoExistente(
        MetodoPagoCompletoRequest metodoPagoRequest,
        out Guid idMetodoPago)
    {
        idMetodoPago = Guid.Empty;

        if (metodoPagoRequest.IdMetodosPago.HasValue &&
            metodoPagoRequest.IdMetodosPago.Value != Guid.Empty)
        {
            idMetodoPago = metodoPagoRequest.IdMetodosPago.Value;
            return true;
        }

        return false;
    }

    /// <summary>
    /// Verifica si es un método de pago nuevo (tiene tarjeta o transferencia)
    /// </summary>
    private static bool EsMetodoPagoNuevo(MetodoPagoCompletoRequest metodoPagoRequest)
    {
        return metodoPagoRequest.TarjetaCredito != null ||
               metodoPagoRequest.TransferenciaBancaria != null;
    }

    /// <summary>
    /// Obtiene el ID del método de pago desde el método de pago del cliente
    /// </summary>
    private async Task<Guid?> ObtenerIdMetodoPagoClienteAsync(
        Guid idMetodosPagoCliente,
        CancellationToken cancellationToken)
    {
        var metodoPagoCliente = await _metodoPagoClienteRepositorio.ObtenerPorIdAsync(
            idMetodosPagoCliente,
            cancellationToken);

        if (metodoPagoCliente != null && metodoPagoCliente.Activo)
        {
            return metodoPagoCliente.IdMetodosPago;
        }

        return null;
    }

    private async Task<Guid?> CrearNuevoMetodoPagoAsync(
        MetodoPagoCompletoRequest metodoPagoRequest,
        GuardarVentaCompletaRequest request,
        string usuarioAuditoria,
        CancellationToken cancellationToken)
    {
        // Si viene Empresa (sin cliente contratante), usar el titular para métodos de pago
        var idClienteParaMetodoPago = request.IdClienteTipoContratante != Guid.Empty 
            ? request.IdClienteTipoContratante 
            : request.IdClienteTipoTitular;
        
        var agregarMetodoPagoClienteRequest = new AgregarMetodoPagoClienteRequest
        {
            IdClientes = idClienteParaMetodoPago,
            IdCatTipoMetodoPago = metodoPagoRequest.IdCatTipoMetodoPago,
            UsuarioCreacion = usuarioAuditoria,
            Observaciones = metodoPagoRequest.Observaciones,
            TarjetaCredito = metodoPagoRequest.TarjetaCredito,
            TransferenciaBancaria = metodoPagoRequest.TransferenciaBancaria
        };

        var resultadoMetodoPagoCliente = await _agregarMetodoPagoClienteCasoDeUso.EjecutarAsync(
            agregarMetodoPagoClienteRequest, cancellationToken);

        if (resultadoMetodoPagoCliente.EsFallido)
        {
            _logger.LogError(
                "Error al crear método de pago del cliente: {Errores}",
                string.Join(", ", resultadoMetodoPagoCliente.Errores));
            return null;
        }

        // Retornar el ID del método de pago creado
        return resultadoMetodoPagoCliente.Valor?.IdMetodosPago;
    }

    private static VentaDto MapearAVentaDto(Venta venta)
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
            IdMetodosPago: venta.IdMetodosPago,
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
    }

    #endregion
}