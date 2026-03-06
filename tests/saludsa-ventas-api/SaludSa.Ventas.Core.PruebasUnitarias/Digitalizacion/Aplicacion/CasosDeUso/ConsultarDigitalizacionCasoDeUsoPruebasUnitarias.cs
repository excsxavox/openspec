using Moq;
using SaludSa.Compartido.Aplicacion.Contratos;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Puertos;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Servicios;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas;
using SaludSa.Ventas.Core.Certificado.Dominio.Repositorios;
using SaludSa.Ventas.Core.Certificado.Dominio.Servicios;
using SaludSa.Ventas.Core.Cliente.Dominio.Repositorios;
using SaludSa.Ventas.Core.Digitalizacion.Aplicacion.CasosDeUso;
using SaludSa.Ventas.Core.Digitalizacion.Aplicacion.Contratos;

namespace SaludSa.Ventas.Core.PruebasUnitarias.Digitalizacion.Aplicacion.CasosDeUso;

/// <summary>
/// Pruebas unitarias exhaustivas para <see cref="ConsultarDigitalizacionCasoDeUso"/>.
/// Cubre todos los flujos: resolución de clientes, vendedores, lugares, productos, estados, documentos,
/// enriquecimiento de ventas, agrupación de duplicados, manejo de excepciones y casos de prueba vacíos.
/// </summary>
public class ConsultarDigitalizacionCasoDeUsoPruebasUnitarias
{
    private readonly Mock<IConsultarVentasConClienteCasoDeUso> _mockConsultarVentas;
    private readonly Mock<IIntervinienteRepositorio> _mockIntervinienteRepositorio;
    private readonly Mock<IClienteRepositorio> _mockClienteRepositorio;
    private readonly Mock<IDocumentoRepositorio> _mockDocumentoRepositorio;
    private readonly Mock<IConversionCodigosAffinityServicio> _mockConversionCodigosAffinityServicio;
    private readonly Mock<IServicioUsuarios> _mockServicioUsuarios;
    private readonly Mock<IServicioCatalogos> _mockServicioCatalogos;
    private readonly Mock<IServicioEstadoContratoResumido> _mockServicioEstadoContratoResumido;
    private readonly Mock<ILoggerPort> _mockLogger;

    public ConsultarDigitalizacionCasoDeUsoPruebasUnitarias()
    {
        _mockConsultarVentas = new Mock<IConsultarVentasConClienteCasoDeUso>();
        _mockIntervinienteRepositorio = new Mock<IIntervinienteRepositorio>();
        _mockClienteRepositorio = new Mock<IClienteRepositorio>();
        _mockDocumentoRepositorio = new Mock<IDocumentoRepositorio>();
        _mockConversionCodigosAffinityServicio = new Mock<IConversionCodigosAffinityServicio>();
        _mockServicioUsuarios = new Mock<IServicioUsuarios>();
        _mockServicioCatalogos = new Mock<IServicioCatalogos>();
        _mockServicioEstadoContratoResumido = new Mock<IServicioEstadoContratoResumido>();
        _mockLogger = new Mock<ILoggerPort>();
    }

    private ConsultarDigitalizacionCasoDeUso CrearCasoDeUso()
    {
        return new ConsultarDigitalizacionCasoDeUso(
            _mockConsultarVentas.Object,
            _mockIntervinienteRepositorio.Object,
            _mockClienteRepositorio.Object,
            _mockDocumentoRepositorio.Object,
            _mockConversionCodigosAffinityServicio.Object,
            _mockServicioUsuarios.Object,
            _mockServicioCatalogos.Object,
            _mockServicioEstadoContratoResumido.Object,
            _mockLogger.Object);
    }

    #region Flujos Principales

    /// <summary>
    /// Flujo principal sin filtros (respuesta vacía esperada).
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_SinFiltros_DebeRetornarRespuestaVacia()
    {
        _mockConsultarVentas
            .Setup(x => x.EjecutarAsync(
                It.IsAny<ConsultarVentasRequest>(),
                It.IsAny<Guid?>(),
                It.IsAny<int?>(),
                It.IsAny<int?>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(RespuestaConsultaRepositorio<VentaConClienteDto>.ConPaginacion(
                new List<VentaConClienteDto>(), 0, 1, 10));

        _mockDocumentoRepositorio
            .Setup(x => x.ObtenerPorIdsVentasAsync(It.IsAny<List<Guid>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<Guid, List<Documento>>());

        var solicitud = new ConsultarDigitalizacionSolicitud();
        var casoDeUso = CrearCasoDeUso();

        var resultado = await casoDeUso.EjecutarAsync(solicitud, null, 1, 10);

        Assert.NotNull(resultado);
        Assert.Empty(resultado.Datos);
        Assert.Equal(0, resultado.TotalRegistros);
    }

    /// <summary>
    /// Flujo principal con ventas retornadas desde el repositorio.
    /// Verifica que se enriquecen correctamente con documentos y se agrupan por IdVentas.
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_ConVentasRetornadas_DebeEnriquecerYAgrupar()
    {
        var idVenta1 = Guid.NewGuid();
        var idVenta2 = Guid.NewGuid();
        var idCliente1 = Guid.NewGuid();

        var venta1 = new VentaConClienteDto { IdVentas = idVenta1, IdCliente = idCliente1, NumeroCertificado = null };
        var venta2 = new VentaConClienteDto { IdVentas = idVenta2, IdCliente = idCliente1, NumeroCertificado = null };

        _mockConsultarVentas
            .Setup(x => x.EjecutarAsync(
                It.IsAny<ConsultarVentasRequest>(),
                It.IsAny<Guid?>(),
                It.IsAny<int?>(),
                It.IsAny<int?>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(RespuestaConsultaRepositorio<VentaConClienteDto>.ConPaginacion(
                new List<VentaConClienteDto> { venta1, venta2 }, 2, 1, 10));

        var documento1 = new Documento 
        { 
            IdVentas = idVenta1, 
            NumeroCertificado = "CERT-001", 
            IdCatTipoDocumento = "DIGITALIZACION",
            CodigoDigitalizacion = "DIG-001"
        };

        var documento2 = new Documento 
        { 
            IdVentas = idVenta2, 
            NumeroCertificado = "CERT-002",
            IdCatTipoDocumento = "CERTIFICADO",
            CodigoDigitalizacion = null
        };

        _mockDocumentoRepositorio
            .Setup(x => x.ObtenerPorIdsVentasAsync(
                It.Is<List<Guid>>(l => l.Contains(idVenta1) && l.Contains(idVenta2)),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<Guid, List<Documento>>
            {
                { idVenta1, new List<Documento> { documento1 } },
                { idVenta2, new List<Documento> { documento2 } }
            });

        _mockServicioEstadoContratoResumido
            .Setup(x => x.ObtenerEstadosResumidoPorIdsEstadoContratoAsync(
                It.IsAny<List<string>>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<string, (string Codigo, string Descripcion)>());

        var solicitud = new ConsultarDigitalizacionSolicitud();
        var casoDeUso = CrearCasoDeUso();

        var resultado = await casoDeUso.EjecutarAsync(solicitud, null, 1, 10);

        Assert.NotNull(resultado.Datos);
        Assert.Equal(2, resultado.Datos.Count);
        Assert.Equal("CERT-001", resultado.Datos[0].NumeroCertificado);
        Assert.Equal("CERT-002", resultado.Datos[1].NumeroCertificado);
        Assert.Equal(1, resultado.Datos[0].CantidadDocumentos);
        Assert.Equal(0, resultado.Datos[1].CantidadDocumentos);
    }

    /// <summary>
    /// Verifica que se eliminan duplicados al agrupar por IdVentas.
    /// Cuando el repositorio retorna dos registros con el mismo IdVentas, solo debe retornarse uno.
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_ConDuplicadosPorIdVentas_DebeRetornarSinDuplicados()
    {
        var idVenta = Guid.NewGuid();
        var idCliente = Guid.NewGuid();

        var venta1 = new VentaConClienteDto { IdVentas = idVenta, IdCliente = idCliente };
        var venta2 = new VentaConClienteDto { IdVentas = idVenta, IdCliente = idCliente };

        _mockConsultarVentas
            .Setup(x => x.EjecutarAsync(
                It.IsAny<ConsultarVentasRequest>(),
                It.IsAny<Guid?>(),
                It.IsAny<int?>(),
                It.IsAny<int?>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(RespuestaConsultaRepositorio<VentaConClienteDto>.ConPaginacion(
                new List<VentaConClienteDto> { venta1, venta2 }, 2, 1, 10));

        _mockDocumentoRepositorio
            .Setup(x => x.ObtenerPorIdsVentasAsync(It.IsAny<List<Guid>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<Guid, List<Documento>> { { idVenta, new List<Documento>() } });

        _mockServicioEstadoContratoResumido
            .Setup(x => x.ObtenerEstadosResumidoPorIdsEstadoContratoAsync(
                It.IsAny<List<string>>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<string, (string Codigo, string Descripcion)>());

        var solicitud = new ConsultarDigitalizacionSolicitud();
        var casoDeUso = CrearCasoDeUso();

        var resultado = await casoDeUso.EjecutarAsync(solicitud, null, 1, 10);

        Assert.Single(resultado.Datos);
        Assert.Equal(idVenta, resultado.Datos[0].IdVentas);
        Assert.Equal(2, resultado.TotalRegistros); // TotalRegistros preserva el valor original
    }

    #endregion

    #region Filtro por Identificación Titular

    /// <summary>
    /// Flujo de resolución de clientes por identificación del titular.
    /// Busca intervinientes y luego clientes activos asociados.
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_ConIdentificacionTitular_DebeResolverIdsClientes()
    {
        var idInterviniente1 = Guid.NewGuid();
        var idInterviniente2 = Guid.NewGuid();
        var idCliente1 = Guid.NewGuid();
        var idCliente2 = Guid.NewGuid();

        var intervinientes = new List<dynamic>
        {
            new { IdIntervinientes = idInterviniente1, Activo = true },
            new { IdIntervinientes = idInterviniente2, Activo = true }
        };

        var clientes1 = new List<dynamic>
        {
            new { IdClientes = idCliente1, Activo = true },
            new { IdClientes = idCliente2, Activo = true }
        };

        var clientes2 = new List<dynamic>
        {
            new { IdClientes = idCliente1, Activo = true }
        };

        _mockIntervinienteRepositorio
            .Setup(x => x.ConsultarTodosAsync(
                It.Is<ConsultarIntervinientesFiltros>(f => f.NumeroIdentificacion == "1234567890"),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(intervinientes.Cast<Interviniente>().ToList());

        _mockClienteRepositorio
            .Setup(x => x.ConsultarTodosAsync(
                It.Is<ConsultarClientesFiltros>(f => f.IdInterviniente == idInterviniente1),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(clientes1.Cast<Cliente>().ToList());

        _mockClienteRepositorio
            .Setup(x => x.ConsultarTodosAsync(
                It.Is<ConsultarClientesFiltros>(f => f.IdInterviniente == idInterviniente2),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(clientes2.Cast<Cliente>().ToList());

        ConsultarVentasRequest? capturedRequest = null;
        _mockConsultarVentas
            .Setup(x => x.EjecutarAsync(
                It.IsAny<ConsultarVentasRequest>(),
                It.IsAny<Guid?>(),
                It.IsAny<int?>(),
                It.IsAny<int?>(),
                It.IsAny<CancellationToken>()))
            .Callback<ConsultarVentasRequest, Guid?, int?, int?, CancellationToken>(
                (req, _, _, _, _) => capturedRequest = req)
            .ReturnsAsync(RespuestaConsultaRepositorio<VentaConClienteDto>.ConPaginacion(
                new List<VentaConClienteDto>(), 0, 1, 10));

        _mockDocumentoRepositorio
            .Setup(x => x.ObtenerPorIdsVentasAsync(It.IsAny<List<Guid>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<Guid, List<Documento>>());

        var solicitud = new ConsultarDigitalizacionSolicitud(IdentificacionTitular: "1234567890");
        var casoDeUso = CrearCasoDeUso();

        await casoDeUso.EjecutarAsync(solicitud, null, 1, 10);

        Assert.NotNull(capturedRequest);
        Assert.NotNull(capturedRequest.IdsClientes);
        Assert.Contains(idCliente1, capturedRequest.IdsClientes);
        Assert.Contains(idCliente2, capturedRequest.IdsClientes);
    }

    /// <summary>
    /// Cuando no hay intervinientes con la identificación, retorna lista vacía.
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_ConIdentificacionSinIntervinientes_DebeRetornarClientesVacio()
    {
        _mockIntervinienteRepositorio
            .Setup(x => x.ConsultarTodosAsync(It.IsAny<ConsultarIntervinientesFiltros>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Interviniente>());

        ConsultarVentasRequest? capturedRequest = null;
        _mockConsultarVentas
            .Setup(x => x.EjecutarAsync(
                It.IsAny<ConsultarVentasRequest>(),
                It.IsAny<Guid?>(),
                It.IsAny<int?>(),
                It.IsAny<int?>(),
                It.IsAny<CancellationToken>()))
            .Callback<ConsultarVentasRequest, Guid?, int?, int?, CancellationToken>(
                (req, _, _, _, _) => capturedRequest = req)
            .ReturnsAsync(RespuestaConsultaRepositorio<VentaConClienteDto>.ConPaginacion(
                new List<VentaConClienteDto>(), 0, 1, 10));

        _mockDocumentoRepositorio
            .Setup(x => x.ObtenerPorIdsVentasAsync(It.IsAny<List<Guid>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<Guid, List<Documento>>());

        var solicitud = new ConsultarDigitalizacionSolicitud(IdentificacionTitular: "0000000");
        var casoDeUso = CrearCasoDeUso();

        await casoDeUso.EjecutarAsync(solicitud, null, 1, 10);

        Assert.NotNull(capturedRequest);
        Assert.Empty(capturedRequest.IdsClientes ?? new List<Guid>());
    }

    /// <summary>
    /// IdentificacionTitular nula o vacía no resuelve clientes.
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_ConIdentificacionNula_NoResuelveClientes()
    {
        ConsultarVentasRequest? capturedRequest = null;
        _mockConsultarVentas
            .Setup(x => x.EjecutarAsync(
                It.IsAny<ConsultarVentasRequest>(),
                It.IsAny<Guid?>(),
                It.IsAny<int?>(),
                It.IsAny<int?>(),
                It.IsAny<CancellationToken>()))
            .Callback<ConsultarVentasRequest, Guid?, int?, int?, CancellationToken>(
                (req, _, _, _, _) => capturedRequest = req)
            .ReturnsAsync(RespuestaConsultaRepositorio<VentaConClienteDto>.ConPaginacion(
                new List<VentaConClienteDto>(), 0, 1, 10));

        _mockDocumentoRepositorio
            .Setup(x => x.ObtenerPorIdsVentasAsync(It.IsAny<List<Guid>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<Guid, List<Documento>>());

        var solicitud = new ConsultarDigitalizacionSolicitud(IdentificacionTitular: null);
        var casoDeUso = CrearCasoDeUso();

        await casoDeUso.EjecutarAsync(solicitud, null, 1, 10);

        Assert.NotNull(capturedRequest);
        Assert.Null(capturedRequest.IdsClientes);
    }

    #endregion

    #region Filtro por Asesor (Vendedor)

    /// <summary>
    /// Cuando hay asesor(es), debe filtrar solo por IdVendedor.
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_ConAsesor_DebeResolverIdsVendedores()
    {
        var idAsesor1 = Guid.NewGuid();
        var idAsesor2 = Guid.NewGuid();

        ConsultarVentasRequest? capturedRequest = null;
        _mockConsultarVentas
            .Setup(x => x.EjecutarAsync(
                It.IsAny<ConsultarVentasRequest>(),
                It.IsAny<Guid?>(),
                It.IsAny<int?>(),
                It.IsAny<int?>(),
                It.IsAny<CancellationToken>()))
            .Callback<ConsultarVentasRequest, Guid?, int?, int?, CancellationToken>(
                (req, _, _, _, _) => capturedRequest = req)
            .ReturnsAsync(RespuestaConsultaRepositorio<VentaConClienteDto>.ConPaginacion(
                new List<VentaConClienteDto>(), 0, 1, 10));

        _mockDocumentoRepositorio
            .Setup(x => x.ObtenerPorIdsVentasAsync(It.IsAny<List<Guid>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<Guid, List<Documento>>());

        var solicitud = new ConsultarDigitalizacionSolicitud(
            Asesor: new[] { idAsesor1.ToString(), idAsesor2.ToString() });
        var casoDeUso = CrearCasoDeUso();

        await casoDeUso.EjecutarAsync(solicitud, null, 1, 10);

        Assert.NotNull(capturedRequest);
        Assert.NotNull(capturedRequest.IdsVendedores);
        Assert.Contains(idAsesor1, capturedRequest.IdsVendedores);
        Assert.Contains(idAsesor2, capturedRequest.IdsVendedores);
        Assert.Null(capturedRequest.IdLugar);
        Assert.Null(capturedRequest.IdsLugares);
    }

    /// <summary>
    /// Cuando hay asesor(es), no filtrar por lugar aunque se proporcione.
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_ConAsesorYLugar_DebeIgnorarLugar()
    {
        var idAsesor = Guid.NewGuid();
        var idLugar = Guid.NewGuid();

        ConsultarVentasRequest? capturedRequest = null;
        _mockConsultarVentas
            .Setup(x => x.EjecutarAsync(
                It.IsAny<ConsultarVentasRequest>(),
                It.IsAny<Guid?>(),
                It.IsAny<int?>(),
                It.IsAny<int?>(),
                It.IsAny<CancellationToken>()))
            .Callback<ConsultarVentasRequest, Guid?, int?, int?, CancellationToken>(
                (req, _, _, _, _) => capturedRequest = req)
            .ReturnsAsync(RespuestaConsultaRepositorio<VentaConClienteDto>.ConPaginacion(
                new List<VentaConClienteDto>(), 0, 1, 10));

        _mockDocumentoRepositorio
            .Setup(x => x.ObtenerPorIdsVentasAsync(It.IsAny<List<Guid>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<Guid, List<Documento>>());

        var solicitud = new ConsultarDigitalizacionSolicitud(
            Asesor: new[] { idAsesor.ToString() },
            Lugar: idLugar.ToString());
        var casoDeUso = CrearCasoDeUso();

        await casoDeUso.EjecutarAsync(solicitud, null, 1, 10);

        Assert.NotNull(capturedRequest);
        Assert.NotNull(capturedRequest.IdsVendedores);
        Assert.Contains(idAsesor, capturedRequest.IdsVendedores);
        Assert.Null(capturedRequest.IdLugar);
        Assert.Null(capturedRequest.IdsLugares);
    }

    #endregion

    #region Filtro por Lugar

    /// <summary>
    /// Cuando hay lugar único (sin expansión), debe usar IdLugar.
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_ConLugarUnico_DebeUsarIdLugar()
    {
        var idLugar = Guid.NewGuid();

        ConsultarVentasRequest? capturedRequest = null;
        _mockConsultarVentas
            .Setup(x => x.EjecutarAsync(
                It.IsAny<ConsultarVentasRequest>(),
                It.IsAny<Guid?>(),
                It.IsAny<int?>(),
                It.IsAny<int?>(),
                It.IsAny<CancellationToken>()))
            .Callback<ConsultarVentasRequest, Guid?, int?, int?, CancellationToken>(
                (req, _, _, _, _) => capturedRequest = req)
            .ReturnsAsync(RespuestaConsultaRepositorio<VentaConClienteDto>.ConPaginacion(
                new List<VentaConClienteDto>(), 0, 1, 10));

        _mockDocumentoRepositorio
            .Setup(x => x.ObtenerPorIdsVentasAsync(It.IsAny<List<Guid>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<Guid, List<Documento>>());

        var solicitud = new ConsultarDigitalizacionSolicitud(Lugar: idLugar.ToString());
        var casoDeUso = CrearCasoDeUso();

        await casoDeUso.EjecutarAsync(solicitud, null, 1, 10);

        Assert.NotNull(capturedRequest);
        Assert.Equal(idLugar, capturedRequest.IdLugar);
        Assert.Null(capturedRequest.IdsVendedores);
    }

    /// <summary>
    /// Cuando hay múltiples lugares y compañía, debe expandir lugares con hijos.
    /// Si IdsLugaresExpandidos es vacío, retorna respuesta vacía.
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_ConMultiplesLugaresYCompaniaVacia_RetornaRespuestaVacia()
    {
        var idLugar1 = Guid.NewGuid();
        var idLugar2 = Guid.NewGuid();

        _mockServicioUsuarios
            .Setup(x => x.ObtenerIdsLugaresExpandidosConHijosAsync(
                It.IsAny<Guid>(),
                It.IsAny<List<Guid>>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Guid>()); // Expandido vacío

        var solicitud = new ConsultarDigitalizacionSolicitud(
            Lugar: idLugar1.ToString(),
            Lugares: new[] { idLugar2.ToString() });
        var casoDeUso = CrearCasoDeUso();

        var resultado = await casoDeUso.EjecutarAsync(solicitud, Guid.NewGuid(), 1, 10);

        Assert.Empty(resultado.Datos);
    }

    /// <summary>
    /// Cuando hay múltiples lugares y compañía válida, debe expandir y usar IdsLugares.
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_ConMultiplesLugaresYCompania_DebeExpandirYUsarIdsLugares()
    {
        var idCompania = Guid.NewGuid();
        var idLugar1 = Guid.NewGuid();
        var idLugar2 = Guid.NewGuid();
        var idLugarExpandido1 = Guid.NewGuid();
        var idLugarExpandido2 = Guid.NewGuid();

        _mockServicioUsuarios
            .Setup(x => x.ObtenerIdsLugaresExpandidosConHijosAsync(
                idCompania,
                It.IsAny<List<Guid>>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Guid> { idLugarExpandido1, idLugarExpandido2 });

        ConsultarVentasRequest? capturedRequest = null;
        _mockConsultarVentas
            .Setup(x => x.EjecutarAsync(
                It.IsAny<ConsultarVentasRequest>(),
                It.IsAny<Guid?>(),
                It.IsAny<int?>(),
                It.IsAny<int?>(),
                It.IsAny<CancellationToken>()))
            .Callback<ConsultarVentasRequest, Guid?, int?, int?, CancellationToken>(
                (req, _, _, _, _) => capturedRequest = req)
            .ReturnsAsync(RespuestaConsultaRepositorio<VentaConClienteDto>.ConPaginacion(
                new List<VentaConClienteDto>(), 0, 1, 10));

        _mockDocumentoRepositorio
            .Setup(x => x.ObtenerPorIdsVentasAsync(It.IsAny<List<Guid>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<Guid, List<Documento>>());

        var solicitud = new ConsultarDigitalizacionSolicitud(
            Lugar: idLugar1.ToString(),
            Lugares: new[] { idLugar2.ToString() });
        var casoDeUso = CrearCasoDeUso();

        await casoDeUso.EjecutarAsync(solicitud, idCompania, 1, 10);

        Assert.NotNull(capturedRequest);
        Assert.Null(capturedRequest.IdLugar);
        Assert.NotNull(capturedRequest.IdsLugares);
        Assert.Contains(idLugarExpandido1, capturedRequest.IdsLugares);
        Assert.Contains(idLugarExpandido2, capturedRequest.IdsLugares);
    }

    #endregion

    #region Filtro por Productos

    /// <summary>
    /// Resuelve IDs de grupo de producto, producto y plan desde los códigos proporcionados.
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_ConProductos_DebeResolverIdsProductos()
    {
        var idsGrupo = new List<int> { 1, 2 };
        var idsProducto = new List<int> { 10, 20 };
        var idsPlan = new List<int> { 100, 200 };

        _mockConversionCodigosAffinityServicio
            .Setup(x => x.ResolverIdsGrupoProductoAsync(
                It.IsAny<List<object?>>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(idsGrupo);

        _mockConversionCodigosAffinityServicio
            .Setup(x => x.ResolverIdsProductoAsync(
                It.IsAny<List<object?>>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(idsProducto);

        _mockConversionCodigosAffinityServicio
            .Setup(x => x.ResolverIdsPlanAsync(
                It.IsAny<List<object?>>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(idsPlan);

        ConsultarVentasRequest? capturedRequest = null;
        _mockConsultarVentas
            .Setup(x => x.EjecutarAsync(
                It.IsAny<ConsultarVentasRequest>(),
                It.IsAny<Guid?>(),
                It.IsAny<int?>(),
                It.IsAny<int?>(),
                It.IsAny<CancellationToken>()))
            .Callback<ConsultarVentasRequest, Guid?, int?, int?, CancellationToken>(
                (req, _, _, _, _) => capturedRequest = req)
            .ReturnsAsync(RespuestaConsultaRepositorio<VentaConClienteDto>.ConPaginacion(
                new List<VentaConClienteDto>(), 0, 1, 10));

        _mockDocumentoRepositorio
            .Setup(x => x.ObtenerPorIdsVentasAsync(It.IsAny<List<Guid>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<Guid, List<Documento>>());

        var solicitud = new ConsultarDigitalizacionSolicitud(
            GruposProducto: new[] { "GRUPO1", "GRUPO2" },
            Productos: new[] { "PROD1", "PROD2" },
            Planes: new[] { "PLAN1", "PLAN2" });
        var casoDeUso = CrearCasoDeUso();

        await casoDeUso.EjecutarAsync(solicitud, null, 1, 10);

        Assert.NotNull(capturedRequest);
        Assert.NotNull(capturedRequest.IdsGrupoProducto);
        Assert.Equal(idsGrupo, capturedRequest.IdsGrupoProducto);
        Assert.NotNull(capturedRequest.IdsProducto);
        Assert.Equal(idsProducto, capturedRequest.IdsProducto);
        Assert.NotNull(capturedRequest.IdsPlan);
        Assert.Equal(idsPlan, capturedRequest.IdsPlan);
    }

    /// <summary>
    /// Cuando no hay productos, no debe resolver IDs de productos.
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_SinProductos_NoDebeResolverIdsProductos()
    {
        ConsultarVentasRequest? capturedRequest = null;
        _mockConsultarVentas
            .Setup(x => x.EjecutarAsync(
                It.IsAny<ConsultarVentasRequest>(),
                It.IsAny<Guid?>(),
                It.IsAny<int?>(),
                It.IsAny<int?>(),
                It.IsAny<CancellationToken>()))
            .Callback<ConsultarVentasRequest, Guid?, int?, int?, CancellationToken>(
                (req, _, _, _, _) => capturedRequest = req)
            .ReturnsAsync(RespuestaConsultaRepositorio<VentaConClienteDto>.ConPaginacion(
                new List<VentaConClienteDto>(), 0, 1, 10));

        _mockDocumentoRepositorio
            .Setup(x => x.ObtenerPorIdsVentasAsync(It.IsAny<List<Guid>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<Guid, List<Documento>>());

        var solicitud = new ConsultarDigitalizacionSolicitud();
        var casoDeUso = CrearCasoDeUso();

        await casoDeUso.EjecutarAsync(solicitud, null, 1, 10);

        Assert.NotNull(capturedRequest);
        Assert.Null(capturedRequest.IdsGrupoProducto);
        Assert.Null(capturedRequest.IdsProducto);
        Assert.Null(capturedRequest.IdsPlan);
    }

    #endregion

    #region Filtro por Estados

    /// <summary>
    /// Cuando Estados incluye GUIDs válidos, expandir a IdsCatEstado del catálogo.
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_ConEstadosGuid_DebeResolverIdsEstado()
    {
        var idEstado1 = Guid.NewGuid();
        var idEstado2 = Guid.NewGuid();
        var idsEstadoResueltos = new List<string> { "EST-001", "EST-002" };

        _mockServicioCatalogos
            .Setup(x => x.ObtenerIdsEstadoContratoPorIdsResumidoAsync(
                It.Is<List<Guid>>(l => l.Contains(idEstado1) && l.Contains(idEstado2)),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(idsEstadoResueltos);

        ConsultarVentasRequest? capturedRequest = null;
        _mockConsultarVentas
            .Setup(x => x.EjecutarAsync(
                It.IsAny<ConsultarVentasRequest>(),
                It.IsAny<Guid?>(),
                It.IsAny<int?>(),
                It.IsAny<int?>(),
                It.IsAny<CancellationToken>()))
            .Callback<ConsultarVentasRequest, Guid?, int?, int?, CancellationToken>(
                (req, _, _, _, _) => capturedRequest = req)
            .ReturnsAsync(RespuestaConsultaRepositorio<VentaConClienteDto>.ConPaginacion(
                new List<VentaConClienteDto>(), 0, 1, 10));

        _mockDocumentoRepositorio
            .Setup(x => x.ObtenerPorIdsVentasAsync(It.IsAny<List<Guid>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<Guid, List<Documento>>());

        var solicitud = new ConsultarDigitalizacionSolicitud(
            Estados: new[] { idEstado1.ToString(), idEstado2.ToString() });
        var casoDeUso = CrearCasoDeUso();

        await casoDeUso.EjecutarAsync(solicitud, null, 1, 10);

        Assert.NotNull(capturedRequest);
        Assert.NotNull(capturedRequest.IdsCatEstado);
        Assert.Equal(idsEstadoResueltos, capturedRequest.IdsCatEstado);
        Assert.Null(capturedRequest.EstadosAffinity);
    }

    /// <summary>
    /// Cuando Estados no son GUIDs válidos, usar EstadosAffinity.
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_ConEstadosNoGuid_DebeUsarEstadosAffinity()
    {
        var estadoAffinity1 = "Vigente";
        var estadoAffinity2 = "Anulado";

        ConsultarVentasRequest? capturedRequest = null;
        _mockConsultarVentas
            .Setup(x => x.EjecutarAsync(
                It.IsAny<ConsultarVentasRequest>(),
                It.IsAny<Guid?>(),
                It.IsAny<int?>(),
                It.IsAny<int?>(),
                It.IsAny<CancellationToken>()))
            .Callback<ConsultarVentasRequest, Guid?, int?, int?, CancellationToken>(
                (req, _, _, _, _) => capturedRequest = req)
            .ReturnsAsync(RespuestaConsultaRepositorio<VentaConClienteDto>.ConPaginacion(
                new List<VentaConClienteDto>(), 0, 1, 10));

        _mockDocumentoRepositorio
            .Setup(x => x.ObtenerPorIdsVentasAsync(It.IsAny<List<Guid>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<Guid, List<Documento>>());

        var solicitud = new ConsultarDigitalizacionSolicitud(
            Estados: new[] { estadoAffinity1, estadoAffinity2 });
        var casoDeUso = CrearCasoDeUso();

        await casoDeUso.EjecutarAsync(solicitud, null, 1, 10);

        Assert.NotNull(capturedRequest);
        Assert.Null(capturedRequest.IdsCatEstado);
        Assert.NotNull(capturedRequest.EstadosAffinity);
        Assert.Contains(estadoAffinity1, capturedRequest.EstadosAffinity);
        Assert.Contains(estadoAffinity2, capturedRequest.EstadosAffinity);
    }

    /// <summary>
    /// Cuando Estados es null o vacío, no hay filtro de estados.
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_SinEstados_NoDeberiaFiltrarPorEstado()
    {
        ConsultarVentasRequest? capturedRequest = null;
        _mockConsultarVentas
            .Setup(x => x.EjecutarAsync(
                It.IsAny<ConsultarVentasRequest>(),
                It.IsAny<Guid?>(),
                It.IsAny<int?>(),
                It.IsAny<int?>(),
                It.IsAny<CancellationToken>()))
            .Callback<ConsultarVentasRequest, Guid?, int?, int?, CancellationToken>(
                (req, _, _, _, _) => capturedRequest = req)
            .ReturnsAsync(RespuestaConsultaRepositorio<VentaConClienteDto>.ConPaginacion(
                new List<VentaConClienteDto>(), 0, 1, 10));

        _mockDocumentoRepositorio
            .Setup(x => x.ObtenerPorIdsVentasAsync(It.IsAny<List<Guid>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<Guid, List<Documento>>());

        var solicitud = new ConsultarDigitalizacionSolicitud(Estados: null);
        var casoDeUso = CrearCasoDeUso();

        await casoDeUso.EjecutarAsync(solicitud, null, 1, 10);

        Assert.NotNull(capturedRequest);
        Assert.Null(capturedRequest.IdsCatEstado);
        Assert.Null(capturedRequest.EstadosAffinity);
    }

    #endregion

    #region Filtro por Documentos

    /// <summary>
    /// Documentos = null: buscar solo ventas con certificado.
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_ConDocumentosNull_DebeSetearSoloVentasConCertificado()
    {
        ConsultarVentasRequest? capturedRequest = null;
        _mockConsultarVentas
            .Setup(x => x.EjecutarAsync(
                It.IsAny<ConsultarVentasRequest>(),
                It.IsAny<Guid?>(),
                It.IsAny<int?>(),
                It.IsAny<int?>(),
                It.IsAny<CancellationToken>()))
            .Callback<ConsultarVentasRequest, Guid?, int?, int?, CancellationToken>(
                (req, _, _, _, _) => capturedRequest = req)
            .ReturnsAsync(RespuestaConsultaRepositorio<VentaConClienteDto>.ConPaginacion(
                new List<VentaConClienteDto>(), 0, 1, 10));

        _mockDocumentoRepositorio
            .Setup(x => x.ObtenerPorIdsVentasAsync(It.IsAny<List<Guid>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<Guid, List<Documento>>());

        var solicitud = new ConsultarDigitalizacionSolicitud(Documentos: null);
        var casoDeUso = CrearCasoDeUso();

        await casoDeUso.EjecutarAsync(solicitud, null, 1, 10);

        Assert.NotNull(capturedRequest);
        Assert.True(capturedRequest.SoloVentasConDocumentoConNumeroCertificado);
        Assert.Null(capturedRequest.SoloVentasPendientesDigitalizacion);
        Assert.Null(capturedRequest.SoloVentasDigitalizadas);
    }

    /// <summary>
    /// Documentos = "Pendientes": solo ventas pendientes de digitalizar.
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_ConDocumentosPendientes_DebeSetearSoloVentasPendientes()
    {
        ConsultarVentasRequest? capturedRequest = null;
        _mockConsultarVentas
            .Setup(x => x.EjecutarAsync(
                It.IsAny<ConsultarVentasRequest>(),
                It.IsAny<Guid?>(),
                It.IsAny<int?>(),
                It.IsAny<int?>(),
                It.IsAny<CancellationToken>()))
            .Callback<ConsultarVentasRequest, Guid?, int?, int?, CancellationToken>(
                (req, _, _, _, _) => capturedRequest = req)
            .ReturnsAsync(RespuestaConsultaRepositorio<VentaConClienteDto>.ConPaginacion(
                new List<VentaConClienteDto>(), 0, 1, 10));

        _mockDocumentoRepositorio
            .Setup(x => x.ObtenerPorIdsVentasAsync(It.IsAny<List<Guid>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<Guid, List<Documento>>());

        var solicitud = new ConsultarDigitalizacionSolicitud(Documentos: "Pendientes");
        var casoDeUso = CrearCasoDeUso();

        await casoDeUso.EjecutarAsync(solicitud, null, 1, 10);

        Assert.NotNull(capturedRequest);
        Assert.Null(capturedRequest.SoloVentasConDocumentoConNumeroCertificado);
        Assert.True(capturedRequest.SoloVentasPendientesDigitalizacion);
        Assert.Null(capturedRequest.SoloVentasDigitalizadas);
    }

    /// <summary>
    /// Documentos = "Digitalizados": solo ventas digitalizadas.
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_ConDocumentosDigitalizados_DebeSetearSoloVentasDigitalizadas()
    {
        ConsultarVentasRequest? capturedRequest = null;
        _mockConsultarVentas
            .Setup(x => x.EjecutarAsync(
                It.IsAny<ConsultarVentasRequest>(),
                It.IsAny<Guid?>(),
                It.IsAny<int?>(),
                It.IsAny<int?>(),
                It.IsAny<CancellationToken>()))
            .Callback<ConsultarVentasRequest, Guid?, int?, int?, CancellationToken>(
                (req, _, _, _, _) => capturedRequest = req)
            .ReturnsAsync(RespuestaConsultaRepositorio<VentaConClienteDto>.ConPaginacion(
                new List<VentaConClienteDto>(), 0, 1, 10));

        _mockDocumentoRepositorio
            .Setup(x => x.ObtenerPorIdsVentasAsync(It.IsAny<List<Guid>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<Guid, List<Documento>>());

        var solicitud = new ConsultarDigitalizacionSolicitud(Documentos: "Digitalizados");
        var casoDeUso = CrearCasoDeUso();

        await casoDeUso.EjecutarAsync(solicitud, null, 1, 10);

        Assert.NotNull(capturedRequest);
        Assert.True(capturedRequest.SoloVentasConDocumentoConNumeroCertificado);
        Assert.Null(capturedRequest.SoloVentasPendientesDigitalizacion);
        Assert.True(capturedRequest.SoloVentasDigitalizadas);
    }

    #endregion

    #region Enriquecimiento de Documentos

    /// <summary>
    /// Verifica que NumeroCertificado se enriquece correctamente desde documentos.
    /// Prioridad: DIGITALIZACION > CERTIFICADO > primero con NumeroCertificado.
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_EnriquecerNumeroCertificadoConPrioridad()
    {
        var idVenta = Guid.NewGuid();
        var idCliente = Guid.NewGuid();

        var venta = new VentaConClienteDto { IdVentas = idVenta, IdCliente = idCliente, NumeroCertificado = null };

        _mockConsultarVentas
            .Setup(x => x.EjecutarAsync(
                It.IsAny<ConsultarVentasRequest>(),
                It.IsAny<Guid?>(),
                It.IsAny<int?>(),
                It.IsAny<int?>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(RespuestaConsultaRepositorio<VentaConClienteDto>.ConPaginacion(
                new List<VentaConClienteDto> { venta }, 1, 1, 10));

        var docCertificado = new Documento 
        { 
            IdVentas = idVenta, 
            NumeroCertificado = "CERT-001", 
            IdCatTipoDocumento = "CERTIFICADO",
            CodigoDigitalizacion = null
        };

        var docDigitalizacion = new Documento 
        { 
            IdVentas = idVenta, 
            NumeroCertificado = "CERT-002", 
            IdCatTipoDocumento = "DIGITALIZACION",
            CodigoDigitalizacion = "DIG-001"
        };

        _mockDocumentoRepositorio
            .Setup(x => x.ObtenerPorIdsVentasAsync(It.IsAny<List<Guid>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<Guid, List<Documento>>
            {
                { idVenta, new List<Documento> { docCertificado, docDigitalizacion } }
            });

        _mockServicioEstadoContratoResumido
            .Setup(x => x.ObtenerEstadosResumidoPorIdsEstadoContratoAsync(
                It.IsAny<List<string>>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<string, (string Codigo, string Descripcion)>());

        var solicitud = new ConsultarDigitalizacionSolicitud();
        var casoDeUso = CrearCasoDeUso();

        var resultado = await casoDeUso.EjecutarAsync(solicitud, null, 1, 10);

        Assert.NotNull(resultado.Datos);
        Assert.Single(resultado.Datos);
        Assert.Equal("CERT-002", resultado.Datos[0].NumeroCertificado); // DIGITALIZACION tiene prioridad
    }

    /// <summary>
    /// Verifica CantidadDocumentos (cuenta documentos con CodigoDigitalizacion).
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_CalculaCantidadDocumentosDigitalizados()
    {
        var idVenta = Guid.NewGuid();
        var idCliente = Guid.NewGuid();

        var venta = new VentaConClienteDto { IdVentas = idVenta, IdCliente = idCliente, CantidadDocumentos = 0 };

        _mockConsultarVentas
            .Setup(x => x.EjecutarAsync(
                It.IsAny<ConsultarVentasRequest>(),
                It.IsAny<Guid?>(),
                It.IsAny<int?>(),
                It.IsAny<int?>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(RespuestaConsultaRepositorio<VentaConClienteDto>.ConPaginacion(
                new List<VentaConClienteDto> { venta }, 1, 1, 10));

        var doc1 = new Documento 
        { 
            IdVentas = idVenta, 
            CodigoDigitalizacion = "DIG-001",
            NumeroCertificado = "CERT-001"
        };

        var doc2 = new Documento 
        { 
            IdVentas = idVenta, 
            CodigoDigitalizacion = "DIG-002",
            NumeroCertificado = "CERT-001"
        };

        var doc3 = new Documento 
        { 
            IdVentas = idVenta, 
            CodigoDigitalizacion = null, // No digitalizado
            NumeroCertificado = "CERT-001"
        };

        _mockDocumentoRepositorio
            .Setup(x => x.ObtenerPorIdsVentasAsync(It.IsAny<List<Guid>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<Guid, List<Documento>>
            {
                { idVenta, new List<Documento> { doc1, doc2, doc3 } }
            });

        _mockServicioEstadoContratoResumido
            .Setup(x => x.ObtenerEstadosResumidoPorIdsEstadoContratoAsync(
                It.IsAny<List<string>>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<string, (string Codigo, string Descripcion)>());

        var solicitud = new ConsultarDigitalizacionSolicitud();
        var casoDeUso = CrearCasoDeUso();

        var resultado = await casoDeUso.EjecutarAsync(solicitud, null, 1, 10);

        Assert.NotNull(resultado.Datos);
        Assert.Single(resultado.Datos);
        Assert.Equal(2, resultado.Datos[0].CantidadDocumentos); // Solo 2 con CodigoDigitalizacion
    }

    /// <summary>
    /// Verifica Escaneado (concatenación de CodigoDigitalizacion separado por comas).
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_CalculaEscaneado()
    {
        var idVenta = Guid.NewGuid();
        var idCliente = Guid.NewGuid();

        var venta = new VentaConClienteDto { IdVentas = idVenta, IdCliente = idCliente };

        _mockConsultarVentas
            .Setup(x => x.EjecutarAsync(
                It.IsAny<ConsultarVentasRequest>(),
                It.IsAny<Guid?>(),
                It.IsAny<int?>(),
                It.IsAny<int?>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(RespuestaConsultaRepositorio<VentaConClienteDto>.ConPaginacion(
                new List<VentaConClienteDto> { venta }, 1, 1, 10));

        var doc1 = new Documento 
        { 
            IdVentas = idVenta, 
            CodigoDigitalizacion = "DIG-001",
            NumeroCertificado = "CERT-001"
        };

        var doc2 = new Documento 
        { 
            IdVentas = idVenta, 
            CodigoDigitalizacion = "DIG-002",
            NumeroCertificado = "CERT-001"
        };

        _mockDocumentoRepositorio
            .Setup(x => x.ObtenerPorIdsVentasAsync(It.IsAny<List<Guid>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<Guid, List<Documento>>
            {
                { idVenta, new List<Documento> { doc1, doc2 } }
            });

        _mockServicioEstadoContratoResumido
            .Setup(x => x.ObtenerEstadosResumidoPorIdsEstadoContratoAsync(
                It.IsAny<List<string>>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<string, (string Codigo, string Descripcion)>());

        var solicitud = new ConsultarDigitalizacionSolicitud();
        var casoDeUso = CrearCasoDeUso();

        var resultado = await casoDeUso.EjecutarAsync(solicitud, null, 1, 10);

        Assert.NotNull(resultado.Datos);
        Assert.Single(resultado.Datos);
        Assert.Equal("DIG-001,DIG-002", resultado.Datos[0].Escaneado);
    }

    #endregion

    #region Resolución de Estado desde Catálogo

    /// <summary>
    /// Aplica Estado desde el catálogo ESTADOS_CONTRATO_RESUMIDO.
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_AplicaEstadoDesdeCatalogo()
    {
        var idVenta = Guid.NewGuid();
        var idCliente = Guid.NewGuid();
        var idEstado = "EST-001";

        var venta = new VentaConClienteDto 
        { 
            IdVentas = idVenta, 
            IdCliente = idCliente, 
            IdCatEstado = idEstado,
            Estado = null
        };

        _mockConsultarVentas
            .Setup(x => x.EjecutarAsync(
                It.IsAny<ConsultarVentasRequest>(),
                It.IsAny<Guid?>(),
                It.IsAny<int?>(),
                It.IsAny<int?>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(RespuestaConsultaRepositorio<VentaConClienteDto>.ConPaginacion(
                new List<VentaConClienteDto> { venta }, 1, 1, 10));

        _mockDocumentoRepositorio
            .Setup(x => x.ObtenerPorIdsVentasAsync(It.IsAny<List<Guid>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<Guid, List<Documento>>());

        _mockServicioEstadoContratoResumido
            .Setup(x => x.ObtenerEstadosResumidoPorIdsEstadoContratoAsync(
                It.Is<List<string>>(l => l.Contains(idEstado)),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<string, (string Codigo, string Descripcion)>
            {
                { idEstado, ("VIG", "Vigente") }
            });

        var solicitud = new ConsultarDigitalizacionSolicitud();
        var casoDeUso = CrearCasoDeUso();

        var resultado = await casoDeUso.EjecutarAsync(solicitud, null, 1, 10);

        Assert.NotNull(resultado.Datos);
        Assert.Single(resultado.Datos);
        Assert.Equal("VIG", resultado.Datos[0].IdCatEstado);
        Assert.Equal("Vigente", resultado.Datos[0].Estado);
    }

    /// <summary>
    /// Cuando no hay resolución de estado, debe usar "-" como valor por defecto.
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_SinResolucionEstado_UsaValorPorDefecto()
    {
        var idVenta = Guid.NewGuid();
        var idCliente = Guid.NewGuid();

        var venta = new VentaConClienteDto 
        { 
            IdVentas = idVenta, 
            IdCliente = idCliente, 
            IdCatEstado = "UNKNOWN",
            Estado = null
        };

        _mockConsultarVentas
            .Setup(x => x.EjecutarAsync(
                It.IsAny<ConsultarVentasRequest>(),
                It.IsAny<Guid?>(),
                It.IsAny<int?>(),
                It.IsAny<int?>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(RespuestaConsultaRepositorio<VentaConClienteDto>.ConPaginacion(
                new List<VentaConClienteDto> { venta }, 1, 1, 10));

        _mockDocumentoRepositorio
            .Setup(x => x.ObtenerPorIdsVentasAsync(It.IsAny<List<Guid>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<Guid, List<Documento>>());

        _mockServicioEstadoContratoResumido
            .Setup(x => x.ObtenerEstadosResumidoPorIdsEstadoContratoAsync(
                It.IsAny<List<string>>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<string, (string Codigo, string Descripcion)>());

        var solicitud = new ConsultarDigitalizacionSolicitud();
        var casoDeUso = CrearCasoDeUso();

        var resultado = await casoDeUso.EjecutarAsync(solicitud, null, 1, 10);

        Assert.NotNull(resultado.Datos);
        Assert.Single(resultado.Datos);
        Assert.Equal("-", resultado.Datos[0].IdCatEstado);
        Assert.Equal("-", resultado.Datos[0].Estado);
    }

    #endregion

    #region Paginación

    /// <summary>
    /// Verifica que la paginación se pasa correctamente al caso de uso de ventas.
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_ConPaginacion_DebeUsarNumeroYTamano()
    {
        ConsultarVentasRequest? capturedRequest = null;
        Guid? capturedIdCompania = null;
        int? capturedPagina = null;
        int? capturedTamano = null;

        _mockConsultarVentas
            .Setup(x => x.EjecutarAsync(
                It.IsAny<ConsultarVentasRequest>(),
                It.IsAny<Guid?>(),
                It.IsAny<int?>(),
                It.IsAny<int?>(),
                It.IsAny<CancellationToken>()))
            .Callback<ConsultarVentasRequest, Guid?, int?, int?, CancellationToken>(
                (req, comp, pag, tam, _) =>
                {
                    capturedRequest = req;
                    capturedIdCompania = comp;
                    capturedPagina = pag;
                    capturedTamano = tam;
                })
            .ReturnsAsync(RespuestaConsultaRepositorio<VentaConClienteDto>.ConPaginacion(
                new List<VentaConClienteDto>(), 0, 5, 20));

        _mockDocumentoRepositorio
            .Setup(x => x.ObtenerPorIdsVentasAsync(It.IsAny<List<Guid>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<Guid, List<Documento>>());

        var idCompania = Guid.NewGuid();
        var solicitud = new ConsultarDigitalizacionSolicitud();
        var casoDeUso = CrearCasoDeUso();

        await casoDeUso.EjecutarAsync(solicitud, idCompania, 5, 20);

        Assert.Equal(idCompania, capturedIdCompania);
        Assert.Equal(5, capturedPagina);
        Assert.Equal(20, capturedTamano);
    }

    /// <summary>
    /// Verifica que retorna respuesta con paginación correctamente preservada.
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_RetornaPaginacionCorrectamente()
    {
        _mockConsultarVentas
            .Setup(x => x.EjecutarAsync(
                It.IsAny<ConsultarVentasRequest>(),
                It.IsAny<Guid?>(),
                It.IsAny<int?>(),
                It.IsAny<int?>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(RespuestaConsultaRepositorio<VentaConClienteDto>.ConPaginacion(
                new List<VentaConClienteDto>(), 100, 3, 25));

        _mockDocumentoRepositorio
            .Setup(x => x.ObtenerPorIdsVentasAsync(It.IsAny<List<Guid>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<Guid, List<Documento>>());

        var solicitud = new ConsultarDigitalizacionSolicitud();
        var casoDeUso = CrearCasoDeUso();

        var resultado = await casoDeUso.EjecutarAsync(solicitud, null, 3, 25);

        Assert.NotNull(resultado);
        Assert.Empty(resultado.Datos);
        Assert.Equal(100, resultado.TotalRegistros);
    }

    #endregion

    #region Manejo de Excepciones y Casos Edge

    /// <summary>
    /// Cuando BuscarClientesPorIdentificacionTitularAsync lanza excepción, captura y retorna lista vacía.
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_ConExcepcionEnBusquedaClientes_RetornaClientesVacio()
    {
        _mockIntervinienteRepositorio
            .Setup(x => x.ConsultarTodosAsync(It.IsAny<ConsultarIntervinientesFiltros>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new Exception("Error en base de datos"));

        ConsultarVentasRequest? capturedRequest = null;
        _mockConsultarVentas
            .Setup(x => x.EjecutarAsync(
                It.IsAny<ConsultarVentasRequest>(),
                It.IsAny<Guid?>(),
                It.IsAny<int?>(),
                It.IsAny<int?>(),
                It.IsAny<CancellationToken>()))
            .Callback<ConsultarVentasRequest, Guid?, int?, int?, CancellationToken>(
                (req, _, _, _, _) => capturedRequest = req)
            .ReturnsAsync(RespuestaConsultaRepositorio<VentaConClienteDto>.ConPaginacion(
                new List<VentaConClienteDto>(), 0, 1, 10));

        _mockDocumentoRepositorio
            .Setup(x => x.ObtenerPorIdsVentasAsync(It.IsAny<List<Guid>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<Guid, List<Documento>>());

        var solicitud = new ConsultarDigitalizacionSolicitud(IdentificacionTitular: "1234567890");
        var casoDeUso = CrearCasoDeUso();

        await casoDeUso.EjecutarAsync(solicitud, null, 1, 10);

        Assert.NotNull(capturedRequest);
        Assert.Empty(capturedRequest.IdsClientes ?? new List<Guid>());
        _mockLogger.Verify(
            x => x.Error(
                It.IsAny<string>(),
                It.IsAny<Exception>(),
                It.IsAny<Dictionary<string, string>>()),
            Times.Once);
    }

    /// <summary>
    /// Validación: constructores lanzan ArgumentNullException si alguna dependencia es null.
    /// </summary>
    [Fact]
    public void Constructor_ConDependenciaNula_LanzaArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ConsultarDigitalizacionCasoDeUso(
                null!,
                _mockIntervinienteRepositorio.Object,
                _mockClienteRepositorio.Object,
                _mockDocumentoRepositorio.Object,
                _mockConversionCodigosAffinityServicio.Object,
                _mockServicioUsuarios.Object,
                _mockServicioCatalogos.Object,
                _mockServicioEstadoContratoResumido.Object,
                _mockLogger.Object));

        Assert.Equal("consultarVentasConClienteCasoDeUso", ex.ParamName);
    }

    #endregion

    #region Casos de Rangos de Fechas

    /// <summary>
    /// Verifica que los rangos de fechas (FechaDesde, FechaHasta) se pasan correctamente.
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_ConRangoFechas_DebeUsarFechasEnRequest()
    {
        var fechaDesde = new DateTime(2024, 01, 01);
        var fechaHasta = new DateTime(2024, 12, 31);

        ConsultarVentasRequest? capturedRequest = null;
        _mockConsultarVentas
            .Setup(x => x.EjecutarAsync(
                It.IsAny<ConsultarVentasRequest>(),
                It.IsAny<Guid?>(),
                It.IsAny<int?>(),
                It.IsAny<int?>(),
                It.IsAny<CancellationToken>()))
            .Callback<ConsultarVentasRequest, Guid?, int?, int?, CancellationToken>(
                (req, _, _, _, _) => capturedRequest = req)
            .ReturnsAsync(RespuestaConsultaRepositorio<VentaConClienteDto>.ConPaginacion(
                new List<VentaConClienteDto>(), 0, 1, 10));

        _mockDocumentoRepositorio
            .Setup(x => x.ObtenerPorIdsVentasAsync(It.IsAny<List<Guid>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<Guid, List<Documento>>());

        var solicitud = new ConsultarDigitalizacionSolicitud(
            FechaDesde: fechaDesde,
            FechaHasta: fechaHasta);
        var casoDeUso = CrearCasoDeUso();

        await casoDeUso.EjecutarAsync(solicitud, null, 1, 10);

        Assert.NotNull(capturedRequest);
        Assert.Equal(fechaDesde, capturedRequest.FechaVentaDesde);
        Assert.Equal(fechaHasta, capturedRequest.FechaVentaHasta);
    }

    #endregion

    #region Validación de Valores Nulos o Vacíos

    /// <summary>
    /// Lugares con valores nulos o vacíos no deben ser incluidos.
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_ConLugaresVaciosONulos_DebeIgnorarlos()
    {
        var idLugarValido = Guid.NewGuid();

        ConsultarVentasRequest? capturedRequest = null;
        _mockConsultarVentas
            .Setup(x => x.EjecutarAsync(
                It.IsAny<ConsultarVentasRequest>(),
                It.IsAny<Guid?>(),
                It.IsAny<int?>(),
                It.IsAny<int?>(),
                It.IsAny<CancellationToken>()))
            .Callback<ConsultarVentasRequest, Guid?, int?, int?, CancellationToken>(
                (req, _, _, _, _) => capturedRequest = req)
            .ReturnsAsync(RespuestaConsultaRepositorio<VentaConClienteDto>.ConPaginacion(
                new List<VentaConClienteDto>(), 0, 1, 10));

        _mockDocumentoRepositorio
            .Setup(x => x.ObtenerPorIdsVentasAsync(It.IsAny<List<Guid>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<Guid, List<Documento>>());

        var solicitud = new ConsultarDigitalizacionSolicitud(
            Lugares: new[] { "", null, "   ", idLugarValido.ToString() });
        var casoDeUso = CrearCasoDeUso();

        await casoDeUso.EjecutarAsync(solicitud, null, 1, 10);

        // Solo debe haber un ID válido
        Assert.NotNull(capturedRequest);
        Assert.Single(capturedRequest.IdsLugares ?? new List<Guid>());
        Assert.Contains(idLugarValido, capturedRequest.IdsLugares);
    }

    /// <summary>
    /// Asesores con valores nulos o vacíos no deben ser incluidos.
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_ConAsesoresVaciosONulos_DebeIgnorarlos()
    {
        var idAsesorValido = Guid.NewGuid();

        ConsultarVentasRequest? capturedRequest = null;
        _mockConsultarVentas
            .Setup(x => x.EjecutarAsync(
                It.IsAny<ConsultarVentasRequest>(),
                It.IsAny<Guid?>(),
                It.IsAny<int?>(),
                It.IsAny<int?>(),
                It.IsAny<CancellationToken>()))
            .Callback<ConsultarVentasRequest, Guid?, int?, int?, CancellationToken>(
                (req, _, _, _, _) => capturedRequest = req)
            .ReturnsAsync(RespuestaConsultaRepositorio<VentaConClienteDto>.ConPaginacion(
                new List<VentaConClienteDto>(), 0, 1, 10));

        _mockDocumentoRepositorio
            .Setup(x => x.ObtenerPorIdsVentasAsync(It.IsAny<List<Guid>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<Guid, List<Documento>>());

        var solicitud = new ConsultarDigitalizacionSolicitud(
            Asesor: new[] { "", null, "   ", idAsesorValido.ToString() });
        var casoDeUso = CrearCasoDeUso();

        await casoDeUso.EjecutarAsync(solicitud, null, 1, 10);

        Assert.NotNull(capturedRequest);
        Assert.Single(capturedRequest.IdsVendedores ?? new List<Guid>());
        Assert.Contains(idAsesorValido, capturedRequest.IdsVendedores);
    }

    /// <summary>
    /// Estados duplicados deben deduplicarse.
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_ConEstadosDuplicados_DebeRemoverDuplicados()
    {
        ConsultarVentasRequest? capturedRequest = null;
        _mockConsultarVentas
            .Setup(x => x.EjecutarAsync(
                It.IsAny<ConsultarVentasRequest>(),
                It.IsAny<Guid?>(),
                It.IsAny<int?>(),
                It.IsAny<int?>(),
                It.IsAny<CancellationToken>()))
            .Callback<ConsultarVentasRequest, Guid?, int?, int?, CancellationToken>(
                (req, _, _, _, _) => capturedRequest = req)
            .ReturnsAsync(RespuestaConsultaRepositorio<VentaConClienteDto>.ConPaginacion(
                new List<VentaConClienteDto>(), 0, 1, 10));

        _mockDocumentoRepositorio
            .Setup(x => x.ObtenerPorIdsVentasAsync(It.IsAny<List<Guid>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<Guid, List<Documento>>());

        var solicitud = new ConsultarDigitalizacionSolicitud(
            Estados: new[] { "Vigente", "Vigente", "Anulado", "Anulado", "Vigente" });
        var casoDeUso = CrearCasoDeUso();

        await casoDeUso.EjecutarAsync(solicitud, null, 1, 10);

        Assert.NotNull(capturedRequest);
        Assert.NotNull(capturedRequest.EstadosAffinity);
        Assert.Equal(2, capturedRequest.EstadosAffinity.Count); // Solo 2 valores distintos
        Assert.Contains("Vigente", capturedRequest.EstadosAffinity);
        Assert.Contains("Anulado", capturedRequest.EstadosAffinity);
    }

    #endregion
}
