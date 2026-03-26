using System.Globalization;
using System.Linq;
using System.Text.Json;
using Google.Protobuf.Collections;
using Grpc.Core;
using Microsoft.AspNetCore.Http;
using Reportes.Aplicacion.Contratos;
using Reportes.Aplicacion.Puertos;
using Reportes.Infraestructura.Exportacion.Excel;
using SaludSa.Compartido.Dominio.Excepciones;
using SaludSa.Compartido.Grpc.Clientes;
using SaludSa.Compartido.Grpc.VentasIncentivosReporte;
using SaludSa.Compartido.Logging.Abstractions;

namespace Reportes.Infraestructura.Servicios;

/// <summary>
/// Obtiene el JSON completo vía gRPC Ventas y arma el Excel con pivot por vendedor y mes.
/// </summary>
public sealed class ExportarResumenIncentivosInternacionalServicio : IExportarResumenIncentivosInternacionalServicio
{
    private const string TituloReportePredeterminado = "RESUMEN INCENTIVOS INTERNACIONAL";
    private const string CodigoIncentivoPredeterminado = "ResumenIncentivosInternacional";
    private const string MensajeCompaniaIdRequerido = "En filtros debe enviarse 'companiaId' (o 'idCompania').";
    private const string MensajeJsonSinArreglo = "La respuesta de Ventas no contiene un arreglo JSON en 'datos'.";

    private readonly IVentasIncentivosReporteGrpcClient _ventasGrpc;
    private readonly ExcelReporteBuilder _excelBuilder;
    private readonly IObtenerDatosSponsorParaReporteServicio _obtenerDatosSponsor;
    private readonly IHttpContextAccessor? _httpContextAccessor;
    private readonly ILoggerPort _logger;

    /// <summary>
    /// Inicializa el servicio de exportación.
    /// </summary>
    public ExportarResumenIncentivosInternacionalServicio(
        IVentasIncentivosReporteGrpcClient ventasGrpc,
        ExcelReporteBuilder excelReporteBuilder,
        IObtenerDatosSponsorParaReporteServicio obtenerDatosSponsorParaReporte,
        ILoggerPort logger,
        IHttpContextAccessor? httpContextAccessor = null)
    {
        _ventasGrpc = ventasGrpc ?? throw new ArgumentNullException(nameof(ventasGrpc));
        _excelBuilder = excelReporteBuilder ?? throw new ArgumentNullException(nameof(excelReporteBuilder));
        _obtenerDatosSponsor = obtenerDatosSponsorParaReporte
            ?? throw new ArgumentNullException(nameof(obtenerDatosSponsorParaReporte));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        _httpContextAccessor = httpContextAccessor;
    }

    /// <inheritdoc />
    public async Task<(byte[] ArchivoBytes, int TotalRegistros)> ExportarAsync(
        ExportarReporteRequest request,
        CancellationToken cancellationToken = default)
    {
        var filtros = request.Filtros;
        var solicitud = ConstruirSolicitudGrpc(filtros);
        if (string.IsNullOrWhiteSpace(solicitud.CompaniaId))
            throw new ArgumentException(MensajeCompaniaIdRequerido, nameof(request));

        var metadata = CrearMetadataAuthorizationOpcional();
        var sponsorId = ObtenerSponsorIdParaCabecera(request);
        var ventasTask = _ventasGrpc.ConsultarResumenInternacionalParaExportacionAsync(
            solicitud,
            metadata,
            cancellationToken);
        Task<(string? NombreCompania, byte[]? LogoBytes)>? sponsorTask = string.IsNullOrWhiteSpace(sponsorId)
            ? null
            : _obtenerDatosSponsor.ObtenerNombreYLogoAsync(sponsorId, cancellationToken);

        ConsultarResumenInternacionalExportacionRespuesta respuesta;
        string? nombreSponsor = null;
        byte[]? logoSponsor = null;
        try
        {
            if (sponsorTask is not null)
                await Task.WhenAll(ventasTask, sponsorTask).ConfigureAwait(false);
            else
                await ventasTask.ConfigureAwait(false);

            respuesta = await ventasTask.ConfigureAwait(false);
            if (sponsorTask is not null)
                (nombreSponsor, logoSponsor) = await sponsorTask.ConfigureAwait(false);
        }
        catch (NotSupportedException ex)
        {
            _logger.Error("Exportación resumen incentivos internacional: cliente gRPC no configurado", ex);
            throw new ErrorOperacionException(ex.Message, ex);
        }

        var fechaInicio = ParsearFechaDesdeFiltros(filtros, "fechaInicio", "fechaInicioIso");
        var fechaFin = ParsearFechaDesdeFiltros(filtros, "fechaFin", "fechaFinIso");

        var datosJson = string.IsNullOrWhiteSpace(respuesta.DatosJson) ? "[]" : respuesta.DatosJson;
        List<(int Anio, int Mes)> meses;
        List<FilaPivotResumenIncentivosInternacional> filasPivot;
        int totalFilas;
        string? textoVendedoresParaCabecera = null;
        using (var jsonDoc = JsonDocument.Parse(datosJson))
        {
            var elementosJson = ExtraerElementosArregloDatos(jsonDoc.RootElement);
            totalFilas = elementosJson.Count;
            meses = CalcularMesesParaColumnas(elementosJson, fechaInicio, fechaFin);
            filasPivot = ConstruirFilasPivot(elementosJson, meses, solicitud.CodigoPerfil);
            if (solicitud.Vendedores.Count > 0)
                textoVendedoresParaCabecera = ResolverNombresVendedoresParaCabecera(elementosJson, solicitud.Vendedores);
        }

        var nombreColumnas = ResumenIncentivosInternacionalExcelBuilder.CalcularNumeroColumnasAnchoCabecera(meses.Count);

        try
        {
            _excelBuilder.ConfigurarColumnaInicioContenidoExportacion(3);
            _excelBuilder.ConfigurarColumnaLogoIzquierdoCabecera(true);
            _excelBuilder.ConfigurarLogosInsetUnaColumnaRecuadro(true);

            var titulo = string.IsNullOrWhiteSpace(request.NombreReporte)
                ? TituloReportePredeterminado
                : request.NombreReporte.Trim();

            _excelBuilder.AddHeader(titulo, fechaInicio, fechaFin);
            if (logoSponsor is { Length: > 0 })
                _excelBuilder.AddLogo(logoSponsor);
            if (!string.IsNullOrWhiteSpace(nombreSponsor))
                _excelBuilder.AddSponsorNombre(nombreSponsor);

            var filtrosZonificacion = ConstruirListaFiltrosCabecera(solicitud, fechaInicio, fechaFin, textoVendedoresParaCabecera);
            _excelBuilder.SetFiltrosProductosYZonificacion(null, null, null, filtrosZonificacion);

            var filaCuerpo = _excelBuilder.PrepararCabeceraEstandarSinTabla(nombreColumnas);
            var hoja = _excelBuilder.ObtenerHojaActivaParaContenidoAdicional();
            var colInicio = _excelBuilder.ObtenerColumnaInicioContenidoExportacion();

            ResumenIncentivosInternacionalExcelBuilder.EscribirTablaPivot(
                hoja,
                filaCuerpo,
                colInicio,
                meses,
                filasPivot);

            _excelBuilder.RecalcularAlturaFilasFiltrosCabecera(nombreColumnas);
            return (_excelBuilder.Build(), totalFilas);
        }
        catch (Exception ex) when (ex is not ArgumentException and not ErrorOperacionException)
        {
            _logger.Error("Error al generar Excel de resumen incentivos internacional", ex);
            throw new ErrorOperacionException("Error al generar el Excel de resumen de incentivos internacional.", ex);
        }
        finally
        {
            _excelBuilder.ConfigurarLogosInsetUnaColumnaRecuadro(false);
            _excelBuilder.ConfigurarColumnaLogoIzquierdoCabecera(false);
            _excelBuilder.ConfigurarColumnaInicioContenidoExportacion(2);
        }
    }

    private Metadata? CrearMetadataAuthorizationOpcional()
    {
        var auth = _httpContextAccessor?.HttpContext?.Request.Headers.Authorization.ToString();
        if (string.IsNullOrWhiteSpace(auth))
            return null;
        var m = new Metadata { { "Authorization", auth } };
        return m;
    }

    /// <summary>
    /// Resuelve el sponsor para nombre y logo en cabecera: <see cref="ExportarReporteRequest.SponsorId"/>,
    /// o en <c>filtros</c> las propiedades <c>sponsorId</c> / <c>sponsor_id</c> (texto o número),
    /// o el primer elemento de <c>sponsors</c> (alineado con exportación de facturación).
    /// </summary>
    private static string? ObtenerSponsorIdParaCabecera(ExportarReporteRequest request)
    {
        if (!string.IsNullOrWhiteSpace(request.SponsorId))
            return request.SponsorId.Trim();

        if (request.Filtros.ValueKind != JsonValueKind.Object)
            return null;

        if (request.Filtros.TryGetProperty("sponsors", out var arr) &&
            arr.ValueKind == JsonValueKind.Array &&
            arr.GetArrayLength() > 0)
        {
            var first = arr[0];
            return first.ValueKind == JsonValueKind.Number ? first.GetRawText() : first.GetString();
        }

        if (request.Filtros.TryGetProperty("sponsorId", out var sid))
            return ExtraerTextoONumeroJson(sid);

        if (request.Filtros.TryGetProperty("sponsor_id", out var sidSnake))
            return ExtraerTextoONumeroJson(sidSnake);

        return null;
    }

    private static string? ExtraerTextoONumeroJson(JsonElement el)
    {
        return el.ValueKind switch
        {
            JsonValueKind.String => el.GetString() is { } s && !string.IsNullOrWhiteSpace(s) ? s.Trim() : null,
            JsonValueKind.Number => el.GetRawText(),
            _ => null
        };
    }

    private static List<(string Etiqueta, string Valor)> ConstruirListaFiltrosCabecera(
        ConsultarResumenInternacionalExportacionSolicitud solicitud,
        DateTime? fechaInicio,
        DateTime? fechaFin,
        string? textoVendedoresResueltoDesdeDatos)
    {
        var lista = new List<(string Etiqueta, string Valor)>();
        if (!string.IsNullOrWhiteSpace(solicitud.IdTenant))
            lista.Add(("Tenant", solicitud.IdTenant));
        if (!string.IsNullOrWhiteSpace(solicitud.CodigoPerfil))
            lista.Add(("Perfil (código)", solicitud.CodigoPerfil));
        if (solicitud.IdLugar.Count > 0)
            lista.Add(("Lugares", string.Join(", ", solicitud.IdLugar)));
        if (solicitud.Vendedores.Count > 0)
        {
            var textoVendedores = string.IsNullOrWhiteSpace(textoVendedoresResueltoDesdeDatos)
                ? string.Join(", ", solicitud.Vendedores)
                : textoVendedoresResueltoDesdeDatos;
            lista.Add(("Vendedores", textoVendedores));
        }

        if (solicitud.Gerentes.Count > 0)
            lista.Add(("Gerentes", string.Join(", ", solicitud.Gerentes)));

        if (fechaInicio.HasValue && fechaFin.HasValue)
        {
            lista.Add(("Período",
                $"{fechaInicio.Value:dd/MM/yyyy} - {fechaFin.Value:dd/MM/yyyy}"));
        }

        return lista;
    }

    /// <summary>
    /// Para la cabecera del Excel: sustituye los id de vendedor filtrados por el nombre que trae cada fila de <paramref name="filasDatos"/>.
    /// Mismo criterio que el pivot (<c>idVendedor</c> / <c>nombreVendedor</c>).
    /// </summary>
    private static string ResolverNombresVendedoresParaCabecera(
        IReadOnlyList<JsonElement> filasDatos,
        RepeatedField<string> idsVendedoresSolicitados)
    {
        if (idsVendedoresSolicitados.Count == 0)
            return string.Empty;

        var idANombre = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var el in filasDatos)
        {
            var id = ObtenerCadena(el, "idVendedor", "id_vendedor");
            if (string.IsNullOrWhiteSpace(id))
                continue;
            var nombre = ObtenerCadena(el, "nombreVendedor", "nombre_vendedor");
            if (string.IsNullOrWhiteSpace(nombre))
                continue;
            if (!idANombre.ContainsKey(id))
                idANombre[id] = nombre;
        }

        var partes = new List<string>(idsVendedoresSolicitados.Count);
        foreach (var id in idsVendedoresSolicitados)
        {
            if (idANombre.TryGetValue(id, out var nom) && !string.IsNullOrWhiteSpace(nom))
                partes.Add(nom);
            else
                partes.Add(id);
        }

        return string.Join(", ", partes);
    }

    private static ConsultarResumenInternacionalExportacionSolicitud ConstruirSolicitudGrpc(JsonElement filtros)
    {
        var s = new ConsultarResumenInternacionalExportacionSolicitud();
        var compania = ObtenerCadena(filtros, "companiaId", "idCompania", "compania_id");
        s.CompaniaId = compania ?? string.Empty;

        var codigo = ObtenerCadena(filtros, "codigoIncentivo", "codigo_incentivo");
        s.CodigoIncentivo = string.IsNullOrWhiteSpace(codigo) ? CodigoIncentivoPredeterminado : codigo.Trim();

        var fi = ObtenerCadena(filtros, "fechaInicio", "fecha_inicio_iso");
        var ff = ObtenerCadena(filtros, "fechaFin", "fecha_fin_iso");
        s.FechaInicioIso = NormalizarFechaIso(fi);
        s.FechaFinIso = NormalizarFechaIso(ff);

        s.IdTenant = ObtenerCadena(filtros, "idTenant", "id_tenant") ?? string.Empty;

        var cp = ObtenerCadena(filtros, "codigoPerfil", "codigo_perfil");
        s.CodigoPerfil = cp ?? string.Empty;

        AgregarListaSiExiste(filtros, "idLugar", "id_lugar", id => s.IdLugar.Add(id));
        AgregarListaSiExiste(filtros, "vendedores", "vendedores", v => s.Vendedores.Add(v));
        AgregarListaSiExiste(filtros, "gerentes", "gerentes", g => s.Gerentes.Add(g));

        return s;
    }

    private static string NormalizarFechaIso(string? valor)
    {
        if (string.IsNullOrWhiteSpace(valor))
            return string.Empty;
        if (DateTime.TryParse(valor, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out var dt))
            return dt.ToUniversalTime().ToString("o", CultureInfo.InvariantCulture);
        return valor.Trim();
    }

    private static void AgregarListaSiExiste(
        JsonElement filtros,
        string nombreCamel,
        string nombreSnake,
        Action<string> agregar)
    {
        JsonElement? arr = null;
        if (TryGetPropertyInsensitive(filtros, nombreCamel, out var a) && a.ValueKind == JsonValueKind.Array)
            arr = a;
        else if (TryGetPropertyInsensitive(filtros, nombreSnake, out var b) && b.ValueKind == JsonValueKind.Array)
            arr = b;

        if (arr is not { ValueKind: JsonValueKind.Array } x)
            return;

        foreach (var elem in x.EnumerateArray())
        {
            if (elem.ValueKind == JsonValueKind.String)
            {
                var t = elem.GetString();
                if (!string.IsNullOrWhiteSpace(t))
                    agregar(t);
            }
            else if (elem.ValueKind == JsonValueKind.Number)
                agregar(elem.GetRawText());
        }
    }

    private static DateTime? ParsearFechaDesdeFiltros(JsonElement filtros, params string[] nombres)
    {
        foreach (var n in nombres)
        {
            if (!TryGetPropertyInsensitive(filtros, n, out var el))
                continue;
            if (el.ValueKind == JsonValueKind.String &&
                DateTime.TryParse(el.GetString(), CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out var d))
                return d;
            if (el.ValueKind == JsonValueKind.String &&
                DateTime.TryParse(el.GetString(), new CultureInfo("es-ES"), DateTimeStyles.None, out var dEs))
                return dEs;
        }

        return null;
    }

    private static List<JsonElement> ExtraerElementosArregloDatos(JsonElement root)
    {
        JsonElement array;
        if (root.ValueKind == JsonValueKind.Array)
            array = root;
        else if (root.ValueKind == JsonValueKind.Object &&
                 TryGetPropertyInsensitive(root, "datos", out var d) &&
                 d.ValueKind == JsonValueKind.Array)
            array = d;
        else
            throw new ArgumentException(MensajeJsonSinArreglo);

        var lista = new List<JsonElement>();
        foreach (var item in array.EnumerateArray())
            lista.Add(item);
        return lista;
    }

    private static DateTime CrearPrimerDiaDelMesUnspecified(int año, int mes) =>
        new DateTime(año, mes, 1, 0, 0, 0, DateTimeKind.Unspecified);

    private static List<(int Anio, int Mes)> CalcularMesesParaColumnas(
        IReadOnlyList<JsonElement> filas,
        DateTime? fechaInicio,
        DateTime? fechaFin)
    {
        if (fechaInicio.HasValue && fechaFin.HasValue)
        {
            var desde = CrearPrimerDiaDelMesUnspecified(fechaInicio.Value.Year, fechaInicio.Value.Month);
            var hasta = CrearPrimerDiaDelMesUnspecified(fechaFin.Value.Year, fechaFin.Value.Month);
            var list = new List<(int, int)>();
            for (var d = desde; d <= hasta; d = d.AddMonths(1))
                list.Add((d.Year, d.Month));
            return list;
        }

        var set = new SortedSet<(int Y, int M)>();
        foreach (var el in filas)
        {
            if (TryGetInt(el, "anio", out var y) && TryGetInt(el, "mes", out var m))
                set.Add((y, m));
        }

        return set.Select(x => (x.Y, x.M)).ToList();
    }

    private static List<FilaPivotResumenIncentivosInternacional> ConstruirFilasPivot(
        IReadOnlyList<JsonElement> filas,
        IReadOnlyList<(int Anio, int Mes)> meses,
        string? codigoPerfilFiltro)
    {
        var porVendedor = new Dictionary<string, AgregadoVendedor>(StringComparer.OrdinalIgnoreCase);
        foreach (var el in filas)
            AcumularElementoJsonEnAgregadoPorVendedor(el, porVendedor, codigoPerfilFiltro);

        var agregadosOrdenados = porVendedor
            .OrderBy(x => x.Value.Nombre, StringComparer.OrdinalIgnoreCase)
            .Select(kv => kv.Value);

        var resultado = new List<FilaPivotResumenIncentivosInternacional>();
        foreach (var agg in agregadosOrdenados)
            resultado.Add(CrearFilaPivotDesdeAgregado(agg, meses, codigoPerfilFiltro));

        return resultado;
    }

    private static void AcumularElementoJsonEnAgregadoPorVendedor(
        JsonElement el,
        Dictionary<string, AgregadoVendedor> porVendedor,
        string? codigoPerfilFiltro)
    {
        var idV = ObtenerCadena(el, "idVendedor", "id_vendedor") ?? string.Empty;
        if (string.IsNullOrEmpty(idV))
            return;

        if (!TryGetInt(el, "anio", out var anio) || !TryGetInt(el, "mes", out var mes))
            return;

        var comision = ObtenerDecimal(el, "Comision", "comision");
        if (!porVendedor.TryGetValue(idV, out var agg))
        {
            agg = new AgregadoVendedor();
            porVendedor[idV] = agg;
        }

        var clave = (anio, mes);
        agg.ComisionesPorMes.TryGetValue(clave, out var acum);
        agg.ComisionesPorMes[clave] = acum + comision;

        ActualizarMetadatosAgregadoDesdeFilaJson(el, agg, codigoPerfilFiltro);
    }

    private static void ActualizarMetadatosAgregadoDesdeFilaJson(
        JsonElement el,
        AgregadoVendedor agg,
        string? codigoPerfilFiltro)
    {
        if (string.IsNullOrEmpty(agg.Identificacion))
            agg.Identificacion = ObtenerCadena(el, "identificacionVendedor", "identificacion_vendedor") ?? string.Empty;
        if (string.IsNullOrEmpty(agg.Nombre))
            agg.Nombre = ObtenerCadena(el, "nombreVendedor", "nombre_vendedor") ?? string.Empty;

        var perfilNombre = ObtenerCadena(el, "nombrePerfil", "nombre_perfil");
        if (!string.IsNullOrWhiteSpace(perfilNombre))
            agg.Perfil = perfilNombre;
        else if (!string.IsNullOrWhiteSpace(codigoPerfilFiltro) && string.IsNullOrEmpty(agg.Perfil))
            agg.Perfil = codigoPerfilFiltro;

        var agencia = ObtenerCadena(el, "nombresLugaresConcatenados", "nombres_lugares_concatenados");
        if (!string.IsNullOrWhiteSpace(agencia))
            agg.Agencia = agencia;
    }

    private static FilaPivotResumenIncentivosInternacional CrearFilaPivotDesdeAgregado(
        AgregadoVendedor agg,
        IReadOnlyList<(int Anio, int Mes)> meses,
        string? codigoPerfilFiltro)
    {
        var dict = new Dictionary<(int Anio, int Mes), decimal>();
        decimal total = 0;
        foreach (var (y, m) in meses)
        {
            var clave = (y, m);
            agg.ComisionesPorMes.TryGetValue(clave, out var v);
            dict[clave] = v;
            total += v;
        }

        var perfilMostrado = string.IsNullOrEmpty(agg.Perfil)
            ? (codigoPerfilFiltro ?? string.Empty)
            : agg.Perfil;

        return new FilaPivotResumenIncentivosInternacional(
            agg.Identificacion,
            agg.Nombre,
            perfilMostrado,
            agg.Agencia,
            dict,
            total);
    }

    private sealed class AgregadoVendedor
    {
        public string Identificacion { get; set; } = string.Empty;
        public string Nombre { get; set; } = string.Empty;
        public string Perfil { get; set; } = string.Empty;
        public string Agencia { get; set; } = string.Empty;
        public Dictionary<(int Anio, int Mes), decimal> ComisionesPorMes { get; } = new();
    }

    private static string? ObtenerCadena(JsonElement el, params string[] nombres)
    {
        foreach (var n in nombres)
        {
            if (TryGetPropertyInsensitive(el, n, out var p) && p.ValueKind == JsonValueKind.String)
                return p.GetString();
        }

        return null;
    }

    private static bool TryGetInt(JsonElement el, string nombre, out int valor)
    {
        valor = 0;
        if (!TryGetPropertyInsensitive(el, nombre, out var p))
            return false;
        if (p.ValueKind == JsonValueKind.Number && p.TryGetInt32(out var i))
        {
            valor = i;
            return true;
        }

        if (p.ValueKind == JsonValueKind.String && int.TryParse(p.GetString(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var j))
        {
            valor = j;
            return true;
        }

        return false;
    }

    private static decimal ObtenerDecimal(JsonElement el, params string[] nombres)
    {
        foreach (var n in nombres)
        {
            if (!TryGetPropertyInsensitive(el, n, out var p))
                continue;
            if (p.ValueKind == JsonValueKind.Number && p.TryGetDecimal(out var d))
                return d;
            if (p.ValueKind == JsonValueKind.String &&
                decimal.TryParse(p.GetString(), NumberStyles.Number, CultureInfo.InvariantCulture, out var ds))
                return ds;
        }

        return 0;
    }

    private static bool TryGetPropertyInsensitive(JsonElement el, string name, out JsonElement value)
    {
        value = default;
        if (el.ValueKind != JsonValueKind.Object)
            return false;

        var prop = el.EnumerateObject()
            .FirstOrDefault(p => string.Equals(p.Name, name, StringComparison.OrdinalIgnoreCase));
        if (prop.Name is null)
            return false;

        value = prop.Value;
        return true;
    }
}
