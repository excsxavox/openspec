using System.Text.Json.Serialization;

namespace SaludSa.Ventas.Core.Incentivo.Aplicacion.Contratos;

/// <summary>
/// Elemento de la lista <c>parametros</c> enviada al motor de reglas en modo Hunter (tramos de comisión).
/// </summary>
public class ParametroMotorListaItemDto
{
    /// <summary>Obtiene o establece el valor del parámetro (p. ej. monto por plan).</summary>
    public string Valor { get; set; } = string.Empty;

    /// <summary>Obtiene o establece la referencia opaca (p. ej. id de plan).</summary>
    public string? RelacionId { get; set; }

    /// <summary>Obtiene o establece el límite inferior del tramo.</summary>
    public string? ValorMinimo { get; set; }

    /// <summary>Obtiene o establece el límite superior del tramo.</summary>
    public string? ValorMaximo { get; set; }

    /// <summary>Obtiene o establece el tipo semántico del parámetro según negocio (campo <c>TipoParametro</c> en BD).</summary>
    public string? TipoParametro { get; set; }

    /// <summary>Identificador de perfil Nexsa en BD (<c>IncentivoParametros.IdPerfil</c>); solo filtra en API, no se serializa al motor.</summary>
    [JsonIgnore]
    public Guid? IdPerfil { get; set; }
}
