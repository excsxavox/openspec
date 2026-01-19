using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Puertos;

namespace SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Puertos;

public interface IGeneradorPlantillaUsuario
{
    byte[] Generar(DatosPlantillaUsuarioExcel datosPlantilla);
}
