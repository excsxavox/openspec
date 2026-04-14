using System.Globalization;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.CadenaResponsabilidad;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.Contratos;

namespace SaludSa.Ventas.Infraestructura.Incentivos.ManejadoresTablaIncentivosPorAgencia;

/// <summary>
/// Primer eslabón: genera una fila vacía por cada mes entre <see cref="ConsultarIncentivosPorAgenciaSolicitudDto.FechaInicio"/> y <see cref="ConsultarIncentivosPorAgenciaSolicitudDto.FechaFin"/> (inclusive por mes).
/// </summary>
public class ManejadorGenerarFilasMensualesIncentivosPorAgencia : IIncentivosPorAgenciaTablaManejador
{
    private const int OrdenEjecucion = 10;

    /// <inheritdoc />
    public int Orden => OrdenEjecucion;

    /// <inheritdoc />
    public Task ManejarAsync(
        ConsultaIncentivosPorAgenciaContextoConstruccion contexto,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(contexto);

        var solicitud = contexto.Solicitud;
        var inicioMes = new DateTime(
            solicitud.FechaInicio!.Value.Year,
            solicitud.FechaInicio.Value.Month,
            1,
            0,
            0,
            0,
            DateTimeKind.Unspecified);
        var finMes = new DateTime(
            solicitud.FechaFin!.Value.Year,
            solicitud.FechaFin.Value.Month,
            1,
            0,
            0,
            0,
            DateTimeKind.Unspecified);

        contexto.Filas.Clear();

        for (var cursor = inicioMes; cursor <= finMes; cursor = cursor.AddMonths(1))
        {
            cancellationToken.ThrowIfCancellationRequested();
            contexto.Filas.Add(CrearFilaVaciaParaMes(cursor));
        }

        return Task.CompletedTask;
    }

    private static FilaTablaIncentivosPorAgenciaDto CrearFilaVaciaParaMes(DateTime primerDiaDelMes)
    {
        return new FilaTablaIncentivosPorAgenciaDto
        {
            Mes = FormatearEtiquetaMes(primerDiaDelMes),
            ReferenciaPrimerDiaMesCalendario = primerDiaDelMes,
            NumeroEjecutivos = 0,
            VentasPeriodo = 0,
            MetaPeriodo = 0,
            PuntosCobradosPeriodo = 0,
            PuntosDigitalizadosPeriodo = 0,
            VentasDigitalizadasPeriodo = 0,
            Cumplimiento = "0,00%",
            EsFilaTotales = false
        };
    }

    private static string FormatearEtiquetaMes(DateTime primerDiaDelMes)
    {
        var cultura = CultureInfo.GetCultureInfo("es-ES");
        var abreviatura = cultura.DateTimeFormat.GetAbbreviatedMonthName(primerDiaDelMes.Month);
        var mesMayusculas = cultura.TextInfo.ToUpper(abreviatura.TrimEnd('.'));
        return $"{mesMayusculas} - {primerDiaDelMes.Year}";
    }
}
