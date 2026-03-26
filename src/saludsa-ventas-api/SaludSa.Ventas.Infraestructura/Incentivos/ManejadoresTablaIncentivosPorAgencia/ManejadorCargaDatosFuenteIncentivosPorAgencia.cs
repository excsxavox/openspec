using SaludSa.Compartido.Dominio.Excepciones;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Certificado.Dominio.Servicios;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.CadenaResponsabilidad;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.Contratos;
using SaludSa.Ventas.Core.ZonificacionVenta.Dominio.Repositorios;

namespace SaludSa.Ventas.Infraestructura.Incentivos.ManejadoresTablaIncentivosPorAgencia;

/// <summary>
/// Carga el número de ejecutivos por mes desde <c>Ventas.ZonificacionVenta</c>, filtrando lugares por región/zona (ruta gRPC Usuarios) y agencia (lugar raíz con hijos o todas).
/// </summary>
public class ManejadorCargaDatosFuenteIncentivosPorAgencia : IIncentivosPorAgenciaTablaManejador
{
    private const int OrdenEjecucion = 50;
    private const string ValorFiltroTodas = "Todas";
    private const string ClaveLogIdCompania = "IdCompania";
    private const string MensajeErrorCargaEjecutivos =
        "Error al calcular el número de ejecutivos por zonificación para incentivos por agencia.";

    private readonly IZonificacionVentaRepositorio _zonificacionVentaRepositorio;
    private readonly IServicioUsuarios _servicioUsuarios;
    private readonly ILoggerPort _loggerEventGrid;

    /// <summary>
    /// Inicializa el manejador con repositorio de zonificación, servicio de usuarios (jerarquía de lugares) y logger.
    /// </summary>
    public ManejadorCargaDatosFuenteIncentivosPorAgencia(
        IZonificacionVentaRepositorio zonificacionVentaRepositorio,
        IServicioUsuarios servicioUsuarios,
        ILoggerPort loggerEventGrid)
    {
        _zonificacionVentaRepositorio = zonificacionVentaRepositorio
            ?? throw new ArgumentNullException(nameof(zonificacionVentaRepositorio));
        _servicioUsuarios = servicioUsuarios ?? throw new ArgumentNullException(nameof(servicioUsuarios));
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
    }

    /// <inheritdoc />
    public int Orden => OrdenEjecucion;

    /// <inheritdoc />
    public async Task ManejarAsync(
        ConsultaIncentivosPorAgenciaContextoConstruccion contexto,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(contexto);
        cancellationToken.ThrowIfCancellationRequested();

        var solicitud = contexto.Solicitud;
        var (tieneCompania, idCompania) = await ResolverIdTenantParaConsultaAsync(solicitud, cancellationToken)
            .ConfigureAwait(false);
        if (!tieneCompania)
        {
            _loggerEventGrid.Info(
                "Consulta incentivos por agencia sin IdTenant/IdCompania resuelto (idAffinity, idTenant o GUID de compañía); NumeroEjecutivos permanece en cero.",
                new Dictionary<string, string>
                {
                    { "IdTenant", solicitud.IdTenant },
                    { "IdAffinity", solicitud.IdAffinity ?? string.Empty }
                });
            return;
        }

        try
        {
            var idsLugarFiltrados = await ResolverIdsLugarSegunFiltrosAsync(
                idCompania,
                solicitud,
                cancellationToken).ConfigureAwait(false);

            if (idsLugarFiltrados.Count == 0)
            {
                return;
            }

            var meses = EnumerarPrimerDiaDeCadaMes(
                solicitud.FechaInicio!.Value,
                solicitud.FechaFin!.Value).ToList();

            var filasMensuales = contexto.Filas.Where(f => !f.EsFilaTotales).ToList();
            var limite = Math.Min(meses.Count, filasMensuales.Count);

            for (var i = 0; i < limite; i++)
            {
                cancellationToken.ThrowIfCancellationRequested();
                var primerDia = meses[i];
                var ultimoDia = primerDia.AddMonths(1).AddDays(-1);
                var conteo = await _zonificacionVentaRepositorio
                    .ContarUsuariosDistintosConVigenciaEnMesAsync(
                        idCompania,
                        idsLugarFiltrados,
                        primerDia,
                        ultimoDia,
                        cancellationToken)
                    .ConfigureAwait(false);
                filasMensuales[i].NumeroEjecutivos = conteo;
            }
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(MensajeErrorCargaEjecutivos, ex, new Dictionary<string, string>
            {
                { ClaveLogIdCompania, idCompania.ToString() }
            });
            throw new ErrorOperacionException(MensajeErrorCargaEjecutivos, ex);
        }
    }

    private async Task<IReadOnlyList<Guid>> ResolverIdsLugarSegunFiltrosAsync(
        Guid idCompania,
        ConsultarIncentivosPorAgenciaSolicitudDto solicitud,
        CancellationToken cancellationToken)
    {
        var zonificaciones = await _zonificacionVentaRepositorio
            .ConsultarTodosAsync(
                new ConsultarZonificacionVentaFiltros(IdCompania: idCompania, Activo: true),
                cancellationToken)
            .ConfigureAwait(false);

        var idsLugaresConAsignacion = zonificaciones
            .Select(z => z.IdLugar)
            .Where(id => id != Guid.Empty)
            .Distinct()
            .ToList();

        if (idsLugaresConAsignacion.Count == 0)
        {
            return Array.Empty<Guid>();
        }

        var lugarIdZona = await _servicioUsuarios
            .ObtenerIdZonaPorIdsLugarAsync(idsLugaresConAsignacion, cancellationToken)
            .ConfigureAwait(false);

        var idsZonas = lugarIdZona.Values.Distinct().ToList();
        var zonasConRuta = await _servicioUsuarios
            .ObtenerZonasConRutaAsync(idsZonas, idCompania, cancellationToken)
            .ConfigureAwait(false);

        var region = solicitud.Region ?? string.Empty;
        var zona = solicitud.Zona ?? string.Empty;

        var porJerarquia = idsLugaresConAsignacion
            .Where(id =>
            {
                if (!lugarIdZona.TryGetValue(id, out var idZona))
                {
                    return false;
                }

                if (!zonasConRuta.TryGetValue(idZona, out var datosZona))
                {
                    return false;
                }

                return CoincideJerarquiaConFiltros(datosZona.RutaJerarquia ?? datosZona.Nombre, region, zona);
            })
            .ToHashSet();

        if (porJerarquia.Count == 0)
        {
            return Array.Empty<Guid>();
        }

        if (EsValorTodas(solicitud.Agencia))
        {
            return porJerarquia.ToList();
        }

        if (!Guid.TryParse(solicitud.Agencia.AsSpan().Trim(), out var idLugarAgencia) || idLugarAgencia == Guid.Empty)
        {
            _loggerEventGrid.Info(
                "Agencia no es GUID ni 'Todas'; se aplican todos los lugares que coinciden con región y zona.",
                new Dictionary<string, string> { { "Agencia", solicitud.Agencia } });
            return porJerarquia.ToList();
        }

        var idsAgenciaYHijos = await _servicioUsuarios
            .ObtenerIdsLugaresIncluyendoHijosAsync(idLugarAgencia, idCompania, cancellationToken)
            .ConfigureAwait(false);

        var conjuntoHijos = idsAgenciaYHijos.ToHashSet();
        return porJerarquia.Where(conjuntoHijos.Contains).ToList();
    }

    private async Task<(bool TieneCompania, Guid IdCompania)> ResolverIdTenantParaConsultaAsync(
        ConsultarIncentivosPorAgenciaSolicitudDto solicitud,
        CancellationToken cancellationToken)
    {
        if (IntentarGuidNoVacio(solicitud.IdCompania, out var desdeCampoCompania))
        {
            return (true, desdeCampoCompania);
        }

        if (IntentarGuidNoVacio(solicitud.CompaniaId, out var desdeCompaniaId))
        {
            return (true, desdeCompaniaId);
        }

        if (!string.IsNullOrWhiteSpace(solicitud.IdAffinity)
            && int.TryParse(solicitud.IdAffinity.AsSpan().Trim(), out var affinityCampo) && affinityCampo > 0)
        {
            var (encontrado, idTenant) = await _servicioUsuarios
                .ObtenerIdTenantPorIdAffinityAsync(affinityCampo, cancellationToken)
                .ConfigureAwait(false);
            if (encontrado && idTenant.HasValue && idTenant.Value != Guid.Empty)
            {
                return (true, idTenant.Value);
            }
        }

        var idTenantTexto = solicitud.IdTenant.AsSpan().Trim();
        if (Guid.TryParse(idTenantTexto, out var guidTenant) && guidTenant != Guid.Empty)
        {
            return (true, guidTenant);
        }

        if (int.TryParse(idTenantTexto, out var affinityTenant) && affinityTenant > 0)
        {
            var (encontrado, idTenant) = await _servicioUsuarios
                .ObtenerIdTenantPorIdAffinityAsync(affinityTenant, cancellationToken)
                .ConfigureAwait(false);
            if (encontrado && idTenant.HasValue && idTenant.Value != Guid.Empty)
            {
                return (true, idTenant.Value);
            }
        }

        return (false, Guid.Empty);
    }

    private static bool IntentarGuidNoVacio(string? texto, out Guid guid)
    {
        guid = Guid.Empty;
        return !string.IsNullOrWhiteSpace(texto)
            && Guid.TryParse(texto.AsSpan().Trim(), out guid)
            && guid != Guid.Empty;
    }

    private static IEnumerable<DateTime> EnumerarPrimerDiaDeCadaMes(DateTime fechaInicio, DateTime fechaFin)
    {
        var inicioMes = new DateTime(fechaInicio.Year, fechaInicio.Month, 1, 0, 0, 0, DateTimeKind.Unspecified);
        var finMes = new DateTime(fechaFin.Year, fechaFin.Month, 1, 0, 0, 0, DateTimeKind.Unspecified);
        for (var cursor = inicioMes; cursor <= finMes; cursor = cursor.AddMonths(1))
        {
            yield return cursor;
        }
    }

    private static bool EsValorTodas(string? valor)
    {
        return string.IsNullOrWhiteSpace(valor)
            || string.Equals(valor.Trim(), ValorFiltroTodas, StringComparison.OrdinalIgnoreCase);
    }

    private static bool CoincideJerarquiaConFiltros(string? rutaONombreZona, string regionSolicitada, string zonaSolicitada)
    {
        if (string.IsNullOrWhiteSpace(rutaONombreZona))
        {
            return false;
        }

        var segmentos = rutaONombreZona
            .Split('>', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries)
            .Select(s => s.Trim())
            .ToList();

        if (segmentos.Count == 0)
        {
            segmentos.Add(rutaONombreZona.Trim());
        }

        var regionOk = EsValorTodas(regionSolicitada)
            || segmentos.Any(s => s.Equals(regionSolicitada.Trim(), StringComparison.OrdinalIgnoreCase));
        var zonaOk = EsValorTodas(zonaSolicitada)
            || segmentos.Any(s => s.Equals(zonaSolicitada.Trim(), StringComparison.OrdinalIgnoreCase));
        return regionOk && zonaOk;
    }
}
