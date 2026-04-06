using SaludSa.Compartido.Aplicacion.Abstracciones;
using SaludSa.Compartido.Aplicacion.Contratos;
using SaludSa.Compartido.Dominio.Excepciones;
using SaludSa.Ventas.Core.Certificado.Dominio.Servicios;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.Contratos;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.Helpers;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.Puertos;
using SaludSa.Ventas.Core.Incentivo.Dominio.Constantes;

namespace SaludSa.Ventas.Core.Incentivo.Aplicacion.CasosDeUso;

/// <summary>
/// Orquesta validación de mes, expansión de lugares, parametrización de planes, agregación vía puerto y enriquecimiento con Usuarios/Perfil.
/// </summary>
public class ConsultarResumenIncentivosVentasMensualCasoDeUso : IConsultarResumenIncentivosVentasMensualCasoDeUso
{
    private readonly IObtenerAgregacionResumenIncentivosVentasMensualPort _agregacionPort;
    private readonly IServicioUsuarios _servicioUsuarios;
    private readonly IObtenerNombrePerfilPorId _obtenerNombrePerfilPorId;
    private readonly IParametrizacionIncentivoRepositorio _parametrizacionIncentivoRepositorio;

    /// <summary>
    /// Constructor.
    /// </summary>
    public ConsultarResumenIncentivosVentasMensualCasoDeUso(
        IObtenerAgregacionResumenIncentivosVentasMensualPort agregacionPort,
        IServicioUsuarios servicioUsuarios,
        IObtenerNombrePerfilPorId obtenerNombrePerfilPorId,
        IParametrizacionIncentivoRepositorio parametrizacionIncentivoRepositorio)
    {
        _agregacionPort = agregacionPort ?? throw new ArgumentNullException(nameof(agregacionPort));
        _servicioUsuarios = servicioUsuarios ?? throw new ArgumentNullException(nameof(servicioUsuarios));
        _obtenerNombrePerfilPorId = obtenerNombrePerfilPorId ?? throw new ArgumentNullException(nameof(obtenerNombrePerfilPorId));
        _parametrizacionIncentivoRepositorio = parametrizacionIncentivoRepositorio
            ?? throw new ArgumentNullException(nameof(parametrizacionIncentivoRepositorio));
    }

    /// <inheritdoc />
    public async Task<RespuestaConsultaRepositorio<ResumenIncentivosVentasMensualFilaDto>> EjecutarAsync(
        ConsultarResumenIncentivosVentasMensualSolicitudDto solicitud,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(solicitud);

        if (string.IsNullOrWhiteSpace(solicitud.CodigoPerfil))
            throw new ValidacionDominioException("El código de perfil del informe es obligatorio.");

        ResumenIncentivosVentasMensualRangoMesValidador.ValidarMesCalendarioCompleto(solicitud.FechaInicio, solicitud.FechaFin);

        if (!Guid.TryParse(solicitud.IdCompania, out var idCompania) || idCompania == Guid.Empty)
            throw new ValidacionDominioException("El identificador de compañía debe ser un GUID válido.");

        var fechaFinExclusiva = solicitud.FechaFin.Date.AddDays(1);
        IReadOnlyList<Guid>? lugaresExpandidos = null;
        if (solicitud.Lugar is { Count: > 0 })
        {
            lugaresExpandidos = await ResolverLugaresExpandidosAsync(solicitud, idCompania, cancellationToken).ConfigureAwait(false);
            if (lugaresExpandidos == null || lugaresExpandidos.Count == 0)
                return RespuestaSinDatos(solicitud);
        }

        var codigoIncentivo = string.IsNullOrWhiteSpace(solicitud.CodigoIncentivoParametros)
            ? ResumenIncentivosVentasMensualConstantes.CodigoIncentivoParametrosPorDefecto
            : solicitud.CodigoIncentivoParametros.Trim();

        var parametros = await _parametrizacionIncentivoRepositorio
            .ObtenerParametrosPorCodigoIncentivoAsync(
                codigoIncentivo,
                idCompania,
                DateOnly.FromDateTime(solicitud.FechaInicio.Date),
                cancellationToken)
            .ConfigureAwait(false);

        var (idPlanTitularSolo, idPlanTitularFamilia) =
            ResumenIncentivosVentasParametrosPlanesHelper.ObtenerIdPlanesTitularResumenIncentivosVentas(parametros);

        var contextoAgregacion = new ConsultarResumenIncentivosVentasMensualContextoAgregacionDto
        {
            IdCompania = idCompania,
            FechaInicioReporte = solicitud.FechaInicio.Date,
            FechaFinReporteExclusiva = fechaFinExclusiva,
            CodigoPerfil = solicitud.CodigoPerfil.Trim(),
            IdsVendedores = solicitud.Vendedores,
            IdsGerentes = solicitud.Gerentes,
            IdsLugaresExpandidos = lugaresExpandidos,
            IdPlanTitularSolo = idPlanTitularSolo,
            IdPlanTitularFamilia = idPlanTitularFamilia
        };

        var agregadas = await _agregacionPort
            .ObtenerFilasAgregadasAsync(contextoAgregacion, cancellationToken)
            .ConfigureAwait(false);

        var filasCompletas = await ConstruirFilasEnriquecidasAsync(agregadas, idCompania, cancellationToken)
            .ConfigureAwait(false);

        return AplicarPaginacion(filasCompletas, solicitud);
    }

    private static RespuestaConsultaRepositorio<ResumenIncentivosVentasMensualFilaDto> RespuestaSinDatos(
        ConsultarResumenIncentivosVentasMensualSolicitudDto solicitud)
    {
        if (solicitud.Pagina.HasValue && solicitud.TamanoPagina.HasValue)
        {
            return RespuestaConsultaRepositorio<ResumenIncentivosVentasMensualFilaDto>.ConPaginacion(
                new List<ResumenIncentivosVentasMensualFilaDto>(),
                0,
                solicitud.Pagina.Value,
                solicitud.TamanoPagina.Value);
        }

        return RespuestaConsultaRepositorio<ResumenIncentivosVentasMensualFilaDto>.SinPaginacion(
            new List<ResumenIncentivosVentasMensualFilaDto>());
    }

    private async Task<IReadOnlyList<Guid>> ResolverLugaresExpandidosAsync(
        ConsultarResumenIncentivosVentasMensualSolicitudDto solicitud,
        Guid idCompania,
        CancellationToken cancellationToken)
    {
        var idsRaiz = solicitud.Lugar!.Where(x => x != Guid.Empty).Distinct().ToList();
        if (idsRaiz.Count == 0)
            return new List<Guid>();

        var expandidos = (await _servicioUsuarios
            .ObtenerIdsLugaresExpandidosConHijosAsync(idCompania, idsRaiz, cancellationToken)
            .ConfigureAwait(false)).ToList();

        return expandidos;
    }

    private async Task<List<ResumenIncentivosVentasMensualFilaDto>> ConstruirFilasEnriquecidasAsync(
        List<ResumenIncentivosVentasMensualFilaAgregadaDto> agregadas,
        Guid idCompania,
        CancellationToken cancellationToken)
    {
        var idsUsuarios = agregadas.Select(a => a.IdUsuario).Where(x => x != Guid.Empty).Distinct().ToList();
        var infoUsuarios = idsUsuarios.Count == 0
            ? new Dictionary<Guid, (string? NombreCompleto, string? NumeroIdentificacion, string? Usuario)>()
            : await _servicioUsuarios
                .ObtenerInformacionUsuariosAsync(idsUsuarios, idCompania, cancellationToken)
                .ConfigureAwait(false);

        var todosLugares = agregadas.SelectMany(a => a.IdsLugaresEnVentas).Where(x => x != Guid.Empty).Distinct().ToList();
        var mapaLugarZona = todosLugares.Count == 0
            ? new Dictionary<Guid, Guid>()
            : await _servicioUsuarios.ObtenerIdZonaPorIdsLugarAsync(todosLugares, cancellationToken).ConfigureAwait(false);

        var idsZonas = mapaLugarZona.Values.Where(x => x != Guid.Empty).Distinct().ToList();
        var zonasConRuta = idsZonas.Count == 0
            ? new Dictionary<Guid, (string? Nombre, string? RutaJerarquia)>()
            : await _servicioUsuarios
                .ObtenerZonasConRutaAsync(idsZonas, idCompania, cancellationToken)
                .ConfigureAwait(false);

        var nombresLugar = todosLugares.Count == 0
            ? new Dictionary<Guid, string>()
            : await _servicioUsuarios
                .ObtenerNombresLugaresAsync(todosLugares, idCompania, cancellationToken)
                .ConfigureAwait(false);

        var nombresPerfil = new Dictionary<Guid, string?>();
        foreach (var idPerfil in agregadas
                     .Select(a => a.IdPerfilNexsa)
                     .Where(x => x.HasValue && x.Value != Guid.Empty)
                     .Select(x => x!.Value)
                     .Distinct())
        {
            nombresPerfil[idPerfil] = await _obtenerNombrePerfilPorId
                .ObtenerNombrePerfilAsync(idPerfil, cancellationToken)
                .ConfigureAwait(false);
        }

        var resultado = new List<ResumenIncentivosVentasMensualFilaDto>(agregadas.Count);
        foreach (var a in agregadas.OrderBy(x => x.IdUsuario))
        {
            infoUsuarios.TryGetValue(a.IdUsuario, out var info);
            var (ciudad, departamento) = ResolverGeografiaFila(a, mapaLugarZona, zonasConRuta, nombresLugar);
            string? perfil = null;
            if (a.IdPerfilNexsa is { } idP && idP != Guid.Empty && nombresPerfil.TryGetValue(idP, out var np))
                perfil = np;

            resultado.Add(new ResumenIncentivosVentasMensualFilaDto
            {
                IdUsuario = a.IdUsuario,
                Identificacion = info.NumeroIdentificacion,
                Nombre = info.NombreCompleto,
                Perfil = perfil,
                Ciudad = ciudad,
                Departamento = departamento,
                ConPresupuesto = a.ConPresupuesto,
                NumeroVendedores = a.NumeroVendedores,
                TotalVentas = a.TotalVentas,
                VentasTitularSolo = a.VentasTitularSolo,
                VentasTitularFamilia = a.VentasTitularFamilia,
                TotalComision = 0m
            });
        }

        return resultado;
    }

    private static (string Ciudad, string Departamento) ResolverGeografiaFila(
        ResumenIncentivosVentasMensualFilaAgregadaDto fila,
        Dictionary<Guid, Guid> mapaLugarZona,
        Dictionary<Guid, (string? Nombre, string? RutaJerarquia)> zonasConRuta,
        Dictionary<Guid, string> nombresLugar)
    {
        var ciudades = new List<string>();
        var departamentos = new List<string>();
        foreach (var idLugar in fila.IdsLugaresEnVentas.Where(x => x != Guid.Empty).Distinct().OrderBy(x => x))
        {
            nombresLugar.TryGetValue(idLugar, out var nombreLugar);
            if (!mapaLugarZona.TryGetValue(idLugar, out var idZona) || idZona == Guid.Empty)
            {
                var soloDep = string.IsNullOrWhiteSpace(nombreLugar) ? string.Empty : nombreLugar.Trim();
                if (soloDep.Length > 0)
                    departamentos.Add(soloDep);
                continue;
            }

            zonasConRuta.TryGetValue(idZona, out var zr);
            var (ciu, dep) = ResumenIncentivosVentasMensualGeografiaHelper.ResolverCiudadDepartamentoDesdeRuta(
                zr.RutaJerarquia,
                nombreLugar);
            if (ciu.Length > 0)
                ciudades.Add(ciu);
            if (dep.Length > 0)
                departamentos.Add(dep);
        }

        var sep = ResumenIncentivosVentasMensualConstantes.SeparadorTextoMultiLugar;
        return (
            ResumenIncentivosVentasMensualGeografiaHelper.ConcatenarTextosOrdenados(ciudades, sep),
            ResumenIncentivosVentasMensualGeografiaHelper.ConcatenarTextosOrdenados(departamentos, sep));
    }

    private static RespuestaConsultaRepositorio<ResumenIncentivosVentasMensualFilaDto> AplicarPaginacion(
        List<ResumenIncentivosVentasMensualFilaDto> filasOrdenadas,
        ConsultarResumenIncentivosVentasMensualSolicitudDto solicitud)
    {
        if (solicitud.Pagina is not { } pagina || solicitud.TamanoPagina is not { } tamano || tamano <= 0 || pagina < 1)
            return RespuestaConsultaRepositorio<ResumenIncentivosVentasMensualFilaDto>.SinPaginacion(filasOrdenadas);

        var total = filasOrdenadas.Count;
        var slice = filasOrdenadas
            .Skip((pagina - 1) * tamano)
            .Take(tamano)
            .ToList();

        return RespuestaConsultaRepositorio<ResumenIncentivosVentasMensualFilaDto>.ConPaginacion(slice, total, pagina, tamano);
    }
}
