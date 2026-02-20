using System.Text.RegularExpressions;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Contratos;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Helpers;
using SaludSa.Ventas.Core.Certificado.Dominio.Servicios;

namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Servicios;

/// <summary>
/// Servicio para el reemplazo de variables en plantillas HTML de certificados.
/// Construye un diccionario de resolución por variable y ejecuta el reemplazo en una sola pasada.
/// </summary>
public partial class ServicioReemplazoVariables : IServicioReemplazoVariables
{
    private const string FORMATO_FECHA = "dd/MM/yyyy";

    private readonly IServicioImagenes _servicioImagenes;

    /// <summary>
    /// Inicializa el servicio de reemplazo de variables
    /// </summary>
    /// <param name="servicioImagenes">Servicio de imágenes para obtener URL base CDN</param>
    public ServicioReemplazoVariables(IServicioImagenes servicioImagenes)
    {
        _servicioImagenes = servicioImagenes ?? throw new ArgumentNullException(nameof(servicioImagenes));
    }

    /// <inheritdoc />
    public string ReemplazarVariables(string html, CatalogoCompleto catalogo, GenerarCertificadoRequest request)
    {
        if (string.IsNullOrEmpty(html))
            return html;

        var diccionario = ConstruirDiccionarioReemplazo(request);
        var resultado = html;

        var codigosOrdenados = catalogo.Variables
            .Where(v => v.EstaActiva)
            .OrderByDescending(v => v.CodigoVariable.Length)
            .Select(v => NormalizarCodigoVariable(v.CodigoVariable))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        foreach (var codigo in codigosOrdenados)
        {
            if (EsVariableDePlan(codigo))
                continue;

            var claveBusqueda = codigo.ToLowerInvariant();
            var valor = diccionario.TryGetValue(claveBusqueda, out var resolutor)
                ? resolutor()
                : string.Empty;
            resultado = resultado.Replace(codigo, valor, StringComparison.OrdinalIgnoreCase);
        }

        resultado = MarcarVariablesPlan(resultado, request);

        return resultado;
    }

    /// <summary>
    /// Construye el diccionario completo de variables con sus resolutores lazy.
    /// Cada entrada mapea @variableEnMinusculas a una función que devuelve el valor.
    /// </summary>
    private Dictionary<string, Func<string>> ConstruirDiccionarioReemplazo(GenerarCertificadoRequest request)
    {
        var urlBaseCdn = _servicioImagenes.ObtenerUrlBaseCdn() ?? string.Empty;

        return new Dictionary<string, Func<string>>(StringComparer.OrdinalIgnoreCase)
        {
            ["@directorio"] = () => urlBaseCdn,
            ["@prmfecha"] = () => DateTime.Now.ToString(FORMATO_FECHA),
            ["@prmfechaemision"] = () => DateTime.Now.ToString(FORMATO_FECHA),

            ["@prmnombres"] = () => request.NombresCompletos ?? string.Empty,
            ["@prmsolonombres"] = () => request.SoloNombres ?? string.Empty,
            ["@prmsoloapellidos"] = () => request.SoloApellidos ?? string.Empty,
            ["@prmapellidos"] = () => request.SoloApellidos ?? string.Empty,
            ["@prmidentificacion"] = () => request.NumeroIdentificacion ?? string.Empty,
            ["@prmtipoidentificacion"] = () => request.TipoIdentificacion ?? string.Empty,
            ["@prmtipoidentificacion2"] = () => request.TipoIdentificacion2 ?? request.TipoIdentificacion ?? string.Empty,
            ["@prmfechanacimiento"] = () => request.FechaNacimiento?.ToString(FORMATO_FECHA) ?? string.Empty,
            ["@prmnumeroidentificacion"] = () => request.NumeroIdentificacion ?? string.Empty,
            ["@prmnumeroidentificacion2"] = () => request.NumeroIdentificacion2 ?? request.NumeroIdentificacion ?? string.Empty,
            ["@prmidentificacion2"] = () => request.NumeroIdentificacion2 ?? request.NumeroIdentificacion ?? string.Empty,
            ["@prmgenero"] = () => string.Empty,

            ["@prmnombrestitular"] = () => request.NombresCompletos ?? string.Empty,
            ["@prmidentificaciontitular"] = () => request.NumeroIdentificacion ?? string.Empty,
            ["@prmtipoidentificaciontitular"] = () => request.TipoIdentificacion ?? string.Empty,

            ["@prmnombresasegurado"] = () => request.AseguradoNombresCompletos ?? request.NombresCompletos ?? string.Empty,
            ["@prmsolonombresasegurado"] = () => ExtraerNombresDesdeNombreCompleto(
                request.AseguradoNombresCompletos ?? request.NombresCompletos),
            ["@prmsoloapellidosasegurado"] = () => ExtraerApellidosDesdeNombreCompleto(
                request.AseguradoNombresCompletos ?? request.NombresCompletos),
            ["@prmidentificacionasegurado"] = () => request.NumeroIdentificacion2 ?? request.NumeroIdentificacion ?? string.Empty,
            ["@prmtipoidentificacionasegurado2"] = () => request.TipoIdentificacion2 ?? request.TipoIdentificacion ?? string.Empty,
            ["@prmfechanacimientoasegurado"] = () => request.FechaNacimiento?.ToString(FORMATO_FECHA) ?? string.Empty,

            ["@prmplan"] = () => request.NombrePlan ?? string.Empty,
            ["@prmprecio"] = () => request.PrecioMensual?.ToString("F2") ?? string.Empty,
            ["@prmvalorprima"] = () => request.PrecioMensual?.ToString("F2") ?? string.Empty,
            ["@prmnpoliza"] = () => request.NumeroPoliza ?? string.Empty,
            ["@prmnumeropoliza"] = () => request.NumeroPoliza ?? string.Empty,
            ["@prmtipocuenta"] = () => LimpiarTipoCuenta(request.TipoCuenta ?? string.Empty),
            ["@prmncuenta"] = () => request.NumeroCuenta ?? string.Empty,

            ["@prmasegurado"] = () => ResolverAsegurado(request),
            ["@prmemail"] = () => request.SolicitanteEmail ?? request.AseguradoEmail ?? string.Empty,
            ["@prmtelefono"] = () => request.AseguradoTelefono ?? string.Empty,
            ["@prmtelcontacto"] = () => request.AseguradoTelefono ?? string.Empty,
            ["@prmciudad"] = () => request.AseguradoCiudad ?? string.Empty,
            ["@prmprovincia"] = () => string.Empty,
            ["@prmdireccion"] = () => request.SolicitanteDireccion ?? string.Empty,
            ["@prmdireccion1"] = () => request.SolicitanteDireccion ?? string.Empty,
            ["@prmdireccionempresa"] = () => request.SolicitanteDireccion ?? string.Empty,
            ["@prmruc"] = () => request.NumeroIdentificacion ?? string.Empty,
            ["@prmrucempresa"] = () => request.NumeroIdentificacion ?? string.Empty,
            ["@prmnombreempresa"] = () => request.NombresCompletos ?? string.Empty,
            ["@prmnombreasesor"] = () => string.Empty,
            ["@prmasesor"] = () => string.Empty,
            ["@prmciudadagencia"] = () => string.Empty,
            ["@prmdirsucursal1"] = () => request.SolicitanteDireccion ?? string.Empty,
            ["@prmtipoestructura"] = () => string.Empty,
            ["@prmfirma"] = () => string.Empty,
            ["@prmntarjeta"] = () => string.Empty,
            ["@prmestarjeta"] = () => string.Empty,
            ["@prmestarmastercard"] = () => EsMarcaTarjeta(request.TipoCuenta, "MASTER"),
            ["@prmestarvisa"] = () => EsMarcaTarjeta(request.TipoCuenta, "VISA"),
            ["@prmesctaahorro"] = () => EsMarcaCuenta(request.TipoCuenta, "AHORRO"),
            ["@prmesctacorriente"] = () => EsMarcaCuenta(request.TipoCuenta, "CORRIENTE"),
            ["@prmmensual"] = () => string.Empty,
            ["@prmanual"] = () => string.Empty,
            ["@prmformapago"] = () => string.Empty,
            ["@prmfechainiciovigencia"] = () => string.Empty,
            ["@prmfechafinvigencia"] = () => string.Empty,
            ["@prmnumerocertificado"] = () => request.NumeroCertificado ?? string.Empty,
            ["@imgxplan"] = () => string.Empty,

            ["@valuescontent"] = () => ProcesarCoberturas(request.HtmlCoberturas),
            ["@prmcoberturas"] = () => ProcesarCoberturas(request.HtmlCoberturas),
        };
    }

    /// <summary>
    /// Normaliza el código de variable al formato canónico @variable (sin corchetes)
    /// </summary>
    internal static string NormalizarCodigoVariable(string codigo)
    {
        var normalizado = codigo.Trim();
        if (normalizado.StartsWith('[') && normalizado.EndsWith(']'))
            normalizado = normalizado[1..^1];
        if (!normalizado.StartsWith('@'))
            normalizado = $"@{normalizado}";
        return normalizado;
    }

    /// <summary>
    /// Resuelve el nombre completo del asegurado, priorizando los datos específicos del asegurado
    /// sobre los datos del titular
    /// </summary>
    /// <param name="request">Request con los datos del certificado</param>
    /// <returns>Nombre completo del asegurado o del titular como respaldo</returns>
    private static string ResolverAsegurado(GenerarCertificadoRequest request)
    {
        if (!string.IsNullOrWhiteSpace(request.AseguradoNombresCompletos))
            return request.AseguradoNombresCompletos;
        return request.NombresCompletos ?? string.Empty;
    }

    /// <summary>
    /// Procesa el HTML de coberturas extrayendo las filas de la tabla para insertar en la plantilla
    /// </summary>
    /// <param name="htmlCoberturas">HTML crudo con la tabla de coberturas</param>
    /// <returns>Filas de la tabla de coberturas extraídas, o cadena vacía si no hay coberturas</returns>
    private static string ProcesarCoberturas(string? htmlCoberturas)
    {
        if (string.IsNullOrWhiteSpace(htmlCoberturas))
            return string.Empty;
        return CoberturasHtmlHelper.ExtraerFilasTablaCoberturas(htmlCoberturas);
    }

    /// <summary>
    /// Determina si el tipo de cuenta corresponde al tipo especificado y retorna la marca correspondiente
    /// </summary>
    /// <param name="tipoCuenta">Tipo de cuenta del request (ej: "CUENTA AHORROS")</param>
    /// <param name="tipo">Tipo de cuenta a verificar (ej: "AHORRO", "CORRIENTE")</param>
    /// <returns>"X" si el tipo de cuenta coincide, cadena vacía en caso contrario</returns>
    private static string EsMarcaCuenta(string? tipoCuenta, string tipo)
    {
        if (string.IsNullOrWhiteSpace(tipoCuenta))
            return string.Empty;
        return tipoCuenta.Contains(tipo, StringComparison.OrdinalIgnoreCase) ? "X" : string.Empty;
    }

    /// <summary>
    /// Determina si el tipo de cuenta corresponde a una marca de tarjeta específica
    /// </summary>
    /// <param name="tipoCuenta">Tipo de cuenta del request</param>
    /// <param name="marcaTarjeta">Marca de tarjeta a verificar (ej: "MASTER", "VISA")</param>
    /// <returns>"X" si la marca de tarjeta coincide, cadena vacía en caso contrario</returns>
    private static string EsMarcaTarjeta(string? tipoCuenta, string marcaTarjeta)
    {
        if (string.IsNullOrWhiteSpace(tipoCuenta))
            return string.Empty;
        return tipoCuenta.Contains(marcaTarjeta, StringComparison.OrdinalIgnoreCase) ? "X" : string.Empty;
    }

    /// <summary>
    /// Determina si una variable es de tipo plan (C1-4, E1-4, EC1-4) que se manejan en MarcarVariablesPlan
    /// </summary>
    private static bool EsVariableDePlan(string codigoNormalizado)
    {
        var codigo = codigoNormalizado.ToLowerInvariant();
        return VariablePlanRegex().IsMatch(codigo);
    }

    [GeneratedRegex(@"^@prm(c[1-4]|e[1-4]|ec[1-4])$", RegexOptions.IgnoreCase, matchTimeoutMilliseconds: 1000)]
    private static partial Regex VariablePlanRegex();

    /// <summary>
    /// Marca con "X" la variable de plan correspondiente según el nombre del plan y tipo de cobertura,
    /// y limpia las variables de plan restantes que no aplican
    /// </summary>
    /// <param name="html">HTML con variables de plan (@prmC1-4, @prmE1-4, @prmEC1-4)</param>
    /// <param name="request">Request con el nombre del plan y tipo de cobertura</param>
    /// <returns>HTML con la variable de plan correcta marcada con "X" y las demás eliminadas</returns>
    private static string MarcarVariablesPlan(string html, GenerarCertificadoRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.NombrePlan))
            return LimpiarTodasVariablesPlan(html);

        var nombrePlan = request.NombrePlan.Trim().ToUpperInvariant();
        var planLetra = DeterminarLetraPlan(nombrePlan);

        if (!planLetra.HasValue)
            return LimpiarTodasVariablesPlan(html);

        var (esContenidos, esEstructura) = DeterminarTipoCobertura(request, nombrePlan);
        int indicePlan = planLetra.Value - 'A';
        var prefijo = ObtenerPrefijoPlan(esContenidos, esEstructura, nombrePlan);
        var variableMarcada = $"@prm{prefijo}{indicePlan + 1}";

        html = html.Replace(variableMarcada, "X", StringComparison.OrdinalIgnoreCase);

        return LimpiarTodasVariablesPlan(html);
    }

    /// <summary>
    /// Elimina todas las variables de plan restantes del HTML que no fueron marcadas con "X".
    /// Prioriza la limpieza de variables EC (estructura+contenido) antes que C y E
    /// para evitar coincidencias parciales
    /// </summary>
    /// <param name="html">HTML con posibles variables de plan sin reemplazar</param>
    /// <returns>HTML sin variables de plan residuales</returns>
    private static string LimpiarTodasVariablesPlan(string html)
    {
        for (int i = 1; i <= 4; i++)
        {
            html = html.Replace($"@prmEC{i}", string.Empty, StringComparison.OrdinalIgnoreCase);
        }
        for (int i = 1; i <= 4; i++)
        {
            html = html.Replace($"@prmC{i}", string.Empty, StringComparison.OrdinalIgnoreCase);
            html = html.Replace($"@prmE{i}", string.Empty, StringComparison.OrdinalIgnoreCase);
        }
        return html;
    }

    /// <summary>
    /// Determina la letra del plan (A, B, C o D) a partir del nombre del plan
    /// </summary>
    /// <param name="nombrePlan">Nombre del plan en mayúsculas (ej: "PLAN A CONTENIDO")</param>
    /// <returns>Letra del plan si se encuentra, null en caso contrario</returns>
    private static char? DeterminarLetraPlan(string nombrePlan)
    {
        foreach (var letra in new[] { 'A', 'B', 'C', 'D' })
        {
            if (nombrePlan.Contains($"PLAN {letra}"))
                return letra;
        }
        return null;
    }

    /// <summary>
    /// Determina el tipo de cobertura (contenidos y/o estructura) del plan,
    /// priorizando los flags explícitos del request sobre la inferencia por nombre
    /// </summary>
    /// <param name="request">Request con los flags de cobertura</param>
    /// <param name="nombrePlan">Nombre del plan en mayúsculas para inferencia por nombre</param>
    /// <returns>Tupla indicando si el plan cubre contenidos y/o estructura</returns>
    private static (bool EsContenidos, bool EsEstructura) DeterminarTipoCobertura(
        GenerarCertificadoRequest request, string nombrePlan)
    {
        if (request.IsContentCovered.HasValue || request.IsStructureCovered.HasValue)
            return (request.IsContentCovered == true, request.IsStructureCovered == true);

        bool esContenidos = nombrePlan.Contains("CONTENIDO");
        bool esEstructura = nombrePlan.Contains("ESTRUCTURA") || nombrePlan.Contains("EDIFICAC") ||
                            nombrePlan.Contains("CONSTRUCC");

        return (esContenidos, esEstructura);
    }

    /// <summary>
    /// Obtiene el prefijo de la variable de plan según el tipo de cobertura.
    /// "C" para contenidos, "E" para estructura, "EC" para ambos
    /// </summary>
    /// <param name="esContenidos">Indica si el plan cubre contenidos</param>
    /// <param name="esEstructura">Indica si el plan cubre estructura</param>
    /// <param name="nombrePlan">Nombre del plan para inferencia en caso de que no haya flags explícitos</param>
    /// <returns>Prefijo de la variable de plan: "C", "E" o "EC"</returns>
    private static string ObtenerPrefijoPlan(bool esContenidos, bool esEstructura, string nombrePlan)
    {
        if (esContenidos && esEstructura) return "EC";
        if (esContenidos) return "C";
        if (esEstructura) return "E";

        bool esEdificacion = nombrePlan.Contains("EDIFICAC") || nombrePlan.Contains("CONSTRUCC");
        return esEdificacion ? "E" : "C";
    }

    /// <summary>
    /// Extrae los nombres (primera mitad) de un nombre completo, asumiendo que la primera mitad
    /// corresponde a nombres y la segunda mitad a apellidos
    /// </summary>
    /// <param name="nombreCompleto">Nombre completo del cual extraer los nombres</param>
    /// <returns>Primera mitad del nombre completo, o cadena vacía si el nombre es nulo o vacío</returns>
    internal static string ExtraerNombresDesdeNombreCompleto(string? nombreCompleto)
    {
        if (string.IsNullOrWhiteSpace(nombreCompleto))
            return string.Empty;

        var partes = nombreCompleto.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (partes.Length == 0)
            return string.Empty;

        var mitad = Math.Max(1, partes.Length / 2);
        return string.Join(" ", partes.Take(mitad));
    }

    /// <summary>
    /// Extrae los apellidos (segunda mitad) de un nombre completo, asumiendo que la primera mitad
    /// corresponde a nombres y la segunda mitad a apellidos
    /// </summary>
    /// <param name="nombreCompleto">Nombre completo del cual extraer los apellidos</param>
    /// <returns>Segunda mitad del nombre completo, o cadena vacía si el nombre tiene una sola palabra o es nulo</returns>
    internal static string ExtraerApellidosDesdeNombreCompleto(string? nombreCompleto)
    {
        if (string.IsNullOrWhiteSpace(nombreCompleto))
            return string.Empty;

        var partes = nombreCompleto.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (partes.Length <= 1)
            return string.Empty;

        return string.Join(" ", partes.Skip(Math.Max(1, partes.Length / 2)));
    }

    /// <summary>
    /// Normaliza y limpia el tipo de cuenta a su descripción legible.
    /// Convierte códigos internos (ej: "CUENTA 1", "TARJETA 13") a descripciones
    /// legibles (ej: "CUENTA AHORROS", "TARJETA MASTER CARD")
    /// </summary>
    /// <param name="tipoCuenta">Tipo de cuenta crudo proveniente del request</param>
    /// <returns>Descripción normalizada del tipo de cuenta, o cadena vacía si es nulo</returns>
    internal static string LimpiarTipoCuenta(string tipoCuenta)
    {
        if (string.IsNullOrWhiteSpace(tipoCuenta))
            return string.Empty;

        var tipoNormalizado = tipoCuenta.Trim().ToUpperInvariant();

        return tipoNormalizado switch
        {
            "1" or "CUENTA 1" or "AHORROS" or "CUENTA AHORROS" => "CUENTA AHORROS",
            "2" or "CUENTA 2" or "CORRIENTE" or "CUENTA CORRIENTE" => "CUENTA CORRIENTE",
            "17" or "CUENTA 17" or "DIGITAL" or "CUENTA DIGITAL" => "CUENTA DIGITAL",
            "13" or "TARJETA 13" or "MASTER CARD" or "MASTERCARD" or "TARJETA MASTER CARD" => "TARJETA MASTER CARD",
            "14" or "TARJETA 14" or "VISA" or "TARJETA VISA" => "TARJETA VISA",
            "CUENTA" => "CUENTA",
            "TARJETA" => "TARJETA",
            _ => tipoNormalizado
        };
    }

    [GeneratedRegex(@"[^A-Z\s]", RegexOptions.None, matchTimeoutMilliseconds: 1000)]
    private static partial Regex PlanCoincidePorPatron();
}
