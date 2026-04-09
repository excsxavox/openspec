using System.Globalization;
using System.Text.Json;
using SaludSa.Compartido.Grpc.VentasIncentivosReporte;

namespace Reportes.Infraestructura.Servicios;

/// <summary>
/// Arma <see cref="ConsultarResumenIncentivosPuntosExportacionSolicitud"/> desde el JSON de filtros del request de exportación (mismo criterio que otros reportes de incentivos vía gRPC Ventas).
/// </summary>
internal static class VentasIncentivosExportacionSolicitudFabrica
{
    private const string JSON_PROPIEDAD_COMPANIA_ID = "companiaId";
    private const string JSON_PROPIEDAD_ID_COMPANIA = "idCompania";
    private const string JSON_PROPIEDAD_COMPANIA_ID_SNAKE = "compania_id";

    private const string JSON_PROPIEDAD_CODIGO_INCENTIVO = "codigoIncentivo";
    private const string JSON_PROPIEDAD_CODIGO_INCENTIVO_SNAKE = "codigo_incentivo";

    private const string JSON_PROPIEDAD_FECHA_INICIO = "fechaInicio";
    private const string JSON_PROPIEDAD_FECHA_INICIO_ISO = "fecha_inicio_iso";
    private const string JSON_PROPIEDAD_FECHA_INICIO_SNAKE = "fecha_inicio";

    private const string JSON_PROPIEDAD_FECHA_FIN = "fechaFin";
    private const string JSON_PROPIEDAD_FECHA_FIN_ISO = "fecha_fin_iso";
    private const string JSON_PROPIEDAD_FECHA_FIN_SNAKE = "fecha_fin";

    private const string JSON_PROPIEDAD_ID_TENANT = "idTenant";
    private const string JSON_PROPIEDAD_ID_TENANT_SNAKE = "id_tenant";

    private const string JSON_PROPIEDAD_CODIGO_PERFIL = "codigoPerfil";
    private const string JSON_PROPIEDAD_CODIGO_PERFIL_SNAKE = "codigo_perfil";

    private const string JSON_PROPIEDAD_ID_LUGAR = "idLugar";
    private const string JSON_PROPIEDAD_ID_LUGAR_SNAKE = "id_lugar";

    private const string JSON_PROPIEDAD_VENDEDORES = "vendedores";

    private const string JSON_PROPIEDAD_GERENTES = "gerentes";

    private const string JSON_PROPIEDAD_CODIGO_INCENTIVO_PARAMETROS = "codigoIncentivoParametros";
    private const string JSON_PROPIEDAD_CODIGO_INCENTIVO_PARAMETROS_SNAKE = "codigo_incentivo_parametros";

    private static readonly JsonSerializerOptions OpcionesSerializacionJsonCamelCase = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    /// <summary>
    /// Crea la solicitud gRPC leyendo compañía, fechas, lugares, perfiles y listas de vendedores/gerentes.
    /// </summary>
    /// <param name="filtros">Objeto JSON de filtros del body.</param>
    /// <param name="codigoIncentivoPredeterminado">Código si no viene <c>codigoIncentivo</c> en filtros.</param>
    /// <returns>Solicitud lista para <c>ConsultarResumenIncentivosPuntosParaExportacion</c> (gRPC Ventas).</returns>
    public static ConsultarResumenIncentivosPuntosExportacionSolicitud CrearDesdeFiltros(
        JsonElement filtros,
        string codigoIncentivoPredeterminado)
    {
        var solicitud = new ConsultarResumenIncentivosPuntosExportacionSolicitud();
        if (filtros.ValueKind is not JsonValueKind.Object)
            return solicitud;

        var compania = ObtenerCadena(
            filtros,
            JSON_PROPIEDAD_COMPANIA_ID,
            JSON_PROPIEDAD_ID_COMPANIA,
            JSON_PROPIEDAD_COMPANIA_ID_SNAKE);
        solicitud.CompaniaId = compania ?? string.Empty;

        var codigo = ObtenerCadena(filtros, JSON_PROPIEDAD_CODIGO_INCENTIVO, JSON_PROPIEDAD_CODIGO_INCENTIVO_SNAKE);
        solicitud.CodigoIncentivo = string.IsNullOrWhiteSpace(codigo)
            ? codigoIncentivoPredeterminado
            : codigo.Trim();

        var fechaInicio = ObtenerCadena(
            filtros,
            JSON_PROPIEDAD_FECHA_INICIO,
            JSON_PROPIEDAD_FECHA_INICIO_ISO,
            JSON_PROPIEDAD_FECHA_INICIO_SNAKE);
        var fechaFin = ObtenerCadena(
            filtros,
            JSON_PROPIEDAD_FECHA_FIN,
            JSON_PROPIEDAD_FECHA_FIN_ISO,
            JSON_PROPIEDAD_FECHA_FIN_SNAKE);
        solicitud.FechaInicioIso = NormalizarFechaIso(fechaInicio);
        solicitud.FechaFinIso = NormalizarFechaIso(fechaFin);

        solicitud.IdTenant = ObtenerCadena(filtros, JSON_PROPIEDAD_ID_TENANT, JSON_PROPIEDAD_ID_TENANT_SNAKE) ?? string.Empty;

        var codigoPerfil = ObtenerCadena(filtros, JSON_PROPIEDAD_CODIGO_PERFIL, JSON_PROPIEDAD_CODIGO_PERFIL_SNAKE);
        solicitud.CodigoPerfil = codigoPerfil ?? string.Empty;

        AgregarListaSiExiste(filtros, JSON_PROPIEDAD_ID_LUGAR, JSON_PROPIEDAD_ID_LUGAR_SNAKE, id => solicitud.IdLugar.Add(id));
        AgregarListaSiExiste(filtros, JSON_PROPIEDAD_VENDEDORES, JSON_PROPIEDAD_VENDEDORES, v => solicitud.Vendedores.Add(v));
        AgregarListaSiExiste(filtros, JSON_PROPIEDAD_GERENTES, JSON_PROPIEDAD_GERENTES, g => solicitud.Gerentes.Add(g));

        return solicitud;
    }

    /// <summary>
    /// Copia compañía, fechas, tenant, lugares y perfil; limpia vendedores y gerentes para rellenar en una segunda llamada.
    /// </summary>
    public static ConsultarResumenIncentivosPuntosExportacionSolicitud ClonarBaseSinPersonas(
        ConsultarResumenIncentivosPuntosExportacionSolicitud origen)
    {
        var n = new ConsultarResumenIncentivosPuntosExportacionSolicitud
        {
            CompaniaId = origen.CompaniaId,
            CodigoIncentivo = origen.CodigoIncentivo,
            FechaInicioIso = origen.FechaInicioIso,
            FechaFinIso = origen.FechaFinIso,
            IdTenant = origen.IdTenant,
            CodigoPerfil = origen.CodigoPerfil
        };
        foreach (var id in origen.IdLugar)
            n.IdLugar.Add(id);
        return n;
    }

    /// <summary>
    /// Indica si el detalle por persona debe invocarse con <c>gerentes</c> en lugar de <c>vendedores</c> (informe gerente sin lista de vendedores).
    /// </summary>
    public static bool DebeUsarGerentesParaDetallePorPersona(ConsultarResumenIncentivosPuntosExportacionSolicitud solicitudListado) =>
        solicitudListado.Gerentes.Count > 0 && solicitudListado.Vendedores.Count == 0;

    /// <summary>
    /// Serializa el cuerpo JSON para <c>POST .../incentivos-puntos/.../consultar</c> (exportación vía gRPC Ventas).
    /// </summary>
    public static string CrearSolicitudIncentivosPuntosJsonDesdeFiltros(JsonElement filtros) =>
        CrearSolicitudIncentivosPuntosJsonInterno(filtros, null, null);

    /// <summary>
    /// Igual que <see cref="CrearSolicitudIncentivosPuntosJsonDesdeFiltros"/> pero fija un único vendedor o gerente (detalle por persona).
    /// </summary>
    public static string CrearSolicitudIncentivosPuntosJsonParaDetallePorPersona(
        JsonElement filtros,
        string idPersona,
        bool usarGerente) =>
        usarGerente
            ? CrearSolicitudIncentivosPuntosJsonInterno(filtros, null, new List<string> { idPersona })
            : CrearSolicitudIncentivosPuntosJsonInterno(filtros, new List<string> { idPersona }, null);

    private static string CrearSolicitudIncentivosPuntosJsonInterno(
        JsonElement filtros,
        List<string>? vendedoresSolo,
        List<string>? gerentesSolo)
    {
        if (filtros.ValueKind is not JsonValueKind.Object)
            return "{}";

        var dict = new Dictionary<string, object?>();
        AgregarCompaniaAlDiccionarioDesdeFiltros(filtros, dict);
        AgregarFechasFlexibleAlDiccionarioDesdeFiltros(filtros, dict);
        AgregarCadenaNoVaciaAlDiccionario(
            dict,
            JSON_PROPIEDAD_CODIGO_PERFIL,
            ObtenerCadena(filtros, JSON_PROPIEDAD_CODIGO_PERFIL, JSON_PROPIEDAD_CODIGO_PERFIL_SNAKE));
        AgregarCadenaNoVaciaAlDiccionario(
            dict,
            JSON_PROPIEDAD_CODIGO_INCENTIVO_PARAMETROS,
            ObtenerCadena(
                filtros,
                JSON_PROPIEDAD_CODIGO_INCENTIVO_PARAMETROS,
                JSON_PROPIEDAD_CODIGO_INCENTIVO_PARAMETROS_SNAKE));
        AgregarListaIdLugarAlDiccionarioSiHay(filtros, dict);
        AgregarVendedoresYGerentesAlDiccionario(dict, ResolverVendedoresYGerentes(filtros, vendedoresSolo, gerentesSolo));

        return JsonSerializer.Serialize(dict, OpcionesSerializacionJsonCamelCase);
    }

    /// <summary>
    /// Añade <c>companiaId</c> e <c>idCompania</c> al diccionario si el filtro trae compañía.
    /// </summary>
    private static void AgregarCompaniaAlDiccionarioDesdeFiltros(JsonElement filtros, Dictionary<string, object?> dict)
    {
        var compania = ObtenerCadena(
            filtros,
            JSON_PROPIEDAD_COMPANIA_ID,
            JSON_PROPIEDAD_ID_COMPANIA,
            JSON_PROPIEDAD_COMPANIA_ID_SNAKE);
        if (string.IsNullOrWhiteSpace(compania))
            return;

        var c = compania.Trim();
        dict[JSON_PROPIEDAD_COMPANIA_ID] = c;
        dict[JSON_PROPIEDAD_ID_COMPANIA] = c;
    }

    /// <summary>
    /// Parsea fechas de filtros con <see cref="TryParseFechaFlexible"/> y las escribe como <see cref="DateTime"/> en el diccionario.
    /// </summary>
    private static void AgregarFechasFlexibleAlDiccionarioDesdeFiltros(JsonElement filtros, Dictionary<string, object?> dict)
    {
        var fechaInicioStr = ObtenerCadena(
            filtros,
            JSON_PROPIEDAD_FECHA_INICIO,
            JSON_PROPIEDAD_FECHA_INICIO_ISO,
            JSON_PROPIEDAD_FECHA_INICIO_SNAKE);
        var fechaFinStr = ObtenerCadena(
            filtros,
            JSON_PROPIEDAD_FECHA_FIN,
            JSON_PROPIEDAD_FECHA_FIN_ISO,
            JSON_PROPIEDAD_FECHA_FIN_SNAKE);
        if (TryParseFechaFlexible(fechaInicioStr, out var fi))
            dict[JSON_PROPIEDAD_FECHA_INICIO] = fi;
        if (TryParseFechaFlexible(fechaFinStr, out var ff))
            dict[JSON_PROPIEDAD_FECHA_FIN] = ff;
    }

    /// <summary>
    /// Inserta la clave solo si <paramref name="valor"/> no es vacío (tras trim).
    /// </summary>
    private static void AgregarCadenaNoVaciaAlDiccionario(Dictionary<string, object?> dict, string claveJson, string? valor)
    {
        if (string.IsNullOrWhiteSpace(valor))
            return;
        dict[claveJson] = valor.Trim();
    }

    private static void AgregarListaIdLugarAlDiccionarioSiHay(JsonElement filtros, Dictionary<string, object?> dict)
    {
        var idLugarLista = ExtraerListaCadenasDesdeFiltros(filtros, JSON_PROPIEDAD_ID_LUGAR, JSON_PROPIEDAD_ID_LUGAR_SNAKE);
        if (idLugarLista.Count > 0)
            dict[JSON_PROPIEDAD_ID_LUGAR] = idLugarLista;
    }

    /// <summary>
    /// Resuelve listas de vendedores y gerentes: modo detalle por persona o lectura desde <paramref name="filtros"/>.
    /// </summary>
    private static (List<string> Vendedores, List<string> Gerentes) ResolverVendedoresYGerentes(
        JsonElement filtros,
        List<string>? vendedoresSolo,
        List<string>? gerentesSolo)
    {
        if (vendedoresSolo != null)
            return (vendedoresSolo, gerentesSolo ?? new List<string>());
        if (gerentesSolo != null)
            return (new List<string>(), gerentesSolo);
        return (
            ExtraerListaCadenasDesdeFiltros(filtros, JSON_PROPIEDAD_VENDEDORES, JSON_PROPIEDAD_VENDEDORES),
            ExtraerListaCadenasDesdeFiltros(filtros, JSON_PROPIEDAD_GERENTES, JSON_PROPIEDAD_GERENTES));
    }

    private static void AgregarVendedoresYGerentesAlDiccionario(
        Dictionary<string, object?> dict,
        (List<string> Vendedores, List<string> Gerentes) listas)
    {
        if (listas.Vendedores.Count > 0)
            dict[JSON_PROPIEDAD_VENDEDORES] = listas.Vendedores;
        if (listas.Gerentes.Count > 0)
            dict[JSON_PROPIEDAD_GERENTES] = listas.Gerentes;
    }

    private static List<string> ExtraerListaCadenasDesdeFiltros(
        JsonElement filtros,
        string nombreCamel,
        string nombreSnake)
    {
        var resultado = new List<string>();
        JsonElement? escalar = null;
        if (TryGetPropertyInsensitive(filtros, nombreCamel, out var c))
        {
            escalar = c;
        }
        else if (!string.Equals(nombreCamel, nombreSnake, StringComparison.Ordinal)
                 && TryGetPropertyInsensitive(filtros, nombreSnake, out var s))
        {
            escalar = s;
        }

        if (escalar is not { } valorLista)
        {
            return resultado;
        }

        if (valorLista.ValueKind == JsonValueKind.Array)
        {
            foreach (var elem in valorLista.EnumerateArray())
            {
                AgregarElementoListaSiValido(elem, resultado.Add);
            }

            return resultado;
        }

        AgregarElementoListaSiValido(valorLista, resultado.Add);
        return resultado;
    }

    private static bool TryParseFechaFlexible(string? texto, out DateTime fecha)
    {
        fecha = default;
        if (string.IsNullOrWhiteSpace(texto))
        {
            return false;
        }

        var t = texto.Trim();
        if (DateTime.TryParse(t, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out fecha))
        {
            return true;
        }

        if (DateTime.TryParse(t, new CultureInfo("es-ES"), DateTimeStyles.None, out fecha))
        {
            return true;
        }

        return DateTime.TryParse(t, CultureInfo.CurrentCulture, DateTimeStyles.None, out fecha);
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
        JsonElement? escalar = null;
        if (TryGetPropertyInsensitive(filtros, nombreCamel, out var c))
            escalar = c;
        else if (!string.Equals(nombreCamel, nombreSnake, StringComparison.Ordinal)
                 && TryGetPropertyInsensitive(filtros, nombreSnake, out var s))
            escalar = s;

        if (escalar is not { } valorLista)
            return;

        if (valorLista.ValueKind == JsonValueKind.Array)
        {
            foreach (var elem in valorLista.EnumerateArray())
                AgregarElementoListaSiValido(elem, agregar);
            return;
        }

        AgregarElementoListaSiValido(valorLista, agregar);
    }

    private static void AgregarElementoListaSiValido(JsonElement elem, Action<string> agregar)
    {
        switch (elem.ValueKind)
        {
            case JsonValueKind.String:
                var t = elem.GetString();
                if (!string.IsNullOrWhiteSpace(t))
                    agregar(t);
                break;
            case JsonValueKind.Number:
                agregar(elem.GetRawText());
                break;
        }
    }

    private static string? ObtenerCadena(JsonElement elemento, params string[] nombres)
    {
        foreach (var n in nombres)
        {
            if (!TryGetPropertyInsensitive(elemento, n, out var p))
                continue;

            switch (p.ValueKind)
            {
                case JsonValueKind.String:
                    return p.GetString();
                case JsonValueKind.Number:
                    return p.GetRawText();
                case JsonValueKind.True:
                case JsonValueKind.False:
                    return p.GetRawText();
            }
        }

        return null;
    }

    /// <summary>Busca una propiedad por nombre sin distinguir mayúsculas (recorrido manual; <see cref="JsonProperty"/> por defecto no permite leer <c>Name</c> con seguridad).</summary>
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
