using Moq;
using SaludSa.Compartido.Aplicacion.Contratos;
using SaludSa.Compartido.Dominio.Excepciones;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.CasosDeUso;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.Contratos;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.Puertos;

namespace SaludSa.Ventas.Core.PruebasUnitarias.Incentivo.Aplicacion.CasosDeUso;

public sealed class ConsultarResumenIncentivosVentasPorPeriodoCasoDeUsoPruebasUnitarias
{
    [Fact]
    public async Task EjecutarAsync_UnMes_DelegaEnCasoDeUsoMensual()
    {
        var mensual = new Mock<IConsultarResumenIncentivosVentasMensualCasoDeUso>();
        var ambito = new Mock<IConsultarResumenIncentivosVentasMensualEnAmbitoAisladoCasoDeUso>();
        var esperado = RespuestaConsultaRepositorio<ResumenIncentivosVentasMensualFilaDto>.SinPaginacion(
            new List<ResumenIncentivosVentasMensualFilaDto>());
        mensual
            .Setup(x => x.EjecutarAsync(It.IsAny<ConsultarResumenIncentivosVentasMensualSolicitudDto>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(esperado);

        var sut = new ConsultarResumenIncentivosVentasPorPeriodoCasoDeUso(mensual.Object, ambito.Object);
        var solicitud = new ConsultarResumenIncentivosVentasMensualSolicitudDto
        {
            IdCompania = Guid.NewGuid().ToString(),
            CodigoPerfil = "PERFIL_X",
            FechaInicio = new DateTime(2016, 2, 1),
            FechaFin = new DateTime(2016, 2, 29),
            Pagina = 2,
            TamanoPagina = 10
        };

        var resultado = await sut.EjecutarAsync(solicitud, CancellationToken.None);

        Assert.Same(esperado, resultado);
        mensual.Verify(
            x => x.EjecutarAsync(
                It.Is<ConsultarResumenIncentivosVentasMensualSolicitudDto>(s =>
                    s.FechaInicio == solicitud.FechaInicio && s.FechaFin == solicitud.FechaFin && s.Pagina == 2 && s.TamanoPagina == 10),
                It.IsAny<CancellationToken>()),
            Times.Once);
        ambito.Verify(
            x => x.EjecutarAsync(It.IsAny<ConsultarResumenIncentivosVentasMensualSolicitudDto>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task EjecutarAsync_Trimestre_LlamaTresVecesAmbitoAisladoYSumaVentas()
    {
        var mensual = new Mock<IConsultarResumenIncentivosVentasMensualCasoDeUso>();
        var ambito = new Mock<IConsultarResumenIncentivosVentasMensualEnAmbitoAisladoCasoDeUso>();
        var idUsuario = Guid.NewGuid();

        ambito
            .Setup(x => x.EjecutarAsync(It.IsAny<ConsultarResumenIncentivosVentasMensualSolicitudDto>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((ConsultarResumenIncentivosVentasMensualSolicitudDto s, CancellationToken _) =>
                RespuestaConsultaRepositorio<ResumenIncentivosVentasMensualFilaDto>.SinPaginacion(
                    new List<ResumenIncentivosVentasMensualFilaDto>
                    {
                        new()
                        {
                            IdUsuario = idUsuario,
                            TotalVentas = 1,
                            NumeroVendedores = 1
                        }
                    }));

        var sut = new ConsultarResumenIncentivosVentasPorPeriodoCasoDeUso(mensual.Object, ambito.Object);
        var solicitud = new ConsultarResumenIncentivosVentasMensualSolicitudDto
        {
            IdCompania = Guid.NewGuid().ToString(),
            CodigoPerfil = "PERFIL_X",
            FechaInicio = new DateTime(2016, 1, 1),
            FechaFin = new DateTime(2016, 3, 31)
        };

        var resultado = await sut.EjecutarAsync(solicitud, CancellationToken.None);

        mensual.Verify(
            x => x.EjecutarAsync(It.IsAny<ConsultarResumenIncentivosVentasMensualSolicitudDto>(), It.IsAny<CancellationToken>()),
            Times.Never);
        ambito.Verify(
            x => x.EjecutarAsync(It.IsAny<ConsultarResumenIncentivosVentasMensualSolicitudDto>(), It.IsAny<CancellationToken>()),
            Times.Exactly(3));

        var fila = Assert.Single(resultado.Datos);
        Assert.Equal(idUsuario, fila.IdUsuario);
        Assert.Equal(3, fila.TotalVentas);
        Assert.Equal(3, fila.NumeroVendedores);
    }

    [Fact]
    public async Task EjecutarAsync_TrimestreConPaginacion_RetornaPaginaSobreFusionadas()
    {
        var mensual = new Mock<IConsultarResumenIncentivosVentasMensualCasoDeUso>();
        var ambito = new Mock<IConsultarResumenIncentivosVentasMensualEnAmbitoAisladoCasoDeUso>();
        ambito
            .Setup(x => x.EjecutarAsync(It.IsAny<ConsultarResumenIncentivosVentasMensualSolicitudDto>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(RespuestaConsultaRepositorio<ResumenIncentivosVentasMensualFilaDto>.SinPaginacion(
                new List<ResumenIncentivosVentasMensualFilaDto>
                {
                    new() { IdUsuario = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaa1") },
                    new() { IdUsuario = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbb2") }
                }));

        var sut = new ConsultarResumenIncentivosVentasPorPeriodoCasoDeUso(mensual.Object, ambito.Object);
        var solicitud = new ConsultarResumenIncentivosVentasMensualSolicitudDto
        {
            IdCompania = Guid.NewGuid().ToString(),
            CodigoPerfil = "PERFIL_X",
            FechaInicio = new DateTime(2016, 1, 1),
            FechaFin = new DateTime(2016, 3, 31),
            Pagina = 2,
            TamanoPagina = 1
        };

        var resultado = await sut.EjecutarAsync(solicitud, CancellationToken.None);

        Assert.True(resultado.EsPaginada);
        Assert.Equal(2, resultado.Pagina);
        Assert.Equal(1, resultado.TamanoPagina);
        Assert.Equal(2, resultado.TotalRegistros);
        var fila = Assert.Single(resultado.Datos);
        Assert.Equal(Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbb2"), fila.IdUsuario);
    }

    [Fact]
    public async Task EjecutarAsync_CodigoPerfilVacio_LanzaValidacionDominio()
    {
        var sut = new ConsultarResumenIncentivosVentasPorPeriodoCasoDeUso(
            Mock.Of<IConsultarResumenIncentivosVentasMensualCasoDeUso>(),
            Mock.Of<IConsultarResumenIncentivosVentasMensualEnAmbitoAisladoCasoDeUso>());

        await Assert.ThrowsAsync<ValidacionDominioException>(() =>
            sut.EjecutarAsync(
                new ConsultarResumenIncentivosVentasMensualSolicitudDto
                {
                    IdCompania = Guid.NewGuid().ToString(),
                    CodigoPerfil = "  ",
                    FechaInicio = new DateTime(2016, 1, 1),
                    FechaFin = new DateTime(2016, 1, 31)
                },
                CancellationToken.None));
    }
}
