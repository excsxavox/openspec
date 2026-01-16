using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Puertos;
using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Servicios;

namespace SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Servicios;

public class GeneradorPlantillaUsuario : IGeneradorPlantillaUsuario
{
    private readonly IServicioExcelPlantilla _servicioExcelPlantilla;
    private readonly IConstructorPlantillaUsuarioExcel _constructorPlantillaUsuarioExcel;

    public GeneradorPlantillaUsuario(
        IServicioExcelPlantilla servicioExcelPlantilla,
        IConstructorPlantillaUsuarioExcel constructorPlantillaUsuarioExcel)
    {
        _servicioExcelPlantilla = servicioExcelPlantilla ?? throw new ArgumentNullException(nameof(servicioExcelPlantilla));
        _constructorPlantillaUsuarioExcel = constructorPlantillaUsuarioExcel
            ?? throw new ArgumentNullException(nameof(constructorPlantillaUsuarioExcel));
    }

    public byte[] Generar(DatosPlantillaUsuarioExcel datosPlantilla)
    {
        if (datosPlantilla == null)
        {
            throw new ArgumentNullException(nameof(datosPlantilla));
        }

        var jsonConfig = _constructorPlantillaUsuarioExcel.ConstruirConfiguracion(datosPlantilla);
        return _servicioExcelPlantilla.GenerarExcelDesdeJson(jsonConfig);
    }
}
