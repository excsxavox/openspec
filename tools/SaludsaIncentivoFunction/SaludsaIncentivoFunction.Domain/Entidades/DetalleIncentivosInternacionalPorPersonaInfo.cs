namespace SaludSa.IncentivoFunction.Domain.Entidades;

/// <summary>
/// Resultado del detalle de incentivos Internacional por persona (idVendedor o idGerente), ya agrupado:
/// un registro por persona con detallePorPlan y totales para que el orquestador solo llame a la regla una vez.
/// </summary>
public class DetalleIncentivosInternacionalPorPersonaInfo
{
    /// <summary>Identificador del vendedor o del gerente (cuando codigoPerfil = GERENTE).</summary>
    public Guid IdVendedor { get; init; }

    /// <summary>Detalle por plan: métricas y puntos por cada plan.</summary>
    public IReadOnlyList<DetallePorPlanItem> DetallePorPlan { get; init; } = Array.Empty<DetallePorPlanItem>();

    /// <summary>
    /// Solo perfil GERENTE con un <c>idGerente</c> en el filtro: ventas de todos los asesores en los lugares donde el usuario fue gerente,
    /// misma forma que <see cref="DetallePorPlan"/> (pipeline Internacional por plan vía COMISIONA + lugares de gerencia). Vacío si no aplica.
    /// </summary>
    public IReadOnlyList<DetallePorPlanItem> DetallePorPlanVentasLugaresGerencia { get; init; } =
        Array.Empty<DetallePorPlanItem>();

    /// <summary>
    /// Referencias de parámetros API: catálogo IdGrupoProducto → nombre e exclusiones (IdProducto → nombre).
    /// </summary>
    public IReadOnlyList<ReferenciaCatalogoInternacionalItem> ReferenciasCatalogoInternacional { get; init; } =
        Array.Empty<ReferenciaCatalogoInternacionalItem>();

    /// <summary>Suma de puntos ganados (ventas + upgrades) de todos los planes.</summary>
    public decimal TotalPuntosGanados { get; init; }

    /// <summary>Suma de totalPuntosDigitalizadosPlan; se envía a la regla como TotalPuntosNexsa.</summary>
    public decimal TotalPuntosDigitalizados { get; init; }

    /// <summary>Número de vendedores bajo el gerente (solo cuando codigoPerfil = GERENTE y hay un gerente).</summary>
    public int? NumeroVendedores { get; init; }
}
