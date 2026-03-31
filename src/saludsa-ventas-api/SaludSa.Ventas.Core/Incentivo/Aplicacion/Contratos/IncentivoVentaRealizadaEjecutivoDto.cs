using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas.CasosDeUso;

namespace SaludSa.Ventas.Core.Incentivo.Aplicacion.Contratos;

/// <summary>
/// Detalle por vendedor para la vista «Ventas realizadas» (en producto, vista agencia/vendedor) dentro de una fila mensual de incentivos por agencia.
/// Se expone en <see cref="IncentivoVentasMesLineaDto.DetalleEjecutivo"/> cuando <see cref="IncentivoVentasMesLineaDto.Tipo"/> es <c>Agencia</c>.
/// La resolución de nombre e identificación del vendedor sigue la misma línea que el listado de ventas con cliente
/// (<see cref="ConsultarVentasConClienteCasoDeUso"/>) vía <c>ObtenerInformacionUsuariosAsync</c>.
/// </summary>
public class IncentivoVentaRealizadaEjecutivoDto
{
    /// <summary>
    /// Número de identificación del vendedor (cédula), alineado a <see cref="VendedorVentaDto.NumeroIdentificacion"/>.
    /// En JSON (<c>idVendedor</c>) sustituye al GUID para la columna «Identificación vendedor»; si Usuarios no devuelve cédula, se usa el GUID como texto.
    /// </summary>
    public string IdVendedor { get; set; } = string.Empty;

    /// <summary>GUID del usuario vendedor en Nexsa (equivalente a <see cref="VendedorVentaDto.IdVendedor"/> y <c>Venta.IdVendedor</c>).</summary>
    public Guid IdUsuarioVendedor { get; set; }

    /// <summary>Número de identificación del vendedor (p. ej. cédula); coincide con <see cref="IdVendedor"/> cuando Usuarios aporta el valor.</summary>
    public string? IdentificacionVendedor { get; set; }

    /// <summary>Nombre completo del vendedor.</summary>
    public string? NombreVendedor { get; set; }

    /// <summary>Código de perfil en zonificación (p. ej. VENDEDOR).</summary>
    public string? Perfil { get; set; }

    /// <summary>Identificador del lugar (agencia/sucursal).</summary>
    public Guid IdLugar { get; set; }

    /// <summary>Nombre del lugar para UI.</summary>
    public string? NombreAgencia { get; set; }

    /// <summary>Inicio de vigencia de la asignación en zonificación, si aplica.</summary>
    public DateTime? ZonificacionVigenciaDesde { get; set; }

    /// <summary>Fin de vigencia de la asignación en zonificación, si aplica.</summary>
    public DateTime? ZonificacionVigenciaHasta { get; set; }

    /// <summary>Puntos vendidos (período/mes de la fila).</summary>
    public decimal PuntosVendidos { get; set; }

    /// <summary>Puntos no cobrados.</summary>
    public decimal PuntosNoCobrados { get; set; }

    /// <summary>Puntos cobrados en el mes.</summary>
    public decimal PuntosCobrados { get; set; }

    /// <summary>Puntos por cobros de ventas de meses anteriores liquidados en el mes.</summary>
    public decimal PuntosCobradosMesesAnteriores { get; set; }

    /// <summary>Puntos no digitalizados (ventas con métrica y sin código de digitalización).</summary>
    public decimal PuntosNoDigitalizados { get; set; }
}
