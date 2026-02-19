using Moq;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Helpers;
using SaludSa.Ventas.Core.Certificado.Entidades;
using SaludSa.Ventas.Core.Cliente.Dominio.Entidades;
using SaludSa.Ventas.Core.Cliente.Dominio.Repositorios;
using ClienteEntity = SaludSa.Ventas.Core.Cliente.Dominio.Entidades.Cliente;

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

    private static ClienteEntity CrearCliente(Guid idCliente, Guid? idIntervinientes = null)
    {
        // Si idIntervinientes es null o Guid.Empty, usar un Guid válido para crear el cliente
        // Luego usar reflection para establecer el valor real si es necesario
        var idIntervinientesParaCrear = (idIntervinientes.HasValue && idIntervinientes.Value != Guid.Empty) 
            ? idIntervinientes.Value 
            : Guid.NewGuid();
        
        var configuracion = new ClienteEntity.ClienteConfiguracion();
        var cliente = new ClienteEntity(idIntervinientesParaCrear, configuracion, "test-user");
        
        // Usar reflection para establecer IdClientes ya que es privado
        var idClientesProperty = typeof(ClienteEntity).GetProperty("IdClientes", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance);
        if (idClientesProperty != null)
        {
            var setter = idClientesProperty.GetSetMethod(nonPublic: true);
            setter?.Invoke(cliente, new object[] { idCliente });
        }
        
        // Si se necesita IdIntervinientes como Guid.Empty, establecerlo usando reflection
        if (idIntervinientes.HasValue && idIntervinientes.Value == Guid.Empty)
        {
            var idIntervinientesProperty = typeof(ClienteEntity).GetProperty("IdIntervinientes", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance);
            if (idIntervinientesProperty != null)
            {
                var setter = idIntervinientesProperty.GetSetMethod(nonPublic: true);
                setter?.Invoke(cliente, new object[] { Guid.Empty });
            }
        }
        
        return cliente;
    }

    private static Interviniente CrearInterviniente(Guid idInterviniente, string? direccion = null, string? correo = null)
    {
        var datosInterviniente = new DatosInterviniente(
            IdCompania: Guid.NewGuid(),
            IdCatTipoIdentificacion: "CED",
            NumeroIdentificacion: "1234567890",
            Nombres: "Juan",
            Apellidos: "Pérez",
            IdCatProvincia: "PICHINCHA",
            IdCatCiudad: "QUITO",
            Direccion: direccion ?? "Calle Principal 123",
            CorreoElectronico: correo ?? "test@test.com");
        
        var interviniente = new Interviniente(datosInterviniente, "test-user");
        
        // Usar reflection para establecer IdIntervinientes ya que es privado
        var idIntervinientesProperty = typeof(Interviniente).GetProperty("IdIntervinientes", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance);
        if (idIntervinientesProperty != null)
        {
            var setter = idIntervinientesProperty.GetSetMethod(nonPublic: true);
            setter?.Invoke(interviniente, new object[] { idInterviniente });
        }
        
        return interviniente;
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
                null,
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
                null,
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
                null,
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
                null,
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
            .ReturnsAsync((ClienteEntity?)null);

        var resultado = await DatosBienesEnriquecerHelper.ObtenerDatosBienesAsync(
            venta,
            _mockContactoRepositorio.Object,
            _mockClienteRepositorio.Object,
            _mockIntervinienteRepositorio.Object,
                (_, _) => Task.FromResult<Guid?>(Guid.NewGuid()),
                null,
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
                null,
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
                null,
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
                null,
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
                null,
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
                null,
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
                null,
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
                null,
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
                null,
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
                null,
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
                null,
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
                null,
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
                null,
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
        
        // Crear contacto con valores válidos primero (la entidad requiere nombres y apellidos)
        var configuracion = new Contacto.ContactoConfiguracion
        {
            IdCatTipoContacto = idTipoContactoRepresentanteLegal.ToString(),
            Identificacion = "1234567890",
            Nombres = "ValorTemporal",
            Apellidos = "ValorTemporal",
            Correo = "test@test.com",
            Telefonos = "0987654321",
            IdAffinity = null
        };
        var contactoSinNombres = new Contacto(idClienteContratante, configuracion, "test-user");
        
        // Usar reflection para establecer nombres y apellidos vacíos después de la creación
        var nombresProperty = typeof(Contacto).GetProperty("Nombres", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance);
        var apellidosProperty = typeof(Contacto).GetProperty("Apellidos", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance);
        
        if (nombresProperty != null)
        {
            var setter = nombresProperty.GetSetMethod(nonPublic: true);
            setter?.Invoke(contactoSinNombres, new object[] { "" });
        }
        
        if (apellidosProperty != null)
        {
            var setter = apellidosProperty.GetSetMethod(nonPublic: true);
            setter?.Invoke(contactoSinNombres, new object[] { "" });
        }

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
                null,
                _mockLoggerEventGrid.Object,
                CancellationToken.None);

        Assert.Null(resultado.AseguradoNombresCompletos);
        Assert.Equal("test@test.com", resultado.AseguradoEmail);
        Assert.Equal("0987654321", resultado.AseguradoTelefono);
    }

    #endregion
}
