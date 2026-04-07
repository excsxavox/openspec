namespace SaludSa.Ventas.Core.Incentivo.Aplicacion.Contratos;

/// <summary>
/// Parámetros de planes, incentivo Hunter y motores de regla necesarios para enriquecer filas del resumen mensual.
/// </summary>
public class ConsultarResumenIncentivosVentasMensualContextoEnriquecimientoDto
{
    /// <summary>Compañía del informe.</summary>
    public Guid IdCompania { get; set; }

    /// <summary>Parámetros vigentes del incentivo (tramos Hunter).</summary>
    public IReadOnlyList<ParametroIncentivoDto> ParametrosIncentivo { get; set; } = Array.Empty<ParametroIncentivoDto>();

    /// <summary>Id numérico de plan titular solo.</summary>
    public int IdPlanTitularSolo { get; set; }

    /// <summary>Id numérico de plan titular + familia.</summary>
    public int IdPlanTitularFamilia { get; set; }

    /// <summary>Código XPlan de la regla (habilita motores según contenido).</summary>
    public string? CodigoXPlanRegla { get; set; }

    /// <summary>Ítems de motor para comisión ejecutivo cuando aplica.</summary>
    public IReadOnlyList<ParametroMotorListaItemDto> ParametrosListaMotorComisionEjecutivo { get; set; } =
        Array.Empty<ParametroMotorListaItemDto>();

    /// <summary>Ítems de motor para comisión jefatura cuando aplica.</summary>
    public IReadOnlyList<ParametroMotorListaItemDto> ParametrosListaComisionJefatura { get; set; } =
        Array.Empty<ParametroMotorListaItemDto>();

    /// <summary>Filas de parámetros de presupuesto para informe jefatura.</summary>
    public IReadOnlyList<ParametroIncentivoDto> FilasParametrosPresupuestoJefatura { get; set; } =
        Array.Empty<ParametroIncentivoDto>();

    /// <summary>Stage code del motor de regla (opcional).</summary>
    public string? XStageCodeMotor { get; set; }
}
