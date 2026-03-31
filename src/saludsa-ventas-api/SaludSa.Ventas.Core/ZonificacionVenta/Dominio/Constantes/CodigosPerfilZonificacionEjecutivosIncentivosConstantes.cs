namespace SaludSa.Ventas.Core.ZonificacionVenta.Dominio.Constantes;

/// <summary>
/// Códigos de perfil de respaldo cuando en <c>Incentivos.IncentivoParametros</c> no hay fila vigente
/// <c>ZonificacionPerfilesEjecutivos</c> (tipo <c>presupuesto</c>) para el incentivo <c>IncentivosPorAgencia</c>.
/// </summary>
public static class CodigosPerfilZonificacionEjecutivosIncentivosConstantes
{
    /// <summary>Código de perfil gerente de agencia.</summary>
    public const string Gerente = "GERENTE";

    /// <summary>Código de perfil que comisiona (vendedor u rol equivalente en datos de migración).</summary>
    public const string Comisiona = "COMISIONA";
}
