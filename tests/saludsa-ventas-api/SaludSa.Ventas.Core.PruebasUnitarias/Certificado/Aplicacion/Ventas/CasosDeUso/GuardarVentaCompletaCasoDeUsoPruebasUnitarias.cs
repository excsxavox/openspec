using Microsoft.EntityFrameworkCore;
using Moq;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Compartido.Grpc.Clientes;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas.CasosDeUso;
using SaludSa.Ventas.Core.Certificado.Dominio.Servicios;
using SaludSa.Ventas.Core.Shared.Aplicacion.UnidadTrabajo;
using SaludSa.Ventas.Infraestructura.DbContext;

namespace SaludSa.Ventas.Core.PruebasUnitarias.Certificado.Aplicacion.Ventas.CasosDeUso;

/// <summary>
/// Pruebas unitarias para GuardarVentaCompletaCasoDeUso.
/// </summary>
public class GuardarVentaCompletaCasoDeUsoPruebasUnitarias
{
    private readonly Mock<ILoggerPort> _mockLogger;
    private readonly Mock<IActualizarNumeroCertificadoReportesServicio> _mockActualizarNumeroCertificado;
    private readonly Mock<ISeguridadGrpcClient> _mockSeguridadGrpcClient;

    public GuardarVentaCompletaCasoDeUsoPruebasUnitarias()
    {
        _mockLogger = new Mock<ILoggerPort>();
        _mockActualizarNumeroCertificado = new Mock<IActualizarNumeroCertificadoReportesServicio>();
        _mockSeguridadGrpcClient = new Mock<ISeguridadGrpcClient>();
    }

    private static IVentasUnidadTrabajo CrearUnidadTrabajoInMemory()
    {
        var options = new DbContextOptionsBuilder<VentasDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .ConfigureWarnings(w => w.Ignore(new Microsoft.Extensions.Logging.EventId(30000, "TransactionIgnoredWarning")))
            .Options;
        return new VentasDbContext(options);
    }

    private static GuardarVentaCompletaCasoDeUso CrearCasoDeUso(
        IVentasUnidadTrabajo unidadTrabajo,
        ILoggerPort logger,
        IActualizarNumeroCertificadoReportesServicio actualizarNumeroCertificado,
        ISeguridadGrpcClient seguridadGrpcClient)
    {
        return new GuardarVentaCompletaCasoDeUso(
            unidadTrabajo,
            logger,
            actualizarNumeroCertificado,
            seguridadGrpcClient);
    }

    /// <summary>
    /// Crea un request con datos mínimos válidos para las validaciones básicas (ValidarVenta).
    /// </summary>
    private static GuardarVentaCompletaRequest CrearRequestValidoParaValidacion(
        Guid? idCompania = null,
        decimal? monto = null,
        Guid? idClienteTipoContratante = null,
        Guid? idIntervinienteEmpresa = null,
        Guid? idClienteTipoTitular = null,
        Guid? idVendedor = null)
    {
        var idCompaniaVal = idCompania ?? Guid.NewGuid();
        var idContratante = idClienteTipoContratante ?? Guid.NewGuid();
        var idTitular = idClienteTipoTitular ?? Guid.NewGuid();
        var idVendedorVal = idVendedor ?? Guid.NewGuid();
        return new GuardarVentaCompletaRequest(
            IdVentas: null,
            IdCompania: idCompaniaVal,
            IdVentasPadre: null,
            IdClienteTipoContratante: idContratante,
            IdClienteTipoTitular: idTitular,
            IdIntervinienteTipoFacturacion: Guid.NewGuid(),
            IdGrupoProducto: 1,
            IdProducto: 1,
            IdPlan: 1,
            IdCatPeriodicidadPago: "M",
            Monto: monto ?? 100m,
            IdCatEtapa: "PREVENTA",
            IdCatTipoVenta: "NUEVA",
            IdVendedor: idVendedorVal,
            IdJerarquiaZona: Guid.NewGuid(),
            IdLugar: Guid.NewGuid(),
            IdIntervinienteEmpresa: idIntervinienteEmpresa,
            FechaVenta: null,
            IdCatEstado: null,
            MetodosPago: null,
            Documentos: null,
            Inmuebles: null);
    }

    #region Constructor

    [Fact]
    public void Constructor_ConUnidadTrabajoNull_DeberiaLanzarArgumentNullException()
    {
        var unidadTrabajo = CrearUnidadTrabajoInMemory();
        var ex = Assert.Throws<ArgumentNullException>(() =>
            CrearCasoDeUso(
                null!,
                _mockLogger.Object,
                _mockActualizarNumeroCertificado.Object,
                _mockSeguridadGrpcClient.Object));

        Assert.Equal("unidadTrabajo", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConLoggerNull_DeberiaLanzarArgumentNullException()
    {
        var unidadTrabajo = CrearUnidadTrabajoInMemory();
        var ex = Assert.Throws<ArgumentNullException>(() =>
            CrearCasoDeUso(
                unidadTrabajo,
                null!,
                _mockActualizarNumeroCertificado.Object,
                _mockSeguridadGrpcClient.Object));

        Assert.Equal("loggerEventGrid", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConActualizarNumeroCertificadoServicioNull_DeberiaLanzarArgumentNullException()
    {
        var unidadTrabajo = CrearUnidadTrabajoInMemory();
        var ex = Assert.Throws<ArgumentNullException>(() =>
            CrearCasoDeUso(
                unidadTrabajo,
                _mockLogger.Object,
                null!,
                _mockSeguridadGrpcClient.Object));

        Assert.Equal("actualizarNumeroCertificadoServicio", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConSeguridadGrpcClientNull_DeberiaLanzarArgumentNullException()
    {
        var unidadTrabajo = CrearUnidadTrabajoInMemory();
        var ex = Assert.Throws<ArgumentNullException>(() =>
            CrearCasoDeUso(
                unidadTrabajo,
                _mockLogger.Object,
                _mockActualizarNumeroCertificado.Object,
                null!));

        Assert.Equal("seguridadGrpcClient", ex.ParamName);
    }

    #endregion

    #region EjecutarAsync - Validaciones

    [Fact]
    public async Task EjecutarAsync_ConIdCompaniaVacio_DeberiaRetornarFalloConMensajeIdCompaniaRequerido()
    {
        var request = CrearRequestValidoParaValidacion(idCompania: Guid.Empty);
        var unidadTrabajo = CrearUnidadTrabajoInMemory();
        var casoDeUso = CrearCasoDeUso(
            unidadTrabajo,
            _mockLogger.Object,
            _mockActualizarNumeroCertificado.Object,
            _mockSeguridadGrpcClient.Object);

        var resultado = await casoDeUso.EjecutarAsync(
            request,
            Guid.Empty,
            "usuario-test",
            CancellationToken.None);

        Assert.NotNull(resultado);
        Assert.False(resultado.EsExitoso);
        Assert.Equal("El IdCompania es requerido", resultado.Error);
    }

    [Fact]
    public async Task EjecutarAsync_ConMontoCero_DeberiaRetornarFalloConMensajeMontoMayorACero()
    {
        var idCompania = Guid.NewGuid();
        var request = CrearRequestValidoParaValidacion(idCompania: idCompania, monto: 0);
        var unidadTrabajo = CrearUnidadTrabajoInMemory();
        var casoDeUso = CrearCasoDeUso(
            unidadTrabajo,
            _mockLogger.Object,
            _mockActualizarNumeroCertificado.Object,
            _mockSeguridadGrpcClient.Object);

        var resultado = await casoDeUso.EjecutarAsync(
            request,
            idCompania,
            "usuario-test",
            CancellationToken.None);

        Assert.NotNull(resultado);
        Assert.False(resultado.EsExitoso);
        Assert.Equal("El monto debe ser mayor a cero", resultado.Error);
    }

    [Fact]
    public async Task EjecutarAsync_ConMontoNegativo_DeberiaRetornarFalloConMensajeMontoMayorACero()
    {
        var idCompania = Guid.NewGuid();
        var request = CrearRequestValidoParaValidacion(idCompania: idCompania, monto: -10m);
        var unidadTrabajo = CrearUnidadTrabajoInMemory();
        var casoDeUso = CrearCasoDeUso(
            unidadTrabajo,
            _mockLogger.Object,
            _mockActualizarNumeroCertificado.Object,
            _mockSeguridadGrpcClient.Object);

        var resultado = await casoDeUso.EjecutarAsync(
            request,
            idCompania,
            "usuario-test",
            CancellationToken.None);

        Assert.NotNull(resultado);
        Assert.False(resultado.EsExitoso);
        Assert.Equal("El monto debe ser mayor a cero", resultado.Error);
    }

    [Fact]
    public async Task EjecutarAsync_ConIdClienteTipoContratanteYIdIntervinienteEmpresaVacios_DeberiaRetornarFallo()
    {
        var idCompania = Guid.NewGuid();
        var request = CrearRequestValidoParaValidacion(
            idCompania: idCompania,
            idClienteTipoContratante: Guid.Empty,
            idIntervinienteEmpresa: null);
        var unidadTrabajo = CrearUnidadTrabajoInMemory();
        var casoDeUso = CrearCasoDeUso(
            unidadTrabajo,
            _mockLogger.Object,
            _mockActualizarNumeroCertificado.Object,
            _mockSeguridadGrpcClient.Object);

        var resultado = await casoDeUso.EjecutarAsync(
            request,
            idCompania,
            "usuario-test",
            CancellationToken.None);

        Assert.NotNull(resultado);
        Assert.False(resultado.EsExitoso);
        Assert.Equal("Debe proporcionarse IdClienteTipoContratante o IdIntervinienteEmpresa", resultado.Error);
    }

    [Fact]
    public async Task EjecutarAsync_ConIdClienteTipoContratanteVacioEIdIntervinienteEmpresaVacio_DeberiaRetornarFallo()
    {
        var idCompania = Guid.NewGuid();
        var request = CrearRequestValidoParaValidacion(
            idCompania: idCompania,
            idClienteTipoContratante: Guid.Empty,
            idIntervinienteEmpresa: Guid.Empty);
        var unidadTrabajo = CrearUnidadTrabajoInMemory();
        var casoDeUso = CrearCasoDeUso(
            unidadTrabajo,
            _mockLogger.Object,
            _mockActualizarNumeroCertificado.Object,
            _mockSeguridadGrpcClient.Object);

        var resultado = await casoDeUso.EjecutarAsync(
            request,
            idCompania,
            "usuario-test",
            CancellationToken.None);

        Assert.NotNull(resultado);
        Assert.False(resultado.EsExitoso);
        Assert.Equal("Debe proporcionarse IdClienteTipoContratante o IdIntervinienteEmpresa", resultado.Error);
    }

    [Fact]
    public async Task EjecutarAsync_ConIdClienteTipoTitularVacio_DeberiaRetornarFallo()
    {
        var idCompania = Guid.NewGuid();
        var request = CrearRequestValidoParaValidacion(
            idCompania: idCompania,
            idClienteTipoTitular: Guid.Empty);
        var unidadTrabajo = CrearUnidadTrabajoInMemory();
        var casoDeUso = CrearCasoDeUso(
            unidadTrabajo,
            _mockLogger.Object,
            _mockActualizarNumeroCertificado.Object,
            _mockSeguridadGrpcClient.Object);

        var resultado = await casoDeUso.EjecutarAsync(
            request,
            idCompania,
            "usuario-test",
            CancellationToken.None);

        Assert.NotNull(resultado);
        Assert.False(resultado.EsExitoso);
        Assert.Equal("El IdClienteTipoTitular es requerido", resultado.Error);
    }

    [Fact]
    public async Task EjecutarAsync_ConIdVendedorVacio_DeberiaRetornarFallo()
    {
        var idCompania = Guid.NewGuid();
        var request = CrearRequestValidoParaValidacion(
            idCompania: idCompania,
            idVendedor: Guid.Empty);
        var unidadTrabajo = CrearUnidadTrabajoInMemory();
        var casoDeUso = CrearCasoDeUso(
            unidadTrabajo,
            _mockLogger.Object,
            _mockActualizarNumeroCertificado.Object,
            _mockSeguridadGrpcClient.Object);

        var resultado = await casoDeUso.EjecutarAsync(
            request,
            idCompania,
            "usuario-test",
            CancellationToken.None);

        Assert.NotNull(resultado);
        Assert.False(resultado.EsExitoso);
        Assert.Equal("El IdVendedor es requerido", resultado.Error);
    }

    /// <summary>
    /// Con IdIntervinienteEmpresa válido, la validación de contratante/empresa debe pasar;
    /// el flujo puede fallar después por otras razones (ej. datos no existentes en BD).
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_ConIdIntervinienteEmpresaValidoYContratanteVacio_NoDebeFallarPorValidacionContratanteEmpresa()
    {
        var idCompania = Guid.NewGuid();
        var idIntervinienteEmpresa = Guid.NewGuid();
        var request = CrearRequestValidoParaValidacion(
            idCompania: idCompania,
            idClienteTipoContratante: Guid.Empty,
            idIntervinienteEmpresa: idIntervinienteEmpresa);
        var unidadTrabajo = CrearUnidadTrabajoInMemory();
        var casoDeUso = CrearCasoDeUso(
            unidadTrabajo,
            _mockLogger.Object,
            _mockActualizarNumeroCertificado.Object,
            _mockSeguridadGrpcClient.Object);

        var resultado = await casoDeUso.EjecutarAsync(
            request,
            idCompania,
            "usuario-test",
            CancellationToken.None);

        Assert.NotNull(resultado);
        var mensajeContratanteEmpresa = "Debe proporcionarse IdClienteTipoContratante o IdIntervinienteEmpresa";
        Assert.False(
            resultado.EsFallido && resultado.Error == mensajeContratanteEmpresa,
            $"Cuando IdIntervinienteEmpresa es válido no debe devolverse el error de contratante/empresa. Error actual: {resultado.Error ?? "(null)"}");
    }

    #endregion
}
