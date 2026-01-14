namespace SaludSa.Seguridad.Core.ProteccionDatos.Aplicacion.Puertos;

/// <summary>
/// Puerto de entrada para el caso de uso de encriptación de datos sensibles
/// </summary>
public interface IEncriptarDatoSensibleCasoDeUso
{
    Task<string> EjecutarAsync(string datoPlano, string proposito);
}
