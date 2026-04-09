using System.Globalization;
using System.Linq;
using System.Text.Json;
using Google.Protobuf.Collections;
using Reportes.Aplicacion.Contratos;
using Reportes.Infraestructura.Exportacion.Excel;
using SaludSa.Compartido.Grpc.VentasIncentivosReporte;

namespace Reportes.Infraestructura.Helpers;

/// <summary>
/// Funciones puras de parseo JSON, catálogo internacional y armado de filas para la exportación de detalle de incentivos internacional.
/// </summary>
public static class ExportarDetalleIncentivosPuntosJsonHelper
{
    /// <summary>
    /// Crea un <see cref="JsonDocument"/> por cada fragmento JSON y devuelve los <see cref="JsonElement"/> raíz; los documentos deben disponerse en un <c>finally</c> del llamador.
    /// </summary>
    public static JsonElement?[] MaterializarElementosDetalleDesdeTextoJson(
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

    /// <summary>Devuelve el identificador de persona del listado para solicitar el detalle.</summary>
    public static string? ObtenerIdPersonaListado(JsonElement filaListado) =>
        ObtenerCadena(filaListado, IncentivosPuntosExportacionJsonConstantes.VendedorYListado.IdVendedor);

    /// <summary>Extrae el arreglo de datos desde la raíz JSON del listado o del detalle.</summary>
    public static List<JsonElement> ExtraerElementosArregloDatos(JsonElement raiz)
    {
        JsonElement arreglo;
        if (raiz.ValueKind == JsonValueKind.Array)
            arreglo = raiz;
        else if (raiz.ValueKind == JsonValueKind.Object &&
                 TryGetPropertyInsensitive(raiz, IncentivosPuntosExportacionJsonConstantes.PropiedadesRaizYCatalogo.Datos, out var datos) &&
                 datos.ValueKind == JsonValueKind.Array)
            arreglo = datos;
        else
            throw new ArgumentException(IncentivosPuntosExportacionJsonConstantes.MensajeJsonSinArreglo);

        var lista = new List<JsonElement>();
        foreach (var item in arreglo.EnumerateArray())
            lista.Add(item);
        return lista;
    }

    /// <summary>Resuelve columnas de catálogo, enriquece multiplicadores y expande si el informe es por gerente.</summary>
    public static List<ColumnaGrupoCatalogoPuntos> ResolverYExpandirColumnasCatalogo(
        JsonElement?[] detalles,
        bool usarInformeGerente)
    {
        var columnasBase = FusionarReferenciasCatalogoPuntosDesdeDetalles(detalles);
        EnriquecerMultiplicadoresPuntosColumnas(columnasBase, detalles);
        return ExpandirColumnasCatalogoSiInformeGerente(columnasBase, usarInformeGerente);
    }

    /// <summary>
    /// Escribe en consola un diagnóstico del JSON de detalle y del resultado de columnas (por qué faltan bloques de producto en el Excel).
    /// </summary>
    public static void EscribirDiagnosticoColumnasCatalogoExportacionDetallePuntos(
        JsonElement?[] detallesPorIndice,
        bool usarInformeGerente,
        IReadOnlyList<ColumnaGrupoCatalogoPuntos> columnasFinales)
    {
        var prefijo = $"{DateTime.UtcNow:yyyy-MM-ddTHH:mm:ss.fffZ} [Reportes export detalle puntos — diagnóstico columnas]";
        void L(string mensaje) => Console.WriteLine($"{prefijo} {mensaje}");

        L($"usarInformeGerente={usarInformeGerente} (true=doble bloque VENTAS GERENTE/AGENCIA si hay columnas base)");
        L($"columnasFinales.Count={columnasFinales.Count}");
        if (columnasFinales.Count > 0)
        {
            var resumen = string.Join(
                " | ",
                columnasFinales.Select(c =>
                    $"{c.TituloGrupo}[id={c.IdCatalogo},x{c.MultiplicadorPuntosParaEtiqueta},prod={c.EsCoincidenciaPorIdProducto},sec={c.TituloSeccionExportacion ?? "-"}]"));
            L($"columnas resueltas: {resumen}");
        }
        else
        {
            L("SIN columnas de catálogo: el Excel solo mostrará fijas + totales. Revisar referencias y tipos abajo.");
        }

        L(
            $"Tipos aceptados (INTERNACIONAL o alias Ventas): grupo='{IncentivosPuntosExportacionJsonConstantes.CatalogoTiposParametro.GrupoProducto}' | '{IncentivosPuntosExportacionJsonConstantes.CatalogoTiposParametro.GrupoProductoTipoParametroVentasApi}'; producto/exclusión='{IncentivosPuntosExportacionJsonConstantes.CatalogoTiposParametro.ExclusionGrupoProducto3}' | '{IncentivosPuntosExportacionJsonConstantes.CatalogoTiposParametro.ExclusionPorProductoTipoParametroVentasApi}'");

        for (var i = 0; i < detallesPorIndice.Length; i++)
        {
            var d = detallesPorIndice[i];
            if (d is null)
            {
                L($"detalle[{i}]=null (sin fragmento JSON para esta fila del listado).");
                continue;
            }

            var root = d.Value;
            L($"detalle[{i}] ValueKind={root.ValueKind} propiedadesRaiz={ResumirNombresPropiedadesJson(root)}");

            if (TryGetPropertyInsensitive(
                    root,
                    IncentivosPuntosExportacionJsonConstantes.PropiedadesRaizYCatalogo.DetallePorPlan,
                    out var dp) &&
                dp.ValueKind == JsonValueKind.Array)
                L($"detalle[{i}] detallePorPlan elementos={dp.GetArrayLength()}");
            else
                L($"detalle[{i}] detallePorPlan ausente o no es arreglo.");

            if (!TryGetReferenciasCatalogoArray(root, out var refs, out var claveUsada))
            {
                L(
                    $"detalle[{i}] NO hay arreglo de referencias con claves: {string.Join(", ", IncentivosPuntosExportacionJsonConstantes.PropiedadesRaizYCatalogo.ClavesJsonReferenciasCatalogo)}");
                continue;
            }

            L($"detalle[{i}] referencias encontradas con clave JSON '{claveUsada}' elementos={refs.GetArrayLength()}");
            var idxRef = 0;
            foreach (var r in refs.EnumerateArray())
            {
                var tipo = ObtenerCadena(
                    r,
                    IncentivosPuntosExportacionJsonConstantes.PropiedadesRaizYCatalogo.TipoParametro,
                    IncentivosPuntosExportacionJsonConstantes.PropiedadesRaizYCatalogo.TipoParametroSnake) ?? "(sin tipo)";
                var idRef = ObtenerCadena(r, IncentivosPuntosExportacionJsonConstantes.PropiedadesRaizYCatalogo.Id) ?? "";
                var nom = ObtenerCadena(r, IncentivosPuntosExportacionJsonConstantes.PropiedadesRaizYCatalogo.Nombre) ?? "";
                var aceptado = IncentivosPuntosExportacionJsonConstantes.CatalogoTiposParametro.EsTipoGrupoProductoCatalogo(tipo)
                    || IncentivosPuntosExportacionJsonConstantes.CatalogoTiposParametro.EsTipoExclusionProductoPlan(tipo);
                L(
                    $"detalle[{i}] ref[{idxRef++}] tipoParametro='{RecortarTextoDiagnostico(tipo, 80)}' aceptadoParaColumna={aceptado} id='{RecortarTextoDiagnostico(idRef, 36)}' nombre='{RecortarTextoDiagnostico(nom, 48)}'");
            }
        }
    }

    private static string ResumirNombresPropiedadesJson(JsonElement elemento)
    {
        if (elemento.ValueKind != JsonValueKind.Object)
            return $"(no es objeto, kind={elemento.ValueKind})";

        return string.Join(
            ", ",
            elemento.EnumerateObject().OrderBy(p => p.Name, StringComparer.OrdinalIgnoreCase).Select(p => p.Name));
    }

    private static string RecortarTextoDiagnostico(string texto, int maximo)
    {
        if (string.IsNullOrEmpty(texto))
            return "";
        var t = texto.Trim();
        return t.Length <= maximo ? t : t[..maximo] + "...";
    }

    /// <summary>Construye las filas del Excel alineando listado, detalles y columnas de grupo.</summary>
    public static List<FilaExportacionDetalleIncentivosPuntos> ConstruirFilasExcel(
        List<JsonElement> listado,
        JsonElement?[] detalles,
        List<ColumnaGrupoCatalogoPuntos> columnasGrupo)
    {
        var filas = new List<FilaExportacionDetalleIncentivosPuntos>();
        for (var i = 0; i < listado.Count; i++)
        {
            var itemListado = listado[i];
            var detalle = i < detalles.Length ? detalles[i] : null;

            var identificacion = ObtenerTextoFlexible(itemListado, IncentivosPuntosExportacionJsonConstantes.VendedorYListado.Identificacion) ?? string.Empty;
            var nombre = ObtenerCadena(itemListado, IncentivosPuntosExportacionJsonConstantes.VendedorYListado.NombreCompleto) ?? string.Empty;
            var cargo = ObtenerCadena(itemListado, IncentivosPuntosExportacionJsonConstantes.VendedorYListado.NombrePerfil) ?? string.Empty;
            var codigoAgente = ObtenerTextoFlexible(itemListado, IncentivosPuntosExportacionJsonConstantes.VendedorYListado.CodigoAgente) ?? string.Empty;
            var ubicacion = ObtenerCadena(itemListado, IncentivosPuntosExportacionJsonConstantes.VendedorYListado.Agencia) ?? string.Empty;

            var metricas = new List<MetricasGrupoProductoDetalleExportacion>();
            foreach (var col in columnasGrupo)
                metricas.Add(CalcularMetricasGrupo(detalle, col));

            var totalDig = DetalleIncentivosPuntosExcelBuilder.SumarPuntosDigitalizadosPorFilaDesdeGrupos(
                columnasGrupo,
                metricas);
            var textoCumplimiento = ObtenerTextoCumplimientoEstandarDigitalizados(detalle, itemListado);
            var incentivosMonetarios = ObtenerIncentivosMonetariosDetalle(detalle, itemListado);

            filas.Add(new FilaExportacionDetalleIncentivosPuntos(
                new DatosPersonaFilaDetalleIncentivosPuntos(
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

    /// <summary>Obtiene <c>sponsorId</c> desde la petición o filtros.</summary>
    public static string? ObtenerSponsorIdParaCabecera(ExportarReporteRequest request)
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

    /// <summary>Arma la lista de filtros mostrados en la cabecera del Excel.</summary>
    public static List<(string Etiqueta, string Valor)> ConstruirListaFiltrosCabecera(
        ConsultarResumenIncentivosPuntosExportacionSolicitud solicitud,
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

    /// <summary>Resuelve nombres de vendedores para la cabecera a partir del listado JSON.</summary>
    public static string ResolverNombresPersonasParaCabecera(
        IReadOnlyList<JsonElement> filasListado,
        RepeatedField<string> idsSolicitados)
    {
        var idANombre = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var el in filasListado)
        {
            var id = ObtenerCadena(el, IncentivosPuntosExportacionJsonConstantes.VendedorYListado.IdVendedor);
            if (string.IsNullOrWhiteSpace(id))
                continue;
            var nombre = ObtenerCadena(el, IncentivosPuntosExportacionJsonConstantes.VendedorYListado.NombreCompleto);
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

    /// <summary>Parsea una fecha desde el objeto de filtros probando varios nombres de propiedad.</summary>
    public static DateTime? ParsearFechaDesdeFiltros(JsonElement filtros, params string[] nombres)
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

    private static int EncontrarIndiceDetalleReferenciasMasLargas(JsonElement?[] detalles)
    {
        var indiceCanonico = -1;
        var maxLen = -1;
        for (var i = 0; i < detalles.Length; i++)
        {
            if (detalles[i] is not { } el)
                continue;
            if (!TryGetReferenciasCatalogoArray(el, out var refs, out _))
                continue;
            var n = refs.GetArrayLength();
            if (n > maxLen)
            {
                maxLen = n;
                indiceCanonico = i;
            }
        }

        return indiceCanonico;
    }

    private static bool TryGetReferenciasCatalogoArray(
        JsonElement elemento,
        out JsonElement referencias,
        out string? claveCoincidente)
    {
        foreach (var clave in IncentivosPuntosExportacionJsonConstantes.PropiedadesRaizYCatalogo.ClavesJsonReferenciasCatalogo)
        {
            if (TryGetPropertyInsensitive(elemento, clave, out referencias) &&
                referencias.ValueKind == JsonValueKind.Array)
            {
                claveCoincidente = clave;
                return true;
            }
        }

        claveCoincidente = null;
        referencias = default;
        return false;
    }

    private static void AgregarColumnasCatalogoDesdeDetalleUnicas(
        JsonElement detalle,
        HashSet<string> claves,
        List<ColumnaGrupoCatalogoPuntos> resultado)
    {
        foreach (var col in ExtraerColumnasCatalogoPuntosDesdeDetalle(detalle))
        {
            if (!claves.Add(ConstruirClaveUnicaColumnaCatalogoPuntos(col)))
                continue;
            resultado.Add(col);
        }
    }

    private static List<ColumnaGrupoCatalogoPuntos> FusionarReferenciasCatalogoPuntosDesdeDetalles(
        JsonElement?[] detalles)
    {
        var indiceCanonico = EncontrarIndiceDetalleReferenciasMasLargas(detalles);
        var resultado = new List<ColumnaGrupoCatalogoPuntos>();
        var claves = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        if (indiceCanonico >= 0 && detalles[indiceCanonico] is { } detalleCanonico)
            AgregarColumnasCatalogoDesdeDetalleUnicas(detalleCanonico, claves, resultado);

        for (var i = 0; i < detalles.Length; i++)
        {
            if (i == indiceCanonico || detalles[i] is not { } otro)
                continue;
            AgregarColumnasCatalogoDesdeDetalleUnicas(otro, claves, resultado);
        }

        return resultado;
    }

    private static string ConstruirClaveUnicaColumnaCatalogoPuntos(ColumnaGrupoCatalogoPuntos columna) =>
        (columna.EsCoincidenciaPorIdProducto ? "P:" : "G:") + columna.IdCatalogo;

    private static List<ColumnaGrupoCatalogoPuntos> ExtraerColumnasCatalogoPuntosDesdeDetalle(
        JsonElement detallePersona)
    {
        if (!TryGetReferenciasCatalogoArray(detallePersona, out var refs, out _))
            return new List<ColumnaGrupoCatalogoPuntos>();

        return ExtraerColumnasCatalogoPuntosDesdeElementoReferencias(refs);
    }

    private static List<ColumnaGrupoCatalogoPuntos> ExtraerColumnasCatalogoPuntosDesdeElementoReferencias(
        JsonElement referencias)
    {
        var lista = new List<ColumnaGrupoCatalogoPuntos>();
        foreach (var r in referencias.EnumerateArray())
        {
            var tipo = ObtenerCadena(
                r,
                IncentivosPuntosExportacionJsonConstantes.PropiedadesRaizYCatalogo.TipoParametro,
                IncentivosPuntosExportacionJsonConstantes.PropiedadesRaizYCatalogo.TipoParametroSnake);
            var esGrupoProducto = IncentivosPuntosExportacionJsonConstantes.CatalogoTiposParametro.EsTipoGrupoProductoCatalogo(tipo);
            var esExclusionGrupo3 = IncentivosPuntosExportacionJsonConstantes.CatalogoTiposParametro.EsTipoExclusionProductoPlan(tipo);
            if (!esGrupoProducto && !esExclusionGrupo3)
                continue;

            var id = ObtenerCadena(r, IncentivosPuntosExportacionJsonConstantes.PropiedadesRaizYCatalogo.Id);
            if (string.IsNullOrWhiteSpace(id))
                continue;

            var nombre = ObtenerCadena(r, IncentivosPuntosExportacionJsonConstantes.PropiedadesRaizYCatalogo.Nombre);
            var titulo = string.IsNullOrWhiteSpace(nombre) ? id.Trim() : nombre.Trim();
            var (multDesdeExtra, multFijado) = ResolverMultiplicadorDesdeReferenciaCatalogo(r);
            lista.Add(new ColumnaGrupoCatalogoPuntos(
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
    /// Prioriza <c>multiplicador</c> en el objeto de referencia (API Ventas); si no aplica, usa <c>calculoExtra</c>.
    /// </summary>
    private static (int Multiplicador, bool Fijado) ResolverMultiplicadorDesdeReferenciaCatalogo(JsonElement referencia)
    {
        if (TryGetPropertyInsensitive(
                referencia,
                IncentivosPuntosExportacionJsonConstantes.PropiedadesRaizYCatalogo.Multiplicador,
                out var multDirecto)
            && IntentarLeerMultiplicadorEnteroParaEtiquetaColumna(multDirecto, out var m))
        {
            return (m, true);
        }

        return ResolverMultiplicadorDesdeCalculoExtraReferenciaCatalogo(referencia);
    }

    private static (int Multiplicador, bool Fijado) ResolverMultiplicadorDesdeCalculoExtraReferenciaCatalogo(JsonElement referencia)
    {
        if (!TryGetPropertyInsensitive(referencia, IncentivosPuntosExportacionJsonConstantes.PropiedadesRaizYCatalogo.CalculoExtra, out var raw) &&
            !TryGetPropertyInsensitive(referencia, IncentivosPuntosExportacionJsonConstantes.PropiedadesRaizYCatalogo.CalculoExtraSnake, out raw))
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
        if (!TryGetPropertyInsensitive(objeto, IncentivosPuntosExportacionJsonConstantes.PropiedadesRaizYCatalogo.Multiplicador, out var mEl))
            return (1, false);
        if (!IntentarLeerMultiplicadorEnteroParaEtiquetaColumna(mEl, out var m))
            return (1, false);
        return (m, true);
    }

    /// <summary>
    /// Convierte número o cadena numérica JSON en entero ≥ 1 para la etiqueta «Puntos (xN pt)» (redondeo away-from-zero).
    /// </summary>
    private static bool IntentarLeerMultiplicadorEnteroParaEtiquetaColumna(JsonElement elemento, out int valor)
    {
        valor = 1;
        if (elemento.ValueKind is JsonValueKind.Null or JsonValueKind.Undefined)
            return false;

        if (elemento.ValueKind == JsonValueKind.Number)
        {
            if (elemento.TryGetInt32(out var i))
            {
                if (i < 1)
                    return false;
                valor = i;
                return true;
            }

            if (elemento.TryGetDouble(out var d))
            {
                var r = (int)Math.Round(d, MidpointRounding.AwayFromZero);
                if (r < 1)
                    return false;
                valor = r;
                return true;
            }

            return false;
        }

        if (elemento.ValueKind == JsonValueKind.String)
        {
            var texto = elemento.GetString();
            if (string.IsNullOrWhiteSpace(texto))
                return false;
            if (!decimal.TryParse(texto.Trim(), NumberStyles.Number, CultureInfo.InvariantCulture, out var dec))
                return false;
            var r = (int)Math.Round((double)dec, MidpointRounding.AwayFromZero);
            if (r < 1)
                return false;
            valor = r;
            return true;
        }

        return false;
    }

    private static void EnriquecerMultiplicadoresPuntosColumnas(
        List<ColumnaGrupoCatalogoPuntos> columnas,
        JsonElement?[] detalles)
    {
        for (var i = 0; i < columnas.Count; i++)
        {
            var col = columnas[i];
            var mult = col.MultiplicadorFijadoPorReferenciasCatalogo
                ? col.MultiplicadorPuntosParaEtiqueta
                : ResolverMultiplicadorPuntosParaColumna(detalles, col);
            columnas[i] = new ColumnaGrupoCatalogoPuntos(
                col.IdCatalogo,
                col.TituloGrupo,
                col.TituloSeccionExportacion,
                col.EsDetalleVentasLugaresGerencia,
                mult,
                col.EsCoincidenciaPorIdProducto,
                col.MultiplicadorFijadoPorReferenciasCatalogo);
        }
    }

    private static List<ColumnaGrupoCatalogoPuntos> ExpandirColumnasCatalogoSiInformeGerente(
        List<ColumnaGrupoCatalogoPuntos> columnasBase,
        bool usarInformeGerente)
    {
        if (!usarInformeGerente || columnasBase.Count == 0)
            return columnasBase;

        var resultado = new List<ColumnaGrupoCatalogoPuntos>(columnasBase.Count * 2);
        foreach (var c in columnasBase)
        {
            resultado.Add(new ColumnaGrupoCatalogoPuntos(
                c.IdCatalogo,
                c.TituloGrupo,
                IncentivosPuntosExportacionJsonConstantes.TitulosSeccionExportacion.VentasGerente,
                false,
                c.MultiplicadorPuntosParaEtiqueta,
                c.EsCoincidenciaPorIdProducto,
                c.MultiplicadorFijadoPorReferenciasCatalogo));
        }

        foreach (var c in columnasBase)
        {
            resultado.Add(new ColumnaGrupoCatalogoPuntos(
                c.IdCatalogo,
                c.TituloGrupo,
                IncentivosPuntosExportacionJsonConstantes.TitulosSeccionExportacion.VentasAgencia,
                true,
                c.MultiplicadorPuntosParaEtiqueta,
                c.EsCoincidenciaPorIdProducto,
                c.MultiplicadorFijadoPorReferenciasCatalogo));
        }

        return resultado;
    }

    private static int ResolverMultiplicadorPuntosParaColumna(
        JsonElement?[] detalles,
        ColumnaGrupoCatalogoPuntos columna)
    {
        foreach (var detalle in detalles)
        {
            if (detalle is not { } root)
                continue;
            if (!TryGetPropertyInsensitive(root, IncentivosPuntosExportacionJsonConstantes.PropiedadesRaizYCatalogo.DetallePorPlan, out var planes) ||
                planes.ValueKind != JsonValueKind.Array)
                continue;

            var inferido = columna.EsCoincidenciaPorIdProducto
                ? InferirMultiplicadorDesdePlanesCoincidenciaProducto(planes, columna)
                : InferirMultiplicadorDesdePlanesGrupoAgregado(planes, columna);
            if (inferido.HasValue)
                return inferido.Value;
        }

        return 1;
    }

    private static int? InferirMultiplicadorDesdePlanesCoincidenciaProducto(
        JsonElement planes,
        ColumnaGrupoCatalogoPuntos columna)
    {
        foreach (var plan in planes.EnumerateArray())
        {
            if (!CoincidePlanConColumnaCatalogo(plan, columna))
                continue;
            return InferirMultiplicadorPuntosDesdeFilaPlan(plan);
        }

        return null;
    }

    private static int? InferirMultiplicadorDesdePlanesGrupoAgregado(
        JsonElement planes,
        ColumnaGrupoCatalogoPuntos columna)
    {
        foreach (var plan in planes.EnumerateArray())
        {
            if (!CoincidePlanConColumnaCatalogo(plan, columna))
                continue;
            if (!ObtenerBool(plan, IncentivosPuntosExportacionJsonConstantes.PlanYMetricas.EsAgregacionPorGrupoProducto))
                continue;
            return InferirMultiplicadorPuntosDesdeFilaPlan(plan);
        }

        return null;
    }

    private static int InferirMultiplicadorPuntosDesdeFilaPlan(JsonElement plan)
    {
        var puntosVentas = ObtenerInt(plan, IncentivosPuntosExportacionJsonConstantes.PlanYMetricas.PuntosGanadosVentas);
        var digVentas = ObtenerInt(plan, IncentivosPuntosExportacionJsonConstantes.PlanYMetricas.VentasCobradasDigitalizadas);
        if (digVentas > 0 && puntosVentas > 0 && puntosVentas % digVentas == 0)
            return puntosVentas / digVentas;

        var puntosUpgrades = ObtenerInt(plan, IncentivosPuntosExportacionJsonConstantes.PlanYMetricas.PuntosGanadosUpgrades);
        var digUpgrades = ObtenerInt(plan, IncentivosPuntosExportacionJsonConstantes.PlanYMetricas.UpgradesCobradasDigitalizadas);
        if (digUpgrades > 0 && puntosUpgrades > 0 && puntosUpgrades % digUpgrades == 0)
            return puntosUpgrades / digUpgrades;

        var ventasTotales = ObtenerInt(plan, IncentivosPuntosExportacionJsonConstantes.PlanYMetricas.VentasMesActualCobradas)
            + ObtenerInt(plan, IncentivosPuntosExportacionJsonConstantes.PlanYMetricas.VentasMesesAnterioresCobradas);
        if (ventasTotales > 0 && puntosVentas > 0 && puntosVentas % ventasTotales == 0)
            return puntosVentas / ventasTotales;

        var upgradesTotales = ObtenerInt(plan, IncentivosPuntosExportacionJsonConstantes.PlanYMetricas.UpgradesMesActualCobradas)
            + ObtenerInt(plan, IncentivosPuntosExportacionJsonConstantes.PlanYMetricas.UpgradesMesesAnterioresCobradas);
        if (upgradesTotales > 0 && puntosUpgrades > 0 && puntosUpgrades % upgradesTotales == 0)
            return puntosUpgrades / upgradesTotales;

        return 1;
    }

    private static MetricasGrupoProductoDetalleExportacion CalcularMetricasGrupo(
        JsonElement? detallePersona,
        ColumnaGrupoCatalogoPuntos columna)
    {
        if (detallePersona is not { } root)
            return MetricasGrupoVacias();

        var nombreArregloPlanes = columna.EsDetalleVentasLugaresGerencia
            ? IncentivosPuntosExportacionJsonConstantes.PropiedadesRaizYCatalogo.DetallePorPlanVentasLugaresGerencia
            : IncentivosPuntosExportacionJsonConstantes.PropiedadesRaizYCatalogo.DetallePorPlan;

        if (!TryGetPropertyInsensitive(root, nombreArregloPlanes, out var planes) ||
            planes.ValueKind != JsonValueKind.Array)
            return MetricasGrupoVacias();

        var elegido = ElegirPlanParaMetricasDesdeArreglo(planes, columna);
        if (elegido is not { } p)
            return MetricasGrupoVacias();

        return ConstruirMetricasDesdePlanSeleccionado(p);
    }

    private static MetricasGrupoProductoDetalleExportacion MetricasGrupoVacias() =>
        new(0, 0, 0, 0, 0);

    private static JsonElement? ElegirPlanParaMetricasDesdeArreglo(
        JsonElement planes,
        ColumnaGrupoCatalogoPuntos columna)
    {
        JsonElement? elegido = null;
        foreach (var plan in planes.EnumerateArray())
        {
            if (!CoincidePlanConColumnaCatalogo(plan, columna))
                continue;

            if (columna.EsCoincidenciaPorIdProducto)
                return plan;

            if (ObtenerBool(plan, IncentivosPuntosExportacionJsonConstantes.PlanYMetricas.EsAgregacionPorGrupoProducto))
                return plan;

            elegido ??= plan;
        }

        return elegido;
    }

    private static MetricasGrupoProductoDetalleExportacion ConstruirMetricasDesdePlanSeleccionado(JsonElement p)
    {
        var ventasAct = ObtenerInt(p, IncentivosPuntosExportacionJsonConstantes.PlanYMetricas.VentasMesActualCobradas);
        var ventasAnt = ObtenerInt(p, IncentivosPuntosExportacionJsonConstantes.PlanYMetricas.VentasMesesAnterioresCobradas);
        var ventasDig = ObtenerInt(p, IncentivosPuntosExportacionJsonConstantes.PlanYMetricas.VentasCobradasDigitalizadas);
        var upgradesDig = ObtenerInt(p, IncentivosPuntosExportacionJsonConstantes.PlanYMetricas.UpgradesCobradasDigitalizadas);

        return new MetricasGrupoProductoDetalleExportacion(
            ventasAct,
            ventasAnt,
            ventasAct + ventasAnt,
            ventasDig + upgradesDig,
            ObtenerInt(p, IncentivosPuntosExportacionJsonConstantes.PlanYMetricas.PuntosGanadosPlan));
    }

    private static bool CoincidePlanConColumnaCatalogo(JsonElement plan, ColumnaGrupoCatalogoPuntos columna)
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
        if (!TryGetPropertyInsensitive(plan, IncentivosPuntosExportacionJsonConstantes.PlanYMetricas.IdProducto, out var p))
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
        if (!TryGetPropertyInsensitive(plan, IncentivosPuntosExportacionJsonConstantes.PlanYMetricas.IdGrupoProducto, out var p))
            return null;
        if (p.ValueKind == JsonValueKind.Number && p.TryGetInt32(out var i))
            return i.ToString(CultureInfo.InvariantCulture);
        if (p.ValueKind == JsonValueKind.String)
            return p.GetString()?.Trim();
        return null;
    }

    private static string ObtenerTextoCumplimientoEstandarDigitalizados(JsonElement? detalle, JsonElement listado)
    {
        if (detalle is { } d)
        {
            var desdeDetalle = ResolverTextoCumplimientoDesdeElemento(d);
            if (!string.IsNullOrEmpty(desdeDetalle))
                return desdeDetalle;
        }

        var desdeListado = ResolverTextoCumplimientoDesdeElemento(listado);
        return desdeListado ?? string.Empty;
    }

    private static string? ResolverTextoCumplimientoDesdeElemento(JsonElement elemento)
    {
        var desde = ObtenerCadena(elemento, IncentivosPuntosExportacionJsonConstantes.CumplimientoDigitalizacion.PropiedadesTextoCumplimiento);
        if (!string.IsNullOrWhiteSpace(desde))
            return desde.Trim();
        return IntentarTextoCumpleDesdePropiedadesBooleanas(elemento);
    }

    private static string? IntentarTextoCumpleDesdePropiedadesBooleanas(JsonElement elemento)
    {
        foreach (var nombre in IncentivosPuntosExportacionJsonConstantes.CumplimientoDigitalizacion.PropiedadesBooleanasCumple)
        {
            if (!TryGetPropertyInsensitive(elemento, nombre, out var p))
                continue;
            if (p.ValueKind == JsonValueKind.True)
                return IncentivosPuntosExportacionJsonConstantes.CumplimientoDigitalizacion.TextoCumple;
            if (p.ValueKind == JsonValueKind.False)
                return IncentivosPuntosExportacionJsonConstantes.CumplimientoDigitalizacion.TextoNoCumple;
        }

        return null;
    }

    private static decimal ObtenerIncentivosMonetariosDetalle(JsonElement? detalle, JsonElement listado)
    {
        if (IntentarObtenerDecimalDesdePropiedad(
                listado,
                out var comisionDesdeListado,
                IncentivosPuntosExportacionJsonConstantes.IncentivosMonetarios.Comision,
                IncentivosPuntosExportacionJsonConstantes.IncentivosMonetarios.Commission))
            return comisionDesdeListado;

        if (detalle is { } d && IntentarObtenerDecimalDesdePropiedad(
                d,
                out var vDet,
                IncentivosPuntosExportacionJsonConstantes.IncentivosMonetarios.PropiedadesDetalleOListado))
            return vDet;

        if (IntentarObtenerDecimalDesdePropiedad(
                listado,
                out var vLista,
                IncentivosPuntosExportacionJsonConstantes.IncentivosMonetarios.PropiedadesDetalleOListado))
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

    private static string? ExtraerTextoONumeroJson(JsonElement el) =>
        el.ValueKind switch
        {
            JsonValueKind.String => el.GetString() is { } s && !string.IsNullOrWhiteSpace(s) ? s.Trim() : null,
            JsonValueKind.Number => el.GetRawText(),
            _ => null
        };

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

    private static string? ObtenerCadena(JsonElement elemento, params string[] nombres)
    {
        foreach (var n in nombres)
        {
            if (TryGetPropertyInsensitive(elemento, n, out var p) && p.ValueKind == JsonValueKind.String)
                return p.GetString();
        }

        return null;
    }

    /// <summary>Como <see cref="ObtenerCadena"/> pero acepta también números JSON (p. ej. cédula numérica).</summary>
    private static string? ObtenerTextoFlexible(JsonElement elemento, params string[] nombres)
    {
        foreach (var n in nombres)
        {
            if (!TryGetPropertyInsensitive(elemento, n, out var p))
                continue;
            if (p.ValueKind == JsonValueKind.String)
                return p.GetString();
            if (p.ValueKind == JsonValueKind.Number)
                return p.GetRawText();
        }

        return null;
    }

    private static bool TryGetInt(JsonElement elemento, string nombre, out int valor)
    {
        valor = 0;
        if (!TryGetPropertyInsensitive(elemento, nombre, out var p))
            return false;
        if (p.ValueKind == JsonValueKind.Number)
        {
            if (p.TryGetInt32(out var i))
            {
                valor = i;
                return true;
            }

            if (p.TryGetDouble(out var d))
            {
                valor = (int)Math.Round(d, MidpointRounding.AwayFromZero);
                return true;
            }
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
