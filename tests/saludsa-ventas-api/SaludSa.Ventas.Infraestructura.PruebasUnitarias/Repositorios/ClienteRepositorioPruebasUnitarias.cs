using System.Reflection;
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

    #region ConsultarConIntervinienteAsync

    [Fact]
    public async Task ConsultarConIntervinienteAsync_ConPaginacion_DeberiaRetornarClientesConInterviniente()
    {
        using var contexto = CrearContextoInMemory();
        var idCompania = Guid.NewGuid();
        var (interviniente, cliente) = AgregarClienteConInterviniente(contexto, idCompania);

        var logger = new Mock<ILoggerPort>().Object;
        var repositorio = new ClienteRepositorio(contexto, logger);
        var filtros = new ConsultarClientesFiltros(IdCompania: idCompania);

        var (datos, totalRegistros) = await repositorio.ConsultarConIntervinienteAsync(filtros, pagina: 1, tamanoPagina: 10);

        Assert.NotNull(datos);
        Assert.Single(datos);
        Assert.Equal(1, totalRegistros);
        Assert.NotNull(datos[0].Interviniente);
        Assert.Equal(interviniente.IdIntervinientes, datos[0].Interviniente.IdIntervinientes);
    }

    [Fact]
    public async Task ConsultarConIntervinienteAsync_ConFiltroNombre_DeberiaFiltrarYRetornarConInterviniente()
    {
        using var contexto = CrearContextoInMemory();
        var idCompania = Guid.NewGuid();
        var (_, cliente) = AgregarClienteConInterviniente(contexto, idCompania, nombres: "Carlos", apellidos: "Méndez");

        var logger = new Mock<ILoggerPort>().Object;
        var repositorio = new ClienteRepositorio(contexto, logger);
        var filtros = new ConsultarClientesFiltros(IdCompania: idCompania, NombresApellidos: "Carlos");

        var (datos, totalRegistros) = await repositorio.ConsultarConIntervinienteAsync(filtros, pagina: 1, tamanoPagina: 10);

        Assert.NotNull(datos);
        Assert.Single(datos);
        Assert.Equal(1, totalRegistros);
        Assert.NotNull(datos[0].Interviniente);
    }

    #endregion

    #region ConsultarTodosConIntervinienteAsync

    [Fact]
    public async Task ConsultarTodosConIntervinienteAsync_SinFiltros_DeberiaRetornarTodosConInterviniente()
    {
        using var contexto = CrearContextoInMemory();
        var idCompania = Guid.NewGuid();
        var (interviniente, cliente) = AgregarClienteConInterviniente(contexto, idCompania);

        var logger = new Mock<ILoggerPort>().Object;
        var repositorio = new ClienteRepositorio(contexto, logger);
        var filtros = new ConsultarClientesFiltros();

        var resultado = await repositorio.ConsultarTodosConIntervinienteAsync(filtros);

        Assert.NotNull(resultado);
        Assert.Single(resultado);
        Assert.NotNull(resultado[0].Interviniente);
        Assert.Equal(interviniente.IdIntervinientes, resultado[0].Interviniente.IdIntervinientes);
    }

    [Fact]
    public async Task ConsultarTodosConIntervinienteAsync_ConIdInterviniente_DeberiaFiltrarYRetornarConInterviniente()
    {
        using var contexto = CrearContextoInMemory();
        var idCompania = Guid.NewGuid();
        var (interviniente, cliente) = AgregarClienteConInterviniente(contexto, idCompania);

        var logger = new Mock<ILoggerPort>().Object;
        var repositorio = new ClienteRepositorio(contexto, logger);
        var filtros = new ConsultarClientesFiltros(IdInterviniente: interviniente.IdIntervinientes);

        var resultado = await repositorio.ConsultarTodosConIntervinienteAsync(filtros);

        Assert.NotNull(resultado);
        Assert.Single(resultado);
        Assert.Equal(cliente.IdClientes, resultado[0].IdClientes);
        Assert.NotNull(resultado[0].Interviniente);
    }

    #endregion

    #region ObtenerPorIdAsync

    [Fact]
    public async Task ObtenerPorIdAsync_ConIdExistente_DeberiaRetornarCliente()
    {
        using var contexto = CrearContextoInMemory();
        var idCompania = Guid.NewGuid();
        var (_, cliente) = AgregarClienteConInterviniente(contexto, idCompania);

        var logger = new Mock<ILoggerPort>().Object;
        var repositorio = new ClienteRepositorio(contexto, logger);

        var resultado = await repositorio.ObtenerPorIdAsync(cliente.IdClientes);

        Assert.NotNull(resultado);
        Assert.Equal(cliente.IdClientes, resultado.IdClientes);
        Assert.True(resultado.Activo);
    }

    [Fact]
    public async Task ObtenerPorIdAsync_ConIdInexistente_DeberiaRetornarNull()
    {
        using var contexto = CrearContextoInMemory();
        var logger = new Mock<ILoggerPort>().Object;
        var repositorio = new ClienteRepositorio(contexto, logger);

        var resultado = await repositorio.ObtenerPorIdAsync(Guid.NewGuid());

        Assert.Null(resultado);
    }

    #endregion

    #region ObtenerPorIdConTrackingAsync

    [Fact]
    public async Task ObtenerPorIdConTrackingAsync_ConIdExistente_DeberiaRetornarClienteConTracking()
    {
        using var contexto = CrearContextoInMemory();
        var idCompania = Guid.NewGuid();
        var (_, cliente) = AgregarClienteConInterviniente(contexto, idCompania);

        var logger = new Mock<ILoggerPort>().Object;
        var repositorio = new ClienteRepositorio(contexto, logger);

        var resultado = await repositorio.ObtenerPorIdConTrackingAsync(cliente.IdClientes);

        Assert.NotNull(resultado);
        Assert.Equal(cliente.IdClientes, resultado.IdClientes);
        Assert.True(resultado.Activo);
    }

    [Fact]
    public async Task ObtenerPorIdConTrackingAsync_ConIdInexistente_DeberiaRetornarNull()
    {
        using var contexto = CrearContextoInMemory();
        var logger = new Mock<ILoggerPort>().Object;
        var repositorio = new ClienteRepositorio(contexto, logger);

        var resultado = await repositorio.ObtenerPorIdConTrackingAsync(Guid.NewGuid());

        Assert.Null(resultado);
    }

    #endregion

    #region ObtenerPorIdIntervinienteAsync

    [Fact]
    public async Task ObtenerPorIdIntervinienteAsync_ConIdIntervinienteExistente_DeberiaRetornarCliente()
    {
        using var contexto = CrearContextoInMemory();
        var idCompania = Guid.NewGuid();
        var (interviniente, cliente) = AgregarClienteConInterviniente(contexto, idCompania);

        var logger = new Mock<ILoggerPort>().Object;
        var repositorio = new ClienteRepositorio(contexto, logger);

        var resultado = await repositorio.ObtenerPorIdIntervinienteAsync(interviniente.IdIntervinientes);

        Assert.NotNull(resultado);
        Assert.Equal(cliente.IdClientes, resultado.IdClientes);
        Assert.Equal(interviniente.IdIntervinientes, resultado.IdIntervinientes);
        Assert.True(resultado.Activo);
    }

    [Fact]
    public async Task ObtenerPorIdIntervinienteAsync_ConIdIntervinienteInexistente_DeberiaRetornarNull()
    {
        using var contexto = CrearContextoInMemory();
        var logger = new Mock<ILoggerPort>().Object;
        var repositorio = new ClienteRepositorio(contexto, logger);

        var resultado = await repositorio.ObtenerPorIdIntervinienteAsync(Guid.NewGuid());

        Assert.Null(resultado);
    }

    #endregion

    #region ObtenerPorIdsConIntervinienteAsync

    [Fact]
    public async Task ObtenerPorIdsConIntervinienteAsync_ConIdsExistentes_DeberiaRetornarClientesConInterviniente()
    {
        using var contexto = CrearContextoInMemory();
        var idCompania = Guid.NewGuid();
        var (interviniente1, cliente1) = AgregarClienteConInterviniente(contexto, idCompania, nombres: "Cliente1");
        var (interviniente2, cliente2) = AgregarClienteConInterviniente(contexto, idCompania, nombres: "Cliente2");

        var logger = new Mock<ILoggerPort>().Object;
        var repositorio = new ClienteRepositorio(contexto, logger);
        var ids = new[] { cliente1.IdClientes, cliente2.IdClientes };

        var resultado = await repositorio.ObtenerPorIdsConIntervinienteAsync(ids);

        Assert.NotNull(resultado);
        Assert.Equal(2, resultado.Count);
        Assert.All(resultado, c => Assert.NotNull(c.Interviniente));
        Assert.Contains(resultado, c => c.IdClientes == cliente1.IdClientes);
        Assert.Contains(resultado, c => c.IdClientes == cliente2.IdClientes);
    }

    [Fact]
    public async Task ObtenerPorIdsConIntervinienteAsync_ConListaVacia_DeberiaRetornarListaVacia()
    {
        using var contexto = CrearContextoInMemory();
        var logger = new Mock<ILoggerPort>().Object;
        var repositorio = new ClienteRepositorio(contexto, logger);

        var resultado = await repositorio.ObtenerPorIdsConIntervinienteAsync(Array.Empty<Guid>());

        Assert.NotNull(resultado);
        Assert.Empty(resultado);
    }

    [Fact]
    public async Task ObtenerPorIdsConIntervinienteAsync_ConIdsInexistentes_DeberiaRetornarListaVacia()
    {
        using var contexto = CrearContextoInMemory();
        var logger = new Mock<ILoggerPort>().Object;
        var repositorio = new ClienteRepositorio(contexto, logger);
        var ids = new[] { Guid.NewGuid(), Guid.NewGuid() };

        var resultado = await repositorio.ObtenerPorIdsConIntervinienteAsync(ids);

        Assert.NotNull(resultado);
        Assert.Empty(resultado);
    }

    #endregion

    #region CrearAsync

    [Fact]
    public async Task CrearAsync_ConClienteValido_DeberiaCrearYRetornarCliente()
    {
        using var contexto = CrearContextoInMemory();
        var idCompania = Guid.NewGuid();

        // Create only the Interviniente (without a Cliente) so CrearAsync can create the first Cliente
        // for this Interviniente. AgregarClienteConInterviniente creates both, which causes a
        // one-to-one relationship conflict when trying to add a second Cliente.
        var datosInv = new DatosInterviniente(
            IdCompania: idCompania,
            IdCatTipoIdentificacion: "CED",
            NumeroIdentificacion: "9999999999",
            Nombres: "NuevoCliente",
            Apellidos: "Test",
            IdCatProvincia: "GUAY",
            IdCatCiudad: "GYE",
            Direccion: "Calle Test 456");
        var interviniente = new Interviniente(datosInv, "test");
        contexto.Intervinientes.Add(interviniente);
        contexto.SaveChanges();

        var logger = new Mock<ILoggerPort>().Object;
        var repositorio = new ClienteRepositorio(contexto, logger);

        var configCliente = new Cliente.ClienteConfiguracion
        {
            IdCatGenero = "F",
            IdCatEstadoCivil = "CASADO",
            IdCatProvinciaResidencia = "GUAY",
            IdCatCiudadResidencia = "GYE"
        };
        var nuevoCliente = new Cliente(interviniente.IdIntervinientes, configCliente, "test");

        var resultado = await repositorio.CrearAsync(nuevoCliente);

        Assert.NotNull(resultado);
        Assert.Equal(nuevoCliente.IdClientes, resultado.IdClientes);
        Assert.Equal(interviniente.IdIntervinientes, resultado.IdIntervinientes);

        var clienteEnDb = await contexto.Clientes.FindAsync(resultado.IdClientes);
        Assert.NotNull(clienteEnDb);
        Assert.Equal("F", clienteEnDb.IdCatGenero);
    }

    #endregion

    #region ActualizarAsync

    [Fact]
    public async Task ActualizarAsync_ConClienteModificado_DeberiaActualizarYRetornarCliente()
    {
        using var contexto = CrearContextoInMemory();
        var idCompania = Guid.NewGuid();
        var (interviniente, cliente) = AgregarClienteConInterviniente(contexto, idCompania);

        var logger = new Mock<ILoggerPort>().Object;
        var repositorio = new ClienteRepositorio(contexto, logger);

        var clienteConTracking = await repositorio.ObtenerPorIdConTrackingAsync(cliente.IdClientes);
        Assert.NotNull(clienteConTracking);

        var configActualizada = new Cliente.ClienteConfiguracion
        {
            IdCatGenero = "F",
            IdCatEstadoCivil = "CASADO",
            IdCatProvinciaResidencia = "GUAY",
            IdCatCiudadResidencia = "GYE"
        };
        clienteConTracking.Actualizar(configActualizada, "test");

        var resultado = await repositorio.ActualizarAsync(clienteConTracking);

        Assert.NotNull(resultado);
        Assert.Equal(cliente.IdClientes, resultado.IdClientes);

        var clienteActualizado = await contexto.Clientes.FindAsync(cliente.IdClientes);
        Assert.NotNull(clienteActualizado);
        Assert.Equal("F", clienteActualizado.IdCatGenero);
    }

    #endregion
}
