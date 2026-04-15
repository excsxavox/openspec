using SaludSa.Compartido.Aplicacion.Abstracciones;
using SaludSa.Compartido.Aplicacion.Contratos;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.Contratos;

namespace SaludSa.Ventas.Core.Incentivo.Aplicacion.Puertos;

/// <summary>
/// Caso de uso reutilizable: resumen mensual de incentivos por ventas (validación, parametrización, agregación, enriquecimiento, paginación).
/// </summary>
public interface IConsultarResumenIncentivosVentasMensualCasoDeUso
    : ICasoDeUso<ConsultarResumenIncentivosVentasMensualSolicitudDto, RespuestaConsultaRepositorio<ResumenIncentivosVentasMensualFilaDto>>;
