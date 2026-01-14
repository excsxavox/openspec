namespace SaludSa.Seguridad.Core.ProteccionDatos.Aplicacion.Puertos;

/// <summary>
/// Puerto de entrada para el caso de uso de desencriptación de datos sensibles
/// </summary>
public interface IDesencriptarDatoSensibleCasoDeUso
{
    Task<string> EjecutarAsync(string datoEncriptado, string proposito);
}