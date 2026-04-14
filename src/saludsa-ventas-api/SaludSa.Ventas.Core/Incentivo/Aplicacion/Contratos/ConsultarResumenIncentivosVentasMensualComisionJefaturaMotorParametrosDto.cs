namespace SaludSa.Ventas.Core.Incentivo.Aplicacion.Contratos;

/// <summary>
/// Entrada para calcular la comisión de jefatura vía motor de regla (presupuesto, Hunter de respaldo).
/// </summary>
public class ConsultarResumenIncentivosVentasMensualComisionJefaturaMotorParametrosDto
{
    /// <summary>Ítems de motor de comisión jefatura.</summary>
    public IReadOnlyList<ParametroMotorListaItemDto> ParametrosListaComisionJefatura { get; set; } =
        Array.Empty<ParametroMotorListaItemDto>();

    /// <summary>Filas de parámetros de presupuesto jefatura.</summary>
    public IReadOnlyList<ParametroIncentivoDto> FilasParametrosPresupuestoJefatura { get; set; } =
        Array.Empty<ParametroIncentivoDto>();

    /// <summary>Parámetros Hunter vigentes del incentivo.</summary>
    public IReadOnlyList<ParametroIncentivoDto> ParametrosIncentivoHunter { get; set; } =
        Array.Empty<ParametroIncentivoDto>();

    /// <summary>Fila agregada del informe (gerente).</summary>
    public ResumenIncentivosVentasMensualFilaAgregadaDto Fila { get; set; } = null!;

    /// <summary>Id numérico de plan titular solo.</summary>
    public int IdPlanTitularSolo { get; set; }

    /// <summary>Id numérico de plan titular + familia.</summary>
    public int IdPlanTitularFamilia { get; set; }

    /// <summary>Stage code del motor de regla (opcional).</summary>
    public string? XStageCodeMotor { get; set; }
}
