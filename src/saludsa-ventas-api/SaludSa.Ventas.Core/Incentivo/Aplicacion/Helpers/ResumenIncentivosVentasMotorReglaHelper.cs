using System.Globalization;
using System.Text.Json;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.Contratos;
using SaludSa.Ventas.Core.Incentivo.Dominio.Constantes;

namespace SaludSa.Ventas.Core.Incentivo.Aplicacion.Helpers;

/// <summary>
/// Mapeo de parámetros de BD al payload del motor y lectura de la comisión devuelta.
/// </summary>
public static class ResumenIncentivosVentasMotorReglaHelper
{
    /// <summary>
    /// Indica si <paramref name="codigoXPlan"/> (valor de <c>Regla.XPlan</c>) solicita comisión ejecutivo vía motor:
    /// debe contener el marcador <see cref="ResumenIncentivosVentasMensualConstantes.TipoParametroComisionEjecutivoMotor"/>.
    /// </summary>
    public static bool IndicaComisionEjecutivoMotorPorCodigoXPlan(string? codigoXPlan)
    {
        if (string.IsNullOrWhiteSpace(codigoXPlan))
            return false;

        return codigoXPlan.Contains(
            ResumenIncentivosVentasMensualConstantes.TipoParametroComisionEjecutivoMotor,
            StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Indica si <paramref name="codigoXPlan"/> activa comisión jefatura vía motor (contiene <see cref="ResumenIncentivosVentasMensualConstantes.TipoParametroComisionJefaturaMotor"/>).
    /// </summary>
    public static bool IndicaComisionJefaturaMotorPorCodigoXPlan(string? codigoXPlan)
    {
        if (string.IsNullOrWhiteSpace(codigoXPlan))
            return false;

        return codigoXPlan.Contains(
            ResumenIncentivosVentasMensualConstantes.TipoParametroComisionJefaturaMotor,
            StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Filtra ítems <see cref="ResumenIncentivosVentasMensualConstantes.TipoParametroComisionJefaturaMotor"/> por perfil del gerente
    /// y ordena por <c>valorMinimo</c> ascendente.
    /// </summary>
    public static List<ParametroMotorListaItemDto> FiltrarYOrdenarItemsMotorComisionJefatura(
        IReadOnlyList<ParametroMotorListaItemDto> fuente,
        Guid? idPerfilGerente)
    {
        if (fuente.Count == 0)
            return new List<ParametroMotorListaItemDto>();

        var filtrados = fuente
            .Where(p => ItemMotorParametroAplicaAPerfil(p.IdPerfil, idPerfilGerente))
            .ToList();

        OrdenarPorValorMinimoAscendente(filtrados);
        return filtrados;
    }

    /// <summary>
    /// Convierte filas de incentivo (p. ej. <c>TipoParametro</c> comisión ejecutivo) en items para el arreglo <c>parametros</c> del motor.
    /// </summary>
    public static List<ParametroMotorListaItemDto> MapearFilasAListaMotor(IReadOnlyList<ParametroIncentivoDto> filas)
    {
        var lista = new List<ParametroMotorListaItemDto>(filas.Count);
        foreach (var p in filas)
        {
            lista.Add(new ParametroMotorListaItemDto
            {
                Valor = p.Valor ?? string.Empty,
                RelacionId = p.RelacionId,
                ValorMinimo = p.ValorMinimo,
                ValorMaximo = p.ValorMaximo,
                TipoParametro = p.TipoParametro,
                IdPerfil = p.IdPerfil
            });
        }

        return lista;
    }

    /// <summary>
    /// Filtra items de comisión ejecutivo por plan (<see cref="ParametroMotorListaItemDto.RelacionId"/>) y por perfil:
    /// si el ítem tiene <see cref="ParametroMotorListaItemDto.IdPerfil"/>, debe coincidir con <paramref name="idPerfilVendedor"/>.
    /// Sin <c>IdPerfil</c> en el ítem se considera aplicable a cualquier vendedor.
    /// Orden: <see cref="ParametroMotorListaItemDto.ValorMinimo"/> numérico ascendente (tramos menores primero, mayores al final);
    /// valores no numéricos o vacíos van al final.
    /// </summary>
    public static List<ParametroMotorListaItemDto> FiltrarYOrdenarItemsMotorComisionEjecutivoPorPlan(
        IReadOnlyList<ParametroMotorListaItemDto> fuente,
        int idPlan,
        Guid? idPerfilVendedor)
    {
        if (fuente.Count == 0 || idPlan <= 0)
            return new List<ParametroMotorListaItemDto>();

        var idPlanTexto = idPlan.ToString(CultureInfo.InvariantCulture);
        var filtrados = fuente
            .Where(p => string.Equals(p.RelacionId?.Trim(), idPlanTexto, StringComparison.OrdinalIgnoreCase))
            .Where(p => ItemMotorParametroAplicaAPerfil(p.IdPerfil, idPerfilVendedor))
            .ToList();

        OrdenarPorValorMinimoAscendente(filtrados);
        return filtrados;
    }

    private static void OrdenarPorValorMinimoAscendente(List<ParametroMotorListaItemDto> filtrados)
    {
        filtrados.Sort(static (a, b) =>
        {
            var da = LeerValorMinimoParaOrdenAscendente(a);
            var db = LeerValorMinimoParaOrdenAscendente(b);
            return da.CompareTo(db);
        });
    }

    private static bool ItemMotorParametroAplicaAPerfil(Guid? idPerfilParametro, Guid? idPerfilVendedor)
    {
        if (!idPerfilParametro.HasValue || idPerfilParametro.Value == Guid.Empty)
            return true;

        if (!idPerfilVendedor.HasValue || idPerfilVendedor.Value == Guid.Empty)
            return false;

        return idPerfilParametro.Value == idPerfilVendedor.Value;
    }

    private static decimal LeerValorMinimoParaOrdenAscendente(ParametroMotorListaItemDto item)
    {
        if (string.IsNullOrWhiteSpace(item.ValorMinimo))
            return decimal.MaxValue;

        return decimal.TryParse(item.ValorMinimo.Trim(), NumberStyles.Number, CultureInfo.InvariantCulture, out var valor)
            ? valor
            : decimal.MaxValue;
    }

    /// <summary>
    /// Obtiene el valor numérico de <see cref="ResumenIncentivosVentasMensualConstantes.ClaveJsonResultadoMotorComision"/> en el diccionario del motor (clave insensible a mayúsculas).
    /// </summary>
    public static decimal LeerComisionDesdeResultadoMotor(IReadOnlyDictionary<string, object?> resultado)
    {
        if (resultado.Count == 0)
            return 0m;

        foreach (var kv in resultado)
        {
            if (!string.Equals(kv.Key, ResumenIncentivosVentasMensualConstantes.ClaveJsonResultadoMotorComision, StringComparison.OrdinalIgnoreCase))
                continue;
            return ConvertirACdecimal(kv.Value);
        }

        return 0m;
    }

    private static decimal ConvertirACdecimal(object? valor)
    {
        if (valor == null)
            return 0m;
        return valor switch
        {
            decimal d => d,
            double db => (decimal)db,
            float f => (decimal)f,
            int i => i,
            long l => l,
            JsonElement je when je.ValueKind == JsonValueKind.Number && je.TryGetDecimal(out var dec) => dec,
            JsonElement je when je.ValueKind == JsonValueKind.Number && je.TryGetDouble(out var dbl) => (decimal)dbl,
            string s when decimal.TryParse(s, NumberStyles.Number, CultureInfo.InvariantCulture, out var parsed) => parsed,
            _ => 0m
        };
    }
}
