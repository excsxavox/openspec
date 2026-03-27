namespace SaludSa.Ventas.Core.Incentivo.Dominio.Constantes;

/// <summary>
/// Valores de <see cref="SaludSa.Ventas.Core.Incentivo.Aplicacion.Contratos.IncentivoVentasMesLineaDto.Tipo"/> en la respuesta de incentivos por agencia.
/// </summary>
public static class IncentivosPorAgenciaVentasMesTipoConstantes
{
    /// <summary>Cada elemento de <c>ventas</c> describe un vendedor (filtro de agencia o <c>idLugar</c> concreto).</summary>
    public const string Ejecutivo = "Ejecutivo";

    /// <summary>Cada elemento de <c>ventas</c> resume una agencia del universo filtrado (sin <c>idLugar</c> ni <c>agencia</c> concretos en la solicitud).</summary>
    public const string Agencia = "Agencia";
}
