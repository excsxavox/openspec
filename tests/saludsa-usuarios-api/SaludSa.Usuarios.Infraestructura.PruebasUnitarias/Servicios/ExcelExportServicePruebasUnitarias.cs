using Moq;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Contratos;
using SaludSa.Usuarios.Infraestructura.Servicios;

namespace SaludSa.Usuarios.Infraestructura.PruebasUnitarias.Servicios;

/// <summary>
/// Pruebas unitarias para <see cref="ExcelExportService"/>.
/// </summary>
public class ExcelExportServicePruebasUnitarias
{
    [Fact]
    public void Constructor_ConLoggerNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() => new ExcelExportService(null!));
        Assert.Equal("loggerEventGrid", ex.ParamName);
    }

    [Fact]
    public void ExportarUsuarios_ListaVacia_DeberiaRetornarBytesConEncabezados()
    {
        var mockLogger = new Mock<ILoggerPort>();
        var servicio = new ExcelExportService(mockLogger.Object);

        var resultado = servicio.ExportarUsuarios(new List<UsuarioListadoRespuesta>());

        Assert.NotNull(resultado);
        Assert.NotEmpty(resultado);
    }

    [Fact]
    public void ExportarUsuarios_ConUnUsuario_DeberiaRetornarBytesConDatos()
    {
        var mockLogger = new Mock<ILoggerPort>();
        var servicio = new ExcelExportService(mockLogger.Object);
        var usuarios = new List<UsuarioListadoRespuesta>
        {
            new(
                IdUsuario: Guid.NewGuid(),
                SecuencialUsuario: 1,
                Nombres: "Juan",
                Apellidos: "Pérez",
                Identificacion: "1234567890",
                Correo: "juan@test.com",
                Estado: "Activo",
                Perfil: "Admin")
        };

        var resultado = servicio.ExportarUsuarios(usuarios);

        Assert.NotNull(resultado);
        Assert.NotEmpty(resultado);
    }

    [Fact]
    public void ExportarUsuarios_ConVariosUsuarios_DeberiaRetornarBytes()
    {
        var mockLogger = new Mock<ILoggerPort>();
        var servicio = new ExcelExportService(mockLogger.Object);
        var usuarios = new List<UsuarioListadoRespuesta>
        {
            new(Guid.NewGuid(), 1, "A", "B", "123", "a@b.com", "Activo", "P1"),
            new(Guid.NewGuid(), 2, "C", "D", "456", "c@d.com", "Activo", "P2")
        };

        var resultado = servicio.ExportarUsuarios(usuarios);

        Assert.NotNull(resultado);
        Assert.NotEmpty(resultado);
    }
}
