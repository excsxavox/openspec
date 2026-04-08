using SaludSa.Compartido.Aplicacion.Abstracciones;
using SaludSa.Compartido.Aplicacion.Contratos;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.Contratos;

namespace SaludSa.Ventas.Core.Incentivo.Aplicacion.Puertos;

/// <summary>
/// Ejecuta <see cref="IConsultarResumenIncentivosVentasMensualCasoDeUso"/> en un ámbito de inyección independiente (p. ej. DbContext propio) para invocaciones en paralelo.
/// </summary>
public interface IConsultarResumenIncentivosVentasMensualEnAmbitoAisladoCasoDeUso
    : ICasoDeUso<ConsultarResumenIncentivosVentasMensualSolicitudDto, RespuestaConsultaRepositorio<ResumenIncentivosVentasMensualFilaDto>>;
