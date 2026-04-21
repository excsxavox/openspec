using System.Globalization;
using System.Linq;
using System.Text.Json;
using Grpc.Core;
using Microsoft.AspNetCore.Http;
using SaludSa.Compartido.Aplicacion.Incentivos;
using SaludSa.Compartido.Grpc.Clientes;
using Reportes.Aplicacion.Contratos;
using Reportes.Aplicacion.Puertos;
using Reportes.Infraestructura.Exportacion.Excel;
using SaludSa.Compartido.Dominio.Excepciones;
using SaludSa.Compartido.Grpc.VentasIncentivosReporte;
using SaludSa.Compartido.Logging.Abstractions;
namespace Reportes.Infraestructura.Servicios;

/// <summary>
/// Obtiene el JSON completo vía gRPC Ventas y arma el Excel del resumen mensual de incentivos por ventas.
/// </summary>
public sealed class ExportarResumenIncentivosVentasMensualServicio : IExportarResumenIncentivosVentasMensualServicio
{
    private const string TituloReportePredeterminado = "RESUMEN MENSUAL INCENTIVOS POR VENTAS";
    private const string MensajeFiltrosObjeto = "Los filtros deben ser un objeto JSON.";
    private const string MensajeIdCompaniaRequerido = "En filtros debe enviarse 'idCompania'.";
    private const string MensajeJsonSinArreglo = "La respuesta de Ventas no contiene un arreglo JSON en los datos.";
    private const string TextoConPresupuesto = "CON PRESUPUESTO";
    private const string TextoSinPresupuesto = "SIN PRESUPUESTO";
    private const string CodigoPerfilGerenteResumenVentasMensual = "GERENTE";
    private const int LongitudMaximaLogJson = 8000;
    private const string EtiquetaCabeceraFiltroCodigoPerfil = "Código perfil";
    private const string EtiquetaCabeceraFiltroIdCompania = "Id compañía";
    private const string EtiquetaCabeceraFiltroVendedores = "Vendedores";
    private const string EtiquetaCabeceraFiltroGerentes = "Gerentes";
    private const string EtiquetaCabeceraFiltroLugar = "Lugar";

    private static readonly string[] OrdenCabeceraFiltrosResumenVentasMensual =
    [
        "Fecha inicio",
        "Fecha fin",
        EtiquetaCabeceraFiltroVendedores,
        EtiquetaCabeceraFiltroGerentes,
        EtiquetaCabeceraFiltroLugar,
        "Código incentivo parámetros"
    ];

    private static readonly JsonSerializerOptions OpcionesJsonFilas = new()
    {
        PropertyNameCaseInsensitive = true
    };

    private readonly IVentasIncentivosReporteGrpcClient _ventasGrpc;
    private readonly IUsuariosGrpcClient _usuariosGrpc;
    private readonly ExcelReporteBuilder _excelBuilder;
    private readonly IObtenerDatosSponsorParaReporteServicio _obtenerDatosSponsor;
    private readonly IHttpContextAccessor? _httpContextAccessor;
    private readonly ILoggerPort _logger;

    /// <summary>
    /// Inicializa el servicio de exportación.
    /// </summary>
    public ExportarResumenIncentivosVentasMensualServicio(
        IVentasIncentivosReporteGrpcClient ventasGrpc,
        IUsuariosGrpcClient usuariosGrpc,
        ExcelReporteBuilder excelReporteBuilder,
        IObtenerDatosSponsorParaReporteServicio obtenerDatosSponsorParaReporte,
        ILoggerPort logger,
        IHttpContextAccessor? httpContextAccessor = null)
    {
        _ventasGrpc = ventasGrpc ?? throw new ArgumentNullException(nameof(ventasGrpc));
        _usuariosGrpc = usuariosGrpc ?? throw new ArgumentNullException(nameof(usuariosGrpc));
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
        if (request.Filtros.ValueKind != JsonValueKind.Object)
            throw new ArgumentException(MensajeFiltrosObjeto, nameof(request));

        if (!TieneIdCompaniaEnFiltros(request.Filtros))
            throw new ArgumentException(MensajeIdCompaniaRequerido, nameof(request));

        var perfilesEfectivos = ExportarReportePerfilesIncentivosResolver.ObtenerPerfilesEfectivos(request);
        IncentivosExportacionPerfilesValidador.AsegurarValidosOThrow(perfilesEfectivos);

        var solicitudJson = request.Filtros.GetRawText();
        var metadata = CrearMetadataAuthorizationOpcional();
        var sponsorIdCabecera = ObtenerSponsorIdParaCabecera(request);

        RegistrarDiagnosticoEnvio(solicitudJson, metadata);

        ConsultarResumenIncentivosVentasMensualExportacionRespuesta respuesta;
        string? nombreSponsor = null;
        byte[]? logoSponsor = null;

        try
        {
            respuesta = await _ventasGrpc
                .ConsultarResumenIncentivosVentasMensualParaExportacionAsync(
                    solicitudJson,
                    perfilesEfectivos!,
                    metadata,
                    cancellationToken)
                .ConfigureAwait(false);

            RegistrarDiagnosticoRespuesta(respuesta);

            string? sponsorParaLogo;
            if (!string.IsNullOrWhiteSpace(sponsorIdCabecera))
            {
                sponsorParaLogo = sponsorIdCabecera;
            }
            else if (!string.IsNullOrWhiteSpace(respuesta.SponsorId))
            {
                sponsorParaLogo = respuesta.SponsorId;
            }
            else
            {
                sponsorParaLogo = null;
            }

            if (!string.IsNullOrWhiteSpace(sponsorParaLogo))
            {
                (nombreSponsor, logoSponsor) = await _obtenerDatosSponsor
                    .ObtenerNombreYLogoAsync(sponsorParaLogo, cancellationToken)
                    .ConfigureAwait(false);
            }
        }
        catch (NotSupportedException ex)
        {
            _logger.Error("Exportación resumen incentivos ventas mensual: cliente gRPC no configurado", ex);
            throw new ErrorOperacionException(ex.Message, ex);
        }

        var fechaInicio = ParsearFechaIso(respuesta.FechaDesdeIso)
            ?? ParsearFechaDesdeFiltros(request.Filtros, "fechaInicio", "fecha_inicio");
        var fechaFin = ParsearFechaIso(respuesta.FechaHastaIso)
            ?? ParsearFechaDesdeFiltros(request.Filtros, "fechaFin", "fecha_fin");

        var datosJson = string.IsNullOrWhiteSpace(respuesta.DatosJson) ? "[]" : respuesta.DatosJson;
        var esInformeGerente = EsInformeGerenteResumenVentasMensual(request.Filtros);
        var filasExcel = DeserializarYmapearFilas(datosJson);
        var totalFilas = filasExcel.Count;

        var filtrosCabecera = await ConstruirListaFiltrosCabeceraAsync(respuesta.FiltrosJson, cancellationToken)
            .ConfigureAwait(false);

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

            _excelBuilder.SetFiltrosProductosYZonificacion(null, null, null, filtrosCabecera);

            var nombreColumnas = Math.Max(ResumenIncentivosVentasMensualExcelBuilder.NumeroColumnas, 7);
            var filaCuerpo = _excelBuilder.PrepararCabeceraEstandarSinTabla(nombreColumnas);
            var hoja = _excelBuilder.ObtenerHojaActivaParaContenidoAdicional();
            var colInicio = _excelBuilder.ObtenerColumnaInicioContenidoExportacion();

            ResumenIncentivosVentasMensualExcelBuilder.EscribirTabla(hoja, filaCuerpo, colInicio, filasExcel, esInformeGerente);

            _excelBuilder.RecalcularAlturaFilasFiltrosCabecera(nombreColumnas);
            return (_excelBuilder.Build(), totalFilas);
        }
        catch (Exception ex) when (ex is not ArgumentException and not ErrorOperacionException)
        {
            _logger.Error("Error al generar Excel de resumen mensual incentivos por ventas", ex);
            throw new ErrorOperacionException("Error al generar el Excel de resumen mensual de incentivos por ventas.", ex);
        }
        finally
        {
            _excelBuilder.ConfigurarLogosInsetUnaColumnaRecuadro(false);
            _excelBuilder.ConfigurarColumnaLogoIzquierdoCabecera(false);
            _excelBuilder.ConfigurarColumnaInicioContenidoExportacion(2);
        }
    }

    private static bool EsInformeGerenteResumenVentasMensual(JsonElement filtros)
    {
        if (filtros.ValueKind != JsonValueKind.Object)
            return false;

        foreach (var nombrePropiedad in new[] { "codigoPerfil", "codigo_perfil" })
        {
            if (!TryGetPropertyInsensitive(filtros, nombrePropiedad, out var el))
                continue;
            if (el.ValueKind != JsonValueKind.String)
                continue;
            var codigo = el.GetString();
            if (!string.IsNullOrWhiteSpace(codigo) &&
                string.Equals(codigo.Trim(), CodigoPerfilGerenteResumenVentasMensual, StringComparison.OrdinalIgnoreCase))
                return true;
        }

        return false;
    }

    private static bool TieneIdCompaniaEnFiltros(JsonElement filtros)
    {
        if (filtros.TryGetProperty("idCompania", out var p) &&
            p.ValueKind == JsonValueKind.String &&
            !string.IsNullOrWhiteSpace(p.GetString()))
            return true;

        return filtros.TryGetProperty("id_compania", out var p2) &&
               p2.ValueKind == JsonValueKind.String &&
               !string.IsNullOrWhiteSpace(p2.GetString());
    }

    private Metadata? CrearMetadataAuthorizationOpcional()
    {
        var auth = _httpContextAccessor?.HttpContext?.Request.Headers.Authorization.ToString();
        if (string.IsNullOrWhiteSpace(auth))
            return null;
        return new Metadata { { "Authorization", auth } };
    }

    /// <summary>
    /// Resuelve el sponsor para nombre y logo: <see cref="ExportarReporteRequest.SponsorId"/> o claves en <c>filtros</c>.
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

    private static string? ExtraerTextoONumeroJson(JsonElement el) =>
        el.ValueKind switch
        {
            JsonValueKind.String => el.GetString() is { } s && !string.IsNullOrWhiteSpace(s) ? s.Trim() : null,
            JsonValueKind.Number => el.GetRawText(),
            _ => null
        };

    private static DateTime? ParsearFechaIso(string? iso)
    {
        if (string.IsNullOrWhiteSpace(iso))
            return null;
        return DateTime.TryParse(iso, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out var d)
            ? d
            : null;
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

    private static bool TryGetPropertyInsensitive(JsonElement el, string name, out JsonElement value)
    {
        value = default;
        if (el.ValueKind != JsonValueKind.Object)
            return false;

        foreach (var prop in el.EnumerateObject())
        {
            if (!string.Equals(prop.Name, name, StringComparison.OrdinalIgnoreCase))
                continue;
            value = prop.Value;
            return true;
        }

        return false;
    }

    private async Task<List<(string Etiqueta, string Valor)>> ConstruirListaFiltrosCabeceraAsync(
        string? filtrosJson,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(filtrosJson))
            return [];

        Dictionary<string, string>? dict;
        try
        {
            dict = JsonSerializer.Deserialize<Dictionary<string, string>>(filtrosJson, OpcionesJsonFilas);
        }
        catch (JsonException)
        {
            return [];
        }

        if (dict == null || dict.Count == 0)
            return [];

        EliminarFiltroCodigoPerfil(dict);
        EliminarFiltroIdCompania(dict);

        var procesadas = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var lista = new List<(string Etiqueta, string Valor)>();

        foreach (var etiquetaOrden in OrdenCabeceraFiltrosResumenVentasMensual)
        {
            var par = EncontrarParPorEtiqueta(dict, etiquetaOrden);
            if (par == null)
                continue;

            procesadas.Add(par.Value.Key);
            var etiqueta = string.IsNullOrWhiteSpace(par.Value.Key) ? par.Value.Key : par.Value.Key.Trim();
            var valor = await NormalizarValorFiltroCabeceraAsync(etiquetaOrden, par.Value.Value, cancellationToken)
                .ConfigureAwait(false);
            lista.Add((etiqueta, valor));
        }

        foreach (var kv in dict.OrderBy(f => f.Key, StringComparer.OrdinalIgnoreCase))
        {
            if (procesadas.Contains(kv.Key))
                continue;

            var etiqueta = string.IsNullOrWhiteSpace(kv.Key) ? kv.Key : kv.Key.Trim();
            var valor = await NormalizarValorFiltroCabeceraAsync(kv.Key, kv.Value, cancellationToken)
                .ConfigureAwait(false);
            lista.Add((etiqueta, valor));
        }

        return lista;
    }

    private static void EliminarFiltroCodigoPerfil(Dictionary<string, string> dict)
    {
        var claveAEliminar = dict.Keys
            .FirstOrDefault(k => string.Equals(k.Trim(), EtiquetaCabeceraFiltroCodigoPerfil, StringComparison.OrdinalIgnoreCase));

        if (claveAEliminar != null)
            dict.Remove(claveAEliminar);
    }

    private static void EliminarFiltroIdCompania(Dictionary<string, string> dict)
    {
        var claveAEliminar = dict.Keys
            .FirstOrDefault(k => string.Equals(k.Trim(), EtiquetaCabeceraFiltroIdCompania, StringComparison.OrdinalIgnoreCase));

        if (claveAEliminar != null)
            dict.Remove(claveAEliminar);
    }

    private static KeyValuePair<string, string>? EncontrarParPorEtiqueta(Dictionary<string, string> dict, string etiquetaCanonico)
    {
        foreach (var kv in dict)
        {
            if (string.Equals(kv.Key.Trim(), etiquetaCanonico, StringComparison.OrdinalIgnoreCase))
                return kv;
        }

        return null;
    }

    private async Task<string> NormalizarValorFiltroCabeceraAsync(
        string etiquetaClave,
        string? valorBruto,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(valorBruto))
            return "Todos";

        var v = valorBruto.Trim();

        if (EtiquetaCoincide(etiquetaClave, EtiquetaCabeceraFiltroVendedores) ||
            EtiquetaCoincide(etiquetaClave, EtiquetaCabeceraFiltroGerentes))
            return await ResolverCadenaGuidsANombresUsuarioAsync(v, cancellationToken).ConfigureAwait(false);

        if (EtiquetaCoincide(etiquetaClave, EtiquetaCabeceraFiltroLugar))
            return await ResolverCadenaGuidsANombresLugarAsync(v, cancellationToken).ConfigureAwait(false);

        return v;
    }

    private static bool EtiquetaCoincide(string etiquetaRecibida, string etiquetaReferencia) =>
        string.Equals(etiquetaRecibida.Trim(), etiquetaReferencia, StringComparison.OrdinalIgnoreCase);

    private async Task<string> ResolverCadenaGuidsANombresUsuarioAsync(string valores, CancellationToken cancellationToken)
    {
        var partes = valores.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (partes.Length == 0)
            return "Todos";

        var tareas = partes.Select(p => ResolverUnSegmentoUsuarioAsync(p, cancellationToken));
        var resueltos = await Task.WhenAll(tareas).ConfigureAwait(false);
        return string.Join(", ", resueltos);
    }

    private async Task<string> ResolverUnSegmentoUsuarioAsync(string segmento, CancellationToken cancellationToken)
    {
        if (!Guid.TryParse(segmento, out var id) || id == Guid.Empty)
            return segmento;

        try
        {
            var nombre = await _usuariosGrpc.ObtenerNombreUsuarioPorIdAsync(id, cancellationToken).ConfigureAwait(false);
            return string.IsNullOrWhiteSpace(nombre) ? id.ToString() : nombre;
        }
        catch (RpcException ex)
        {
            _logger.Error("Exportación resumen incentivos ventas mensual: error gRPC al resolver nombre de usuario por ID", ex);
            return id.ToString();
        }
        catch (NotSupportedException)
        {
            return id.ToString();
        }
    }

    private async Task<string> ResolverCadenaGuidsANombresLugarAsync(string valores, CancellationToken cancellationToken)
    {
        var partes = valores.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (partes.Length == 0)
            return "Todos";

        var tareas = partes.Select(p => ResolverUnSegmentoLugarAsync(p, cancellationToken));
        var resueltos = await Task.WhenAll(tareas).ConfigureAwait(false);
        return string.Join(", ", resueltos);
    }

    private async Task<string> ResolverUnSegmentoLugarAsync(string segmento, CancellationToken cancellationToken)
    {
        if (!Guid.TryParse(segmento, out var id) || id == Guid.Empty)
            return segmento;

        try
        {
            var dto = await _usuariosGrpc.ObtenerLugarPorIdAsync(id, cancellationToken).ConfigureAwait(false);
            return string.IsNullOrWhiteSpace(dto.NombreLugar) ? id.ToString() : dto.NombreLugar;
        }
        catch (RpcException ex)
        {
            _logger.Error("Exportación resumen incentivos ventas mensual: error gRPC al resolver nombre de lugar por ID", ex);
            return id.ToString();
        }
        catch (NotSupportedException)
        {
            return id.ToString();
        }
    }

    private void RegistrarDiagnosticoEnvio(string solicitudJson, Metadata? metadata)
    {
        var tieneAuth = metadata is { Count: > 0 };
        var props = new Dictionary<string, string>
        {
            ["LongitudSolicitudJson"] = solicitudJson.Length.ToString(CultureInfo.InvariantCulture),
            ["SolicitudJson"] = TruncarParaLog(solicitudJson),
            ["IncluyeAuthorizationGrpc"] = tieneAuth.ToString()
        };
        _logger.Info("Exportación resumen incentivos ventas mensual: envío gRPC a Ventas (ConsultarResumenIncentivosVentasMensualParaExportacion)", props);
    }

    private void RegistrarDiagnosticoRespuesta(ConsultarResumenIncentivosVentasMensualExportacionRespuesta respuesta)
    {
        var datos = respuesta.DatosJson ?? string.Empty;
        var props = new Dictionary<string, string>
        {
            ["LongitudDatosJson"] = datos.Length.ToString(CultureInfo.InvariantCulture),
            ["LongitudFiltrosJson"] = (respuesta.FiltrosJson ?? string.Empty).Length.ToString(CultureInfo.InvariantCulture),
            ["FechaDesdeIso"] = respuesta.FechaDesdeIso ?? string.Empty,
            ["FechaHastaIso"] = respuesta.FechaHastaIso ?? string.Empty,
            ["SponsorId"] = respuesta.SponsorId ?? string.Empty,
            ["PrefijoDatosJson"] = TruncarParaLog(datos)
        };
        _logger.Info("Exportación resumen incentivos ventas mensual: respuesta Ventas (gRPC)", props);
    }

    private static string TruncarParaLog(string? texto)
    {
        if (string.IsNullOrEmpty(texto))
            return string.Empty;
        return texto.Length <= LongitudMaximaLogJson
            ? texto
            : texto[..LongitudMaximaLogJson] + "…[truncado]";
    }

    private static List<FilaResumenIncentivosVentasMensualExcel> DeserializarYmapearFilas(string datosJson)
    {
        using var doc = JsonDocument.Parse(datosJson);
        var root = doc.RootElement;
        JsonElement array;
        if (root.ValueKind == JsonValueKind.Array)
            array = root;
        else
            throw new ArgumentException(MensajeJsonSinArreglo);

        var lista = new List<FilaResumenIncentivosVentasMensualExcel>();
        foreach (var el in array.EnumerateArray())
        {
            var identificacion = ObtenerCadena(el, "identificacion");
            var nombre = ObtenerCadena(el, "nombre");
            var ciudad = ObtenerCadena(el, "ciudad");
            var departamento = ObtenerCadena(el, "departamento");
            var textoPresupuesto = MapearTextoPresupuesto(el);
            var numeroVendedores = ObtenerInt(el, "numeroVendedores", "numero_vendedores");
            var solo = ObtenerInt(el, "ventasTitularSolo", "ventas_titular_solo");
            var familia = ObtenerInt(el, "ventasTitularFamilia", "ventas_titular_familia");
            var total = ObtenerInt(el, "totalVentas", "total_ventas");
            var comision = ObtenerDecimal(el, "totalComision", "total_comision");

            lista.Add(new FilaResumenIncentivosVentasMensualExcel(
                identificacion,
                nombre,
                ciudad,
                departamento,
                textoPresupuesto,
                numeroVendedores,
                solo,
                familia,
                total,
                comision));
        }

        return lista;
    }

    private static string MapearTextoPresupuesto(JsonElement el)
    {
        if (!TryGetPropertyInsensitive(el, "conPresupuesto", out var p) &&
            !TryGetPropertyInsensitive(el, "con_presupuesto", out p))
            return string.Empty;

        if (p.ValueKind == JsonValueKind.Null || p.ValueKind == JsonValueKind.Undefined)
            return string.Empty;
        if (p.ValueKind == JsonValueKind.True)
            return TextoConPresupuesto;
        if (p.ValueKind == JsonValueKind.False)
            return TextoSinPresupuesto;
        return string.Empty;
    }

    private static string? ObtenerCadena(JsonElement el, string nombre)
    {
        if (!TryGetPropertyInsensitive(el, nombre, out var p))
            return null;
        return p.ValueKind == JsonValueKind.String ? p.GetString() : p.GetRawText();
    }

    private static int ObtenerInt(JsonElement el, params string[] nombres)
    {
        foreach (var n in nombres)
        {
            if (!TryGetPropertyInsensitive(el, n, out var p))
                continue;
            if (p.ValueKind == JsonValueKind.Number && p.TryGetInt32(out var i))
                return i;
            if (p.ValueKind == JsonValueKind.String && int.TryParse(p.GetString(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var j))
                return j;
        }

        return 0;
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
}
