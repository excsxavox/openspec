using Microsoft.EntityFrameworkCore;
using Moq;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Cliente.Dominio.Entidades;
using SaludSa.Ventas.Core.Cliente.Dominio.Repositorios;
using SaludSa.Ventas.Infraestructura.DbContext;
using SaludSa.Ventas.Infraestructura.Repositorios;

namespace SaludSa.Ventas.Infraestructura.PruebasUnitarias.Repositorios;

/// <summary>
/// Pruebas unitarias para <see cref="ClienteRepositorio"/> (filtros y consultas).
/// </summary>
public class ClienteRepositorioPruebasUnitarias
{
    private static VentasDbContext CrearContextoInMemory()
    {
        var options = new DbContextOptionsBuilder<VentasDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;
        return new VentasDbContext(options);
    }

    /// <summary>
    /// Crea y agrega un interviniente y un cliente activos con datos para filtros.
    /// </summary>
    private static (Interviniente Interviniente, Cliente Cliente) AgregarClienteConInterviniente(
        VentasDbContext contexto,
        Guid idCompania,
        string nombres = "Juan",
        string apellidos = "Pérez García",
        string numeroIdentificacion = "1234567890",
        string? idCatGenero = "M",
        string? idCatProvinciaResidencia = "PICH",
        string? idCatCiudadResidencia = "UIO")
    {
        var datosInv = new DatosInterviniente(
            IdCompania: idCompania,
            IdCatTipoIdentificacion: "CED",
            NumeroIdentificacion: numeroIdentificacion,
            Nombres: nombres,
            Apellidos: apellidos,
            IdCatProvincia: idCatProvinciaResidencia,
            IdCatCiudad: idCatCiudadResidencia,
            Direccion: "Calle Test 123",
            RazonSocial: null,
            NombreComercial: null,
            GiroNegocio: null,
            Telefono: null,
            CorreoElectronico: null,
            Celular: null,
            IdAffinity: null);

        var interviniente = new Interviniente(datosInv, "test");
        contexto.Intervinientes.Add(interviniente);

        var configCliente = new Cliente.ClienteConfiguracion
        {
            IdCatGenero = idCatGenero,
            IdCatEstadoCivil = "SOLTERO",
            IdCatProvinciaResidencia = idCatProvinciaResidencia,
            IdCatCiudadResidencia = idCatCiudadResidencia
        };
        var cliente = new Cliente(interviniente.IdIntervinientes, configCliente, "test");
        contexto.Clientes.Add(cliente);

        contexto.SaveChanges();
        return (interviniente, cliente);
    }

    [Fact]
    public void Constructor_ConContextoNull_DeberiaLanzarArgumentNullException()
    {
        var logger = new Mock<ILoggerPort>().Object;
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ClienteRepositorio(null!, logger));
        Assert.Equal("contexto", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConLoggerNull_DeberiaLanzarArgumentNullException()
    {
        using var contexto = CrearContextoInMemory();
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ClienteRepositorio(contexto, null!));
        Assert.Equal("loggerEventGrid", ex.ParamName);
    }

    [Fact]
    public async Task ConsultarTodosAsync_SinFiltros_DeberiaRetornarSoloClientesActivos()
    {
        using var contexto = CrearContextoInMemory();
        var idCompania = Guid.NewGuid();
        AgregarClienteConInterviniente(contexto, idCompania);

        var logger = new Mock<ILoggerPort>().Object;
        var repositorio = new ClienteRepositorio(contexto, logger);
        var filtros = new ConsultarClientesFiltros();

        var resultado = await repositorio.ConsultarTodosAsync(filtros);

        Assert.NotNull(resultado);
        Assert.Single(resultado);
        Assert.True(resultado[0].Activo);
    }

    [Fact]
    public async Task ConsultarTodosAsync_ConIdInterviniente_DeberiaFiltrarPorInterviniente()
    {
        using var contexto = CrearContextoInMemory();
        var idCompania = Guid.NewGuid();
        var (interviniente, cliente) = AgregarClienteConInterviniente(contexto, idCompania);

        var logger = new Mock<ILoggerPort>().Object;
        var repositorio = new ClienteRepositorio(contexto, logger);
        var filtros = new ConsultarClientesFiltros(IdInterviniente: interviniente.IdIntervinientes);

        var resultado = await repositorio.ConsultarTodosAsync(filtros);

        Assert.NotNull(resultado);
        Assert.Single(resultado);
        Assert.Equal(cliente.IdClientes, resultado[0].IdClientes);
        Assert.Equal(interviniente.IdIntervinientes, resultado[0].IdIntervinientes);
    }

    [Fact]
    public async Task ConsultarTodosAsync_ConIdIntervinienteInexistente_DeberiaRetornarListaVacia()
    {
        using var contexto = CrearContextoInMemory();
        var idCompania = Guid.NewGuid();
        AgregarClienteConInterviniente(contexto, idCompania);

        var logger = new Mock<ILoggerPort>().Object;
        var repositorio = new ClienteRepositorio(contexto, logger);
        var filtros = new ConsultarClientesFiltros(IdInterviniente: Guid.NewGuid());

        var resultado = await repositorio.ConsultarTodosAsync(filtros);

        Assert.NotNull(resultado);
        Assert.Empty(resultado);
    }

    [Fact]
    public async Task ConsultarTodosAsync_ConIdCompania_DeberiaFiltrarPorCompaniaYIntervinienteActivo()
    {
        using var contexto = CrearContextoInMemory();
        var idCompania = Guid.NewGuid();
        var (_, cliente) = AgregarClienteConInterviniente(contexto, idCompania);

        var logger = new Mock<ILoggerPort>().Object;
        var repositorio = new ClienteRepositorio(contexto, logger);
        var filtros = new ConsultarClientesFiltros(IdCompania: idCompania);

        var resultado = await repositorio.ConsultarTodosAsync(filtros);

        Assert.NotNull(resultado);
        Assert.Single(resultado);
        Assert.Equal(cliente.IdClientes, resultado[0].IdClientes);
    }

    [Fact]
    public async Task ConsultarTodosAsync_ConIdCatGenero_DeberiaFiltrarPorGenero()
    {
        using var contexto = CrearContextoInMemory();
        var idCompania = Guid.NewGuid();
        var (_, cliente) = AgregarClienteConInterviniente(contexto, idCompania, idCatGenero: "M");

        var logger = new Mock<ILoggerPort>().Object;
        var repositorio = new ClienteRepositorio(contexto, logger);
        var filtros = new ConsultarClientesFiltros(IdCatGenero: "M");

        var resultado = await repositorio.ConsultarTodosAsync(filtros);

        Assert.NotNull(resultado);
        Assert.Single(resultado);
        Assert.Equal("M", resultado[0].IdCatGenero);
    }

    [Fact]
    public async Task ConsultarTodosAsync_ConIdCatGeneroDistinto_DeberiaRetornarListaVacia()
    {
        using var contexto = CrearContextoInMemory();
        var idCompania = Guid.NewGuid();
        AgregarClienteConInterviniente(contexto, idCompania, idCatGenero: "M");

        var logger = new Mock<ILoggerPort>().Object;
        var repositorio = new ClienteRepositorio(contexto, logger);
        var filtros = new ConsultarClientesFiltros(IdCatGenero: "F");

        var resultado = await repositorio.ConsultarTodosAsync(filtros);

        Assert.NotNull(resultado);
        Assert.Empty(resultado);
    }

    [Fact]
    public async Task ConsultarTodosAsync_ConNombresApellidos_DeberiaFiltrarPorTextoEnNombresOApellidos()
    {
        using var contexto = CrearContextoInMemory();
        var idCompania = Guid.NewGuid();
        AgregarClienteConInterviniente(contexto, idCompania, nombres: "Juan", apellidos: "Pérez García");

        var logger = new Mock<ILoggerPort>().Object;
        var repositorio = new ClienteRepositorio(contexto, logger);
        var filtros = new ConsultarClientesFiltros(
            IdCompania: idCompania,
            NombresApellidos: "Pérez");

        var resultado = await repositorio.ConsultarTodosAsync(filtros);

        Assert.NotNull(resultado);
        Assert.Single(resultado);
    }

    [Fact]
    public async Task ConsultarTodosAsync_ConNumeroIdentificacion_DeberiaFiltrarPorIdentificacion()
    {
        using var contexto = CrearContextoInMemory();
        var idCompania = Guid.NewGuid();
        AgregarClienteConInterviniente(contexto, idCompania, numeroIdentificacion: "1234567890");

        var logger = new Mock<ILoggerPort>().Object;
        var repositorio = new ClienteRepositorio(contexto, logger);
        var filtros = new ConsultarClientesFiltros(
            IdCompania: idCompania,
            NumeroIdentificacion: "123456");

        var resultado = await repositorio.ConsultarTodosAsync(filtros);

        Assert.NotNull(resultado);
        Assert.Single(resultado);
    }

    [Fact]
    public async Task ConsultarTodosAsync_ConIdCatProvinciaResidencia_DeberiaFiltrarPorProvincia()
    {
        using var contexto = CrearContextoInMemory();
        var idCompania = Guid.NewGuid();
        AgregarClienteConInterviniente(contexto, idCompania, idCatProvinciaResidencia: "PICH", idCatCiudadResidencia: "UIO");

        var logger = new Mock<ILoggerPort>().Object;
        var repositorio = new ClienteRepositorio(contexto, logger);
        var filtros = new ConsultarClientesFiltros(IdCatProvinciaResidencia: "PICH");

        var resultado = await repositorio.ConsultarTodosAsync(filtros);

        Assert.NotNull(resultado);
        Assert.Single(resultado);
        Assert.Equal("PICH", resultado[0].IdCatProvinciaResidencia);
    }

    [Fact]
    public async Task ConsultarTodosAsync_ConIdCatCiudadResidencia_DeberiaFiltrarPorCiudad()
    {
        using var contexto = CrearContextoInMemory();
        var idCompania = Guid.NewGuid();
        AgregarClienteConInterviniente(contexto, idCompania, idCatCiudadResidencia: "UIO");

        var logger = new Mock<ILoggerPort>().Object;
        var repositorio = new ClienteRepositorio(contexto, logger);
        var filtros = new ConsultarClientesFiltros(IdCatCiudadResidencia: "UIO");

        var resultado = await repositorio.ConsultarTodosAsync(filtros);

        Assert.NotNull(resultado);
        Assert.Single(resultado);
        Assert.Equal("UIO", resultado[0].IdCatCiudadResidencia);
    }

    [Fact]
    public async Task ConsultarAsync_ConPaginacion_DeberiaRetornarTotalYPagina()
    {
        using var contexto = CrearContextoInMemory();
        var idCompania = Guid.NewGuid();
        AgregarClienteConInterviniente(contexto, idCompania);

        var logger = new Mock<ILoggerPort>().Object;
        var repositorio = new ClienteRepositorio(contexto, logger);
        var filtros = new ConsultarClientesFiltros();

        var (datos, totalRegistros) = await repositorio.ConsultarAsync(filtros, pagina: 1, tamanoPagina: 10);

        Assert.NotNull(datos);
        Assert.Single(datos);
        Assert.Equal(1, totalRegistros);
    }

    [Fact]
    public async Task ConsultarAsync_ConBusquedaGeneral_DeberiaFiltrarPorTextoEnVariosCampos()
    {
        using var contexto = CrearContextoInMemory();
        var idCompania = Guid.NewGuid();
        AgregarClienteConInterviniente(contexto, idCompania, nombres: "María", apellidos: "López", numeroIdentificacion: "9876543210");

        var logger = new Mock<ILoggerPort>().Object;
        var repositorio = new ClienteRepositorio(contexto, logger);
        var filtros = new ConsultarClientesFiltros(IdCompania: idCompania, Busqueda: "María");

        var resultado = await repositorio.ConsultarTodosAsync(filtros);

        Assert.NotNull(resultado);
        Assert.Single(resultado);
    }
}
