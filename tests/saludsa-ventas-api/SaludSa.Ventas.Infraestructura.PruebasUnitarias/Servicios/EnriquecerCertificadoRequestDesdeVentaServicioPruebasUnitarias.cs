using Microsoft.Extensions.Configuration;
using Moq;
using SaludSa.Compartido.Grpc.Clientes;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Contratos;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Servicios;
using SaludSa.Ventas.Core.Certificado.Dominio.Constantes;
using SaludSa.Ventas.Core.Certificado.Dominio.Repositorios;
using SaludSa.Ventas.Core.Certificado.Dominio.Servicios;
using SaludSa.Ventas.Core.Certificado.Entidades;
using SaludSa.Ventas.Core.Cliente.Dominio.Entidades;
using SaludSa.Ventas.Core.Cliente.Dominio.Repositorios;
using SaludSa.Ventas.Core.Shared.Aplicacion.MetodosPago;
using SaludSa.Ventas.Infraestructura.Servicios;
using SaludSa.Ventas.Infraestructura.Servicios.Dependencias;

namespace SaludSa.Ventas.Infraestructura.PruebasUnitarias.Servicios;

/// <summary>
/// Pruebas unitarias para <see cref="EnriquecerCertificadoRequestDesdeVentaServicio"/>
/// </summary>
public class EnriquecerCertificadoRequestDesdeVentaServicioPruebasUnitarias
{
    private readonly Mock<IVentaRepositorio> _mockVentaRepositorio;
    private readonly Mock<IClienteRepositorio> _mockClienteRepositorio;
    private readonly Mock<IIntervinienteRepositorio> _mockIntervinienteRepositorio;
    private readonly Mock<IDocumentoRepositorio> _mockDocumentoRepositorio;
    private readonly Mock<IMetodoPagoClienteRepositorio> _mockMetodoPagoClienteRepositorio;
    private readonly Mock<IContactoRepositorio> _mockContactoRepositorio;
    private readonly Mock<IInmuebleRepositorio> _mockInmuebleRepositorio;
    private readonly Mock<IServicioCatalogos> _mockServicioCatalogos;
    private readonly Mock<IUsuariosGrpcClient> _mockUsuariosGrpcClient;
    private readonly Mock<ICatalogosGrpcClient> _mockCatalogosGrpcClient;
    private readonly Mock<IConversionCodigosAffinityServicio> _mockConversionCodigos;
    private readonly Mock<IObtencionDatosClienteServicio> _mockObtencionDatosCliente;
    private readonly Mock<ILoggerPort> _mockLogger;
    private readonly Mock<IHttpClientFactory> _mockHttpClientFactory;
    private readonly Mock<IConfiguration> _mockConfiguration;
    private readonly Mock<IObtencionEmailContactoServicio> _mockObtencionEmailContacto;
    private readonly Mock<IObtencionVendedorAffinityServicio> _mockObtencionVendedorAffinity;

    private readonly DependenciasRepositoriosVenta _repositorios;
    private readonly DependenciasGrpcClientes _grpcClientes;
    private readonly DependenciasConfiguracionAffinity _configuracionAffinity;

    public EnriquecerCertificadoRequestDesdeVentaServicioPruebasUnitarias()
    {
        _mockVentaRepositorio = new Mock<IVentaRepositorio>();
        _mockClienteRepositorio = new Mock<IClienteRepositorio>();
        _mockIntervinienteRepositorio = new Mock<IIntervinienteRepositorio>();
        _mockDocumentoRepositorio = new Mock<IDocumentoRepositorio>();
        _mockMetodoPagoClienteRepositorio = new Mock<IMetodoPagoClienteRepositorio>();
        _mockContactoRepositorio = new Mock<IContactoRepositorio>();
        _mockInmuebleRepositorio = new Mock<IInmuebleRepositorio>();
        _mockServicioCatalogos = new Mock<IServicioCatalogos>();
        _mockUsuariosGrpcClient = new Mock<IUsuariosGrpcClient>();
        _mockCatalogosGrpcClient = new Mock<ICatalogosGrpcClient>();
        _mockConversionCodigos = new Mock<IConversionCodigosAffinityServicio>();
        _mockObtencionDatosCliente = new Mock<IObtencionDatosClienteServicio>();
        _mockLogger = new Mock<ILoggerPort>();
        _mockHttpClientFactory = new Mock<IHttpClientFactory>();
        _mockConfiguration = new Mock<IConfiguration>();
        _mockObtencionEmailContacto = new Mock<IObtencionEmailContactoServicio>();
        _mockObtencionVendedorAffinity = new Mock<IObtencionVendedorAffinityServicio>();

        _repositorios = new DependenciasRepositoriosVenta(
            _mockVentaRepositorio.Object,
            _mockClienteRepositorio.Object,
            _mockIntervinienteRepositorio.Object,
            _mockDocumentoRepositorio.Object,
            _mockMetodoPagoClienteRepositorio.Object,
            _mockContactoRepositorio.Object,
            _mockInmuebleRepositorio.Object);

        _grpcClientes = new DependenciasGrpcClientes(
            _mockUsuariosGrpcClient.Object,
            _mockCatalogosGrpcClient.Object);

        _configuracionAffinity = new DependenciasConfiguracionAffinity(
            _mockHttpClientFactory.Object,
            _mockConfiguration.Object,
            _mockObtencionEmailContacto.Object,
            _mockObtencionVendedorAffinity.Object);
    }

    private EnriquecerCertificadoRequestDesdeVentaServicio CrearServicio()
    {
        return new EnriquecerCertificadoRequestDesdeVentaServicio(
            _repositorios,
            _mockServicioCatalogos.Object,
            _grpcClientes,
            _configuracionAffinity,
            _mockConversionCodigos.Object,
            _mockObtencionDatosCliente.Object,
            _mockLogger.Object);
    }

    #region Constructor

    [Fact]
    public void Constructor_ConRepositoriosNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new EnriquecerCertificadoRequestDesdeVentaServicio(
                null!, _mockServicioCatalogos.Object, _grpcClientes,
                _configuracionAffinity, _mockConversionCodigos.Object,
                _mockObtencionDatosCliente.Object, _mockLogger.Object));

        Assert.Equal("repositorios", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConServicioCatalogosNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new EnriquecerCertificadoRequestDesdeVentaServicio(
                _repositorios, null!, _grpcClientes,
                _configuracionAffinity, _mockConversionCodigos.Object,
                _mockObtencionDatosCliente.Object, _mockLogger.Object));

        Assert.Equal("servicioCatalogos", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConGrpcClientesNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new EnriquecerCertificadoRequestDesdeVentaServicio(
                _repositorios, _mockServicioCatalogos.Object, null!,
                _configuracionAffinity, _mockConversionCodigos.Object,
                _mockObtencionDatosCliente.Object, _mockLogger.Object));

        Assert.Equal("grpcClientes", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConConfiguracionAffinityNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new EnriquecerCertificadoRequestDesdeVentaServicio(
                _repositorios, _mockServicioCatalogos.Object, _grpcClientes,
                null!, _mockConversionCodigos.Object,
                _mockObtencionDatosCliente.Object, _mockLogger.Object));

        Assert.Equal("configuracionAffinity", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConConversionCodigosNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new EnriquecerCertificadoRequestDesdeVentaServicio(
                _repositorios, _mockServicioCatalogos.Object, _grpcClientes,
                _configuracionAffinity, null!,
                _mockObtencionDatosCliente.Object, _mockLogger.Object));

        Assert.Equal("conversionCodigosAffinityServicio", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConObtencionDatosClienteNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new EnriquecerCertificadoRequestDesdeVentaServicio(
                _repositorios, _mockServicioCatalogos.Object, _grpcClientes,
                _configuracionAffinity, _mockConversionCodigos.Object,
                null!, _mockLogger.Object));

        Assert.Equal("obtencionDatosClienteServicio", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConLoggerNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new EnriquecerCertificadoRequestDesdeVentaServicio(
                _repositorios, _mockServicioCatalogos.Object, _grpcClientes,
                _configuracionAffinity, _mockConversionCodigos.Object,
                _mockObtencionDatosCliente.Object, null!));

        Assert.Equal("loggerEventGrid", ex.ParamName);
    }

    #endregion

    #region EnriquecerDesdeVentaAsync

    [Fact]
    public async Task EnriquecerDesdeVentaAsync_ConVentaInexistente_DeberiaLanzarExcepcion()
    {
        var idVentas = Guid.NewGuid();
        _mockVentaRepositorio
            .Setup(r => r.ObtenerPorIdAsync(idVentas, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Venta?)null);

        var servicio = CrearServicio();

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            servicio.EnriquecerDesdeVentaAsync(new GenerarCertificadoDesdeVentaRequest(idVentas)));
    }

    [Fact]
    public async Task EnriquecerDesdeVentaAsync_ConContratanteIgualTitular_DeberiaRetornarIdTipoCliente1()
    {
        var idCliente = Guid.NewGuid();
        var venta = CrearVenta(idClienteTipoContratante: idCliente, idClienteTipoTitular: idCliente);
        ConfigurarMocksBasicos(venta);

        var servicio = CrearServicio();
        var resultado = await servicio.EnriquecerDesdeVentaAsync(
            new GenerarCertificadoDesdeVentaRequest(venta.IdVentas));

        Assert.Equal(1, resultado.idTipoCliente);
    }

    [Fact]
    public async Task EnriquecerDesdeVentaAsync_ConContratanteDiferenteTitular_DeberiaRetornarIdTipoCliente2()
    {
        var venta = CrearVenta(
            idClienteTipoContratante: Guid.NewGuid(),
            idClienteTipoTitular: Guid.NewGuid());
        ConfigurarMocksBasicos(venta);

        var servicio = CrearServicio();
        var resultado = await servicio.EnriquecerDesdeVentaAsync(
            new GenerarCertificadoDesdeVentaRequest(venta.IdVentas));

        Assert.Equal(2, resultado.idTipoCliente);
    }

    [Fact]
    public async Task EnriquecerDesdeVentaAsync_ConIdEmpresaNoEncontrado_DeberiaRetornarIdEmpresaNull()
    {
        var idCliente = Guid.NewGuid();
        var venta = CrearVenta(idClienteTipoContratante: idCliente, idClienteTipoTitular: idCliente);
        ConfigurarMocksBasicos(venta, idEmpresaEncontrado: false);

        var servicio = CrearServicio();
        var resultado = await servicio.EnriquecerDesdeVentaAsync(
            new GenerarCertificadoDesdeVentaRequest(venta.IdVentas));

        Assert.Null(resultado.idEmpresa);
    }

    [Fact]
    public async Task EnriquecerDesdeVentaAsync_ConIdEmpresaEncontrado_DeberiaRetornarIdEmpresa()
    {
        var idCliente = Guid.NewGuid();
        var venta = CrearVenta(idClienteTipoContratante: idCliente, idClienteTipoTitular: idCliente);
        ConfigurarMocksBasicos(venta, idEmpresa: 42);

        var servicio = CrearServicio();
        var resultado = await servicio.EnriquecerDesdeVentaAsync(
            new GenerarCertificadoDesdeVentaRequest(venta.IdVentas));

        Assert.Equal(42, resultado.idEmpresa);
    }

    [Fact]
    public async Task EnriquecerDesdeVentaAsync_DeberiaMapearDatosDeTitularCorrectamente()
    {
        var idCliente = Guid.NewGuid();
        var venta = CrearVenta(idClienteTipoContratante: idCliente, idClienteTipoTitular: idCliente);
        ConfigurarMocksBasicos(venta);

        var servicio = CrearServicio();
        var resultado = await servicio.EnriquecerDesdeVentaAsync(
            new GenerarCertificadoDesdeVentaRequest(venta.IdVentas));

        Assert.Equal("Juan Pérez", resultado.NombresCompletos);
        Assert.Equal("Juan", resultado.SoloNombres);
        Assert.Equal("Pérez", resultado.SoloApellidos);
        Assert.Equal("1234567890", resultado.NumeroIdentificacion);
    }

    [Fact]
    public async Task EnriquecerDesdeVentaAsync_DeberiaMapearDatosDeVenta()
    {
        var idCliente = Guid.NewGuid();
        var venta = CrearVenta(idClienteTipoContratante: idCliente, idClienteTipoTitular: idCliente);
        ConfigurarMocksBasicos(venta);

        var servicio = CrearServicio();
        var resultado = await servicio.EnriquecerDesdeVentaAsync(
            new GenerarCertificadoDesdeVentaRequest(venta.IdVentas));

        Assert.Equal(venta.IdPlan, resultado.idPlan);
        Assert.Equal(venta.IdGrupoProducto, resultado.IdGrupoProducto);
        Assert.Equal(venta.Monto, resultado.PrecioMensual);
        Assert.Equal(venta.IdCatEstado, resultado.EstadoVentaCodigo);
        Assert.Equal(venta.IdVentas, resultado.IdVentas);
    }

    [Fact]
    public async Task EnriquecerDesdeVentaAsync_ConMetodoPagoConDatos_DeberiaMapearTipoCuenta()
    {
        var idCliente = Guid.NewGuid();
        var venta = CrearVenta(idClienteTipoContratante: idCliente, idClienteTipoTitular: idCliente);
        var metodoPago = new MetodoPagoCliente
        {
            IdMetodosPago = Guid.NewGuid(),
            IdClientes = idCliente,
            Activo = true,
            InformacionMetodoPago = "{\"idTipoPago\":2,\"NumeroCuenta\":\"9876543210\",\"TipoCuenta\":\"AHORROS\"}"
        };

        ConfigurarMocksBasicos(venta, metodosPago: new List<MetodoPagoCliente> { metodoPago });

        var servicio = CrearServicio();
        var resultado = await servicio.EnriquecerDesdeVentaAsync(
            new GenerarCertificadoDesdeVentaRequest(venta.IdVentas));

        Assert.Equal(2, resultado.idTipoPago);
        Assert.Equal("AHORROS", resultado.TipoCuenta);
        Assert.Equal("9876543210", resultado.NumeroCuenta);
    }

    [Fact]
    public async Task EnriquecerDesdeVentaAsync_ConDocumentoCertificado_DeberiaMapearNumeroCertificadoYPoliza()
    {
        var idCliente = Guid.NewGuid();
        var venta = CrearVenta(idClienteTipoContratante: idCliente, idClienteTipoTitular: idCliente);
        var documento = new Documento
        {
            IdDocumentos = Guid.NewGuid(),
            IdVentas = venta.IdVentas,
            IdCatTipoDocumento = ValoresConstantes.IdCatTipoDocumentoCertificado,
            NumeroCertificado = "CERT-2025-001",
            IdContratoAffinity = 54321,
            IdGeneradoPorUsuario = Guid.NewGuid()
        };

        ConfigurarMocksBasicos(venta, documentos: new List<Documento> { documento });

        var servicio = CrearServicio();
        var resultado = await servicio.EnriquecerDesdeVentaAsync(
            new GenerarCertificadoDesdeVentaRequest(venta.IdVentas));

        Assert.Equal("CERT-2025-001", resultado.NumeroCertificado);
        Assert.Equal("54321", resultado.NumeroPoliza);
        Assert.Equal(documento.IdGeneradoPorUsuario, resultado.IdGeneradoPorUsuario);
    }

    [Fact]
    public async Task EnriquecerDesdeVentaAsync_SinDocumentoCertificado_DeberiaRetornarNumeroCertificadoNull()
    {
        var idCliente = Guid.NewGuid();
        var venta = CrearVenta(idClienteTipoContratante: idCliente, idClienteTipoTitular: idCliente);
        ConfigurarMocksBasicos(venta, documentos: new List<Documento>());

        var servicio = CrearServicio();
        var resultado = await servicio.EnriquecerDesdeVentaAsync(
            new GenerarCertificadoDesdeVentaRequest(venta.IdVentas));

        Assert.Null(resultado.NumeroCertificado);
        Assert.Null(resultado.NumeroPoliza);
    }

    #endregion

    #region Helpers

    private static Venta CrearVenta(
        Guid? idClienteTipoContratante = null,
        Guid? idClienteTipoTitular = null)
    {
        var contratante = idClienteTipoContratante ?? Guid.NewGuid();
        return new Venta
        {
            IdVentas = Guid.NewGuid(),
            IdCompania = Guid.NewGuid(),
            IdClienteTipoContratante = contratante,
            IdClienteTipoTitular = idClienteTipoTitular ?? contratante,
            IdIntervinienteTipoFacturacion = Guid.NewGuid(),
            IdGrupoProducto = 1,
            IdProducto = 1,
            IdPlan = 100,
            Monto = 50m,
            IdCatEstado = "PREVENTA"
        };
    }

    private void ConfigurarMocksBasicos(
        Venta venta,
        int? idEmpresa = null,
        bool idEmpresaEncontrado = true,
        List<MetodoPagoCliente>? metodosPago = null,
        List<Documento>? documentos = null)
    {
        _mockVentaRepositorio
            .Setup(r => r.ObtenerPorIdAsync(venta.IdVentas, It.IsAny<CancellationToken>()))
            .ReturnsAsync(venta);

        var datosCliente = new DatosCliente
        {
            Nombres = "Juan",
            Apellidos = "Pérez",
            NombresCompletos = "Juan Pérez",
            NumeroIdentificacion = "1234567890",
            TipoIdentificacion = "CED",
            FechaNacimiento = new DateTime(1990, 1, 1)
        };

        _mockObtencionDatosCliente
            .Setup(s => s.ObtenerDatosClienteAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(datosCliente);

        if (idEmpresaEncontrado && idEmpresa.HasValue)
        {
            _mockUsuariosGrpcClient
                .Setup(c => c.ObtenerIdAffinityPorCompaniaAsync(venta.IdCompania, It.IsAny<CancellationToken>()))
                .ReturnsAsync((idEmpresa, true, "Compañía Test", null));
        }
        else
        {
            _mockUsuariosGrpcClient
                .Setup(c => c.ObtenerIdAffinityPorCompaniaAsync(venta.IdCompania, It.IsAny<CancellationToken>()))
                .ReturnsAsync(((int?)null, false, (string?)null, (string?)null));
        }

        _mockIntervinienteRepositorio
            .Setup(r => r.ObtenerPorIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Interviniente?)null);

        _mockDocumentoRepositorio
            .Setup(r => r.ObtenerPorIdVentasAsync(venta.IdVentas, It.IsAny<CancellationToken>()))
            .ReturnsAsync(documentos ?? new List<Documento>());

        var metodos = metodosPago ?? new List<MetodoPagoCliente>();
        _mockMetodoPagoClienteRepositorio
            .Setup(r => r.ConsultarTodosAsync(
                It.IsAny<ConsultarMetodosPagoClienteFiltros>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(metodos);

        _mockServicioCatalogos
            .Setup(s => s.ObtenerPlanPorIdAsync(It.IsAny<long>(), It.IsAny<long>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((PlanDetalle?)null);

        _mockClienteRepositorio
            .Setup(r => r.ObtenerPorIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((SaludSa.Ventas.Core.Cliente.Dominio.Entidades.Cliente?)null);
    }

    #endregion
}
