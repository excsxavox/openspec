using Moq;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Helpers;
using SaludSa.Ventas.Core.Certificado.Entidades;
using SaludSa.Ventas.Core.Cliente.Dominio.Entidades;
using SaludSa.Ventas.Core.Cliente.Dominio.Repositorios;

namespace SaludSa.Ventas.Core.PruebasUnitarias.Certificado.Aplicacion.Helpers;

/// <summary>
/// Pruebas unitarias para <see cref="DatosBienesEnriquecerHelper"/>.
/// </summary>
public class DatosBienesEnriquecerHelperPruebasUnitarias
{
    private readonly Mock<ILoggerPort> _mockLoggerEventGrid;
    private readonly Mock<IContactoRepositorio> _mockContactoRepositorio;
    private readonly Mock<IClienteRepositorio> _mockClienteRepositorio;
    private readonly Mock<IIntervinienteRepositorio> _mockIntervinienteRepositorio;

    public DatosBienesEnriquecerHelperPruebasUnitarias()
    {
        _mockLoggerEventGrid = new Mock<ILoggerPort>();
        _mockContactoRepositorio = new Mock<IContactoRepositorio>();
        _mockClienteRepositorio = new Mock<IClienteRepositorio>();
        _mockIntervinienteRepositorio = new Mock<IIntervinienteRepositorio>();
    }

    private static Venta CrearVenta(Guid idVentas, Guid idClienteTipoContratante)
    {
        return new Venta
        {
            IdVentas = idVentas,
            IdClienteTipoContratante = idClienteTipoContratante,
            IdClienteTipoTitular = Guid.NewGuid(),
            IdCompania = Guid.NewGuid(),
            IdIntervinienteTipoFacturacion = Guid.NewGuid(),
            IdGrupoProducto = 1,
            IdProducto = 1,
            IdPlan = 1,
            IdCatPeriodicidadPago = "MENSUAL",
            Monto = 100,
            IdCatEtapa = "CIERRE_VENTA",
            IdCatEstado = "ACTIVO",
            IdCatTipoVenta = "NORMAL",
            IdVendedor = Guid.NewGuid(),
            IdJerarquiaZona = Guid.NewGuid(),
            IdLugar = Guid.NewGuid()
        };
    }

    private static Cliente CrearCliente(Guid idCliente, Guid? idIntervinientes = null)
    {
        return new Cliente
        {
            IdClientes = idCliente,
            IdIntervinientes = idIntervinientes ?? Guid.Empty,
            Activo = true
        };
    }

    private static Interviniente CrearInterviniente(Guid idInterviniente, string? direccion = null, string? correo = null)
    {
        return new Interviniente
        {
            IdIntervinientes = idInterviniente,
            Direccion = direccion ?? "Calle Principal 123",
            CorreoElectronico = correo ?? "test@test.com",
            Activo = true
        };
    }

    private static Contacto CrearContacto(Guid idContacto, Guid idCliente, string? idCatTipoContacto = null, bool activo = true)
    {
        var configuracion = new Contacto.ContactoConfiguracion
        {
            IdCatTipoContacto = idCatTipoContacto ?? Guid.NewGuid().ToString(),
            Identificacion = "1234567890",
            Nombres = "Juan",
            Apellidos = "Pérez",
            Correo = "juan.perez@test.com",
            Telefonos = "0987654321",
            IdAffinity = null
        };
        
        var contacto = new Contacto(idCliente, configuracion, "test-user");
        if (!activo)
        {
            contacto.MarcarEliminacion("test-user");
        }
        return contacto;
    }

    #region ObtenerDatosBienesAsync

    [Fact]
    public async Task ObtenerDatosBienesAsync_ConVentaNull_DeberiaLanzarArgumentNullException()
    {
        await Assert.ThrowsAsync<ArgumentNullException>(async () =>
            await DatosBienesEnriquecerHelper.ObtenerDatosBienesAsync(
                null!,
                _mockContactoRepositorio.Object,
                _mockClienteRepositorio.Object,
                _mockIntervinienteRepositorio.Object,
                (_, _) => Task.FromResult<Guid?>(Guid.NewGuid()),
                _mockLoggerEventGrid.Object,
                CancellationToken.None));
    }

    [Fact]
    public async Task ObtenerDatosBienesAsync_ConIdClienteTipoContratanteVacio_DeberiaRetornarResultadoVacio()
    {
        var venta = CrearVenta(Guid.NewGuid(), Guid.Empty);

        var resultado = await DatosBienesEnriquecerHelper.ObtenerDatosBienesAsync(
            venta,
            _mockContactoRepositorio.Object,
            _mockClienteRepositorio.Object,
            _mockIntervinienteRepositorio.Object,
            (_, _) => Task.FromResult<Guid?>(Guid.NewGuid()),
            _mockLoggerEventGrid.Object,
            CancellationToken.None);

        Assert.Null(resultado.DatosContratante);
        Assert.Null(resultado.AseguradoNombresCompletos);
        Assert.Null(resultado.SolicitanteDireccion);
    }

    [Fact]
    public async Task ObtenerDatosBienesAsync_ConDatosCompletos_DeberiaRetornarTodosLosDatos()
    {
        var idVentas = Guid.NewGuid();
        var idClienteContratante = Guid.NewGuid();
        var idInterviniente = Guid.NewGuid();
        var idTipoContactoRepresentanteLegal = Guid.NewGuid();
        
        var venta = CrearVenta(idVentas, idClienteContratante);
        var clienteContratante = CrearCliente(idClienteContratante, idInterviniente);
        var interviniente = CrearInterviniente(idInterviniente, "Calle Test 456", "interviniente@test.com");
        var contactoRepresentanteLegal = CrearContacto(Guid.NewGuid(), idClienteContratante, idTipoContactoRepresentanteLegal.ToString());

        _mockClienteRepositorio
            .Setup(x => x.ObtenerPorIdAsync(idClienteContratante, It.IsAny<CancellationToken>()))
            .ReturnsAsync(clienteContratante);
        
        _mockIntervinienteRepositorio
            .Setup(x => x.ObtenerPorIdAsync(idInterviniente, It.IsAny<CancellationToken>()))
            .ReturnsAsync(interviniente);
        
        _mockContactoRepositorio
            .Setup(x => x.ConsultarTodosAsync(idClienteContratante, It.IsAny<ConsultarContactosFiltros>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Contacto> { contactoRepresentanteLegal });

        var resultado = await DatosBienesEnriquecerHelper.ObtenerDatosBienesAsync(
            venta,
            _mockContactoRepositorio.Object,
            _mockClienteRepositorio.Object,
            _mockIntervinienteRepositorio.Object,
            (_, _) => Task.FromResult<Guid?>(idTipoContactoRepresentanteLegal),
            _mockLoggerEventGrid.Object,
            CancellationToken.None);

        Assert.Equal("Calle Test 456", resultado.SolicitanteDireccion);
        Assert.Equal("interviniente@test.com", resultado.SolicitanteEmail);
        Assert.Equal("Juan Pérez", resultado.AseguradoNombresCompletos);
        Assert.Equal("juan.perez@test.com", resultado.AseguradoEmail);
        Assert.Equal("0987654321", resultado.AseguradoTelefono);
    }

    [Fact]
    public async Task ObtenerDatosBienesAsync_ConClienteSinInterviniente_DeberiaRetornarSolicitanteNull()
    {
        var idVentas = Guid.NewGuid();
        var idClienteContratante = Guid.NewGuid();
        
        var venta = CrearVenta(idVentas, idClienteContratante);
        var clienteContratante = CrearCliente(idClienteContratante, Guid.Empty);

        _mockClienteRepositorio
            .Setup(x => x.ObtenerPorIdAsync(idClienteContratante, It.IsAny<CancellationToken>()))
            .ReturnsAsync(clienteContratante);

        var resultado = await DatosBienesEnriquecerHelper.ObtenerDatosBienesAsync(
            venta,
            _mockContactoRepositorio.Object,
            _mockClienteRepositorio.Object,
            _mockIntervinienteRepositorio.Object,
            (_, _) => Task.FromResult<Guid?>(Guid.NewGuid()),
            _mockLoggerEventGrid.Object,
            CancellationToken.None);

        Assert.Null(resultado.SolicitanteDireccion);
        Assert.Null(resultado.SolicitanteEmail);
    }

    [Fact]
    public async Task ObtenerDatosBienesAsync_ConClienteNull_DeberiaRetornarSolicitanteNull()
    {
        var idVentas = Guid.NewGuid();
        var idClienteContratante = Guid.NewGuid();
        
        var venta = CrearVenta(idVentas, idClienteContratante);

        _mockClienteRepositorio
            .Setup(x => x.ObtenerPorIdAsync(idClienteContratante, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Cliente?)null);

        var resultado = await DatosBienesEnriquecerHelper.ObtenerDatosBienesAsync(
            venta,
            _mockContactoRepositorio.Object,
            _mockClienteRepositorio.Object,
            _mockIntervinienteRepositorio.Object,
            (_, _) => Task.FromResult<Guid?>(Guid.NewGuid()),
            _mockLoggerEventGrid.Object,
            CancellationToken.None);

        Assert.Null(resultado.SolicitanteDireccion);
        Assert.Null(resultado.SolicitanteEmail);
    }

    [Fact]
    public async Task ObtenerDatosBienesAsync_ConIntervinienteNull_DeberiaRetornarSolicitanteNull()
    {
        var idVentas = Guid.NewGuid();
        var idClienteContratante = Guid.NewGuid();
        var idInterviniente = Guid.NewGuid();
        
        var venta = CrearVenta(idVentas, idClienteContratante);
        var clienteContratante = CrearCliente(idClienteContratante, idInterviniente);

        _mockClienteRepositorio
            .Setup(x => x.ObtenerPorIdAsync(idClienteContratante, It.IsAny<CancellationToken>()))
            .ReturnsAsync(clienteContratante);
        
        _mockIntervinienteRepositorio
            .Setup(x => x.ObtenerPorIdAsync(idInterviniente, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Interviniente?)null);

        var resultado = await DatosBienesEnriquecerHelper.ObtenerDatosBienesAsync(
            venta,
            _mockContactoRepositorio.Object,
            _mockClienteRepositorio.Object,
            _mockIntervinienteRepositorio.Object,
            (_, _) => Task.FromResult<Guid?>(Guid.NewGuid()),
            _mockLoggerEventGrid.Object,
            CancellationToken.None);

        Assert.Null(resultado.SolicitanteDireccion);
        Assert.Null(resultado.SolicitanteEmail);
    }

    [Fact]
    public async Task ObtenerDatosBienesAsync_ConErrorAlObtenerGuidTipoContacto_DeberiaRetornarAseguradoNull()
    {
        var idVentas = Guid.NewGuid();
        var idClienteContratante = Guid.NewGuid();
        var idInterviniente = Guid.NewGuid();
        
        var venta = CrearVenta(idVentas, idClienteContratante);
        var clienteContratante = CrearCliente(idClienteContratante, idInterviniente);
        var interviniente = CrearInterviniente(idInterviniente);

        _mockClienteRepositorio
            .Setup(x => x.ObtenerPorIdAsync(idClienteContratante, It.IsAny<CancellationToken>()))
            .ReturnsAsync(clienteContratante);
        
        _mockIntervinienteRepositorio
            .Setup(x => x.ObtenerPorIdAsync(idInterviniente, It.IsAny<CancellationToken>()))
            .ReturnsAsync(interviniente);

        var resultado = await DatosBienesEnriquecerHelper.ObtenerDatosBienesAsync(
            venta,
            _mockContactoRepositorio.Object,
            _mockClienteRepositorio.Object,
            _mockIntervinienteRepositorio.Object,
            (_, _) => throw new Exception("Error al obtener GUID"),
            _mockLoggerEventGrid.Object,
            CancellationToken.None);

        Assert.Null(resultado.AseguradoNombresCompletos);
        Assert.Null(resultado.AseguradoEmail);
        Assert.Null(resultado.AseguradoTelefono);
        
        _mockLoggerEventGrid.Verify(
            x => x.Warning(
                It.Is<string>(s => s.Contains("Error al obtener GUID de REPRESENTANTE_LEGAL")),
                It.IsAny<Dictionary<string, string>>()),
            Times.Once);
    }

    [Fact]
    public async Task ObtenerDatosBienesAsync_ConGuidTipoContactoNull_DeberiaRetornarAseguradoNull()
    {
        var idVentas = Guid.NewGuid();
        var idClienteContratante = Guid.NewGuid();
        var idInterviniente = Guid.NewGuid();
        
        var venta = CrearVenta(idVentas, idClienteContratante);
        var clienteContratante = CrearCliente(idClienteContratante, idInterviniente);
        var interviniente = CrearInterviniente(idInterviniente);

        _mockClienteRepositorio
            .Setup(x => x.ObtenerPorIdAsync(idClienteContratante, It.IsAny<CancellationToken>()))
            .ReturnsAsync(clienteContratante);
        
        _mockIntervinienteRepositorio
            .Setup(x => x.ObtenerPorIdAsync(idInterviniente, It.IsAny<CancellationToken>()))
            .ReturnsAsync(interviniente);

        var resultado = await DatosBienesEnriquecerHelper.ObtenerDatosBienesAsync(
            venta,
            _mockContactoRepositorio.Object,
            _mockClienteRepositorio.Object,
            _mockIntervinienteRepositorio.Object,
            (_, _) => Task.FromResult<Guid?>(null),
            _mockLoggerEventGrid.Object,
            CancellationToken.None);

        Assert.Null(resultado.AseguradoNombresCompletos);
        Assert.Null(resultado.AseguradoEmail);
        Assert.Null(resultado.AseguradoTelefono);
    }

    [Fact]
    public async Task ObtenerDatosBienesAsync_ConContactoRepresentanteLegalNoEncontrado_DeberiaRetornarAseguradoNull()
    {
        var idVentas = Guid.NewGuid();
        var idClienteContratante = Guid.NewGuid();
        var idInterviniente = Guid.NewGuid();
        var idTipoContactoRepresentanteLegal = Guid.NewGuid();
        
        var venta = CrearVenta(idVentas, idClienteContratante);
        var clienteContratante = CrearCliente(idClienteContratante, idInterviniente);
        var interviniente = CrearInterviniente(idInterviniente);

        _mockClienteRepositorio
            .Setup(x => x.ObtenerPorIdAsync(idClienteContratante, It.IsAny<CancellationToken>()))
            .ReturnsAsync(clienteContratante);
        
        _mockIntervinienteRepositorio
            .Setup(x => x.ObtenerPorIdAsync(idInterviniente, It.IsAny<CancellationToken>()))
            .ReturnsAsync(interviniente);
        
        _mockContactoRepositorio
            .Setup(x => x.ConsultarTodosAsync(idClienteContratante, It.IsAny<ConsultarContactosFiltros>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Contacto>());

        var resultado = await DatosBienesEnriquecerHelper.ObtenerDatosBienesAsync(
            venta,
            _mockContactoRepositorio.Object,
            _mockClienteRepositorio.Object,
            _mockIntervinienteRepositorio.Object,
            (_, _) => Task.FromResult<Guid?>(idTipoContactoRepresentanteLegal),
            _mockLoggerEventGrid.Object,
            CancellationToken.None);

        Assert.Null(resultado.AseguradoNombresCompletos);
        Assert.Null(resultado.AseguradoEmail);
        Assert.Null(resultado.AseguradoTelefono);
    }

    [Fact]
    public async Task ObtenerDatosBienesAsync_ConContactoInactivo_DeberiaRetornarAseguradoNull()
    {
        var idVentas = Guid.NewGuid();
        var idClienteContratante = Guid.NewGuid();
        var idInterviniente = Guid.NewGuid();
        var idTipoContactoRepresentanteLegal = Guid.NewGuid();
        
        var venta = CrearVenta(idVentas, idClienteContratante);
        var clienteContratante = CrearCliente(idClienteContratante, idInterviniente);
        var interviniente = CrearInterviniente(idInterviniente);
        var contactoRepresentanteLegal = CrearContacto(Guid.NewGuid(), idClienteContratante, idTipoContactoRepresentanteLegal.ToString(), activo: false);

        _mockClienteRepositorio
            .Setup(x => x.ObtenerPorIdAsync(idClienteContratante, It.IsAny<CancellationToken>()))
            .ReturnsAsync(clienteContratante);
        
        _mockIntervinienteRepositorio
            .Setup(x => x.ObtenerPorIdAsync(idInterviniente, It.IsAny<CancellationToken>()))
            .ReturnsAsync(interviniente);
        
        _mockContactoRepositorio
            .Setup(x => x.ConsultarTodosAsync(idClienteContratante, It.IsAny<ConsultarContactosFiltros>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Contacto> { contactoRepresentanteLegal });

        var resultado = await DatosBienesEnriquecerHelper.ObtenerDatosBienesAsync(
            venta,
            _mockContactoRepositorio.Object,
            _mockClienteRepositorio.Object,
            _mockIntervinienteRepositorio.Object,
            (_, _) => Task.FromResult<Guid?>(idTipoContactoRepresentanteLegal),
            _mockLoggerEventGrid.Object,
            CancellationToken.None);

        Assert.Null(resultado.AseguradoNombresCompletos);
        Assert.Null(resultado.AseguradoEmail);
        Assert.Null(resultado.AseguradoTelefono);
    }

    [Fact]
    public async Task ObtenerDatosBienesAsync_ConContactoConIdCatTipoContactoInvalido_DeberiaRetornarAseguradoNull()
    {
        var idVentas = Guid.NewGuid();
        var idClienteContratante = Guid.NewGuid();
        var idInterviniente = Guid.NewGuid();
        var idTipoContactoRepresentanteLegal = Guid.NewGuid();
        
        var venta = CrearVenta(idVentas, idClienteContratante);
        var clienteContratante = CrearCliente(idClienteContratante, idInterviniente);
        var interviniente = CrearInterviniente(idInterviniente);
        var contactoConIdInvalido = CrearContacto(Guid.NewGuid(), idClienteContratante, "NO_ES_UN_GUID_VALIDO");

        _mockClienteRepositorio
            .Setup(x => x.ObtenerPorIdAsync(idClienteContratante, It.IsAny<CancellationToken>()))
            .ReturnsAsync(clienteContratante);
        
        _mockIntervinienteRepositorio
            .Setup(x => x.ObtenerPorIdAsync(idInterviniente, It.IsAny<CancellationToken>()))
            .ReturnsAsync(interviniente);
        
        _mockContactoRepositorio
            .Setup(x => x.ConsultarTodosAsync(idClienteContratante, It.IsAny<ConsultarContactosFiltros>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Contacto> { contactoConIdInvalido });

        var resultado = await DatosBienesEnriquecerHelper.ObtenerDatosBienesAsync(
            venta,
            _mockContactoRepositorio.Object,
            _mockClienteRepositorio.Object,
            _mockIntervinienteRepositorio.Object,
            (_, _) => Task.FromResult<Guid?>(idTipoContactoRepresentanteLegal),
            _mockLoggerEventGrid.Object,
            CancellationToken.None);

        Assert.Null(resultado.AseguradoNombresCompletos);
        Assert.Null(resultado.AseguradoEmail);
        Assert.Null(resultado.AseguradoTelefono);
    }

    [Fact]
    public async Task ObtenerDatosBienesAsync_ConContactoConTipoContactoDiferente_DeberiaRetornarAseguradoNull()
    {
        var idVentas = Guid.NewGuid();
        var idClienteContratante = Guid.NewGuid();
        var idInterviniente = Guid.NewGuid();
        var idTipoContactoRepresentanteLegal = Guid.NewGuid();
        var idTipoContactoOtro = Guid.NewGuid();
        
        var venta = CrearVenta(idVentas, idClienteContratante);
        var clienteContratante = CrearCliente(idClienteContratante, idInterviniente);
        var interviniente = CrearInterviniente(idInterviniente);
        var contactoOtroTipo = CrearContacto(Guid.NewGuid(), idClienteContratante, idTipoContactoOtro.ToString());

        _mockClienteRepositorio
            .Setup(x => x.ObtenerPorIdAsync(idClienteContratante, It.IsAny<CancellationToken>()))
            .ReturnsAsync(clienteContratante);
        
        _mockIntervinienteRepositorio
            .Setup(x => x.ObtenerPorIdAsync(idInterviniente, It.IsAny<CancellationToken>()))
            .ReturnsAsync(interviniente);
        
        _mockContactoRepositorio
            .Setup(x => x.ConsultarTodosAsync(idClienteContratante, It.IsAny<ConsultarContactosFiltros>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Contacto> { contactoOtroTipo });

        var resultado = await DatosBienesEnriquecerHelper.ObtenerDatosBienesAsync(
            venta,
            _mockContactoRepositorio.Object,
            _mockClienteRepositorio.Object,
            _mockIntervinienteRepositorio.Object,
            (_, _) => Task.FromResult<Guid?>(idTipoContactoRepresentanteLegal),
            _mockLoggerEventGrid.Object,
            CancellationToken.None);

        Assert.Null(resultado.AseguradoNombresCompletos);
        Assert.Null(resultado.AseguradoEmail);
        Assert.Null(resultado.AseguradoTelefono);
    }

    [Fact]
    public async Task ObtenerDatosBienesAsync_ConContactoRepositorioNull_DeberiaLanzarArgumentNullException()
    {
        var venta = CrearVenta(Guid.NewGuid(), Guid.NewGuid());

        await Assert.ThrowsAsync<ArgumentNullException>(async () =>
            await DatosBienesEnriquecerHelper.ObtenerDatosBienesAsync(
                venta,
                null!,
                _mockClienteRepositorio.Object,
                _mockIntervinienteRepositorio.Object,
                (_, _) => Task.FromResult<Guid?>(Guid.NewGuid()),
                _mockLoggerEventGrid.Object,
                CancellationToken.None));
    }

    [Fact]
    public async Task ObtenerDatosBienesAsync_ConClienteRepositorioNull_DeberiaLanzarArgumentNullException()
    {
        var venta = CrearVenta(Guid.NewGuid(), Guid.NewGuid());

        await Assert.ThrowsAsync<ArgumentNullException>(async () =>
            await DatosBienesEnriquecerHelper.ObtenerDatosBienesAsync(
                venta,
                _mockContactoRepositorio.Object,
                null!,
                _mockIntervinienteRepositorio.Object,
                (_, _) => Task.FromResult<Guid?>(Guid.NewGuid()),
                _mockLoggerEventGrid.Object,
                CancellationToken.None));
    }

    [Fact]
    public async Task ObtenerDatosBienesAsync_ConIntervinienteRepositorioNull_DeberiaLanzarArgumentNullException()
    {
        var venta = CrearVenta(Guid.NewGuid(), Guid.NewGuid());

        await Assert.ThrowsAsync<ArgumentNullException>(async () =>
            await DatosBienesEnriquecerHelper.ObtenerDatosBienesAsync(
                venta,
                _mockContactoRepositorio.Object,
                _mockClienteRepositorio.Object,
                null!,
                (_, _) => Task.FromResult<Guid?>(Guid.NewGuid()),
                _mockLoggerEventGrid.Object,
                CancellationToken.None));
    }

    [Fact]
    public async Task ObtenerDatosBienesAsync_ConObtenerGuidTipoContactoNull_DeberiaLanzarArgumentNullException()
    {
        var venta = CrearVenta(Guid.NewGuid(), Guid.NewGuid());

        await Assert.ThrowsAsync<ArgumentNullException>(async () =>
            await DatosBienesEnriquecerHelper.ObtenerDatosBienesAsync(
                venta,
                _mockContactoRepositorio.Object,
                _mockClienteRepositorio.Object,
                _mockIntervinienteRepositorio.Object,
                null!,
                _mockLoggerEventGrid.Object,
                CancellationToken.None));
    }

    [Fact]
    public async Task ObtenerDatosBienesAsync_ConLoggerNull_DeberiaLanzarArgumentNullException()
    {
        var venta = CrearVenta(Guid.NewGuid(), Guid.NewGuid());

        await Assert.ThrowsAsync<ArgumentNullException>(async () =>
            await DatosBienesEnriquecerHelper.ObtenerDatosBienesAsync(
                venta,
                _mockContactoRepositorio.Object,
                _mockClienteRepositorio.Object,
                _mockIntervinienteRepositorio.Object,
                (_, _) => Task.FromResult<Guid?>(Guid.NewGuid()),
                null!,
                CancellationToken.None));
    }

    [Fact]
    public async Task ObtenerDatosBienesAsync_ConContactoSinNombresNiApellidos_DeberiaRetornarNombresCompletosNull()
    {
        var idVentas = Guid.NewGuid();
        var idClienteContratante = Guid.NewGuid();
        var idInterviniente = Guid.NewGuid();
        var idTipoContactoRepresentanteLegal = Guid.NewGuid();
        
        var venta = CrearVenta(idVentas, idClienteContratante);
        var clienteContratante = CrearCliente(idClienteContratante, idInterviniente);
        var interviniente = CrearInterviniente(idInterviniente);
        
        var configuracion = new Contacto.ContactoConfiguracion
        {
            IdCatTipoContacto = idTipoContactoRepresentanteLegal.ToString(),
            Identificacion = "1234567890",
            Nombres = "",
            Apellidos = "",
            Correo = "test@test.com",
            Telefonos = "0987654321",
            IdAffinity = null
        };
        var contactoSinNombres = new Contacto(idClienteContratante, configuracion, "test-user");

        _mockClienteRepositorio
            .Setup(x => x.ObtenerPorIdAsync(idClienteContratante, It.IsAny<CancellationToken>()))
            .ReturnsAsync(clienteContratante);
        
        _mockIntervinienteRepositorio
            .Setup(x => x.ObtenerPorIdAsync(idInterviniente, It.IsAny<CancellationToken>()))
            .ReturnsAsync(interviniente);
        
        _mockContactoRepositorio
            .Setup(x => x.ConsultarTodosAsync(idClienteContratante, It.IsAny<ConsultarContactosFiltros>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Contacto> { contactoSinNombres });

        var resultado = await DatosBienesEnriquecerHelper.ObtenerDatosBienesAsync(
            venta,
            _mockContactoRepositorio.Object,
            _mockClienteRepositorio.Object,
            _mockIntervinienteRepositorio.Object,
            (_, _) => Task.FromResult<Guid?>(idTipoContactoRepresentanteLegal),
            _mockLoggerEventGrid.Object,
            CancellationToken.None);

        Assert.Null(resultado.AseguradoNombresCompletos);
        Assert.Equal("test@test.com", resultado.AseguradoEmail);
        Assert.Equal("0987654321", resultado.AseguradoTelefono);
    }

    #endregion
}
