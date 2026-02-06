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
    /// Construye una nueva entidad Venta desde un GuardarVentaCompletaRequest
    /// </summary>
    public static Venta ConstruirVentaDesdeRequest(
        GuardarVentaCompletaRequest request,
        Guid idCompania,
        string usuarioAuditoria)
    {
        var estadoVenta = string.IsNullOrWhiteSpace(request.IdCatEstado) ? "PENDIENTE" : request.IdCatEstado;

        return new Venta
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
            FechaVenta = request.FechaVenta,
            Activo = true,
            FechaCreacion = DateTime.UtcNow,
            FechaModificacion = DateTime.UtcNow,
            UsuarioCreacion = usuarioAuditoria,
            UsuarioModificacion = usuarioAuditoria
        };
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
        venta.IdCatPeriodicidadPago = request.IdCatPeriodicidadPago;
        venta.Monto = request.Monto;
        venta.IdCatEtapa = request.IdCatEtapa;
        venta.IdCatEstado = estadoVenta;
        venta.IdCatTipoVenta = request.IdCatTipoVenta;
        venta.IdVendedor = request.IdVendedor;
        venta.IdJerarquiaZona = request.IdJerarquiaZona;
        venta.IdLugar = request.IdLugar;

        if (request.FechaVenta.HasValue)
        {
            venta.FechaVenta = request.FechaVenta.Value;
        }

        venta.FechaModificacion = DateTime.UtcNow;
        venta.UsuarioModificacion = usuarioAuditoria;
    }

    /// <summary>
    /// Construye una nueva entidad Documento desde un DocumentoCompletoRequest
    /// </summary>
    public static Documento ConstruirDocumentoDesdeRequest(
        DocumentoCompletoRequest documentoRequest,
        Guid idVentas,
        string usuarioAuditoria)
    {
        return new Documento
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
            ReferenciaExterna = documentoRequest.ReferenciaExterna ?? string.Empty,
            IdContratoAffinity = documentoRequest.IdContratoAffinity,
            CodigoDigitalizacion = documentoRequest.CodigoDigitalizacion,
            Activo = true,
            FechaCreacion = DateTime.UtcNow,
            UsuarioCreacion = usuarioAuditoria
        };
    }

    /// <summary>
    /// Aplica las propiedades de un DocumentoCompletoRequest a una entidad Documento existente
    /// </summary>
    public static void AplicarPropiedadesDocumentoDesdeRequest(
        Documento documento,
        DocumentoCompletoRequest request,
        string usuarioAuditoria)
    {
        documento.IdCatTipoDocumento = request.IdCatTipoDocumento;
        documento.NumeroCertificado = request.NumeroCertificado;
        documento.Repositorio = request.Repositorio;
        documento.NombreArchivo = request.NombreArchivo;
        documento.Extension = request.Extension;
        documento.Tamanio = request.Tamanio;
        documento.IdCatEstadoDocumento = request.IdCatEstadoDocumento;
        documento.IdGeneradoPorUsuario = request.IdGeneradoPorUsuario;
        documento.FechaGeneracion = request.FechaGeneracion;
        documento.ReferenciaExterna = request.ReferenciaExterna ?? string.Empty;
        documento.IdContratoAffinity = request.IdContratoAffinity;
        documento.CodigoDigitalizacion = request.CodigoDigitalizacion;
        documento.FechaModificacion = DateTime.UtcNow;
        documento.UsuarioModificacion = usuarioAuditoria;
    }

    /// <summary>
    /// Construye una nueva entidad Inmueble desde un InmuebleCompletoRequest
    /// </summary>
    public static Inmueble ConstruirInmuebleDesdeRequest(
        InmuebleCompletoRequest inmuebleRequest,
        Guid idVentas,
        string usuarioAuditoria)
    {
        return new Inmueble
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
    }

    /// <summary>
    /// Aplica las propiedades de un InmuebleCompletoRequest a una entidad Inmueble existente
    /// </summary>
    public static void AplicarPropiedadesInmuebleDesdeRequest(
        Inmueble inmueble,
        InmuebleCompletoRequest request,
        string usuarioAuditoria)
    {
        inmueble.Activo = true;
        inmueble.IdCatTipoBien = request.IdCatTipoBien;
        inmueble.IdCatProvincia = request.IdCatProvincia;
        inmueble.IdCatCiudad = request.IdCatCiudad;
        inmueble.CallePrincipal = request.CallePrincipal ?? string.Empty;
        inmueble.CalleSecundaria = request.CalleSecundaria;
        inmueble.Sector = request.Sector ?? string.Empty;
        inmueble.NombreConjunto = request.NombreConjunto;
        inmueble.NumeroManzana = request.NumeroManzana;
        inmueble.NumeroCasa = request.NumeroCasa ?? string.Empty;
        inmueble.AnioConstruccion = request.AnioConstruccion;
        inmueble.NumeroPisos = request.NumeroPisos;
        inmueble.DistanciaMarMetros = request.DistanciaMarMetros;
        inmueble.EsRegionInsular = request.EsRegionInsular;
        inmueble.EsZonaUrbana = request.EsZonaUrbana;
        inmueble.CumpleValidaciones = request.CumpleValidaciones;
        inmueble.Observaciones = request.Observaciones;
        inmueble.DetalleEstructura = DetalleEstructuraHelper.Serializar(request.DetalleEstructura);
        inmueble.FechaModificacion = DateTime.UtcNow;
        inmueble.UsuarioModificacion = usuarioAuditoria;
    }
}
