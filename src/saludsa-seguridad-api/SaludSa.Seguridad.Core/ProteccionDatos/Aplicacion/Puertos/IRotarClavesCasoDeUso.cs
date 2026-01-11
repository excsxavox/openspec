namespace SaludSa.Seguridad.Core.ProteccionDatos.Aplicacion.Puertos;

/// <summary>
/// Puerto de entrada para el caso de uso de rotación de claves
/// </summary>
public interface IRotarClavesCasoDeUso
{
    Task EjecutarAsync();
}