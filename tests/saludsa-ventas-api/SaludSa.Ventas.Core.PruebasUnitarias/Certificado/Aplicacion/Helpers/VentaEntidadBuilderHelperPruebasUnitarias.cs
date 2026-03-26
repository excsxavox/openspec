using SaludSa.Ventas.Core.Certificado.Aplicacion.Helpers;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Inmuebles;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas;
using SaludSa.Ventas.Core.Certificado.Entidades;

namespace SaludSa.Ventas.Core.PruebasUnitarias.Certificado.Aplicacion.Helpers;

/// <summary>
/// Pruebas unitarias para <see cref="VentaEntidadBuilderHelper"/>.
/// </summary>
public class VentaEntidadBuilderHelperPruebasUnitarias
{
    private static readonly Guid IdCompania = Guid.NewGuid();
    private const string UsuarioAuditoria = "usuario-test";

    #region ConstruirVentaDesdeRequest

    [Fact]
    public void ConstruirVentaDesdeRequest_ConIdCatEstadoVacio_DeberiaUsarPendiente()
    {
        var request = CrearGuardarVentaCompletaRequest(idCatEstado: null);
        var venta = VentaEntidadBuilderHelper.ConstruirVentaDesdeRequest(request, IdCompania, UsuarioAuditoria);

        Assert.NotNull(venta);
        Assert.Equal("PENDIENTE", venta.IdCatEstado);
        Assert.NotEqual(Guid.Empty, venta.IdVentas);
        Assert.Equal(IdCompania, venta.IdCompania);
        Assert.Equal(request.IdClienteTipoContratante, venta.IdClienteTipoContratante);
        Assert.Null(venta.IdMetodosPago);
    }

    [Fact]
    public void ConstruirVentaDesdeRequest_ConEstadoCompletadoYSinFechaVenta_DeberiaAsignarFechaUtcAhora()
    {
        var request = CrearGuardarVentaCompletaRequest(idCatEstado: "COMPLETADO", fechaVenta: null);
        var antes = DateTime.UtcNow;
        var venta = VentaEntidadBuilderHelper.ConstruirVentaDesdeRequest(request, IdCompania, UsuarioAuditoria);
        var despues = DateTime.UtcNow;

        Assert.NotNull(venta.FechaVenta);
        Assert.True(venta.FechaVenta.Value >= antes && venta.FechaVenta.Value <= despues.AddSeconds(1));
    }

    [Fact]
    public void ConstruirVentaDesdeRequest_ConEstadoYFechaVenta_DeberiaRespetarFechaVenta()
    {
        var fecha = new DateTime(2025, 6, 15, 10, 0, 0, DateTimeKind.Utc);
        var request = CrearGuardarVentaCompletaRequest(idCatEstado: "COMPLETADO", fechaVenta: fecha);
        var venta = VentaEntidadBuilderHelper.ConstruirVentaDesdeRequest(request, IdCompania, UsuarioAuditoria);

        Assert.Equal(fecha, venta.FechaVenta);
    }

    #endregion

    #region AplicarPropiedadesVentaDesdeRequest

    [Fact]
    public void AplicarPropiedadesVentaDesdeRequest_ConRequestCompleto_DeberiaActualizarVenta()
    {
        var venta = new Venta
        {
            IdVentas = Guid.NewGuid(),
            IdCatEstado = "PENDIENTE",
            FechaVenta = null
        };
        var request = CrearGuardarVentaCompletaRequest(idCatEstado: "COMPLETADO", fechaVenta: new DateTime(2025, 7, 1, 0, 0, 0, DateTimeKind.Utc));

        VentaEntidadBuilderHelper.AplicarPropiedadesVentaDesdeRequest(venta, request, UsuarioAuditoria);

        Assert.Equal(request.IdCatEstado, venta.IdCatEstado);
        Assert.NotNull(venta.FechaVenta);
        Assert.Equal(new DateTime(2025, 7, 1, 0, 0, 0, DateTimeKind.Utc), venta.FechaVenta);
    }

    [Fact]
    public void AplicarPropiedadesVentaDesdeRequest_EstadoCompletadoSinFechaEnRequest_DeberiaAsignarUtcAhora()
    {
        var venta = new Venta
        {
            IdVentas = Guid.NewGuid(),
            IdCatEstado = "PENDIENTE",
            FechaVenta = null
        };
        var request = CrearGuardarVentaCompletaRequest(idCatEstado: "COMPLETADO", fechaVenta: null);

        VentaEntidadBuilderHelper.AplicarPropiedadesVentaDesdeRequest(venta, request, UsuarioAuditoria);

        Assert.NotNull(venta.FechaVenta);
    }

    [Fact]
    public void AplicarPropiedadesVentaDesdeRequest_IdCatEstadoVacio_DeberiaMantenerEstadoActual()
    {
        var venta = new Venta
        {
            IdVentas = Guid.NewGuid(),
            IdCatEstado = "VIGENTE"
        };
        var request = CrearGuardarVentaCompletaRequest(idCatEstado: null);

        VentaEntidadBuilderHelper.AplicarPropiedadesVentaDesdeRequest(venta, request, UsuarioAuditoria);

        Assert.Equal("VIGENTE", venta.IdCatEstado);
    }

    [Fact]
    public void AplicarPropiedadesVentaDesdeRequest_CatalogosYPolizaVacios_DeberiaMantenerValoresActuales()
    {
        var venta = new Venta
        {
            IdVentas = Guid.NewGuid(),
            IdCatEtapa = "PREVENTA",
            IdCatPeriodicidadPago = "ANUAL",
            IdCatTipoVenta = "RENOVACION",
            NumeroPoliza = "POL-001"
        };
        var request = CrearGuardarVentaCompletaRequest(
            idCatEtapa: "",
            idCatPeriodicidadPago: "   ",
            idCatTipoVenta: "\t",
            numeroPoliza: "");

        VentaEntidadBuilderHelper.AplicarPropiedadesVentaDesdeRequest(venta, request, UsuarioAuditoria);

        Assert.Equal("PREVENTA", venta.IdCatEtapa);
        Assert.Equal("ANUAL", venta.IdCatPeriodicidadPago);
        Assert.Equal("RENOVACION", venta.IdCatTipoVenta);
        Assert.Equal("POL-001", venta.NumeroPoliza);
    }

    #endregion

    #region ConstruirDocumentoDesdeRequest

    [Fact]
    public void ConstruirDocumentoDesdeRequest_DeberiaCrearDocumentoConDatosDelRequest()
    {
        var idVentas = Guid.NewGuid();
        var request = new DocumentoCompletoRequest(
            IdDocumentos: null,
            IdCatTipoDocumento: "DIG",
            NumeroCertificado: "CERT-001",
            Repositorio: "repo",
            NombreArchivo: "doc.pdf",
            Extension: "pdf",
            Tamanio: 1024,
            IdCatEstadoDocumento: "CARGADO",
            IdGeneradoPorUsuario: Guid.NewGuid(),
            FechaGeneracion: null,
            ReferenciaExterna: null,
            IdContratoAffinity: 123,
            CodigoDigitalizacion: "COD-1");

        var documento = VentaEntidadBuilderHelper.ConstruirDocumentoDesdeRequest(request, idVentas, UsuarioAuditoria);

        Assert.NotNull(documento);
        Assert.NotEqual(Guid.Empty, documento.IdDocumentos);
        Assert.Equal(idVentas, documento.IdVentas);
        Assert.Equal(request.IdCatTipoDocumento, documento.IdCatTipoDocumento);
        Assert.Equal(request.NumeroCertificado, documento.NumeroCertificado);
        Assert.Equal(request.IdContratoAffinity, documento.IdContratoAffinity);
        Assert.Equal(request.CodigoDigitalizacion, documento.CodigoDigitalizacion);
        Assert.Equal(string.Empty, documento.ReferenciaExterna);
    }

    [Fact]
    public void ConstruirDocumentoDesdeRequest_ConFechaGeneracionNull_DeberiaUsarUtcNow()
    {
        var request = new DocumentoCompletoRequest(
            IdDocumentos: null,
            IdCatTipoDocumento: "DIG",
            NumeroCertificado: null,
            Repositorio: "r",
            NombreArchivo: "n.pdf",
            Extension: "pdf",
            Tamanio: 0,
            IdCatEstadoDocumento: "CARGADO",
            IdGeneradoPorUsuario: Guid.NewGuid(),
            FechaGeneracion: null,
            ReferenciaExterna: null,
            IdContratoAffinity: null,
            CodigoDigitalizacion: null);

        var antes = DateTime.UtcNow;
        var documento = VentaEntidadBuilderHelper.ConstruirDocumentoDesdeRequest(request, Guid.NewGuid(), UsuarioAuditoria);
        var despues = DateTime.UtcNow;

        Assert.True(documento.FechaGeneracion >= antes && documento.FechaGeneracion <= despues.AddSeconds(1));
    }

    [Fact]
    public void ConstruirDocumentoDesdeRequest_SinIdGeneradoPorUsuario_DeberiaUsarGuidDeUsuarioAuditoria()
    {
        var idUsuario = Guid.NewGuid();
        var request = new DocumentoCompletoRequest(
            IdDocumentos: null,
            IdCatTipoDocumento: "DIG",
            NumeroCertificado: "C1",
            Repositorio: "r",
            NombreArchivo: "n.pdf",
            Extension: "pdf",
            Tamanio: 1,
            IdCatEstadoDocumento: "CARGADO",
            IdGeneradoPorUsuario: null,
            FechaGeneracion: null,
            ReferenciaExterna: null,
            IdContratoAffinity: null,
            CodigoDigitalizacion: null);

        var documento = VentaEntidadBuilderHelper.ConstruirDocumentoDesdeRequest(
            request,
            Guid.NewGuid(),
            idUsuario.ToString());

        Assert.Equal(idUsuario, documento.IdGeneradoPorUsuario);
    }

    #endregion

    #region AplicarPropiedadesDocumentoDesdeRequest

    [Fact]
    public void AplicarPropiedadesDocumentoDesdeRequest_DeberiaActualizarDocumento()
    {
        var documento = new Documento
        {
            IdDocumentos = Guid.NewGuid(),
            IdVentas = Guid.NewGuid(),
            IdCatTipoDocumento = "OLD"
        };
        var request = new DocumentoCompletoRequest(
            IdDocumentos: null,
            IdCatTipoDocumento: "DIG",
            NumeroCertificado: "NUEVO",
            Repositorio: "repo2",
            NombreArchivo: "n2.pdf",
            Extension: "pdf",
            Tamanio: 100,
            IdCatEstadoDocumento: "CARGADO",
            IdGeneradoPorUsuario: Guid.NewGuid(),
            FechaGeneracion: DateTime.UtcNow,
            ReferenciaExterna: "ref",
            IdContratoAffinity: 456,
            CodigoDigitalizacion: "COD2");

        VentaEntidadBuilderHelper.AplicarPropiedadesDocumentoDesdeRequest(documento, request, UsuarioAuditoria);

        Assert.Equal(request.IdCatTipoDocumento, documento.IdCatTipoDocumento);
        Assert.Equal(request.NumeroCertificado, documento.NumeroCertificado);
        Assert.Equal(request.ReferenciaExterna, documento.ReferenciaExterna);
        Assert.Equal(request.IdContratoAffinity, documento.IdContratoAffinity);
    }

    [Fact]
    public void AplicarPropiedadesDocumentoDesdeRequest_ConCamposVacios_DeberiaPreservarValoresPrevios()
    {
        var idGenerado = Guid.NewGuid();
        var fecha = new DateTime(2024, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        var documento = new Documento
        {
            IdDocumentos = Guid.NewGuid(),
            IdVentas = Guid.NewGuid(),
            IdCatTipoDocumento = "TIPO-KEEP",
            NumeroCertificado = "CERT-KEEP",
            Repositorio = "repo-keep",
            NombreArchivo = "keep.pdf",
            Extension = "pdf",
            Tamanio = 500,
            IdCatEstadoDocumento = "EST-KEEP",
            IdGeneradoPorUsuario = idGenerado,
            FechaGeneracion = fecha,
            ReferenciaExterna = "REF-KEEP",
            IdContratoAffinity = 99,
            CodigoDigitalizacion = "COD-KEEP"
        };
        var request = new DocumentoCompletoRequest(
            IdDocumentos: documento.IdDocumentos,
            IdCatTipoDocumento: null,
            NumeroCertificado: "",
            Repositorio: "   ",
            NombreArchivo: null,
            Extension: null,
            Tamanio: null,
            IdCatEstadoDocumento: "",
            IdGeneradoPorUsuario: null,
            FechaGeneracion: null,
            ReferenciaExterna: null,
            IdContratoAffinity: null,
            CodigoDigitalizacion: null);

        VentaEntidadBuilderHelper.AplicarPropiedadesDocumentoDesdeRequest(documento, request, "no-es-guid");

        Assert.Equal("TIPO-KEEP", documento.IdCatTipoDocumento);
        Assert.Equal("CERT-KEEP", documento.NumeroCertificado);
        Assert.Equal("repo-keep", documento.Repositorio);
        Assert.Equal("keep.pdf", documento.NombreArchivo);
        Assert.Equal("pdf", documento.Extension);
        Assert.Equal(500, documento.Tamanio);
        Assert.Equal("EST-KEEP", documento.IdCatEstadoDocumento);
        Assert.Equal(idGenerado, documento.IdGeneradoPorUsuario);
        Assert.Equal(fecha, documento.FechaGeneracion);
        Assert.Equal("REF-KEEP", documento.ReferenciaExterna);
        Assert.Equal(99, documento.IdContratoAffinity);
        Assert.Equal("COD-KEEP", documento.CodigoDigitalizacion);
    }

    #endregion

    #region ConstruirInmuebleDesdeRequest

    [Fact]
    public void ConstruirInmuebleDesdeRequest_DeberiaCrearInmuebleConDatosDelRequest()
    {
        var idVentas = Guid.NewGuid();
        var request = new InmuebleCompletoRequest(
            IdInmuebles: null,
            IdCatTipoBien: "CASA",
            IdCatProvincia: "P1",
            IdCatCiudad: "C1",
            CallePrincipal: "Calle A",
            CalleSecundaria: "y B",
            Sector: "Sector",
            NombreConjunto: "Conjunto",
            NumeroManzana: "M1",
            NumeroCasa: "10",
            Numeracion: "N1",
            AnioConstruccion: 2020,
            NumeroPisos: 2,
            DistanciaMarMetros: 100m,
            EsRegionInsular: false,
            EsZonaUrbana: true,
            CumpleValidaciones: true,
            Observaciones: "Obs",
            DetalleEstructura: null);

        var inmueble = VentaEntidadBuilderHelper.ConstruirInmuebleDesdeRequest(request, idVentas, UsuarioAuditoria);

        Assert.NotNull(inmueble);
        Assert.NotEqual(Guid.Empty, inmueble.IdInmuebles);
        Assert.Equal(idVentas, inmueble.IdVentas);
        Assert.Equal(request.CallePrincipal, inmueble.CallePrincipal);
        Assert.Equal(request.NumeroCasa, inmueble.NumeroCasa);
        Assert.Equal(request.Numeracion, inmueble.Numeracion);
        Assert.Equal(request.AnioConstruccion, inmueble.AnioConstruccion);
    }

    #endregion

    #region AplicarPropiedadesInmuebleDesdeRequest

    [Fact]
    public void AplicarPropiedadesInmuebleDesdeRequest_DeberiaActualizarInmueble()
    {
        var inmueble = new Inmueble
        {
            IdInmuebles = Guid.NewGuid(),
            IdVentas = Guid.NewGuid(),
            CallePrincipal = "Vieja",
            CalleSecundaria = null,
            Sector = ""
        };
        var request = new InmuebleCompletoRequest(
            IdInmuebles: null,
            IdCatTipoBien: "EDIFICIO",
            IdCatProvincia: "P2",
            IdCatCiudad: "C2",
            CallePrincipal: "Nueva Calle",
            CalleSecundaria: "Sec",
            Sector: "Sector2",
            NombreConjunto: null,
            NumeroManzana: null,
            NumeroCasa: "20",
            Numeracion: null,
            AnioConstruccion: null,
            NumeroPisos: null,
            DistanciaMarMetros: null,
            EsRegionInsular: null,
            EsZonaUrbana: null,
            CumpleValidaciones: false,
            Observaciones: null,
            DetalleEstructura: null);

        VentaEntidadBuilderHelper.AplicarPropiedadesInmuebleDesdeRequest(inmueble, request, UsuarioAuditoria);

        Assert.Equal(request.CallePrincipal, inmueble.CallePrincipal);
        Assert.Equal(request.CalleSecundaria, inmueble.CalleSecundaria);
        Assert.Equal(request.Sector, inmueble.Sector);
        Assert.Equal(request.NumeroCasa, inmueble.NumeroCasa);
    }

    #endregion

    #region Helpers

    private static GuardarVentaCompletaRequest CrearGuardarVentaCompletaRequest(
        string? idCatEstado = "PENDIENTE",
        DateTime? fechaVenta = null,
        string? idCatEtapa = null,
        string? idCatPeriodicidadPago = null,
        string? idCatTipoVenta = null,
        string? numeroPoliza = null)
    {
        return new GuardarVentaCompletaRequest(
            IdVentas: null,
            IdCompania,
            IdVentasPadre: null,
            IdClienteTipoContratante: Guid.NewGuid(),
            IdClienteTipoTitular: Guid.NewGuid(),
            IdIntervinienteTipoFacturacion: Guid.NewGuid(),
            IdGrupoProducto: 1,
            IdProducto: 1,
            IdPlan: 1,
            IdCatPeriodicidadPago: idCatPeriodicidadPago ?? "MENSUAL",
            Monto: 100m,
            IdCatEtapa: idCatEtapa ?? "ETAPA",
            IdCatTipoVenta: idCatTipoVenta ?? "NUEVA",
            IdVendedor: Guid.NewGuid(),
            IdJerarquiaZona: Guid.NewGuid(),
            IdLugar: Guid.NewGuid(),
            IdIntervinienteEmpresa: null,
            FechaVenta: fechaVenta,
            IdCatEstado: idCatEstado,
            NumeroPoliza: numeroPoliza,
            MetodosPago: null,
            Documentos: null,
            Inmuebles: null);
    }

    #endregion
}
