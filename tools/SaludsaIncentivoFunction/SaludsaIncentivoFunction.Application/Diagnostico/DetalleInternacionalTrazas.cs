using System.Diagnostics;

namespace SaludSa.IncentivoFunction.Application.Diagnostico;

/// <summary>
/// Activa trazas <see cref="Console"/> para diagnosticar caídas del detalle Internacional por persona / por plan.
/// </summary>
public static class DetalleInternacionalTrazas
{
    /// <summary>Variable de entorno: valor <c>1</c> o <c>true</c> (sin distinguir mayúsculas).</summary>
    public const string VariableEntorno = "NEXSA_TRACE_DETALLE_INTERNACIONAL";

    /// <summary>
    /// <c>true</c> si el depurador está adjunto o <see cref="VariableEntorno"/> vale <c>1</c> / <c>true</c>.
    /// </summary>
    public static bool Habilitada =>
        Debugger.IsAttached
        || Activa(Environment.GetEnvironmentVariable(VariableEntorno));

    private static bool Activa(string? valor) =>
        string.Equals(valor, "1", StringComparison.OrdinalIgnoreCase)
        || string.Equals(valor, "true", StringComparison.OrdinalIgnoreCase);
}
