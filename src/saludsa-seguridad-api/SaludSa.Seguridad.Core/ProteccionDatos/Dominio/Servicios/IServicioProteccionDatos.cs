namespace SaludSa.Seguridad.Core.ProteccionDatos.Dominio.Servicios;

/// <summary>
/// Servicio de dominio para protección de datos sensibles usando Data Protection
/// </summary>
public interface IServicioProteccionDatos
{
    /// <summary>
    /// Encripta un dato sensible usando un propósito específico
    /// </summary>
    string Encriptar(string datoPlano, string proposito);

    /// <summary>
    /// Desencripta un dato sensible usando un propósito específico
    /// </summary>
    string Desencriptar(string datoEncriptado, string proposito);

    /// <summary>
    /// Genera un valor enmascarado para mostrar en logs/UI
    /// </summary>
    string Enmascarar(string dato, int caracteresVisibles = 4);
}
