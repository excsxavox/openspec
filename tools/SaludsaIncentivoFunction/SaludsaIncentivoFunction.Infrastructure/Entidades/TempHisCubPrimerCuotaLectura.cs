namespace SaludSa.IncentivoFunction.Infrastructure.Entidades;

/// <summary>
/// Entidad de sólo lectura para Ventas.TEMP_HIS_CUB_PRIMER_CUOTA.
/// Se usa para determinar ventas cobradas (join con Ventas.IdContratoAffinity = ID_CLIENTE_PLAN_PRODUCTO).
/// </summary>
internal class TempHisCubPrimerCuotaLectura
{
    /// <summary>
    /// Identificador cliente-plan-producto; coincide con Ventas.IdContratoAffinity (en rango int).
    /// </summary>
    public int IdClientePlanProducto { get; set; }

    /// <summary>
    /// Fecha en que se pagó la primera cuota (para puntos cobrados en meses anteriores).
    /// </summary>
    public DateTime? CmpFechaPagada { get; set; }
}
