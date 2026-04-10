using Moq;
using SaludSa.Compartido.Aplicacion.Abstracciones;
using SaludSa.Compartido.Aplicacion.Contratos;
using SaludSa.Compartido.Dominio.Excepciones;
using SaludSa.Ventas.Core.Certificado.Dominio.Servicios;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.CasosDeUso;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.Contratos;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.Puertos;
using SaludSa.Ventas.Core.Incentivo.Dominio.Constantes;

namespace SaludSa.Ventas.Core.PruebasUnitarias.Incentivo.Aplicacion.CasosDeUso;

/// <summary>
/// Pruebas unitarias para <see cref="ConsultarReporteIncentivosCasoDeUso"/>.
/// </summary>
public class ConsultarReporteIncentivosCasoDeUsoPruebasUnitarias
{
    private static readonly DateTime InicioMesEjemplo = new(2024, 1, 1, 0, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime FinMesEjemplo = new(2024, 1, 31, 0, 0, 0, DateTimeKind.Utc);

    private readonly Mock<IConsultarIncentivosPuntosCasoDeUso> _mockConsultarPuntos;
    private readonly Mock<IServicioUsuarios> _mockServicioUsuarios;
    private readonly Mock<IObtenerNombrePerfilPorId> _mockObtenerNombrePerfilPorId;
    private readonly ConsultarReporteIncentivosCasoDeUso _casoDeUso;

    public ConsultarReporteIncentivosCasoDeUsoPruebasUnitarias()
    {
        _mockConsultarPuntos = new Mock<IConsultarIncentivosPuntosCasoDeUso>();
        _mockServicioUsuarios = new Mock<IServicioUsuarios>();
        _mockObtenerNombrePerfilPorId = new Mock<IObtenerNombrePerfilPorId>();
        _casoDeUso = new ConsultarReporteIncentivosCasoDeUso(
            _mockConsultarPuntos.Object,
            _mockServicioUsuarios.Object,
            _mockObtenerNombrePerfilPorId.Object);
    }

    [Fact]
    public void Constructor_ConConsultarPuntosNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ConsultarReporteIncentivosCasoDeUso(
                null!,
                _mockServicioUsuarios.Object,
                _mockObtenerNombrePerfilPorId.Object));
        Assert.Equal("consultarIncentivosPuntos", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConServicioUsuariosNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ConsultarReporteIncentivosCasoDeUso(
                _mockConsultarPuntos.Object,
                null!,
                _mockObtenerNombrePerfilPorId.Object));
        Assert.Equal("servicioUsuarios", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConObtenerNombrePerfilPorIdNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ConsultarReporteIncentivosCasoDeUso(
                _mockConsultarPuntos.Object,
                _mockServicioUsuarios.Object,
                null!));
        Assert.Equal("obtenerNombrePerfilPorId", ex.ParamName);
    }

    [Fact]
    public async Task EjecutarAsync_ConContextoNull_DeberiaLanzarArgumentNullException()
    {
        await Assert.ThrowsAsync<ArgumentNullException>(() =>
            _casoDeUso.EjecutarAsync("compania", ReporteIncentivosPorPuntosCodigosConstantes.ResumenIncentivoPuntos, null!, CancellationToken.None));
    }

    [Fact]
    public async Task EjecutarAsync_ConCodigoNoSoportado_DeberiaLanzarValidacionDominioException()
    {
        var contexto = new ContextoReporteIncentivosDto
        {
            FechaInicio = InicioMesEjemplo,
            FechaFin = FinMesEjemplo
        };

        var ex = await Assert.ThrowsAsync<ValidacionDominioException>(() =>
            _casoDeUso.EjecutarAsync(Guid.NewGuid().ToString(), "INC01", contexto, CancellationToken.None));

        Assert.Equal(ReporteIncentivosPorPuntosCodigosConstantes.MensajeCodigoNoSoportado, ex.Message);
    }

    [Fact]
    public async Task EjecutarAsync_SinFechas_DeberiaLanzarValidacionDominioException()
    {
        var ex = await Assert.ThrowsAsync<ValidacionDominioException>(() =>
            _casoDeUso.EjecutarAsync(
                Guid.NewGuid().ToString(),
                ReporteIncentivosPorPuntosCodigosConstantes.ResumenIncentivoPuntos,
                new ContextoReporteIncentivosDto(),
                CancellationToken.None));

        Assert.Equal("FechaInicio y FechaFin son obligatorias.", ex.Message);
    }

    [Fact]
    public async Task EjecutarAsync_ConResumenVacio_DeberiaRetornarRespuestaSinRegistros()
    {
        _mockConsultarPuntos
            .Setup(p => p.ConsultarResumenPorMesAsync(It.IsAny<ConsultarIncentivosPuntosSolicitudDto>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(RespuestaConsultaRepositorio<IncentivosPuntosResumenMesFilaDto>.SinPaginacion(new List<IncentivosPuntosResumenMesFilaDto>()));

        var contexto = new ContextoReporteIncentivosDto
        {
            FechaInicio = InicioMesEjemplo,
            FechaFin = FinMesEjemplo
        };

        var resultado = await _casoDeUso.EjecutarAsync(
            Guid.NewGuid().ToString(),
            ReporteIncentivosPorPuntosCodigosConstantes.ResumenIncentivoPuntos,
            contexto,
            CancellationToken.None);

        Assert.NotNull(resultado);
        Assert.NotNull(resultado.Datos);
        Assert.Empty(resultado.Datos);
        Assert.False(resultado.EsPaginada);
    }

    [Fact]
    public async Task EjecutarAsync_ConDetalleListadoYEnriquecimiento_DeberiaIncluirNombreVendedorYNombrePerfil()
    {
        var idVendedor = Guid.NewGuid();
        var idLugar = Guid.NewGuid();
        var idPerfil = Guid.NewGuid();

        _mockConsultarPuntos
            .Setup(p => p.ConsultarDetalleListadoAsync(It.IsAny<ConsultarIncentivosPuntosSolicitudDto>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(RespuestaConsultaRepositorio<IncentivosPuntosDetalleListadoFilaDto>.SinPaginacion(
                new List<IncentivosPuntosDetalleListadoFilaDto>
                {
                    new()
                    {
                        IdVendedor = idVendedor,
                        IdLugaresConcatenados = idLugar.ToString(),
                        IdPerfil = idPerfil
                    }
                }));

        _mockServicioUsuarios
            .Setup(s => s.ObtenerInformacionUsuariosAsync(
                It.IsAny<IReadOnlyCollection<Guid>>(),
                It.IsAny<Guid?>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<Guid, (string? NombreCompleto, string? NumeroIdentificacion, string? Usuario)>
            {
                [idVendedor] = ("Juan Pérez", "1234567890", "jperez")
            });

        _mockServicioUsuarios
            .Setup(s => s.ObtenerNombresLugaresAsync(
                It.IsAny<IReadOnlyCollection<Guid>>(),
                It.IsAny<Guid?>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<Guid, string> { [idLugar] = "Sucursal Norte" });

        _mockObtenerNombrePerfilPorId
            .Setup(p => p.ObtenerNombrePerfilAsync(idPerfil, It.IsAny<CancellationToken>()))
            .ReturnsAsync("Asesor Comercial");

        var contexto = new ContextoReporteIncentivosDto
        {
            FechaInicio = InicioMesEjemplo,
            FechaFin = FinMesEjemplo
        };

        var idCompania = Guid.NewGuid();
        var resultado = await _casoDeUso.EjecutarAsync(
            idCompania.ToString(),
            ReporteIncentivosPorPuntosCodigosConstantes.DetalleIncentivosInternacional,
            contexto,
            CancellationToken.None);

        Assert.NotNull(resultado);
        Assert.Single(resultado.Datos);
        var fila = resultado.Datos![0];
        Assert.True(fila.ContainsKey("nombreVendedor"));
        Assert.Equal("Juan Pérez", fila["nombreVendedor"]);
        Assert.True(fila.ContainsKey("nombrePerfil"));
        Assert.Equal("Asesor Comercial", fila["nombrePerfil"]);
        Assert.True(fila.ContainsKey("nombresLugaresConcatenados"));
        Assert.Equal("Sucursal Norte", fila["nombresLugaresConcatenados"]);
    }

    [Fact]
    public async Task EjecutarAsync_ConPaginacion_DeberiaRetornarRespuestaPaginada()
    {
        var idVendedor = Guid.NewGuid();
        var filas = Enumerable.Range(0, 10)
            .Select(_ => new IncentivosPuntosResumenMesFilaDto { IdVendedor = idVendedor })
            .ToList();

        _mockConsultarPuntos
            .Setup(p => p.ConsultarResumenPorMesAsync(It.IsAny<ConsultarIncentivosPuntosSolicitudDto>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(RespuestaConsultaRepositorio<IncentivosPuntosResumenMesFilaDto>.SinPaginacion(filas));

        _mockServicioUsuarios
            .Setup(s => s.ObtenerInformacionUsuariosAsync(It.IsAny<IReadOnlyCollection<Guid>>(), It.IsAny<Guid?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<Guid, (string?, string?, string?)>());
        _mockServicioUsuarios
            .Setup(s => s.ObtenerNombresLugaresAsync(It.IsAny<IReadOnlyCollection<Guid>>(), It.IsAny<Guid?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<Guid, string>());
        _mockObtenerNombrePerfilPorId
            .Setup(p => p.ObtenerNombrePerfilAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((string?)null);

        var contexto = new ContextoReporteIncentivosDto
        {
            FechaInicio = InicioMesEjemplo,
            FechaFin = FinMesEjemplo,
            Pagina = 2,
            TamanoPagina = 3
        };

        var resultado = await _casoDeUso.EjecutarAsync(
            Guid.NewGuid().ToString(),
            ReporteIncentivosPorPuntosCodigosConstantes.ResumenIncentivosInternacional,
            contexto,
            CancellationToken.None);

        Assert.NotNull(resultado);
        Assert.True(resultado.EsPaginada);
        Assert.Equal(3, resultado.Datos!.Count);
        Assert.Equal(10, resultado.TotalRegistros);
        Assert.Equal(2, resultado.Pagina);
        Assert.Equal(3, resultado.TamanoPagina);
    }

    [Fact]
    public async Task EjecutarAsync_ConDetalleInternacionalPorPersona_YUnSoloVendedor_DeberiaEjecutarSinValidacion()
    {
        _mockConsultarPuntos
            .Setup(p => p.ConsultarDetallePorPersonaAsync(It.IsAny<ConsultarIncentivosPuntosSolicitudDto>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(RespuestaConsultaRepositorio<IncentivosPuntosDetallePorPersonaDto>.SinPaginacion(new List<IncentivosPuntosDetallePorPersonaDto>()));

        var idVendedor = Guid.NewGuid();
        var contexto = new ContextoReporteIncentivosDto
        {
            FechaInicio = InicioMesEjemplo,
            FechaFin = FinMesEjemplo,
            Vendedores = new List<string> { idVendedor.ToString() }
        };

        var resultado = await _casoDeUso.EjecutarAsync(
            Guid.NewGuid().ToString(),
            ReporteIncentivosPorPuntosCodigosConstantes.DetalleIncentivosInternacionalPorPersona,
            contexto,
            CancellationToken.None);

        Assert.NotNull(resultado);
        Assert.Empty(resultado.Datos!);
    }

    [Fact]
    public async Task EjecutarAsync_ConDetalleInternacionalPorPersona_YUnSoloGerente_DeberiaEjecutarSinValidacion()
    {
        _mockConsultarPuntos
            .Setup(p => p.ConsultarDetallePorPersonaAsync(It.IsAny<ConsultarIncentivosPuntosSolicitudDto>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(RespuestaConsultaRepositorio<IncentivosPuntosDetallePorPersonaDto>.SinPaginacion(new List<IncentivosPuntosDetallePorPersonaDto>()));

        var idGerente = Guid.NewGuid();
        var contexto = new ContextoReporteIncentivosDto
        {
            FechaInicio = InicioMesEjemplo,
            FechaFin = FinMesEjemplo,
            Gerentes = new List<string> { idGerente.ToString() }
        };

        var resultado = await _casoDeUso.EjecutarAsync(
            Guid.NewGuid().ToString(),
            "detalleincentivosinternacionalporpersona",
            contexto,
            CancellationToken.None);

        Assert.NotNull(resultado);
        Assert.Empty(resultado.Datos!);
    }

    [Fact]
    public async Task EjecutarAsync_ConDetalleInternacionalPorPersona_YVariosVendedores_DeberiaLanzarValidacionDominioException()
    {
        var contexto = new ContextoReporteIncentivosDto
        {
            FechaInicio = InicioMesEjemplo,
            FechaFin = FinMesEjemplo,
            Vendedores = new List<string> { Guid.NewGuid().ToString(), Guid.NewGuid().ToString() }
        };

        await Assert.ThrowsAsync<ValidacionDominioException>(() =>
            _casoDeUso.EjecutarAsync(
                Guid.NewGuid().ToString(),
                ReporteIncentivosPorPuntosCodigosConstantes.DetalleIncentivosInternacionalPorPersona,
                contexto,
                CancellationToken.None));
    }

    [Fact]
    public async Task EjecutarAsync_SoloFiltroLugarSinVendedores_DeberiaExpandirLugaresYLlamarConsultarResumen()
    {
        var idCompania = Guid.NewGuid();
        var idLugarRaiz = Guid.NewGuid();
        var idExpandido = Guid.NewGuid();

        _mockServicioUsuarios
            .Setup(s => s.ObtenerIdsLugaresExpandidosConHijosAsync(
                idCompania,
                It.Is<IReadOnlyList<Guid>>(l => l.Count == 1 && l[0] == idLugarRaiz),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Guid> { idExpandido });

        ConsultarIncentivosPuntosSolicitudDto? solicitudCapturada = null;
        _mockConsultarPuntos
            .Setup(p => p.ConsultarResumenPorMesAsync(It.IsAny<ConsultarIncentivosPuntosSolicitudDto>(), It.IsAny<CancellationToken>()))
            .Callback<ConsultarIncentivosPuntosSolicitudDto, CancellationToken>((s, _) => solicitudCapturada = s)
            .ReturnsAsync(RespuestaConsultaRepositorio<IncentivosPuntosResumenMesFilaDto>.SinPaginacion(new List<IncentivosPuntosResumenMesFilaDto>()));

        var contexto = new ContextoReporteIncentivosDto
        {
            FechaInicio = InicioMesEjemplo,
            FechaFin = FinMesEjemplo,
            IdLugar = new List<string> { idLugarRaiz.ToString() }
        };

        var resultado = await _casoDeUso.EjecutarAsync(
            idCompania.ToString(),
            ReporteIncentivosPorPuntosCodigosConstantes.ResumenIncentivoPuntos,
            contexto,
            CancellationToken.None);

        Assert.NotNull(resultado);
        Assert.NotNull(solicitudCapturada?.IdLugar);
        Assert.Contains(idExpandido.ToString(), solicitudCapturada!.IdLugar!);
    }

    [Fact]
    public async Task EjecutarAsync_SoloFiltroLugar_ConExpansionVacia_DeberiaRetornarSinLlamarConsultarPuntos()
    {
        var idCompania = Guid.NewGuid();
        var idLugarRaiz = Guid.NewGuid();

        _mockServicioUsuarios
            .Setup(s => s.ObtenerIdsLugaresExpandidosConHijosAsync(
                It.IsAny<Guid>(),
                It.IsAny<IReadOnlyList<Guid>>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Guid>());

        var contexto = new ContextoReporteIncentivosDto
        {
            FechaInicio = InicioMesEjemplo,
            FechaFin = FinMesEjemplo,
            IdLugar = new List<string> { idLugarRaiz.ToString() }
        };

        var resultado = await _casoDeUso.EjecutarAsync(
            idCompania.ToString(),
            ReporteIncentivosPorPuntosCodigosConstantes.ResumenIncentivoPuntos,
            contexto,
            CancellationToken.None);

        Assert.NotNull(resultado);
        Assert.Empty(resultado.Datos!);
        _mockConsultarPuntos.Verify(
            p => p.ConsultarResumenPorMesAsync(It.IsAny<ConsultarIncentivosPuntosSolicitudDto>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task EjecutarAsync_ConLugarSinNombreEnCatalogo_DeberiaDejarNombresLugaresConcatenadosNull()
    {
        var idVendedor = Guid.NewGuid();
        var idLugar = Guid.NewGuid();

        _mockConsultarPuntos
            .Setup(p => p.ConsultarDetalleListadoAsync(It.IsAny<ConsultarIncentivosPuntosSolicitudDto>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(RespuestaConsultaRepositorio<IncentivosPuntosDetalleListadoFilaDto>.SinPaginacion(
                new List<IncentivosPuntosDetalleListadoFilaDto>
                {
                    new()
                    {
                        IdVendedor = idVendedor,
                        IdLugaresConcatenados = idLugar.ToString()
                    }
                }));

        _mockServicioUsuarios
            .Setup(s => s.ObtenerInformacionUsuariosAsync(
                It.IsAny<IReadOnlyCollection<Guid>>(),
                It.IsAny<Guid?>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<Guid, (string?, string?, string?)>());
        _mockServicioUsuarios
            .Setup(s => s.ObtenerNombresLugaresAsync(
                It.IsAny<IReadOnlyCollection<Guid>>(),
                It.IsAny<Guid?>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<Guid, string>());
        _mockObtenerNombrePerfilPorId
            .Setup(p => p.ObtenerNombrePerfilAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((string?)null);

        var resultado = await _casoDeUso.EjecutarAsync(
            Guid.NewGuid().ToString(),
            ReporteIncentivosPorPuntosCodigosConstantes.DetalleIncentivosInternacional,
            new ContextoReporteIncentivosDto
            {
                FechaInicio = InicioMesEjemplo,
                FechaFin = FinMesEjemplo
            },
            CancellationToken.None);

        Assert.Single(resultado.Datos!);
        Assert.Null(resultado.Datos[0]["nombresLugaresConcatenados"]);
    }
}
