using System.IO;
using Moq;
using SaludSa.Autenticacion.Core.Autenticacion.Aplicacion.CasosDeUso;
using SaludSa.Autenticacion.Core.Autenticacion.Aplicacion.Contratos;
using SaludSa.Autenticacion.Core.Autenticacion.Aplicacion.Pipeline;
using SaludSa.Autenticacion.Core.Autenticacion.Dominio.Enums;
using SaludSa.Autenticacion.Core.Autenticacion.Dominio.Servicios;
using SaludSa.Compartido.Dominio.Resultados;
using SaludSa.Compartido.Logging.Abstractions;

namespace SaludSa.Autenticacion.Core.PruebasUnitarias.Autenticacion.Aplicacion.CasosDeUso;

/// <summary>
/// Pruebas unitarias para <see cref="DevolucionLlamadaCasoDeUso"/>.
/// </summary>
public class DevolucionLlamadaCasoDeUsoPruebasUnitarias
{
    private const string MensajeErrorInternoIncompleto = "Error interno al procesar autenticación. Intente nuevamente.";
    private const string MensajeErrorExcepcion = "Error al procesar autenticación. Intente nuevamente.";

    /// <summary>
    /// Si la cadena deja errores en el contexto, debe fallar, auditar login fallido y advertir en log.
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_ConErroresEnCadena_DebeFalloYAuditarLoginFallido()
    {
        var fabrica = new Mock<IFabricaCadenaCallback>();
        var manipulador = new ManipuladorCallbackPrueba(c => c.AgregarError("error-cadena"));
        ConfigurarFabrica(fabrica, manipulador);
        var (caso, logger, auditoria, _, _) = CrearCasoDeUso(fabrica);

        var resultado = await caso.EjecutarAsync(
            new DevolucionLlamadaSolicitud("code", "state"),
            "192.168.0.1",
            "Mozilla",
            "corr-1");

        Assert.False(resultado.EsExitoso);
        Assert.Contains("error-cadena", resultado.Errores);
        logger.Verify(l => l.Warning(It.Is<string>(m => m.Contains("Callback falló", StringComparison.Ordinal))), Times.Once);
        auditoria.Verify(a => a.RegistrarEventoAsync(It.IsAny<AuditoriaEventoBase>()), Times.Once);
    }

    /// <summary>
    /// Sin errores pero sin tokens ni usuario debe tratarse como flujo incompleto.
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_FlujoIncompleto_DebeFalloYRegistrarAuditoria()
    {
        var fabrica = new Mock<IFabricaCadenaCallback>();
        var manipulador = new ManipuladorCallbackPrueba(_ => { });
        ConfigurarFabrica(fabrica, manipulador);
        var (caso, logger, auditoria, _, _) = CrearCasoDeUso(fabrica);

        var resultado = await caso.EjecutarAsync(
            new DevolucionLlamadaSolicitud("c", "s"),
            "ip",
            "ua",
            "corr-2");

        Assert.False(resultado.EsExitoso);
        Assert.Equal(MensajeErrorInternoIncompleto, resultado.Errores.Single());
        logger.Verify(l => l.Info(It.Is<string>(m => m.Contains("Flujo incompleto", StringComparison.Ordinal))), Times.Once);
        auditoria.Verify(a => a.RegistrarEventoAsync(It.IsAny<AuditoriaEventoBase>()), Times.Once);
    }

    /// <summary>
    /// Flujo completo en contexto debe devolver éxito con tokens y registrar login exitoso.
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_FlujoCompleto_DebeExitoYLoginExitoso()
    {
        var idUsuario = Guid.NewGuid();
        var usuario = new UsuarioDto(
            idUsuario,
            "ok@test.com",
            "Nom",
            "Ape",
            "Nom Ape",
            "INTERNO",
            null,
            true,
            null);
        var fabrica = new Mock<IFabricaCadenaCallback>();
        var manipulador = new ManipuladorCallbackPrueba(c =>
        {
            c.AccessToken = "access-jwt";
            c.RefreshToken = "refresh-secreto";
            c.Usuario = usuario;
            c.InfoUsuarioMicrosoft = new InfoUsuarioMicrosoftRespuesta("ok@test.com", "Desde Ms", "ext-1");
        });
        ConfigurarFabrica(fabrica, manipulador);
        var (caso, _, auditoria, _, proveedor) = CrearCasoDeUso(fabrica);
        proveedor.Setup(p => p.ObtenerAccessTokenExpirationMinutesAsync()).ReturnsAsync(25);

        var resultado = await caso.EjecutarAsync(
            new DevolucionLlamadaSolicitud("cod", "st"),
            "10.0.0.1",
            "Chrome",
            "corr-3");

        Assert.True(resultado.EsExitoso);
        Assert.NotNull(resultado.Valor);
        Assert.Equal("access-jwt", resultado.Valor!.AccessToken);
        Assert.Equal("refresh-secreto", resultado.Valor.RefreshToken);
        Assert.Equal(TipoToken.Bearer.ToStringValue(), resultado.Valor.TokenType);
        Assert.Equal(25 * 60, resultado.Valor.ExpiresIn);
        Assert.Equal("ok@test.com", resultado.Valor.Usuario.Correo);
        auditoria.Verify(a => a.RegistrarEventoAsync(It.IsAny<AuditoriaEventoBase>()), Times.Once);
    }

    /// <summary>
    /// Con IdCompania debe enriquecer la respuesta cuando gRPC encuentra compañía.
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_ConIdCompaniaEncontrada_DebeIncluirDatosCompania()
    {
        var idTenant = Guid.NewGuid();
        var usuario = new UsuarioDto(
            Guid.NewGuid(),
            "c@test.com",
            "N",
            "A",
            null,
            "INTERNO",
            idTenant,
            true,
            7);
        var fabrica = new Mock<IFabricaCadenaCallback>();
        var manipulador = new ManipuladorCallbackPrueba(c =>
        {
            c.AccessToken = "a";
            c.RefreshToken = "r";
            c.Usuario = usuario;
            c.InfoUsuarioMicrosoft = new InfoUsuarioMicrosoftRespuesta("c@test.com", null, null);
        });
        ConfigurarFabrica(fabrica, manipulador);
        var (caso, _, _, clientes, proveedor) = CrearCasoDeUso(fabrica);
        proveedor.Setup(p => p.ObtenerAccessTokenExpirationMinutesAsync()).ReturnsAsync(10);
        clientes.Setup(c => c.ObtenerIdAffinityPorCompaniaAsync(idTenant, It.IsAny<CancellationToken>()))
            .ReturnsAsync((100, true, Guid.NewGuid(), "ROL", "Comp SA"));

        var resultado = await caso.EjecutarAsync(
            new DevolucionLlamadaSolicitud("c", "s"),
            "ip",
            "ua",
            "corr-4");

        Assert.True(resultado.EsExitoso);
        Assert.Equal(100, resultado.Valor!.Usuario.IdAffinity);
        Assert.Equal("ROL", resultado.Valor.Usuario.CodigoRol);
        Assert.Equal("Comp SA", resultado.Valor.Usuario.NombreCompania);
    }

    /// <summary>
    /// Si gRPC falla al obtener compañía, el login sigue siendo exitoso y se registra error en log.
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_ErrorAffinity_DebeContinuarSinDatosExtra()
    {
        var idTenant = Guid.NewGuid();
        var usuario = new UsuarioDto(
            Guid.NewGuid(),
            "e@test.com",
            "N",
            "A",
            null,
            "INTERNO",
            idTenant,
            true,
            null);
        var fabrica = new Mock<IFabricaCadenaCallback>();
        var manipulador = new ManipuladorCallbackPrueba(c =>
        {
            c.AccessToken = "a";
            c.RefreshToken = "r";
            c.Usuario = usuario;
            c.InfoUsuarioMicrosoft = new InfoUsuarioMicrosoftRespuesta("e@test.com", null, null);
        });
        ConfigurarFabrica(fabrica, manipulador);
        var (caso, logger, _, clientes, proveedor) = CrearCasoDeUso(fabrica);
        proveedor.Setup(p => p.ObtenerAccessTokenExpirationMinutesAsync()).ReturnsAsync(5);
        clientes.Setup(c => c.ObtenerIdAffinityPorCompaniaAsync(idTenant, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new IOException("grpc"));

        var resultado = await caso.EjecutarAsync(
            new DevolucionLlamadaSolicitud("c", "s"),
            "ip",
            "ua",
            "corr-5");

        Assert.True(resultado.EsExitoso);
        Assert.Null(resultado.Valor!.Usuario.IdAffinity);
        logger.Verify(
            l => l.Error(It.Is<string>(m => m.Contains("CompaniaNegocio", StringComparison.Ordinal)), It.IsAny<Exception>()),
            Times.Once);
    }

    /// <summary>
    /// Excepción no controlada en la cadena debe mapearse a fallo y auditar.
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_ExcepcionEnCadena_DebeFalloYRegistrarAuditoria()
    {
        var fabrica = new Mock<IFabricaCadenaCallback>();
        var manipulador = new ManipuladorCallbackPrueba(_ => throw new InvalidOperationException("fallo cadena"));
        ConfigurarFabrica(fabrica, manipulador);
        var (caso, logger, auditoria, _, _) = CrearCasoDeUso(fabrica);

        var resultado = await caso.EjecutarAsync(
            new DevolucionLlamadaSolicitud("c", "s"),
            "ip",
            "ua",
            "corr-6");

        Assert.False(resultado.EsExitoso);
        Assert.Equal(MensajeErrorExcepcion, resultado.Errores.Single());
        logger.Verify(
            l => l.Error("Excepción no controlada al procesar callback OAuth", It.IsAny<Exception>()),
            Times.Once);
        auditoria.Verify(a => a.RegistrarEventoAsync(It.IsAny<AuditoriaEventoBase>()), Times.Once);
    }

    private static void ConfigurarFabrica(Mock<IFabricaCadenaCallback> fabrica, CallbackHandler cadena)
    {
        fabrica.Setup(f => f.CrearCadena()).Returns(cadena);
    }

    private static (
        DevolucionLlamadaCasoDeUso Caso,
        Mock<ILoggerPort> Logger,
        Mock<IAuditoriaPort> Auditoria,
        Mock<IServicioClienteUsuarios> Clientes,
        Mock<IProveedorConfiguracionJwt> Proveedor)
        CrearCasoDeUso(Mock<IFabricaCadenaCallback> fabrica)
    {
        var logger = new Mock<ILoggerPort>();
        var auditoria = new Mock<IAuditoriaPort>();
        auditoria.Setup(a => a.RegistrarEventoAsync(It.IsAny<AuditoriaEventoBase>())).Returns(Task.CompletedTask);
        var clientes = new Mock<IServicioClienteUsuarios>();
        var proveedor = new Mock<IProveedorConfiguracionJwt>();
        var caso = new DevolucionLlamadaCasoDeUso(
            fabrica.Object,
            logger.Object,
            auditoria.Object,
            clientes.Object,
            proveedor.Object);
        return (caso, logger, auditoria, clientes, proveedor);
    }

    /// <summary>
    /// Handler de prueba que ejecuta una acción sobre el contexto (simula la cadena OAuth).
    /// </summary>
    private sealed class ManipuladorCallbackPrueba : CallbackHandler
    {
        private readonly Action<CallbackContexto> _accion;

        /// <summary>
        /// Inicializa el handler con la acción a aplicar al contexto.
        /// </summary>
        public ManipuladorCallbackPrueba(Action<CallbackContexto> accion)
        {
            _accion = accion;
        }

        /// <inheritdoc />
        protected override Task EjecutarAsync(CallbackContexto contexto, CancellationToken cancellationToken)
        {
            _accion(contexto);
            return Task.CompletedTask;
        }
    }
}
