using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas;
using SaludSa.Ventas.Core.Certificado.Entidades;

namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Helpers;

/// <summary>
/// Helper estático para construir entidades de venta desde requests
/// Reduce duplicación entre CreadorVentaCompletaHelper y GuardarVentaCompletaCasoDeUso
/// </summary>
public static class VentaEntidadBuilderHelper
{
    /// <summary>
    /// Resuelve el usuario que generó el documento: el valor enviado, o el GUID parseado desde <paramref name="usuarioAuditoria"/>.
    /// </summary>
    /// <param name="solicitado">Identificador enviado en el request, si aplica.</param>
    /// <param name="usuarioAuditoria">Cadena de auditoría (se espera un GUID cuando no se envía solicitado).</param>
    /// <returns>GUID resuelto, o <see cref="Guid.Empty"/> si no se pudo determinar.</returns>
    public static Guid ResolverIdGeneradoPorUsuarioParaDocumento(Guid? solicitado, string usuarioAuditoria)
    {
        if (solicitado is { } guidSolicitado && guidSolicitado != Guid.Empty)
        {
            return guidSolicitado;
        }

        return Guid.TryParse(usuarioAuditoria, out var desdeAuditoria) ? desdeAuditoria : Guid.Empty;
    }

    /// <summary>
    /// Construye una nueva entidad Venta desde un GuardarVentaCompletaRequest
    /// </summary>
    public static Venta ConstruirVentaDesdeRequest(
        GuardarVentaCompletaRequest request,
        Guid idCompania,
        string usuarioAuditoria)
    {
        var estadoVenta = string.IsNullOrWhiteSpace(request.IdCatEstado) ? "PENDIENTE" : request.IdCatEstado;

        // Cuando la venta se crea como COMPLETADO, registrar FechaVenta si no se envió en el request
        var fechaVenta = request.FechaVenta;
        if (estadoVenta == "COMPLETADO" && !fechaVenta.HasValue)
        {
            fechaVenta = DateTime.UtcNow;
        }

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
            // IdMetodosPago se guarda como GUID string (se llena después de procesar los métodos de pago)
            // Inicializar como null (el campo es nullable)
            IdMetodosPago = null,
            IdCatEtapa = request.IdCatEtapa,
            IdCatEstado = estadoVenta,
            IdCatTipoVenta = request.IdCatTipoVenta,
            IdVendedor = request.IdVendedor,
            IdJerarquiaZona = request.IdJerarquiaZona,
            IdLugar = request.IdLugar,
            FechaVenta = fechaVenta,
            NumeroPoliza = request.NumeroPoliza,
            FechaCancelacion = request.FechaCancelacion
        };
        venta.MarcarCreacion(usuarioAuditoria);
        return venta;
    }

    /// <summary>
    /// Actualiza las propiedades de una entidad Venta existente desde un GuardarVentaCompletaRequest
    /// </summary>
    public static void AplicarPropiedadesVentaDesdeRequest(
        Venta venta,
        GuardarVentaCompletaRequest request,
        string usuarioAuditoria)
    {
        var estadoVenta = string.IsNullOrWhiteSpace(request.IdCatEstado)
            ? venta.IdCatEstado
            : request.IdCatEstado;

        venta.IdVentasPadre = request.IdVentasPadre;
        venta.IdClienteTipoContratante = request.IdClienteTipoContratante;
        venta.IdClienteTipoTitular = request.IdClienteTipoTitular;
        venta.IdIntervinienteTipoFacturacion = request.IdIntervinienteTipoFacturacion;
        venta.IdIntervinienteEmpresa = request.IdIntervinienteEmpresa;
        venta.IdGrupoProducto = request.IdGrupoProducto;
        venta.IdProducto = request.IdProducto;
        venta.IdPlan = request.IdPlan;
        venta.Monto = request.Monto;
        if (!string.IsNullOrWhiteSpace(request.IdCatEtapa))
        {
            venta.IdCatEtapa = request.IdCatEtapa;
        }

        venta.IdCatEstado = estadoVenta;
        if (!string.IsNullOrWhiteSpace(request.IdCatTipoVenta))
        {
            venta.IdCatTipoVenta = request.IdCatTipoVenta;
        }
        venta.IdVendedor = request.IdVendedor;
        venta.IdJerarquiaZona = request.IdJerarquiaZona;
        venta.IdLugar = request.IdLugar;

        if (request.FechaVenta.HasValue)
        {
            venta.FechaVenta = request.FechaVenta.Value;
        }
        else if (estadoVenta == "COMPLETADO" && !venta.FechaVenta.HasValue)
        {
            // Cuando se actualiza a COMPLETADO y no se envió FechaVenta, registrar la fecha actual
            venta.FechaVenta = DateTime.UtcNow;
        }

        if (!string.IsNullOrWhiteSpace(request.IdCatPeriodicidadPago))
        {
            venta.IdCatPeriodicidadPago = request.IdCatPeriodicidadPago;
        }

        if (!string.IsNullOrWhiteSpace(request.NumeroPoliza))
        {
            venta.NumeroPoliza = request.NumeroPoliza;
        }

        venta.FechaCancelacion = request.FechaCancelacion;

        venta.MarcarModificacion(usuarioAuditoria);
    }

    /// <summary>
    /// Construye una nueva entidad Documento desde un DocumentoCompletoRequest
    /// </summary>
    public static Documento ConstruirDocumentoDesdeRequest(
        DocumentoCompletoRequest documentoRequest,
        Guid idVentas,
        string usuarioAuditoria)
    {
        var documento = new Documento
        {
            IdDocumentos = Guid.NewGuid(),
            IdVentas = idVentas,
            IdCatTipoDocumento = documentoRequest.IdCatTipoDocumento ?? string.Empty,
            NumeroCertificado = documentoRequest.NumeroCertificado,
            Repositorio = documentoRequest.Repositorio ?? string.Empty,
            NombreArchivo = documentoRequest.NombreArchivo ?? string.Empty,
            Extension = documentoRequest.Extension ?? string.Empty,
            Tamanio = documentoRequest.Tamanio ?? 0,
            IdCatEstadoDocumento = documentoRequest.IdCatEstadoDocumento ?? string.Empty,
            IdGeneradoPorUsuario = ResolverIdGeneradoPorUsuarioParaDocumento(
                documentoRequest.IdGeneradoPorUsuario,
                usuarioAuditoria),
            FechaGeneracion = documentoRequest.FechaGeneracion ?? DateTime.UtcNow,
            ReferenciaExterna = documentoRequest.ReferenciaExterna ?? string.Empty,
            IdContratoAffinity = documentoRequest.IdContratoAffinity,
            CodigoDigitalizacion = documentoRequest.CodigoDigitalizacion
        };
        documento.MarcarCreacion(usuarioAuditoria);
        return documento;
    }

    /// <summary>
    /// Aplica las propiedades de un DocumentoCompletoRequest a una entidad Documento existente
    /// </summary>
    public static void AplicarPropiedadesDocumentoDesdeRequest(
        Documento documento,
        DocumentoCompletoRequest request,
        string usuarioAuditoria)
    {
        if (!string.IsNullOrWhiteSpace(request.IdCatTipoDocumento))
        {
            documento.IdCatTipoDocumento = request.IdCatTipoDocumento;
        }

        if (!string.IsNullOrWhiteSpace(request.NumeroCertificado))
        {
            documento.NumeroCertificado = request.NumeroCertificado;
        }

        if (!string.IsNullOrWhiteSpace(request.Repositorio))
        {
            documento.Repositorio = request.Repositorio;
        }

        if (!string.IsNullOrWhiteSpace(request.NombreArchivo))
        {
            documento.NombreArchivo = request.NombreArchivo;
        }

        if (!string.IsNullOrWhiteSpace(request.Extension))
        {
            documento.Extension = request.Extension;
        }

        if (request.Tamanio is > 0)
        {
            documento.Tamanio = request.Tamanio.Value;
        }

        if (!string.IsNullOrWhiteSpace(request.IdCatEstadoDocumento))
        {
            documento.IdCatEstadoDocumento = request.IdCatEstadoDocumento;
        }

        var idGenerado = ResolverIdGeneradoPorUsuarioParaDocumento(
            request.IdGeneradoPorUsuario,
            usuarioAuditoria);
        if (idGenerado != Guid.Empty)
        {
            documento.IdGeneradoPorUsuario = idGenerado;
        }

        if (request.FechaGeneracion.HasValue)
        {
            documento.FechaGeneracion = request.FechaGeneracion;
        }

        if (!string.IsNullOrWhiteSpace(request.ReferenciaExterna))
        {
            documento.ReferenciaExterna = request.ReferenciaExterna;
        }

        if (request.IdContratoAffinity.HasValue)
        {
            documento.IdContratoAffinity = request.IdContratoAffinity;
        }

        if (!string.IsNullOrWhiteSpace(request.CodigoDigitalizacion))
        {
            documento.CodigoDigitalizacion = request.CodigoDigitalizacion;
        }

        documento.MarcarModificacion(usuarioAuditoria);
    }

    /// <summary>
    /// Construye una nueva entidad Inmueble desde un InmuebleCompletoRequest
    /// </summary>
    public static Inmueble ConstruirInmuebleDesdeRequest(
        InmuebleCompletoRequest inmuebleRequest,
        Guid idVentas,
        string usuarioAuditoria)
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
            Numeracion = inmuebleRequest.Numeracion,
            AnioConstruccion = inmuebleRequest.AnioConstruccion,
            NumeroPisos = inmuebleRequest.NumeroPisos,
            DistanciaMarMetros = inmuebleRequest.DistanciaMarMetros,
            EsRegionInsular = inmuebleRequest.EsRegionInsular,
            EsZonaUrbana = inmuebleRequest.EsZonaUrbana,
            CumpleValidaciones = inmuebleRequest.CumpleValidaciones,
            Observaciones = inmuebleRequest.Observaciones,
            DetalleEstructura = DetalleEstructuraHelper.Serializar(inmuebleRequest.DetalleEstructura)
        };
        inmueble.MarcarCreacion(usuarioAuditoria);
        return inmueble;
    }

    /// <summary>
    /// Aplica las propiedades de un InmuebleCompletoRequest a una entidad Inmueble existente
    /// </summary>
    public static void AplicarPropiedadesInmuebleDesdeRequest(
        Inmueble inmueble,
        InmuebleCompletoRequest request,
        string usuarioAuditoria)
    {
        inmueble.IdCatTipoBien = request.IdCatTipoBien;
        inmueble.IdCatProvincia = request.IdCatProvincia;
        inmueble.IdCatCiudad = request.IdCatCiudad;
        inmueble.CallePrincipal = request.CallePrincipal ?? string.Empty;
        inmueble.CalleSecundaria = request.CalleSecundaria;
        inmueble.Sector = request.Sector ?? string.Empty;
        inmueble.NombreConjunto = request.NombreConjunto;
        inmueble.NumeroManzana = request.NumeroManzana;
        inmueble.NumeroCasa = request.NumeroCasa ?? string.Empty;
        inmueble.Numeracion = request.Numeracion;
        inmueble.AnioConstruccion = request.AnioConstruccion;
        inmueble.NumeroPisos = request.NumeroPisos;
        inmueble.DistanciaMarMetros = request.DistanciaMarMetros;
        inmueble.EsRegionInsular = request.EsRegionInsular;
        inmueble.EsZonaUrbana = request.EsZonaUrbana;
        inmueble.CumpleValidaciones = request.CumpleValidaciones;
        inmueble.Observaciones = request.Observaciones;
        inmueble.DetalleEstructura = DetalleEstructuraHelper.Serializar(request.DetalleEstructura);
        inmueble.MarcarModificacion(usuarioAuditoria);
    }
}
