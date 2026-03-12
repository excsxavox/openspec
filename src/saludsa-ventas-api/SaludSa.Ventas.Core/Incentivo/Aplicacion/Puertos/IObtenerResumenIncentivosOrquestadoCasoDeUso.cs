using SaludSa.Compartido.Aplicacion.Abstracciones;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.Contratos;

namespace SaludSa.Ventas.Core.Incentivo.Aplicacion.Puertos;

/// <summary>
/// Puerto de entrada para obtener el resumen de incentivos orquestado (API + Motor de Reglas).
/// </summary>
public interface IObtenerResumenIncentivosOrquestadoCasoDeUso
    : ICasoDeUso<ResumenIncentivosOrquestadoRequest, IReadOnlyList<IReadOnlyDictionary<string, object?>>>
{
}
