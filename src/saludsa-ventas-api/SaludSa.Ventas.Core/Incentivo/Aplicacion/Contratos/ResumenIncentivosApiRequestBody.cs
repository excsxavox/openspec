namespace SaludSa.Ventas.Core.Incentivo.Aplicacion.Contratos;

/// <summary>
/// Cuerpo del request hacia la API/Function de resumen de incentivos (usuario, perfil, fecha, companiaId, parametros).
/// </summary>
public class ResumenIncentivosApiRequestBody
{
    /// <summary>Usuario que consulta</summary>
    public string? Usuario { get; set; }

    /// <summary>Perfil del usuario</summary>
    public string? Perfil { get; set; }

    /// <summary>Fecha de referencia (ISO 8601)</summary>
    public string? Fecha { get; set; }

    /// <summary>Identificador de la compañía</summary>
    public string? CompaniaId { get; set; }

    /// <summary>Lista de parámetros (Tipo API): Valor, Parametro, TipoParametro, CalculoExtra</summary>
    public List<ParametroItemDto> Parametros { get; set; } = new();
}
