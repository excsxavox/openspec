namespace SaludSa.Ventas.Core.Incentivo.Dominio.Constantes;

/// <summary>
/// Valores de <see cref="SaludSa.Ventas.Core.Incentivo.Aplicacion.Contratos.IncentivoVentasMesLineaDto.Tipo"/> en la respuesta de incentivos por agencia.
/// Alineados a la nomenclatura de producto: vista «ejecutivo» = tabla por sucursal; vista «agencia» = filas por vendedor.
/// </summary>
public static class IncentivosPorAgenciaVentasMesTipoConstantes
{
    /// <summary>JSON <c>Ejecutivo</c>: resumen por agencia/sucursal; cuerpo en <see cref="SaludSa.Ventas.Core.Incentivo.Aplicacion.Contratos.IncentivoVentasMesLineaDto.ResumenAgencia"/>.</summary>
    public const string Ejecutivo = "Ejecutivo";

    /// <summary>JSON <c>Agencia</c>: detalle por vendedor; cuerpo en <see cref="SaludSa.Ventas.Core.Incentivo.Aplicacion.Contratos.IncentivoVentasMesLineaDto.DetalleEjecutivo"/>.</summary>
    public const string Agencia = "Agencia";
}
