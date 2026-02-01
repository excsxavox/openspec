using System.Linq;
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
using System.Text.Json;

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
    ISeguridadGrpcClient SeguridadGrpcClient);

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

    public CreadorVentaCompletaHelper(CreadorVentaCompletaContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        _ventaRepositorio = context.VentaRepositorio ?? throw new ArgumentNullException(nameof(context), $"El parámetro {nameof(context)}.{nameof(context.VentaRepositorio)} no puede ser null.");
        _documentoRepositorio = context.DocumentoRepositorio ?? throw new ArgumentNullException(nameof(context), $"El parámetro {nameof(context)}.{nameof(context.DocumentoRepositorio)} no puede ser null.");
        _inmuebleRepositorio = context.InmuebleRepositorio ?? throw new ArgumentNullException(nameof(context), $"El parámetro {nameof(context)}.{nameof(context.InmuebleRepositorio)} no puede ser null.");
        _metodoPagoClienteRepositorio = context.MetodoPagoClienteRepositorio ?? throw new ArgumentNullException(nameof(context), $"El parámetro {nameof(context)}.{nameof(context.MetodoPagoClienteRepositorio)} no puede ser null.");
        _agregarMetodoPagoClienteCasoDeUso = context.AgregarMetodoPagoClienteCasoDeUso ?? throw new ArgumentNullException(nameof(context), $"El parámetro {nameof(context)}.{nameof(context.AgregarMetodoPagoClienteCasoDeUso)} no puede ser null.");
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
            // Determinar si es creación o actualización
            var esActualizacion = request.IdVentas.HasValue && request.IdVentas.Value != Guid.Empty;
            
            var ventaGuardada = esActualizacion
                ? await ActualizarVentaAsync(request, usuarioAuditoria, cancellationToken)
                : await CrearVentaAsync(request, idCompania, usuarioAuditoria, cancellationToken);
            
            if (ventaGuardada == null)
            {
                return Resultado<VentaDto>.Fallo("No se pudo guardar la venta");
            }
            
            // NOTA: La creación de métodos de pago en Ventas.MetodosPago fue eliminada porque la tabla fue eliminada.
            // Los métodos de pago ahora se gestionan a través de Clientes.MetodosPago (MetodosPagoCliente).
            // Los métodos de pago se procesan en CrearEntidadesRelacionadasAsync -> CrearMetodosPagoAsync

            // Crear o actualizar documentos e inmuebles
            await ProcesarDocumentosAsync(request, ventaGuardada.IdVentas, usuarioAuditoria, esActualizacion, cancellationToken);
            await ProcesarInmueblesAsync(request, ventaGuardada.IdVentas, usuarioAuditoria, esActualizacion, cancellationToken);
            
            // Crear métodos de pago y obtener sus IDs
            var idsMetodosPago = await CrearMetodosPagoAsync(request, usuarioAuditoria, cancellationToken);
            
            // Actualizar la venta con los IDs de los métodos de pago guardados
            if (idsMetodosPago.Count > 0)
            {
                ventaGuardada.IdMetodosPago = JsonSerializer.Serialize(idsMetodosPago);
                ventaGuardada = await _ventaRepositorio.ActualizarAsync(ventaGuardada, cancellationToken);
            }

            var ventaDto = VentaMapperHelper.MapearADto(ventaGuardada);
            return Resultado<VentaDto>.Exito(ventaDto);
        }
        catch (Exception ex)
        {
            var mensajeError = ex.Message;
            
            // Si es una DbUpdateException, incluir más detalles
            if (ex is Microsoft.EntityFrameworkCore.DbUpdateException dbEx)
            {
                mensajeError = $"Error al guardar en la base de datos: {dbEx.InnerException?.Message ?? dbEx.Message}";
            }
            else if (ex.InnerException != null)
            {
                mensajeError = $"{ex.Message} | Detalles: {ex.InnerException.Message}";
            }
            
            var accion = request.IdVentas.HasValue && request.IdVentas.Value != Guid.Empty ? "actualizar" : "crear";
            return Resultado<VentaDto>.Fallo($"Error al {accion} venta: {mensajeError}");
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
            // IdMetodosPago se serializa a JSON string (se llena después de procesar los métodos de pago)
            // Inicializar con array JSON vacío para evitar NULL en la base de datos
            IdMetodosPago = "[]",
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

    private async Task<Venta?> ActualizarVentaAsync(
        GuardarVentaCompletaRequest request,
        string usuarioAuditoria,
        CancellationToken cancellationToken)
    {
        if (!request.IdVentas.HasValue || request.IdVentas.Value == Guid.Empty)
        {
            throw new InvalidOperationException("El IdVentas es requerido para actualizar una venta");
        }

        var ventaExistente = await _ventaRepositorio.ObtenerPorIdConTrackingAsync(
            request.IdVentas.Value, cancellationToken);

        if (ventaExistente == null)
        {
            throw new InvalidOperationException($"No se encontró la venta con ID {request.IdVentas.Value}");
        }

        var estadoVenta = string.IsNullOrWhiteSpace(request.IdCatEstado) 
            ? ventaExistente.IdCatEstado 
            : request.IdCatEstado;

        // Actualizar campos de la venta
        ventaExistente.IdVentasPadre = request.IdVentasPadre;
        ventaExistente.IdClienteTipoContratante = request.IdClienteTipoContratante;
        ventaExistente.IdClienteTipoTitular = request.IdClienteTipoTitular;
        ventaExistente.IdIntervinienteTipoFacturacion = request.IdIntervinienteTipoFacturacion;
        ventaExistente.IdIntervinienteEmpresa = request.IdIntervinienteEmpresa;
        ventaExistente.IdGrupoProducto = request.IdGrupoProducto;
        ventaExistente.IdProducto = request.IdProducto;
        ventaExistente.IdPlan = request.IdPlan;
        ventaExistente.IdCatPeriodicidadPago = request.IdCatPeriodicidadPago;
        ventaExistente.Monto = request.Monto;
        ventaExistente.IdCatEtapa = request.IdCatEtapa;
        ventaExistente.IdCatEstado = estadoVenta;
        ventaExistente.IdCatTipoVenta = request.IdCatTipoVenta;
        ventaExistente.IdVendedor = request.IdVendedor;
        ventaExistente.IdJerarquiaZona = request.IdJerarquiaZona;
        ventaExistente.IdLugar = request.IdLugar;
        
        if (request.FechaVenta.HasValue)
        {
            ventaExistente.FechaVenta = request.FechaVenta.Value;
        }

        ventaExistente.FechaModificacion = DateTime.UtcNow;
        ventaExistente.UsuarioModificacion = usuarioAuditoria;

        return await _ventaRepositorio.ActualizarAsync(ventaExistente, cancellationToken);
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

    private async Task ProcesarDocumentosAsync(
        GuardarVentaCompletaRequest request,
        Guid idVentas,
        string usuarioAuditoria,
        bool esActualizacion,
        CancellationToken cancellationToken)
    {
        if (request.Documentos == null || request.Documentos.Count == 0)
            return;

        if (esActualizacion)
        {
            // En actualización, eliminar documentos existentes y crear los nuevos
            // (o implementar lógica de actualización más sofisticada según necesidades)
            var documentosExistentes = await _documentoRepositorio.ObtenerPorIdVentasAsync(idVentas, cancellationToken);
            foreach (var docExistente in documentosExistentes.Where(d => d.Activo))
            {
                docExistente.Activo = false;
                docExistente.FechaModificacion = DateTime.UtcNow;
                docExistente.UsuarioModificacion = usuarioAuditoria;
                await _documentoRepositorio.ActualizarAsync(docExistente, cancellationToken);
            }
        }

        // Crear los nuevos documentos
        await CrearDocumentosAsync(request, idVentas, usuarioAuditoria, cancellationToken);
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

    private async Task ProcesarInmueblesAsync(
        GuardarVentaCompletaRequest request,
        Guid idVentas,
        string usuarioAuditoria,
        bool esActualizacion,
        CancellationToken cancellationToken)
    {
        if (request.Inmuebles == null || request.Inmuebles.Count == 0)
            return;

        // Solo procesar el primer inmueble: el índice único IX_Inmuebles_IdVentas permite uno por venta
        var inmuebleRequest = request.Inmuebles.First();

        if (esActualizacion)
        {
            var inmueblesExistentes = await _inmuebleRepositorio.ObtenerTodosPorIdVentasAsync(idVentas, cancellationToken);
            var existente = inmueblesExistentes.FirstOrDefault(i =>
                i.IdVentas == idVentas &&
                (!inmuebleRequest.IdInmuebles.HasValue || inmuebleRequest.IdInmuebles.Value == Guid.Empty || i.IdInmuebles == inmuebleRequest.IdInmuebles.Value));

            if (existente != null)
            {
                // Actualizar el inmueble existente en lugar de insertar uno nuevo (evita violar IX_Inmuebles_IdVentas)
                existente.Activo = true;
                existente.IdCatTipoBien = inmuebleRequest.IdCatTipoBien;
                existente.IdCatProvincia = inmuebleRequest.IdCatProvincia;
                existente.IdCatCiudad = inmuebleRequest.IdCatCiudad;
                existente.CallePrincipal = inmuebleRequest.CallePrincipal ?? string.Empty;
                existente.CalleSecundaria = inmuebleRequest.CalleSecundaria;
                existente.Sector = inmuebleRequest.Sector ?? string.Empty;
                existente.NombreConjunto = inmuebleRequest.NombreConjunto;
                existente.NumeroManzana = inmuebleRequest.NumeroManzana;
                existente.NumeroCasa = inmuebleRequest.NumeroCasa ?? string.Empty;
                existente.AnioConstruccion = inmuebleRequest.AnioConstruccion;
                existente.NumeroPisos = inmuebleRequest.NumeroPisos;
                existente.DistanciaMarMetros = inmuebleRequest.DistanciaMarMetros;
                existente.EsRegionInsular = inmuebleRequest.EsRegionInsular;
                existente.EsZonaUrbana = inmuebleRequest.EsZonaUrbana;
                existente.CumpleValidaciones = inmuebleRequest.CumpleValidaciones;
                existente.Observaciones = inmuebleRequest.Observaciones;
                existente.DetalleEstructura = DetalleEstructuraHelper.Serializar(inmuebleRequest.DetalleEstructura);
                existente.FechaModificacion = DateTime.UtcNow;
                existente.UsuarioModificacion = usuarioAuditoria;
                await _inmuebleRepositorio.ActualizarAsync(existente, cancellationToken);
                return;
            }
        }

        await CrearInmueblesAsync(request, idVentas, usuarioAuditoria, cancellationToken);
    }

    private async Task<List<Guid>> CrearMetodosPagoAsync(
        GuardarVentaCompletaRequest request,
        string usuarioAuditoria,
        CancellationToken cancellationToken)
    {
        var idsMetodosPago = new List<Guid>();

        if (request.MetodosPago == null || request.MetodosPago.Count == 0)
            return idsMetodosPago;

        if (!ValidarClienteDisponible(request))
        {
            return idsMetodosPago;
        }

        foreach (var metodoPagoRequest in request.MetodosPago)
        {
            try
            {
                var idMetodoPago = await ProcesarMetodoPagoAsync(
                    metodoPagoRequest, request, usuarioAuditoria, cancellationToken);

                if (idMetodoPago.HasValue)
                {
                    idsMetodosPago.Add(idMetodoPago.Value);
                }
            }
            catch (Exception)
            {
                // Continuar con el siguiente método de pago si hay un error
            }
        }

        return idsMetodosPago;
    }

    private static bool ValidarClienteDisponible(GuardarVentaCompletaRequest request)
    {
        // Validar que el ID del cliente contratante o titular esté disponible
        // Si viene Empresa (IdClienteTipoContratante = Guid.Empty), usar el titular para métodos de pago
        return request.IdClienteTipoContratante != Guid.Empty || 
               request.IdClienteTipoTitular != Guid.Empty;
    }

    private async Task<Guid?> ProcesarMetodoPagoAsync(
        MetodoPagoCompletoRequest metodoPagoRequest,
        GuardarVentaCompletaRequest request,
        string usuarioAuditoria,
        CancellationToken cancellationToken)
    {
        // Si ya tiene IdMetodosPago (método existente), retornar el ID
        if (EsMetodoPagoExistente(metodoPagoRequest))
        {
            return metodoPagoRequest.IdMetodosPago!.Value;
        }

        // Si tiene IdMetodosPagoCliente (método del cliente existente), obtener el ID
        if (metodoPagoRequest.IdMetodosPagoCliente.HasValue &&
            metodoPagoRequest.IdMetodosPagoCliente.Value != Guid.Empty)
        {
            return await ObtenerIdMetodoPagoClienteAsync(
                metodoPagoRequest.IdMetodosPagoCliente.Value, cancellationToken);
        }

        // Si es un método nuevo, crearlo y retornar su ID
        if (EsMetodoPagoNuevo(metodoPagoRequest))
        {
            return await CrearNuevoMetodoPagoAsync(
                metodoPagoRequest, request, usuarioAuditoria, cancellationToken);
        }

        return null;
    }

    private static bool EsMetodoPagoExistente(MetodoPagoCompletoRequest metodoPagoRequest)
    {
        return metodoPagoRequest.IdMetodosPago.HasValue && 
               metodoPagoRequest.IdMetodosPago.Value != Guid.Empty;
    }

    private static bool EsMetodoPagoNuevo(MetodoPagoCompletoRequest metodoPagoRequest)
    {
        return metodoPagoRequest.TarjetaCredito != null || 
               metodoPagoRequest.TransferenciaBancaria != null;
    }

    private async Task<Guid?> ObtenerIdMetodoPagoClienteAsync(
        Guid idMetodosPagoCliente,
        CancellationToken cancellationToken)
    {
        var metodoPagoCliente = await _metodoPagoClienteRepositorio.ObtenerPorIdAsync(
            idMetodosPagoCliente, cancellationToken);
        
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
            return null;
        }

        // Retornar el ID del método de pago creado
        return resultadoMetodoPagoCliente.Valor?.IdMetodosPago;
    }


    #endregion
}