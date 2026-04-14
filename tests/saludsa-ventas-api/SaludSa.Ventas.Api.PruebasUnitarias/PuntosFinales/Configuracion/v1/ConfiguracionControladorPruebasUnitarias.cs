using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Moq;
using SaludSa.Compartido.Dominio.Resultados;
using SaludSa.Ventas.Api.PuntosFinales.Configuracion.v1;
using SaludSa.Ventas.Core.Contratos.NuevaVenta;
using SaludSa.Ventas.Core.Servicios;

namespace SaludSa.Ventas.Api.PruebasUnitarias.PuntosFinales.Configuracion.v1;

/// <summary>
/// Pruebas unitarias para <see cref="ConfiguracionControlador"/>.
/// </summary>
public class ConfiguracionControladorPruebasUnitarias
{
    private readonly Mock<IConfiguracionNuevaVentaServicio> _mockServicio = new();

    private ConfiguracionControlador CrearControlador() =>
        new(_mockServicio.Object)
        {
            ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() }
        };

    /// <summary>
    /// Tipos de cliente inválidos en grupos de productos devuelven 400.
    /// </summary>
    [Fact]
    public async Task ObtenerGruposProductos_ConTipoInvalido_DeberiaRetornarBadRequest()
    {
        var controlador = CrearControlador();

        var resultado = await controlador.ObtenerGruposProductos("otro");

        var bad = Assert.IsType<BadRequestObjectResult>(resultado);
        var envoltorio = Assert.IsType<Resultado<string>>(bad.Value);
        Assert.True(envoltorio.EsFallido);
    }

    /// <summary>
    /// Tipo de cliente válido delega al servicio y devuelve 200.
    /// </summary>
    [Fact]
    public async Task ObtenerGruposProductos_ConTipoValido_DeberiaRetornarOk()
    {
        var esperado = new GruposProductosConfigRespuesta();
        _mockServicio
            .Setup(s => s.ObtenerGruposProductosAsync("individual", null))
            .ReturnsAsync(esperado);

        var controlador = CrearControlador();
        var resultado = await controlador.ObtenerGruposProductos("INDIVIDUAL");

        var ok = Assert.IsType<OkObjectResult>(resultado);
        var envoltorio = Assert.IsType<Resultado<GruposProductosConfigRespuesta>>(ok.Value);
        Assert.True(envoltorio.EsExitoso);
        Assert.Same(esperado, envoltorio.Valor);
    }

    /// <summary>
    /// Planes disponibles rechazan tipos de cliente no permitidos.
    /// </summary>
    [Fact]
    public async Task ObtenerPlanesDisponibles_ConTipoInvalido_DeberiaRetornarBadRequest()
    {
        var controlador = CrearControlador();

        var resultado = await controlador.ObtenerPlanesDisponibles("xyz");

        Assert.IsType<BadRequestObjectResult>(resultado);
    }

    /// <summary>
    /// Planes de hogar solo admiten individual o empresas.
    /// </summary>
    [Fact]
    public async Task ObtenerPlanesHogar_ConVip_DeberiaRetornarBadRequest()
    {
        var controlador = CrearControlador();

        var resultado = await controlador.ObtenerPlanesHogar("vip");

        Assert.IsType<BadRequestObjectResult>(resultado);
    }

    /// <summary>
    /// <see cref="ArgumentException"/> del servicio en formulario contratante se traduce en 400.
    /// </summary>
    [Fact]
    public async Task ObtenerConfigFormularioDatosContratante_ConArgumentException_DeberiaRetornarBadRequest()
    {
        _mockServicio
            .Setup(s => s.ObtenerConfigFormularioAsync("datosContratante", It.IsAny<string>(), It.IsAny<string?>(), null))
            .ThrowsAsync(new ArgumentException("tipo inválido"));

        var controlador = CrearControlador();
        var resultado = await controlador.ObtenerConfigFormularioDatosContratante();

        Assert.IsType<BadRequestObjectResult>(resultado);
    }
}
