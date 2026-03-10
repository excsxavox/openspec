namespace SaludSa.Ventas.Core.Incentivo.Aplicacion.Contratos;

/// <summary>
/// Solicitud para obtener el resumen de incentivos orquestado (API + Motor de Reglas).
/// </summary>
public class ResumenIncentivosOrquestadoRequest
{
    /// <summary>Usuario que consulta</summary>
    public string? Usuario { get; set; }

    /// <summary>Perfil del usuario (ej. VENDEDOR)</summary>
    public string? Perfil { get; set; }

    /// <summary>Fecha de referencia para la consulta</summary>
    public DateTime Fecha { get; set; }

    /// <summary>Identificador de la compañía</summary>
    public string CompaniaId { get; set; } = string.Empty;

    /// <summary>Código del incentivo (ej. ResumenIncentivos)</summary>
    public string CodigoIncentivo { get; set; } = "ResumenIncentivos";
}
