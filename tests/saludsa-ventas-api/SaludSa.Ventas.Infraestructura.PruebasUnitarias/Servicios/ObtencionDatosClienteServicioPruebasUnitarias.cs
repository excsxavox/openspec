using System.Runtime.Serialization;
using System.Text.Json;
using Moq;
using SaludSa.Compartido.Grpc.Clientes;
using SaludSa.Compartido.Grpc.Contratos;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Certificado.Dominio.Repositorios;
using SaludSa.Ventas.Core.Cliente.Dominio.Entidades;
using SaludSa.Ventas.Core.Cliente.Dominio.Repositorios;
using SaludSa.Ventas.Infraestructura.Servicios;
using SaludSa.Ventas.Infraestructura.Servicios.Dependencias;
using ClienteEntity = SaludSa.Ventas.Core.Cliente.Dominio.Entidades.Cliente;
using Xunit;

namespace SaludSa.Ventas.Infraestructura.PruebasUnitarias.Servicios;

/// <summary>
/// Pruebas unitarias para <see cref="ObtencionDatosClienteServicio"/>.
/// </summary>
public class ObtencionDatosClienteServicioPruebasUnitarias
{
    [Fact]
    public void Constructor_ConRepositoriosNull_DeberiaLanzarArgumentNullException()
    {
        var mockCatalogos = new Mock<ICatalogosGrpcClient>().Object;
        var mockLogger = new Mock<ILoggerPort>().Object;

        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ObtencionDatosClienteServicio(null!, mockCatalogos, mockLogger));

        Assert.Equal("repositorios", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConCatalogosGrpcClientNull_DeberiaLanzarArgumentNullException()
    {
        var dependencias = CrearDependenciasRepositoriosVenta();
        var mockLogger = new Mock<ILoggerPort>().Object;

        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ObtencionDatosClienteServicio(dependencias, null!, mockLogger));

        Assert.Equal("catalogosGrpcClient", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConLoggerNull_DeberiaLanzarArgumentNullException()
    {
        var dependencias = CrearDependenciasRepositoriosVenta();
        var mockCatalogos = new Mock<ICatalogosGrpcClient>().Object;

        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ObtencionDatosClienteServicio(dependencias, mockCatalogos, null!));

        Assert.Equal("loggerEventGrid", ex.ParamName);
    }

    [Fact]
    public async Task ObtenerDatosClienteAsync_CuandoClienteNoExiste_DeberiaLanzarInvalidOperationException()
    {
        var idCliente = Guid.NewGuid();
        var dependencias = CrearDependenciasRepositoriosVenta();
        var mockClienteRepo = new Mock<IClienteRepositorio>();
        mockClienteRepo
            .Setup(r => r.ObtenerPorIdAsync(idCliente, It.IsAny<CancellationToken>()))
            .ReturnsAsync((ClienteEntity?)null);
        dependencias = new DependenciasRepositoriosVenta(
            new Mock<IVentaRepositorio>().Object,
            mockClienteRepo.Object,
            new Mock<IIntervinienteRepositorio>().Object,
            new Mock<IDocumentoRepositorio>().Object,
            new Mock<IMetodoPagoClienteRepositorio>().Object,
            new Mock<IContactoRepositorio>().Object,
            new Mock<IInmuebleRepositorio>().Object);

        var servicio = new ObtencionDatosClienteServicio(
            dependencias,
            new Mock<ICatalogosGrpcClient>().Object,
            new Mock<ILoggerPort>().Object);

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            servicio.ObtenerDatosClienteAsync(idCliente, CancellationToken.None));

        Assert.Contains(idCliente.ToString(), ex.Message);
        Assert.Contains("cliente", ex.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task ObtenerDatosClienteAsync_CuandoIntervinienteNoExiste_DeberiaLanzarInvalidOperationException()
    {
        var idCliente = Guid.NewGuid();
        var idInterviniente = Guid.NewGuid();
        var cliente = CrearClienteConIdIntervinientes(idInterviniente);
        var mockClienteRepo = new Mock<IClienteRepositorio>();
        var mockIntervinienteRepo = new Mock<IIntervinienteRepositorio>();
        mockClienteRepo
            .Setup(r => r.ObtenerPorIdAsync(idCliente, It.IsAny<CancellationToken>()))
            .ReturnsAsync(cliente);
        mockIntervinienteRepo
            .Setup(r => r.ObtenerPorIdAsync(idInterviniente, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Interviniente?)null);

        var dependencias = new DependenciasRepositoriosVenta(
            new Mock<IVentaRepositorio>().Object,
            mockClienteRepo.Object,
            mockIntervinienteRepo.Object,
            new Mock<IDocumentoRepositorio>().Object,
            new Mock<IMetodoPagoClienteRepositorio>().Object,
            new Mock<IContactoRepositorio>().Object,
            new Mock<IInmuebleRepositorio>().Object);

        var servicio = new ObtencionDatosClienteServicio(
            dependencias,
            new Mock<ICatalogosGrpcClient>().Object,
            new Mock<ILoggerPort>().Object);

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            servicio.ObtenerDatosClienteAsync(idCliente, CancellationToken.None));

        Assert.Contains(idInterviniente.ToString(), ex.Message);
        Assert.Contains("interviniente", ex.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task ObtenerDatosClienteAsync_ConDatosCompletos_DeberiaRetornarDatosClienteConValoresResueltos()
    {
        var idCliente = Guid.NewGuid();
        var idInterviniente = Guid.NewGuid();
        var idTipoIdentificacion = Guid.NewGuid();
        var idGenero = Guid.NewGuid();
        var idProvincia = Guid.NewGuid();

        var cliente = CrearClienteConIdIntervinientes(idInterviniente);
        EstablecerPropiedadCliente(cliente, nameof(ClienteEntity.IdCatGenero), idGenero.ToString());
        EstablecerPropiedadCliente(cliente, nameof(ClienteEntity.FechaNacimiento), new DateTime(1990, 5, 15));

        var interviniente = new Interviniente(
            new DatosInterviniente(
                IdCompania: Guid.NewGuid(),
                IdCatTipoIdentificacion: "CEDULA",
                NumeroIdentificacion: "1234567890",
                Nombres: "Juan",
                Apellidos: "Pérez",
                IdCatProvincia: idProvincia.ToString(),
                IdCatCiudad: "QUITO",
                Direccion: "Av. Test",
                RazonSocial: null),
            "test");
        EstablecerPropiedadInterviniente(interviniente, nameof(Interviniente.IdIntervinientes), idInterviniente);
        EstablecerPropiedadInterviniente(interviniente, nameof(Interviniente.IdCatTipoIdentificacion), idTipoIdentificacion.ToString());

        var mockClienteRepo = new Mock<IClienteRepositorio>();
        var mockIntervinienteRepo = new Mock<IIntervinienteRepositorio>();
        mockClienteRepo.Setup(r => r.ObtenerPorIdAsync(idCliente, It.IsAny<CancellationToken>())).ReturnsAsync(cliente);
        mockIntervinienteRepo.Setup(r => r.ObtenerPorIdAsync(idInterviniente, It.IsAny<CancellationToken>())).ReturnsAsync(interviniente);

        var catalogoTipoId = CrearCatalogoCompletoJson(idTipoIdentificacion, "Cédula");
        var catalogoGenero = CrearCatalogoCompletoJson(idGenero, "Masculino");
        var catalogoProvincia = CrearCatalogoCompletoJson(idProvincia, "Pichincha");

        var mockCatalogos = new Mock<ICatalogosGrpcClient>();
        mockCatalogos
            .Setup(c => c.ObtenerCatalogoPorCodigoAsync(It.IsAny<string>(), null, It.IsAny<CancellationToken>()))
            .ReturnsAsync((string codigo, Guid? _, CancellationToken _) =>
            {
                if (codigo == "TIPOS_IDENTIFICACION") return new CatalogoRespuestaDto(true, "", catalogoTipoId, 1);
                if (codigo == "GENEROS") return new CatalogoRespuestaDto(true, "", catalogoGenero, 1);
                if (codigo == "PROVINCIAS") return new CatalogoRespuestaDto(true, "", catalogoProvincia, 1);
                return new CatalogoRespuestaDto(false, "", "", 0);
            });

        var dependencias = new DependenciasRepositoriosVenta(
            new Mock<IVentaRepositorio>().Object,
            mockClienteRepo.Object,
            mockIntervinienteRepo.Object,
            new Mock<IDocumentoRepositorio>().Object,
            new Mock<IMetodoPagoClienteRepositorio>().Object,
            new Mock<IContactoRepositorio>().Object,
            new Mock<IInmuebleRepositorio>().Object);

        var servicio = new ObtencionDatosClienteServicio(
            dependencias,
            mockCatalogos.Object,
            new Mock<ILoggerPort>().Object);

        var resultado = await servicio.ObtenerDatosClienteAsync(idCliente, CancellationToken.None);

        Assert.NotNull(resultado);
        Assert.Equal("Juan", resultado.Nombres);
        Assert.Equal("Pérez", resultado.Apellidos);
        Assert.Equal("Juan Pérez", resultado.NombresCompletos);
        Assert.Equal("1234567890", resultado.NumeroIdentificacion);
        Assert.Equal("Cédula", resultado.TipoIdentificacion);
        Assert.Equal("Masculino", resultado.Genero);
        Assert.Equal("Pichincha", resultado.Provincia);
        Assert.Equal(new DateTime(1990, 5, 15), resultado.FechaNacimiento);
    }

    private static string CrearCatalogoCompletoJson(Guid idDetalle, string valor)
    {
        var dto = new CatalogoCompletoDto
        {
            Detalles = new List<CatalogoDetalleDto>
            {
                new() { IdCatalogoDetalles = idDetalle, Activo = true, Valor = valor }
            }
        };
        return JsonSerializer.Serialize(dto);
    }

    private static ClienteEntity CrearClienteConIdIntervinientes(Guid idIntervinientes)
    {
        var cliente = (ClienteEntity)FormatterServices.GetUninitializedObject(typeof(ClienteEntity));
        typeof(ClienteEntity).GetProperty(nameof(ClienteEntity.IdIntervinientes))!.SetValue(cliente, idIntervinientes);
        typeof(ClienteEntity).GetProperty(nameof(ClienteEntity.IdClientes))!.SetValue(cliente, Guid.NewGuid());
        return cliente;
    }

    private static void EstablecerPropiedadCliente(ClienteEntity cliente, string nombrePropiedad, object? valor)
    {
        typeof(ClienteEntity).GetProperty(nombrePropiedad)!.SetValue(cliente, valor);
    }

    private static void EstablecerPropiedadInterviniente(Interviniente interviniente, string nombrePropiedad, object? valor)
    {
        typeof(Interviniente).GetProperty(nombrePropiedad)!.SetValue(interviniente, valor);
    }

    private static DependenciasRepositoriosVenta CrearDependenciasRepositoriosVenta()
    {
        return new DependenciasRepositoriosVenta(
            new Mock<IVentaRepositorio>().Object,
            new Mock<IClienteRepositorio>().Object,
            new Mock<IIntervinienteRepositorio>().Object,
            new Mock<IDocumentoRepositorio>().Object,
            new Mock<IMetodoPagoClienteRepositorio>().Object,
            new Mock<IContactoRepositorio>().Object,
            new Mock<IInmuebleRepositorio>().Object);
    }
}
using Moq;
using SaludSa.Compartido.Grpc.Clientes;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Certificado.Dominio.Repositorios;
using SaludSa.Ventas.Core.Cliente.Dominio.Entidades;
using SaludSa.Ventas.Core.Cliente.Dominio.Repositorios;
using SaludSa.Ventas.Infraestructura.Servicios;
using SaludSa.Ventas.Infraestructura.Servicios.Dependencias;

namespace SaludSa.Ventas.Infraestructura.PruebasUnitarias.Servicios;

/// <summary>
/// Pruebas unitarias para <see cref="ObtencionDatosClienteServicio"/>.
/// </summary>
public class ObtencionDatosClienteServicioPruebasUnitarias
{
    private static DependenciasRepositoriosVenta CrearDependenciasRepositorios(
        IClienteRepositorio? clienteRepositorio = null,
        IIntervinienteRepositorio? intervinienteRepositorio = null)
    {
        var mockVenta = new Mock<IVentaRepositorio>();
        var mockCliente = clienteRepositorio ?? new Mock<IClienteRepositorio>().Object;
        var mockInterviniente = intervinienteRepositorio ?? new Mock<IIntervinienteRepositorio>().Object;
        var mockDocumento = new Mock<IDocumentoRepositorio>();
        var mockMetodoPago = new Mock<IMetodoPagoClienteRepositorio>();
        var mockContacto = new Mock<IContactoRepositorio>();
        var mockInmueble = new Mock<IInmuebleRepositorio>();

        return new DependenciasRepositoriosVenta(
            mockVenta.Object,
            mockCliente,
            mockInterviniente,
            mockDocumento.Object,
            mockMetodoPago.Object,
            mockContacto.Object,
            mockInmueble.Object);
    }

    [Fact]
    public void Constructor_ConRepositoriosNull_DeberiaLanzarArgumentNullException()
    {
        var mockCatalogos = new Mock<ICatalogosGrpcClient>();
        var mockLogger = new Mock<ILoggerPort>();

        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ObtencionDatosClienteServicio(null!, mockCatalogos.Object, mockLogger.Object));

        Assert.Equal("repositorios", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConCatalogosNull_DeberiaLanzarArgumentNullException()
    {
        var dependencias = CrearDependenciasRepositorios();
        var mockLogger = new Mock<ILoggerPort>();

        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ObtencionDatosClienteServicio(dependencias, null!, mockLogger.Object));

        Assert.Equal("catalogosGrpcClient", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConLoggerNull_DeberiaLanzarArgumentNullException()
    {
        var dependencias = CrearDependenciasRepositorios();
        var mockCatalogos = new Mock<ICatalogosGrpcClient>();

        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ObtencionDatosClienteServicio(dependencias, mockCatalogos.Object, null!));

        Assert.Equal("loggerEventGrid", ex.ParamName);
    }

    [Fact]
    public async Task ObtenerDatosClienteAsync_CuandoClienteNoExiste_DeberiaLanzarInvalidOperationException()
    {
        var idCliente = Guid.NewGuid();
        var mockClienteRepo = new Mock<IClienteRepositorio>();
        mockClienteRepo
            .Setup(r => r.ObtenerPorIdAsync(idCliente, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Cliente?)null);

        var dependencias = CrearDependenciasRepositorios(clienteRepositorio: mockClienteRepo.Object);
        var servicio = new ObtencionDatosClienteServicio(
            dependencias,
            new Mock<ICatalogosGrpcClient>().Object,
            new Mock<ILoggerPort>().Object);

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            servicio.ObtenerDatosClienteAsync(idCliente, CancellationToken.None));

        Assert.Contains(idCliente.ToString(), ex.Message);
    }
}
