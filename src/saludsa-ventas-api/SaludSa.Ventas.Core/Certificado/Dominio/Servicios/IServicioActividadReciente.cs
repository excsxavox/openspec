using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace SaludSa.Ventas.Core.Certificado.Dominio.Servicios;

/// <summary>
/// Servicio de dominio para obtener actividad reciente
/// </summary>
public interface IServicioActividadReciente
{
    /// <summary>
    /// Obtiene las ventas más recientes para construir la actividad
    /// </summary>
    Task<IEnumerable<ActividadReciente>> ObtenerActividadesAsync(
        Guid? idCliente,
        Guid? idVendedor,
        int limite,
        CancellationToken cancellationToken = default);
}

/// <summary>
/// Entidad de dominio que representa una actividad reciente
/// </summary>
public sealed class ActividadReciente
{
    public Guid IdVenta { get; init; }
    public DateTime FechaCreacion { get; init; }
    public string IdCatEstado { get; init; } = string.Empty;
    public string IdCatPeriodicidadPago { get; init; } = string.Empty;
    public int IdPlan { get; init; }
    public Guid IdCompania { get; init; }
}
