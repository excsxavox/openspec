namespace SaludSa.Ventas.Core.Incentivo.Aplicacion.Contratos;

/// <summary>
/// Solicitud para obtener el resumen de incentivos orquestado (API + Motor de Reglas).
/// Solo CodigoIncentivo e IdCompania son fijos (consulta de parametrización); el resto va en Contexto.
/// </summary>
public class ResumenIncentivosOrquestadoRequest
{
    /// <summary>Identificador de la compañía (para filtrar parametrización).</summary>
    public string IdCompania { get; set; } = string.Empty;

    /// <summary>Código del incentivo (ej. ResumenIncentivos).</summary>
    public string CodigoIncentivo { get; set; } = "ResumenIncentivos";

    /// <summary>Contexto dinámico para la API/GraphQL (claves/valores que espera la query). Parametros se construye desde parametrización.</summary>
    public IReadOnlyDictionary<string, object?>? Contexto { get; set; }
}
