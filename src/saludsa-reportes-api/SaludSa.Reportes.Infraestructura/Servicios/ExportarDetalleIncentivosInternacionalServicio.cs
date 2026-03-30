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
/// Exporta el detalle internacional: primero el listado (<c>DetalleIncentivosInternacional</c>), luego una consulta por persona (<c>DetalleIncentivosInternacionalPorPersona</c>) reutilizando el mismo RPC de Ventas.
/// </summary>
public sealed class ExportarDetalleIncentivosInternacionalServicio : IExportarDetalleIncentivosInternacionalServicio
{
    private const string TituloReportePredeterminado = "DETALLE INCENTIVOS INTERNACIONAL";
    private const string CodigoIncentivoListado = "DetalleIncentivosInternacional";
    private const string CodigoIncentivoPorPersona = "DetalleIncentivosInternacionalPorPersona";
    private const string TipoParametroCatalogoGrupoProducto = "INTERNACIONAL_CATALOGO_GRUPO_PRODUCTO";
    private const string TipoParametroExclusionGrupoProducto3 = "INTERNACIONAL_GRUPO3_EXCLUIR_AGRUPACION_POR_PLAN";
    private const string TituloSeccionVentasGerente = "VENTAS GERENTE";
    private const string TituloSeccionVentasAgencia = "VENTAS AGENCIA";
    private const string NombrePropiedadDetallePorPlan = "detallePorPlan";
    private const string NombrePropiedadDetallePorPlanVentasLugaresGerencia = "detallePorPlanVentasLugaresGerencia";
    private const string ClaveJsonMultiplicadorCalculoExtra = "multiplicador";
    private const string MensajeCompaniaIdRequerido = "En filtros debe enviarse 'companiaId' (o 'idCompania').";
    private const string MensajeJsonSinArreglo = "La respuesta de Ventas no contiene un arreglo JSON en 'datos'.";
    private const string TextoLegibleCumpleEstandarDigitalizacion = "Cumple";
    private const string TextoLegibleNoCumpleEstandarDigitalizacion = "No cumple";
    private const string NombreJsonComision = "comision";
    private const string NombreJsonCommission = "commission";

    private static readonly string[] NombresJsonPropiedadCumpleBooleana =
    {
        "cumple",
        "cumpleEstandarDigitalizados",
        "cumple_estandar_digitalizados"
    };

    private readonly IVentasIncentivosReporteGrpcClient _ventasGrpc;
    private readonly ExcelReporteBuilder _excelBuilder;
    private readonly IObtenerDatosSponsorParaReporteServicio _obtenerDatosSponsor;
    private readonly IHttpContextAccessor? _httpContextAccessor;
    private readonly ILoggerPort _logger;

    /// <summary>
    /// Inicializa el servicio de exportación de detalle internacional.
    /// </summary>
    public ExportarDetalleIncentivosInternacionalServicio(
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
        var solicitudListado = VentasIncentivosExportacionSolicitudFabrica.CrearDesdeFiltros(filtros, CodigoIncentivoListado);
        solicitudListado.CodigoIncentivo = CodigoIncentivoListado;

        if (string.IsNullOrWhiteSpace(solicitudListado.CompaniaId))
            throw new ArgumentException(MensajeCompaniaIdRequerido, nameof(request));

        var metadata = CrearMetadataAuthorizationOpcional();
        var sponsorId = ObtenerSponsorIdParaCabecera(request);
        var usarGerentesParaDetalle = VentasIncentivosExportacionSolicitudFabrica.DebeUsarGerentesParaDetallePorPersona(solicitudListado);

        var jsonListado = await ObtenerJsonListadoDesdeVentasAsync(solicitudListado, metadata, cancellationToken)
            .ConfigureAwait(false);

        using var documentoListado = JsonDocument.Parse(jsonListado);
        var elementosListado = ExtraerElementosArregloDatos(documentoListado.RootElement);
        var totalRegistros = elementosListado.Count;

        var detallesJsonPorIndice = await ObtenerJsonDetallePorFilaEnParaleloAsync(
                elementosListado,
                solicitudListado,
                usarGerentesParaDetalle,
                metadata,
                cancellationToken)
            .ConfigureAwait(false);

        var documentosDetalle = new List<JsonDocument>();
        try
        {
            var detallesPorIndice = MaterializarElementosDetalleDesdeTextoJson(detallesJsonPorIndice, documentosDetalle);
            var columnasGrupo = ResolverYExpandirColumnasCatalogo(detallesPorIndice, usarGerentesParaDetalle);
            var filasExcel = ConstruirFilasExcel(elementosListado, detallesPorIndice, columnasGrupo);

            return await GenerarLibroExcelDetalleInternacionalAsync(
                    new ParametrosCabeceraLibroExcelDetalleInternacional(
                        request,
                        filtros,
                        solicitudListado,
                        sponsorId),
                    new ParametrosTablaLibroExcelDetalleInternacional(
                        elementosListado,
                        columnasGrupo,
                        filasExcel,
                        totalRegistros),
                    cancellationToken)
                .ConfigureAwait(false);
        }
        finally
        {
            foreach (var doc in documentosDetalle)
                doc.Dispose();
        }
    }

    /// <summary>
    /// Invoca Ventas para el listado y devuelve el JSON crudo; encapsula el error de cliente gRPC no configurado.
    /// </summary>
    private async Task<string> ObtenerJsonListadoDesdeVentasAsync(
        ConsultarResumenInternacionalExportacionSolicitud solicitudListado,
        Metadata? metadata,
        CancellationToken cancellationToken)
    {
        try
        {
            var respuestaListado = await _ventasGrpc
                .ConsultarResumenInternacionalParaExportacionAsync(solicitudListado, metadata, cancellationToken)
                .ConfigureAwait(false);
            return string.IsNullOrWhiteSpace(respuestaListado.DatosJson) ? "[]" : respuestaListado.DatosJson;
        }
        catch (NotSupportedException ex)
        {
            throw CrearErrorOperacionClienteGrpcNoDisponible(ex);
        }
    }

    /// <summary>
    /// Por cada fila del listado consulta el detalle por persona y guarda el texto JSON del primer elemento (sin retener <see cref="JsonElement"/> ligados a documentos dispuestos).
    /// </summary>
    private async Task<string?[]> ObtenerJsonDetallePorFilaEnParaleloAsync(
        List<JsonElement> elementosListado,
        ConsultarResumenInternacionalExportacionSolicitud solicitudListado,
        bool usarGerentesParaDetalle,
        Metadata? metadata,
        CancellationToken cancellationToken)
    {
        var totalRegistros = elementosListado.Count;
        var salida = new string?[totalRegistros];
        if (totalRegistros == 0)
            return salida;

        try
        {
            await Parallel.ForEachAsync(
                    Enumerable.Range(0, totalRegistros),
                    new ParallelOptions { MaxDegreeOfParallelism = 4, CancellationToken = cancellationToken },
                    async (indice, ct) =>
                    {
                        var idPersona = ObtenerIdPersonaListado(elementosListado[indice]);
                        if (string.IsNullOrWhiteSpace(idPersona))
                            return;

                        var solicitudDetalle = VentasIncentivosExportacionSolicitudFabrica.ClonarBaseSinPersonas(solicitudListado);
                        solicitudDetalle.CodigoIncentivo = CodigoIncentivoPorPersona;
                        if (usarGerentesParaDetalle)
                            solicitudDetalle.Gerentes.Add(idPersona);
                        else
                            solicitudDetalle.Vendedores.Add(idPersona);

                        var respuestaDetalle = await _ventasGrpc
                            .ConsultarResumenInternacionalParaExportacionAsync(solicitudDetalle, metadata, ct)
                            .ConfigureAwait(false);
                        var jsonDetalle = string.IsNullOrWhiteSpace(respuestaDetalle.DatosJson)
                            ? "[]"
                            : respuestaDetalle.DatosJson;

                        using var docDetalle = JsonDocument.Parse(jsonDetalle);
                        var items = ExtraerElementosArregloDatos(docDetalle.RootElement);
                        if (items.Count > 0)
                            salida[indice] = items[0].GetRawText();
                    })
                .ConfigureAwait(false);
        }
        catch (NotSupportedException ex)
        {
            throw CrearErrorOperacionClienteGrpcNoDisponible(ex);
        }

        return salida;
    }

    /// <summary>
    /// Crea un <see cref="JsonDocument"/> por cada fragmento JSON y devuelve los <see cref="JsonElement"/> raíz; los documentos deben disponerse en un <c>finally</c> del llamador.
    /// </summary>
    private static JsonElement?[] MaterializarElementosDetalleDesdeTextoJson(
        string?[] fragmentosJsonPorIndice,
        List<JsonDocument> documentosASustentar)
    {
        var resultado = new JsonElement?[fragmentosJsonPorIndice.Length];
        for (var i = 0; i < fragmentosJsonPorIndice.Length; i++)
        {
            var texto = fragmentosJsonPorIndice[i];
            if (string.IsNullOrWhiteSpace(texto))
                continue;
            var doc = JsonDocument.Parse(texto);
            documentosASustentar.Add(doc);
            resultado[i] = doc.RootElement;
        }

        return resultado;
    }

    /// <summary>
    /// Arma cabecera, filtros y tabla en el builder de Excel; un solo bloque try/catch para errores de generación.
    /// </summary>
    private async Task<(byte[] ArchivoBytes, int TotalRegistros)> GenerarLibroExcelDetalleInternacionalAsync(
        ParametrosCabeceraLibroExcelDetalleInternacional cabecera,
        ParametrosTablaLibroExcelDetalleInternacional tabla,
        CancellationToken cancellationToken)
    {
        var fechaInicio = ParsearFechaDesdeFiltros(cabecera.Filtros, "fechaInicio", "fechaInicioIso");
        var fechaFin = ParsearFechaDesdeFiltros(cabecera.Filtros, "fechaFin", "fechaFinIso");

        Task<(string? NombreCompania, byte[]? LogoBytes)>? tareaSponsor = string.IsNullOrWhiteSpace(cabecera.SponsorId)
            ? null
            : _obtenerDatosSponsor.ObtenerNombreYLogoAsync(cabecera.SponsorId, cancellationToken);
        string? nombreSponsor = null;
        byte[]? logoSponsor = null;
        if (tareaSponsor is not null)
            (nombreSponsor, logoSponsor) = await tareaSponsor.ConfigureAwait(false);

        var nombreColumnas = DetalleIncentivosInternacionalExcelBuilder.CalcularNumeroColumnasAnchoCabecera(tabla.ColumnasGrupo.Count);
        string? textoVendedoresParaCabecera = null;
        if (cabecera.SolicitudListado.Vendedores.Count > 0)
            textoVendedoresParaCabecera = ResolverNombresPersonasParaCabecera(
                tabla.ElementosListado,
                cabecera.SolicitudListado.Vendedores);

        try
        {
            _excelBuilder.ConfigurarColumnaInicioContenidoExportacion(3);
            _excelBuilder.ConfigurarColumnaLogoIzquierdoCabecera(true);
            _excelBuilder.ConfigurarLogosInsetUnaColumnaRecuadro(true);

            var titulo = string.IsNullOrWhiteSpace(cabecera.Request.NombreReporte)
                ? TituloReportePredeterminado
                : cabecera.Request.NombreReporte.Trim();

            _excelBuilder.AddHeader(titulo, fechaInicio, fechaFin);
            if (logoSponsor is { Length: > 0 })
                _excelBuilder.AddLogo(logoSponsor);
            if (!string.IsNullOrWhiteSpace(nombreSponsor))
                _excelBuilder.AddSponsorNombre(nombreSponsor);

            var filtrosCabecera = ConstruirListaFiltrosCabecera(
                cabecera.SolicitudListado,
                fechaInicio,
                fechaFin,
                textoVendedoresParaCabecera);
            _excelBuilder.SetFiltrosProductosYZonificacion(null, null, null, filtrosCabecera);

            var filaCuerpo = _excelBuilder.PrepararCabeceraEstandarSinTabla(nombreColumnas);
            var hoja = _excelBuilder.ObtenerHojaActivaParaContenidoAdicional();
            var colInicio = _excelBuilder.ObtenerColumnaInicioContenidoExportacion();

            DetalleIncentivosInternacionalExcelBuilder.EscribirTabla(
                hoja,
                filaCuerpo,
                colInicio,
                tabla.ColumnasGrupo,
                tabla.FilasExcel);

            _excelBuilder.RecalcularAlturaFilasFiltrosCabecera(nombreColumnas);
            return (_excelBuilder.Build(), tabla.TotalRegistros);
        }
        catch (Exception ex) when (ex is not ArgumentException and not ErrorOperacionException)
        {
            _logger.Error("Error al generar Excel de detalle incentivos internacional", ex);
            throw new ErrorOperacionException("Error al generar el Excel de detalle de incentivos internacional.", ex);
        }
        finally
        {
            _excelBuilder.ConfigurarLogosInsetUnaColumnaRecuadro(false);
            _excelBuilder.ConfigurarColumnaLogoIzquierdoCabecera(false);
            _excelBuilder.ConfigurarColumnaInicioContenidoExportacion(2);
        }
    }

    private ErrorOperacionException CrearErrorOperacionClienteGrpcNoDisponible(NotSupportedException ex)
    {
        _logger.Error("Exportación detalle incentivos internacional: cliente gRPC no configurado", ex);
        return new ErrorOperacionException(ex.Message, ex);
    }

    private Metadata? CrearMetadataAuthorizationOpcional()
    {
        var auth = _httpContextAccessor?.HttpContext?.Request.Headers.Authorization.ToString();
        if (string.IsNullOrWhiteSpace(auth))
            return null;
        return new Metadata { { "Authorization", auth } };
    }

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

    private static List<(string Etiqueta, string Valor)> ConstruirListaFiltrosCabecera(
        ConsultarResumenInternacionalExportacionSolicitud solicitud,
        DateTime? fechaInicio,
        DateTime? fechaFin,
        string? textoPersonasFiltro)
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
            var texto = string.IsNullOrWhiteSpace(textoPersonasFiltro)
                ? string.Join(", ", solicitud.Vendedores)
                : textoPersonasFiltro;
            lista.Add(("Vendedores", texto));
        }

        if (solicitud.Gerentes.Count > 0)
            lista.Add(("Gerentes", string.Join(", ", solicitud.Gerentes)));

        if (fechaInicio.HasValue && fechaFin.HasValue)
            lista.Add(("Período", $"{fechaInicio.Value:dd/MM/yyyy} - {fechaFin.Value:dd/MM/yyyy}"));

        return lista;
    }

    private static string ResolverNombresPersonasParaCabecera(
        IReadOnlyList<JsonElement> filasListado,
        RepeatedField<string> idsSolicitados)
    {
        var idANombre = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var el in filasListado)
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

        var partes = new List<string>(idsSolicitados.Count);
        foreach (var id in idsSolicitados)
        {
            if (idANombre.TryGetValue(id, out var nom) && !string.IsNullOrWhiteSpace(nom))
                partes.Add(nom);
            else
                partes.Add(id);
        }

        return string.Join(", ", partes);
    }

    private static List<JsonElement> ExtraerElementosArregloDatos(JsonElement raiz)
    {
        JsonElement arreglo;
        if (raiz.ValueKind == JsonValueKind.Array)
            arreglo = raiz;
        else if (raiz.ValueKind == JsonValueKind.Object &&
                 TryGetPropertyInsensitive(raiz, "datos", out var datos) &&
                 datos.ValueKind == JsonValueKind.Array)
            arreglo = datos;
        else
            throw new ArgumentException(MensajeJsonSinArreglo);

        var lista = new List<JsonElement>();
        foreach (var item in arreglo.EnumerateArray())
            lista.Add(item);
        return lista;
    }

    private static string? ObtenerIdPersonaListado(JsonElement filaListado) =>
        ObtenerCadena(filaListado, "idVendedor", "id_vendedor");

    private static List<ColumnaGrupoCatalogoInternacional> ResolverYExpandirColumnasCatalogo(
        JsonElement?[] detalles,
        bool usarInformeGerente)
    {
        var columnasBase = ResolverColumnasCatalogo(detalles);
        EnriquecerMultiplicadoresPuntosColumnasInternacional(columnasBase, detalles);
        return ExpandirColumnasCatalogoSiInformeGerente(columnasBase, usarInformeGerente);
    }

    /// <summary>
    /// Arma las columnas del Excel únicamente desde <c>referenciasCatalogoInternacional</c> del detalle por persona,
    /// en el orden del arreglo más completo y completando entradas faltantes con otros detalles.
    /// </summary>
    private static List<ColumnaGrupoCatalogoInternacional> ResolverColumnasCatalogo(JsonElement?[] detalles) =>
        FusionarReferenciasCatalogoInternacionalDesdeDetalles(detalles);

    private static List<ColumnaGrupoCatalogoInternacional> FusionarReferenciasCatalogoInternacionalDesdeDetalles(
        JsonElement?[] detalles)
    {
        var indiceCanonico = -1;
        var maxLen = -1;
        for (var i = 0; i < detalles.Length; i++)
        {
            if (detalles[i] is not { } el)
                continue;
            if (!TryGetPropertyInsensitive(el, "referenciasCatalogoInternacional", out var refs) ||
                refs.ValueKind != JsonValueKind.Array)
                continue;
            var n = refs.GetArrayLength();
            if (n > maxLen)
            {
                maxLen = n;
                indiceCanonico = i;
            }
        }

        var resultado = new List<ColumnaGrupoCatalogoInternacional>();
        var claves = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        if (indiceCanonico >= 0 && detalles[indiceCanonico] is { } detalleCanonico)
        {
            foreach (var col in ExtraerColumnasCatalogoInternacionalDesdeDetalle(detalleCanonico))
            {
                if (!claves.Add(ConstruirClaveUnicaColumnaCatalogoInternacional(col)))
                    continue;
                resultado.Add(col);
            }
        }

        for (var i = 0; i < detalles.Length; i++)
        {
            if (i == indiceCanonico || detalles[i] is not { } otro)
                continue;

            foreach (var col in ExtraerColumnasCatalogoInternacionalDesdeDetalle(otro))
            {
                if (!claves.Add(ConstruirClaveUnicaColumnaCatalogoInternacional(col)))
                    continue;
                resultado.Add(col);
            }
        }

        return resultado;
    }

    private static string ConstruirClaveUnicaColumnaCatalogoInternacional(ColumnaGrupoCatalogoInternacional columna) =>
        (columna.EsCoincidenciaPorIdProducto ? "P:" : "G:") + columna.IdCatalogo;

    private static List<ColumnaGrupoCatalogoInternacional> ExtraerColumnasCatalogoInternacionalDesdeDetalle(
        JsonElement detallePersona)
    {
        if (!TryGetPropertyInsensitive(detallePersona, "referenciasCatalogoInternacional", out var refs) ||
            refs.ValueKind != JsonValueKind.Array)
            return new List<ColumnaGrupoCatalogoInternacional>();

        return ExtraerColumnasCatalogoInternacionalDesdeElementoReferencias(refs);
    }

    private static List<ColumnaGrupoCatalogoInternacional> ExtraerColumnasCatalogoInternacionalDesdeElementoReferencias(
        JsonElement referencias)
    {
        var lista = new List<ColumnaGrupoCatalogoInternacional>();
        foreach (var r in referencias.EnumerateArray())
        {
            var tipo = ObtenerCadena(r, "tipoParametro", "tipo_parametro");
            var esGrupoProducto = string.Equals(tipo, TipoParametroCatalogoGrupoProducto, StringComparison.OrdinalIgnoreCase);
            var esExclusionGrupo3 = string.Equals(tipo, TipoParametroExclusionGrupoProducto3, StringComparison.OrdinalIgnoreCase);
            if (!esGrupoProducto && !esExclusionGrupo3)
                continue;

            var id = ObtenerCadena(r, "id");
            if (string.IsNullOrWhiteSpace(id))
                continue;

            var nombre = ObtenerCadena(r, "nombre");
            var titulo = string.IsNullOrWhiteSpace(nombre) ? id.Trim() : nombre.Trim();
            var (multDesdeExtra, multFijado) = ResolverMultiplicadorDesdeCalculoExtraReferenciaCatalogo(r);
            lista.Add(new ColumnaGrupoCatalogoInternacional(
                id.Trim(),
                titulo,
                null,
                false,
                multDesdeExtra,
                esExclusionGrupo3,
                multFijado));
        }

        return lista;
    }

    /// <summary>
    /// Lee <c>calculoExtra</c> de la referencia (JSON en cadena u objeto) y, si incluye <c>multiplicador</c> ≥ 1, fija el multiplicador para la columna.
    /// </summary>
    private static (int Multiplicador, bool Fijado) ResolverMultiplicadorDesdeCalculoExtraReferenciaCatalogo(JsonElement referencia)
    {
        if (!TryGetPropertyInsensitive(referencia, "calculoExtra", out var raw) &&
            !TryGetPropertyInsensitive(referencia, "calculo_extra", out raw))
            return (1, false);

        if (raw.ValueKind is JsonValueKind.Null or JsonValueKind.Undefined)
            return (1, false);

        try
        {
            if (raw.ValueKind == JsonValueKind.String)
            {
                var texto = raw.GetString();
                if (string.IsNullOrWhiteSpace(texto))
                    return (1, false);
                using var doc = JsonDocument.Parse(texto);
                return ExtraerMultiplicadorDesdeObjetoCalculoExtra(doc.RootElement);
            }

            if (raw.ValueKind == JsonValueKind.Object)
                return ExtraerMultiplicadorDesdeObjetoCalculoExtra(raw);

            return (1, false);
        }
        catch (JsonException)
        {
            return (1, false);
        }
    }

    private static (int Multiplicador, bool Fijado) ExtraerMultiplicadorDesdeObjetoCalculoExtra(JsonElement objeto)
    {
        if (!TryGetPropertyInsensitive(objeto, ClaveJsonMultiplicadorCalculoExtra, out var mEl))
            return (1, false);
        if (mEl.ValueKind != JsonValueKind.Number || !mEl.TryGetInt32(out var m) || m < 1)
            return (1, false);
        return (m, true);
    }

    private static void EnriquecerMultiplicadoresPuntosColumnasInternacional(
        List<ColumnaGrupoCatalogoInternacional> columnas,
        JsonElement?[] detalles)
    {
        for (var i = 0; i < columnas.Count; i++)
        {
            var col = columnas[i];
            var mult = col.MultiplicadorFijadoPorReferenciasCatalogo
                ? col.MultiplicadorPuntosParaEtiqueta
                : ResolverMultiplicadorPuntosParaColumna(detalles, col);
            columnas[i] = new ColumnaGrupoCatalogoInternacional(
                col.IdCatalogo,
                col.TituloGrupo,
                col.TituloSeccionExportacion,
                col.EsDetalleVentasLugaresGerencia,
                mult,
                col.EsCoincidenciaPorIdProducto,
                col.MultiplicadorFijadoPorReferenciasCatalogo);
        }
    }

    private static List<ColumnaGrupoCatalogoInternacional> ExpandirColumnasCatalogoSiInformeGerente(
        List<ColumnaGrupoCatalogoInternacional> columnasBase,
        bool usarInformeGerente)
    {
        if (!usarInformeGerente || columnasBase.Count == 0)
            return columnasBase;

        var resultado = new List<ColumnaGrupoCatalogoInternacional>(columnasBase.Count * 2);
        foreach (var c in columnasBase)
        {
            resultado.Add(new ColumnaGrupoCatalogoInternacional(
                c.IdCatalogo,
                c.TituloGrupo,
                TituloSeccionVentasGerente,
                false,
                c.MultiplicadorPuntosParaEtiqueta,
                c.EsCoincidenciaPorIdProducto,
                c.MultiplicadorFijadoPorReferenciasCatalogo));
        }

        foreach (var c in columnasBase)
        {
            resultado.Add(new ColumnaGrupoCatalogoInternacional(
                c.IdCatalogo,
                c.TituloGrupo,
                TituloSeccionVentasAgencia,
                true,
                c.MultiplicadorPuntosParaEtiqueta,
                c.EsCoincidenciaPorIdProducto,
                c.MultiplicadorFijadoPorReferenciasCatalogo));
        }

        return resultado;
    }

    private static int ResolverMultiplicadorPuntosParaColumna(
        JsonElement?[] detalles,
        ColumnaGrupoCatalogoInternacional columna)
    {
        foreach (var detalle in detalles)
        {
            if (detalle is not { } root)
                continue;
            if (!TryGetPropertyInsensitive(root, NombrePropiedadDetallePorPlan, out var planes) ||
                planes.ValueKind != JsonValueKind.Array)
                continue;

            if (columna.EsCoincidenciaPorIdProducto)
            {
                foreach (var plan in planes.EnumerateArray())
                {
                    if (!CoincidePlanConColumnaCatalogo(plan, columna))
                        continue;
                    return InferirMultiplicadorPuntosDesdeFilaPlan(plan);
                }

                continue;
            }

            foreach (var plan in planes.EnumerateArray())
            {
                if (!CoincidePlanConColumnaCatalogo(plan, columna))
                    continue;
                if (!ObtenerBool(plan, "esAgregacionPorGrupoProducto", "es_agregacion_por_grupo_producto"))
                    continue;
                return InferirMultiplicadorPuntosDesdeFilaPlan(plan);
            }
        }

        return 1;
    }

    private static int InferirMultiplicadorPuntosDesdeFilaPlan(JsonElement plan)
    {
        var puntosVentas = ObtenerInt(plan, "puntosGanadosVentas", "puntos_ganados_ventas");
        var digVentas = ObtenerInt(plan, "ventasCobradasDigitalizadas", "ventas_cobradas_digitalizadas");
        if (digVentas > 0 && puntosVentas > 0 && puntosVentas % digVentas == 0)
            return puntosVentas / digVentas;

        var puntosUpgrades = ObtenerInt(plan, "puntosGanadosUpgrades", "puntos_ganados_upgrades");
        var digUpgrades = ObtenerInt(plan, "upgradesCobradasDigitalizadas", "upgrades_cobradas_digitalizadas");
        if (digUpgrades > 0 && puntosUpgrades > 0 && puntosUpgrades % digUpgrades == 0)
            return puntosUpgrades / digUpgrades;

        var ventasTotales = ObtenerInt(plan, "ventasMesActualCobradas", "ventas_mes_actual_cobradas")
            + ObtenerInt(plan, "ventasMesesAnterioresCobradas", "ventas_meses_anteriores_cobradas");
        if (ventasTotales > 0 && puntosVentas > 0 && puntosVentas % ventasTotales == 0)
            return puntosVentas / ventasTotales;

        var upgradesTotales = ObtenerInt(plan, "upgradesMesActualCobradas", "upgrades_mes_actual_cobradas")
            + ObtenerInt(plan, "upgradesMesesAnterioresCobradas", "upgrades_meses_anteriores_cobradas");
        if (upgradesTotales > 0 && puntosUpgrades > 0 && puntosUpgrades % upgradesTotales == 0)
            return puntosUpgrades / upgradesTotales;

        return 1;
    }

    private static List<FilaExportacionDetalleIncentivosInternacional> ConstruirFilasExcel(
        List<JsonElement> listado,
        JsonElement?[] detalles,
        List<ColumnaGrupoCatalogoInternacional> columnasGrupo)
    {
        var filas = new List<FilaExportacionDetalleIncentivosInternacional>();
        for (var i = 0; i < listado.Count; i++)
        {
            var itemListado = listado[i];
            var detalle = i < detalles.Length ? detalles[i] : null;

            var identificacion = ObtenerCadena(itemListado, "identificacionVendedor", "identificacion_vendedor") ?? string.Empty;
            var nombre = ObtenerCadena(itemListado, "nombreVendedor", "nombre_vendedor") ?? string.Empty;
            var cargo = ObtenerCadena(itemListado, "nombrePerfil", "nombre_perfil") ?? string.Empty;
            var codigoAgente = ObtenerCadena(itemListado, "usuario", "codigoAgente", "codigo_agente") ?? string.Empty;
            var ubicacion = ObtenerCadena(itemListado, "nombresLugaresConcatenados", "nombres_lugares_concatenados") ??
                            string.Empty;

            var metricas = new List<MetricasGrupoProductoDetalleExportacion>();
            foreach (var col in columnasGrupo)
                metricas.Add(CalcularMetricasGrupo(detalle, col));

            var totalDig = DetalleIncentivosInternacionalExcelBuilder.SumarPuntosDigitalizadosPorFilaDesdeGrupos(
                columnasGrupo,
                metricas);
            var textoCumplimiento = ObtenerTextoCumplimientoEstandarDigitalizados(detalle, itemListado);
            var incentivosMonetarios = ObtenerIncentivosMonetariosDetalle(detalle, itemListado);

            filas.Add(new FilaExportacionDetalleIncentivosInternacional(
                new DatosPersonaFilaDetalleIncentivosInternacional(
                    identificacion,
                    nombre,
                    cargo,
                    codigoAgente,
                    ubicacion),
                metricas,
                totalDig,
                textoCumplimiento,
                incentivosMonetarios));
        }

        return filas;
    }

    private static string ObtenerTextoCumplimientoEstandarDigitalizados(JsonElement? detalle, JsonElement listado)
    {
        if (detalle is { } d)
        {
            var desdeDetalle = ObtenerCadena(
                d,
                "cumplimientoEstandarDigitalizados",
                "cumplimiento_estandar_digitalizados",
                "cumplimientoAgenciaDigitalizados",
                "cumplimiento_agencia_digitalizados",
                "cumple",
                "cumpleEstandarDigitalizados",
                "cumple_estandar_digitalizados");
            if (!string.IsNullOrWhiteSpace(desdeDetalle))
                return desdeDetalle.Trim();
            var legibleBool = IntentarTextoCumpleDesdePropiedadesBooleanas(d);
            if (!string.IsNullOrEmpty(legibleBool))
                return legibleBool;
        }

        var desdeListado = ObtenerCadena(
            listado,
            "cumplimientoEstandarDigitalizados",
            "cumplimiento_estandar_digitalizados",
            "cumplimientoAgenciaDigitalizados",
            "cumplimiento_agencia_digitalizados",
            "cumple",
            "cumpleEstandarDigitalizados",
            "cumple_estandar_digitalizados");
        if (!string.IsNullOrWhiteSpace(desdeListado))
            return desdeListado.Trim();
        var legibleListado = IntentarTextoCumpleDesdePropiedadesBooleanas(listado);
        return legibleListado ?? string.Empty;
    }

    private static string? IntentarTextoCumpleDesdePropiedadesBooleanas(JsonElement elemento)
    {
        foreach (var nombre in NombresJsonPropiedadCumpleBooleana)
        {
            if (!TryGetPropertyInsensitive(elemento, nombre, out var p))
                continue;
            if (p.ValueKind == JsonValueKind.True)
                return TextoLegibleCumpleEstandarDigitalizacion;
            if (p.ValueKind == JsonValueKind.False)
                return TextoLegibleNoCumpleEstandarDigitalizacion;
        }

        return null;
    }

    private static decimal ObtenerIncentivosMonetariosDetalle(JsonElement? detalle, JsonElement listado)
    {
        if (IntentarObtenerDecimalDesdePropiedad(
                listado,
                out var comisionDesdeListado,
                NombreJsonComision,
                NombreJsonCommission))
            return comisionDesdeListado;

        if (detalle is { } d && IntentarObtenerDecimalDesdePropiedad(
                d,
                out var vDet,
                "incentivosMonetarios",
                "incentivos_monetarios",
                "incentivosMonetariosDigitalizados",
                "incentivos_monetarios_digitalizados",
                NombreJsonComision,
                NombreJsonCommission))
            return vDet;

        if (IntentarObtenerDecimalDesdePropiedad(
                listado,
                out var vLista,
                "incentivosMonetarios",
                "incentivos_monetarios",
                "incentivosMonetariosDigitalizados",
                "incentivos_monetarios_digitalizados"))
            return vLista;

        return 0m;
    }

    private static bool IntentarObtenerDecimalDesdePropiedad(
        JsonElement elemento,
        out decimal valor,
        params string[] nombresPropiedad)
    {
        valor = 0m;
        foreach (var n in nombresPropiedad)
        {
            if (!TryGetPropertyInsensitive(elemento, n, out var p))
                continue;
            if (p.ValueKind == JsonValueKind.Number && p.TryGetDecimal(out var dec))
            {
                valor = dec;
                return true;
            }

            if (p.ValueKind == JsonValueKind.String &&
                decimal.TryParse(p.GetString(), NumberStyles.Number, CultureInfo.InvariantCulture, out var j))
            {
                valor = j;
                return true;
            }
        }

        return false;
    }

    private static MetricasGrupoProductoDetalleExportacion CalcularMetricasGrupo(
        JsonElement? detallePersona,
        ColumnaGrupoCatalogoInternacional columna)
    {
        if (detallePersona is not { } root)
            return new MetricasGrupoProductoDetalleExportacion(0, 0, 0, 0, 0);

        var nombreArregloPlanes = columna.EsDetalleVentasLugaresGerencia
            ? NombrePropiedadDetallePorPlanVentasLugaresGerencia
            : NombrePropiedadDetallePorPlan;

        if (!TryGetPropertyInsensitive(root, nombreArregloPlanes, out var planes) ||
            planes.ValueKind != JsonValueKind.Array)
            return new MetricasGrupoProductoDetalleExportacion(0, 0, 0, 0, 0);

        JsonElement? elegido = null;
        foreach (var plan in planes.EnumerateArray())
        {
            if (!CoincidePlanConColumnaCatalogo(plan, columna))
                continue;

            if (columna.EsCoincidenciaPorIdProducto)
            {
                elegido = plan;
                break;
            }

            if (ObtenerBool(plan, "esAgregacionPorGrupoProducto", "es_agregacion_por_grupo_producto"))
            {
                elegido = plan;
                break;
            }

            elegido ??= plan;
        }

        if (elegido is not { } p)
            return new MetricasGrupoProductoDetalleExportacion(0, 0, 0, 0, 0);

        var ventasAct = ObtenerInt(p, "ventasMesActualCobradas", "ventas_mes_actual_cobradas");
        var ventasAnt = ObtenerInt(p, "ventasMesesAnterioresCobradas", "ventas_meses_anteriores_cobradas");
        var ventasDig = ObtenerInt(p, "ventasCobradasDigitalizadas", "ventas_cobradas_digitalizadas");
        var upgradesDig = ObtenerInt(p, "upgradesCobradasDigitalizadas", "upgrades_cobradas_digitalizadas");

        return new MetricasGrupoProductoDetalleExportacion(
            ventasAct,
            ventasAnt,
            ventasAct + ventasAnt,
            ventasDig + upgradesDig,
            ObtenerInt(p, "puntosGanadosPlan", "puntos_ganados_plan"));
    }

    private static bool CoincidePlanConColumnaCatalogo(JsonElement plan, ColumnaGrupoCatalogoInternacional columna)
    {
        if (columna.EsCoincidenciaPorIdProducto)
        {
            var idProducto = ObtenerIdProductoComoTexto(plan);
            return string.Equals(idProducto, columna.IdCatalogo, StringComparison.OrdinalIgnoreCase);
        }

        var idGrupo = ObtenerIdGrupoProductoComoTexto(plan);
        return string.Equals(idGrupo, columna.IdCatalogo, StringComparison.OrdinalIgnoreCase);
    }

    private static string? ObtenerIdProductoComoTexto(JsonElement plan)
    {
        if (!TryGetPropertyInsensitive(plan, "idProducto", out var p))
            return null;
        if (p.ValueKind == JsonValueKind.Null)
            return null;
        if (p.ValueKind == JsonValueKind.Number && p.TryGetInt32(out var i))
            return i.ToString(CultureInfo.InvariantCulture);
        if (p.ValueKind == JsonValueKind.String)
            return p.GetString()?.Trim();
        return null;
    }

    private static string? ObtenerIdGrupoProductoComoTexto(JsonElement plan)
    {
        if (!TryGetPropertyInsensitive(plan, "idGrupoProducto", out var p))
            return null;
        if (p.ValueKind == JsonValueKind.Number && p.TryGetInt32(out var i))
            return i.ToString(CultureInfo.InvariantCulture);
        if (p.ValueKind == JsonValueKind.String)
            return p.GetString()?.Trim();
        return null;
    }

    private static int ObtenerInt(JsonElement elemento, params string[] nombres)
    {
        foreach (var n in nombres)
        {
            if (TryGetInt(elemento, n, out var v))
                return v;
        }

        return 0;
    }

    private static bool ObtenerBool(JsonElement elemento, params string[] nombres)
    {
        foreach (var n in nombres)
        {
            if (!TryGetPropertyInsensitive(elemento, n, out var p))
                continue;
            if (p.ValueKind == JsonValueKind.True)
                return true;
            if (p.ValueKind == JsonValueKind.False)
                return false;
            if (p.ValueKind == JsonValueKind.String &&
                bool.TryParse(p.GetString(), out var b))
                return b;
        }

        return false;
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

    private static string? ObtenerCadena(JsonElement elemento, params string[] nombres)
    {
        foreach (var n in nombres)
        {
            if (TryGetPropertyInsensitive(elemento, n, out var p) && p.ValueKind == JsonValueKind.String)
                return p.GetString();
        }

        return null;
    }

    private static bool TryGetInt(JsonElement elemento, string nombre, out int valor)
    {
        valor = 0;
        if (!TryGetPropertyInsensitive(elemento, nombre, out var p))
            return false;
        if (p.ValueKind == JsonValueKind.Number && p.TryGetInt32(out var i))
        {
            valor = i;
            return true;
        }

        if (p.ValueKind == JsonValueKind.String &&
            int.TryParse(p.GetString(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var j))
        {
            valor = j;
            return true;
        }

        return false;
    }

    private static bool TryGetPropertyInsensitive(JsonElement elemento, string nombre, out JsonElement valor)
    {
        valor = default;
        if (elemento.ValueKind != JsonValueKind.Object)
            return false;

        foreach (var prop in elemento.EnumerateObject())
        {
            if (!string.Equals(prop.Name, nombre, StringComparison.OrdinalIgnoreCase))
                continue;
            valor = prop.Value;
            return true;
        }

        return false;
    }
}
