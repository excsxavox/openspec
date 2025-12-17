namespace SaludSa.Catalogos.Api.Servicios;

/// <summary>
/// Servicio para trackear el estado de la precarga inicial
/// Usado por el readiness probe de Kubernetes/Azure
/// </summary>
public interface IServicioEstadoPrecarga
{
    /// <summary>
    /// Indica si la precarga inicial ya se completó
    /// </summary>
    bool PrecargaCompletada { get; }
    
    /// <summary>
    /// Fecha y hora de la última precarga exitosa
    /// </summary>
    DateTime? FechaPrecarga { get; }
    
    /// <summary>
    /// Marca la precarga como completada
    /// </summary>
    void MarcarCompletada();
}


