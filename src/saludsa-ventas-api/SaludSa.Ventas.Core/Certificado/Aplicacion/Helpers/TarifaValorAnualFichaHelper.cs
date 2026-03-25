using System.Collections.Generic;
using System.Globalization;
using SaludSa.Compartido.Logging.Abstractions;

namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Helpers;

/// <summary>
/// Calcula el valor anual mostrado en ficha a partir de la tarifa y la periodicidad del contrato.
/// </summary>
public static class TarifaValorAnualFichaHelper
{
    private const int MesesPorAnioValorPlan = 12;

    private const string MensajeTarifaNoParseable =
        "No se pudo interpretar la tarifa de ficha para calcular el valor anual del plan.";

    /// <summary>
    /// Obtiene el valor anual del plan para la ficha: si la periodicidad es anual, la tarifa ya es anual (sin ×12);
    /// en caso contrario se asume tarifa mensual y se multiplica por 12.
    /// </summary>
    /// <param name="tarifaTexto">Tarifa desde la ficha (<c>InformacionVentaDto.Tarifa</c>).</param>
    /// <param name="periodoContratoTexto">Texto de periodicidad (<c>InformacionVentaDto.Periodo</c>), p. ej. ANUAL o MENSUAL.</param>
    /// <param name="logger">Registro para advertencias si el texto de tarifa no es un número válido.</param>
    /// <returns>Valor formateado con dos decimales (invariante) o cadena vacía si no hay tarifa o no es parseable.</returns>
    public static string CalcularValorAnualParaFicha(string? tarifaTexto, string? periodoContratoTexto, ILoggerPort logger)
    {
        ArgumentNullException.ThrowIfNull(logger);

        if (string.IsNullOrWhiteSpace(tarifaTexto))
        {
            return string.Empty;
        }

        if (!IntentarParsearTarifa(tarifaTexto, out var monto))
        {
            logger.Warning(
                MensajeTarifaNoParseable,
                new Dictionary<string, string> { ["Tarifa"] = tarifaTexto });
            return string.Empty;
        }

        if (EsPeriodicidadAnual(periodoContratoTexto))
        {
            return monto.ToString("F2", CultureInfo.InvariantCulture);
        }

        var anual = monto * MesesPorAnioValorPlan;
        return anual.ToString("F2", CultureInfo.InvariantCulture);
    }

    /// <summary>
    /// Indica si el texto de periodicidad corresponde a pago anual (la tarifa ya está en base anual).
    /// </summary>
    private static bool EsPeriodicidadAnual(string? periodoContrato)
    {
        if (string.IsNullOrWhiteSpace(periodoContrato))
        {
            return false;
        }

        var u = periodoContrato.Trim().ToUpperInvariant();
        if (u is "ANUAL" or "ANNUAL")
        {
            return true;
        }

        if (u.Contains("MENSUAL", StringComparison.Ordinal) ||
            u.Contains("MONTHLY", StringComparison.Ordinal))
        {
            return false;
        }

        return u.Contains("ANUAL", StringComparison.Ordinal) ||
               u.Contains("ANNUAL", StringComparison.Ordinal);
    }

    private static bool IntentarParsearTarifa(string tarifa, out decimal valor)
    {
        var limpio = tarifa
            .Replace("$", "", StringComparison.Ordinal)
            .Replace("USD", "", StringComparison.OrdinalIgnoreCase)
            .Replace(" ", "", StringComparison.Ordinal)
            .Replace(",", "", StringComparison.Ordinal)
            .Trim();

        return decimal.TryParse(limpio, NumberStyles.Any, CultureInfo.InvariantCulture, out valor);
    }
}
