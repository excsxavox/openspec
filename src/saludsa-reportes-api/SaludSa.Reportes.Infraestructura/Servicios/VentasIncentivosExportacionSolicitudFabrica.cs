using System.Globalization;
using System.Text.Json;
using SaludSa.Compartido.Grpc.VentasIncentivosReporte;

namespace Reportes.Infraestructura.Servicios;

/// <summary>
/// Arma <see cref="ConsultarResumenInternacionalExportacionSolicitud"/> desde el JSON de filtros del request de exportación (mismo criterio que otros reportes de incentivos vía gRPC Ventas).
/// </summary>
internal static class VentasIncentivosExportacionSolicitudFabrica
{
    /// <summary>
    /// Crea la solicitud gRPC leyendo compañía, fechas, lugares, perfiles y listas de vendedores/gerentes.
    /// </summary>
    /// <param name="filtros">Objeto JSON de filtros del body.</param>
    /// <param name="codigoIncentivoPredeterminado">Código si no viene <c>codigoIncentivo</c> en filtros.</param>
    /// <returns>Solicitud lista para <c>ConsultarResumenInternacionalParaExportacion</c>.</returns>
    public static ConsultarResumenInternacionalExportacionSolicitud CrearDesdeFiltros(
        JsonElement filtros,
        string codigoIncentivoPredeterminado)
    {
        var solicitud = new ConsultarResumenInternacionalExportacionSolicitud();
        if (filtros.ValueKind is not JsonValueKind.Object)
            return solicitud;

        var compania = ObtenerCadena(filtros, "companiaId", "idCompania", "compania_id");
        solicitud.CompaniaId = compania ?? string.Empty;

        var codigo = ObtenerCadena(filtros, "codigoIncentivo", "codigo_incentivo");
        solicitud.CodigoIncentivo = string.IsNullOrWhiteSpace(codigo)
            ? codigoIncentivoPredeterminado
            : codigo.Trim();

        var fechaInicio = ObtenerCadena(filtros, "fechaInicio", "fecha_inicio_iso");
        var fechaFin = ObtenerCadena(filtros, "fechaFin", "fecha_fin_iso");
        solicitud.FechaInicioIso = NormalizarFechaIso(fechaInicio);
        solicitud.FechaFinIso = NormalizarFechaIso(fechaFin);

        solicitud.IdTenant = ObtenerCadena(filtros, "idTenant", "id_tenant") ?? string.Empty;

        var codigoPerfil = ObtenerCadena(filtros, "codigoPerfil", "codigo_perfil");
        solicitud.CodigoPerfil = codigoPerfil ?? string.Empty;

        AgregarListaSiExiste(filtros, "idLugar", "id_lugar", id => solicitud.IdLugar.Add(id));
        AgregarListaSiExiste(filtros, "vendedores", "vendedores", v => solicitud.Vendedores.Add(v));
        AgregarListaSiExiste(filtros, "gerentes", "gerentes", g => solicitud.Gerentes.Add(g));

        return solicitud;
    }

    /// <summary>
    /// Copia compañía, fechas, tenant, lugares y perfil; limpia vendedores y gerentes para rellenar en una segunda llamada.
    /// </summary>
    public static ConsultarResumenInternacionalExportacionSolicitud ClonarBaseSinPersonas(
        ConsultarResumenInternacionalExportacionSolicitud origen)
    {
        var n = new ConsultarResumenInternacionalExportacionSolicitud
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
    public static bool DebeUsarGerentesParaDetallePorPersona(ConsultarResumenInternacionalExportacionSolicitud solicitudListado) =>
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
        {
            return "{}";
        }

        var dict = new Dictionary<string, object?>();
        var compania = ObtenerCadena(filtros, "companiaId", "idCompania", "compania_id");
        if (!string.IsNullOrWhiteSpace(compania))
        {
            var c = compania.Trim();
            dict["companiaId"] = c;
            dict["idCompania"] = c;
        }

        var fechaInicioStr = ObtenerCadena(filtros, "fechaInicio", "fecha_inicio_iso");
        var fechaFinStr = ObtenerCadena(filtros, "fechaFin", "fecha_fin_iso");
        if (DateTime.TryParse(
                fechaInicioStr,
                CultureInfo.InvariantCulture,
                DateTimeStyles.RoundtripKind,
                out var fi))
        {
            dict["fechaInicio"] = fi;
        }

        if (DateTime.TryParse(
                fechaFinStr,
                CultureInfo.InvariantCulture,
                DateTimeStyles.RoundtripKind,
                out var ff))
        {
            dict["fechaFin"] = ff;
        }

        var codigoPerfil = ObtenerCadena(filtros, "codigoPerfil", "codigo_perfil");
        if (!string.IsNullOrWhiteSpace(codigoPerfil))
        {
            dict["codigoPerfil"] = codigoPerfil.Trim();
        }

        var codigoParam = ObtenerCadena(filtros, "codigoIncentivoParametros", "codigo_incentivo_parametros");
        if (!string.IsNullOrWhiteSpace(codigoParam))
        {
            dict["codigoIncentivoParametros"] = codigoParam.Trim();
        }

        var idLugarLista = ExtraerListaCadenasDesdeFiltros(filtros, "idLugar", "id_lugar");
        if (idLugarLista.Count > 0)
        {
            dict["idLugar"] = idLugarLista;
        }

        List<string> vendedores;
        List<string> gerentes;
        if (vendedoresSolo != null)
        {
            vendedores = vendedoresSolo;
            gerentes = gerentesSolo ?? new List<string>();
        }
        else if (gerentesSolo != null)
        {
            gerentes = gerentesSolo;
            vendedores = new List<string>();
        }
        else
        {
            vendedores = ExtraerListaCadenasDesdeFiltros(filtros, "vendedores", "vendedores");
            gerentes = ExtraerListaCadenasDesdeFiltros(filtros, "gerentes", "gerentes");
        }

        if (vendedores.Count > 0)
        {
            dict["vendedores"] = vendedores;
        }

        if (gerentes.Count > 0)
        {
            dict["gerentes"] = gerentes;
        }

        return JsonSerializer.Serialize(
            dict,
            new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase });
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
