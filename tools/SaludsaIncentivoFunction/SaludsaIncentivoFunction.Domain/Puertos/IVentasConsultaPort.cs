namespace SaludSa.IncentivoFunction.Domain.Puertos;

/// <summary>
/// Puerto de salida agregado para consultas de ventas e incentivos (resumen, Hunter, Internacional y equipo por zonificación).
/// Las capacidades están particionadas en interfaces específicas para dependencias más claras en casos de uso.
/// </summary>
public interface IVentasConsultaPort
    : IVentasResumenConsultaPort,
      IVentasHunterConsultaPort,
      IVentasInternacionalConsultaPort,
      IVentasEquipoZonificacionConsultaPort
{
}
