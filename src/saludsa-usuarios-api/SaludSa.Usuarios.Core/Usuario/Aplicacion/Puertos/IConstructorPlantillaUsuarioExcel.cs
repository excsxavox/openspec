namespace SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Puertos;

/// <summary>
/// Puerto para construir la configuración JSON de la plantilla Excel de usuarios
/// </summary>
public interface IConstructorPlantillaUsuarioExcel
{
    /// <summary>
    /// Construye la configuración JSON para la plantilla Excel de usuarios
    /// </summary>
    /// <param name="datosPlantilla">Datos necesarios para construir la plantilla</param>
    /// <returns>Configuración JSON como string</returns>
    string ConstruirConfiguracion(DatosPlantillaUsuarioExcel datosPlantilla);
}

/// <summary>
/// DTO con los datos necesarios para construir la plantilla Excel
/// </summary>
public class DatosPlantillaUsuarioExcel
{
    public List<(string Codigo, string Descripcion)> TiposIdentificacion { get; set; } = new();
    public List<(string Codigo, string Descripcion)> Perfiles { get; set; } = new();
    public List<(Guid IdZona, string TipoZona, string NombreZona)> Jerarquias { get; set; } = new();
    public List<List<string>> ZonificacionFilas { get; set; } = new();
    public List<string> TiposZonaPorNivel { get; set; } = new();
}
