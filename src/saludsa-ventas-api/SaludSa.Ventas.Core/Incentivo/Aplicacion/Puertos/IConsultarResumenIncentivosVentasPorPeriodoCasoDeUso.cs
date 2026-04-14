using SaludSa.Compartido.Aplicacion.Abstracciones;
using SaludSa.Compartido.Aplicacion.Contratos;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.Contratos;

namespace SaludSa.Ventas.Core.Incentivo.Aplicacion.Puertos;

/// <summary>
/// Orquesta la consulta del resumen de incentivos por ventas para periodos de 1, 3 o 12 meses calendario completos, reutilizando el cálculo mensual.
/// </summary>
public interface IConsultarResumenIncentivosVentasPorPeriodoCasoDeUso
    : ICasoDeUso<ConsultarResumenIncentivosVentasMensualSolicitudDto, RespuestaConsultaRepositorio<ResumenIncentivosVentasMensualFilaDto>>;
