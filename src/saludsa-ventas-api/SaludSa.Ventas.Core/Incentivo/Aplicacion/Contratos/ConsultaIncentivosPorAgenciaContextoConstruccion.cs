using SaludSa.Ventas.Core.Certificado.Aplicacion.Servicios;
using SaludSa.Ventas.Core.Certificado.Dominio.Repositorios;

namespace SaludSa.Ventas.Core.Incentivo.Aplicacion.Contratos;

/// <summary>
/// Contexto compartido por la cadena de responsabilidad que construye la tabla de incentivos por agencia.
/// Cada manejador puede leer la solicitud y mutar <see cref="Filas"/>.
/// </summary>
public class ConsultaIncentivosPorAgenciaContextoConstruccion
{
    /// <summary>
    /// Inicializa el contexto con la solicitud de consulta y una lista de filas vacía.
    /// </summary>
    /// <param name="solicitud">Filtros de la consulta.</param>
    public ConsultaIncentivosPorAgenciaContextoConstruccion(ConsultarIncentivosPorAgenciaSolicitudDto solicitud)
    {
        Solicitud = solicitud ?? throw new ArgumentNullException(nameof(solicitud));
        Filas = new List<FilaTablaIncentivosPorAgenciaDto>();
    }

    /// <summary>
    /// Solicitud original con sponsor, periodo, región, zona, agencia y fechas.
    /// </summary>
    public ConsultarIncentivosPorAgenciaSolicitudDto Solicitud { get; }

    /// <summary>
    /// Filas de la tabla en construcción (mensuales y eventual fila de totales).
    /// </summary>
    public List<FilaTablaIncentivosPorAgenciaDto> Filas { get; }

    /// <summary>
    /// <c>true</c> cuando aplica el flujo Hunter (<c>IdAffinity</c> distinto de 9): conteo mensual por <c>Ventas</c> + <c>ZonificacionVenta</c> por vendedor; sin CUB ni digitalización.
    /// Lo marca el manejador de flujo otros clientes (Hunter) al procesar la solicitud.
    /// </summary>
    public bool EsFlujoHunterIncentivosPorAgencia { get; set; }

    /// <summary>
    /// Servicio de ventas por periodo (CUB); lo asigna el caso de uso antes de la cadena para una sola consulta al repositorio en carga.
    /// </summary>
    public IVentasPeriodoServicio? VentasPeriodoServicio { get; set; }

    /// <summary>
    /// Ventas + CUB agrupadas por mes tras la carga fuente; null si aún no se ejecutó ese paso (p. ej. flujo que no carga datos).
    /// Tras el filtro por zona del periodo puede quedar un subconjunto respecto a la consulta inicial por lugares.
    /// </summary>
    public List<VentasPrimeraCuotaCubPorMesLectura>? VentasPrimeraCuotaCubPorMesAgrupadas { get; set; }

    /// <summary>
    /// Conteos mensuales de ventas completadas con <c>IdContratoAffinity</c> informado (sin CUB), mismo alcance de compañía, lugares y rango de fechas que la precarga.
    /// En flujo internacional alimenta <see cref="FilaTablaIncentivosPorAgenciaDto.VentasPeriodo"/>; <c>null</c> en Hunter o si no aplica.
    /// </summary>
    public List<VentasPrimeraCuotaCubPorMesLectura>? MetricasVentasPeriodoContratoAffinityPorMes { get; set; }

    /// <summary>
    /// Conteo de filas CUB por zona (servicio Usuarios) sobre el periodo tras <see cref="VentasPrimeraCuotaCubPorMesAgrupadas"/> y filtro de zona; vacío si no hubo carga CUB.
    /// </summary>
    public List<VentasPrimeraCuotaCubPorZonaConteoLectura> DistribucionPrimeraCuotaCubPorZona { get; set; } = new();

    /// <summary>
    /// <c>IdVentas</c> del universo <see cref="VentasPrimeraCuotaCubPorMesAgrupadas"/> (merge ventas + CUB) con al menos un documento activo
    /// en <c>Ventas.Documentos</c> y <c>NumeroCertificado</c> informado (no nulo ni blanco). Vacío si no hubo precarga CUB o ninguna coincide.
    /// </summary>
    public HashSet<Guid> IdsVentasPrecargaCubConNumeroCertificado { get; set; } = new();

    /// <summary>
    /// Lugares del alcance geográfico resueltos en la precarga (misma lista que alimenta la consulta de ventas/CUB o Hunter).
    /// <c>null</c> si no se resolvió compañía; lista vacía si no hubo lugares. Sirve para sumar <c>NumeroVendedores</c> en <c>Incentivos.Presupuesto</c>.
    /// </summary>
    public IReadOnlyList<Guid>? IdsLugarAlcanceConsultaPresupuesto { get; set; }
}
