using System.Text.RegularExpressions;
using Microsoft.Extensions.Logging;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Contratos;
using SaludSa.Ventas.Core.Certificado.Dominio.Servicios;

namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Servicios;

/// <summary>
/// Servicio para el reemplazo de variables en plantillas HTML de certificados.
/// Orquesta la construcción del diccionario de variables (delegada a <see cref="ConstructorDiccionarioVariables"/>)
/// y ejecuta el reemplazo en una sola pasada, incluyendo el marcado de variables de plan.
/// </summary>
public partial class ServicioReemplazoVariables : IServicioReemplazoVariables
{
    private readonly IServicioImagenes _servicioImagenes;
    private readonly ILogger<ServicioReemplazoVariables>? _loggerConsola;

    /// <summary>
    /// Inicializa el servicio de reemplazo de variables
    /// </summary>
    /// <param name="servicioImagenes">Servicio de imágenes para obtener URL base CDN</param>
    /// <param name="loggerConsola">Opcional: logger para escribir en consola (p. ej. asignación de @prmemail)</param>
    public ServicioReemplazoVariables(
        IServicioImagenes servicioImagenes,
        ILogger<ServicioReemplazoVariables>? loggerConsola = null)
    {
        _servicioImagenes = servicioImagenes ?? throw new ArgumentNullException(nameof(servicioImagenes));
        _loggerConsola = loggerConsola;
    }

    /// <inheritdoc />
    public string ReemplazarVariables(string html, CatalogoCompleto catalogo, GenerarCertificadoRequest request)
    {
        if (string.IsNullOrEmpty(html))
            return html;

        var urlBaseCdn = _servicioImagenes.ObtenerUrlBaseCdn() ?? string.Empty;
        var diccionario = ConstructorDiccionarioVariables.Construir(request, urlBaseCdn);

        if (_loggerConsola != null && diccionario.TryGetValue("@prmemail", out var resolutorEmail))
        {
            var valorEmail = resolutorEmail();
            var origen = request.SolicitanteEmail != null ? "SolicitanteEmail" : (request.AseguradoEmail != null ? "AseguradoEmail" : "ninguno");
            _loggerConsola.LogInformation(
                "Certificado.Asignacion: @prmemail asignado para plantilla | Valor={Valor}, SolicitanteEmail={SolicitanteEmail}, AseguradoEmail={AseguradoEmail}, Origen={Origen}",
                valorEmail,
                request.SolicitanteEmail ?? "(null)",
                request.AseguradoEmail ?? "(null)",
                origen);
        }

        if (_loggerConsola != null && diccionario.TryGetValue("@prmdireccion", out _))
        {
            _loggerConsola.LogInformation(
                "Certificado.Asignacion: dirección para plantilla | @prmdireccion/@prmdireccionempresa/@prmdirsucursal1 = SolicitanteDireccion = {SolicitanteDireccion}",
                request.SolicitanteDireccion ?? "(null)");
        }

        if (_loggerConsola != null && diccionario.TryGetValue("@prmdireccionasegurada", out var resolutorDirAsegurada))
        {
            var valorDirAsegurada = resolutorDirAsegurada();
            _loggerConsola.LogInformation(
                "Certificado.Asignacion: dirección asegurada para plantilla | @prmdireccionasegurada/@direccionasegurada = {Valor}",
                valorDirAsegurada);
        }

        if (_loggerConsola != null && diccionario.TryGetValue("@prmidentificacionasegurado", out var resolutorIdAsegurado))
        {
            var valorIdAsegurado = resolutorIdAsegurado();
            _loggerConsola.LogInformation(
                "Certificado.Asignacion: número asegurado para plantilla | @prmidentificacionasegurado/@prmnumeroidentificacionasegurado = {Valor}",
                valorIdAsegurado);
        }

        if (_loggerConsola != null && diccionario.TryGetValue("@prmtelefono", out var resolutorTelefono))
        {
            var valorTelefono = resolutorTelefono();
            _loggerConsola.LogInformation(
                "Certificado.Asignacion: teléfono para plantilla | @prmtelefono/@prmtelcontacto = {Valor}",
                valorTelefono);
        }

        // Resolver todos los valores una sola vez (evita que un valor con @ sea reemplazado por otra variable del catálogo, p. ej. @saludsa dentro del email)
        var valoresResueltos = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var kvp in diccionario)
        {
            if (!EsVariableDePlan(kvp.Key))
                valoresResueltos[kvp.Key] = kvp.Value();
        }

        // Placeholder opaco (sin código de variable) para que reemplazos de variables más cortas
        // (p. ej. @prmNombres) no corrompan el placeholder de variables más largas (p. ej. @prmNombresAsegurado).
        const string PREFIJO_PLACEHOLDER = "{{CERT_PLH_";
        const string SUFIJO_PLACEHOLDER = "_PLH}}";

        var codigosCatalogoActivas = catalogo.Variables
            .Where(v => v.EstaActiva)
            .Select(v => ConstructorDiccionarioVariables.NormalizarCodigoVariable(v.CodigoVariable))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
        var codigosCatalogoInactivas = catalogo.Variables
            .Where(v => !v.EstaActiva)
            .Select(v => ConstructorDiccionarioVariables.NormalizarCodigoVariable(v.CodigoVariable))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        var todasLasVariables = codigosCatalogoActivas
            .Union(diccionario.Keys.Where(k => !codigosCatalogoInactivas.Contains(k)), StringComparer.OrdinalIgnoreCase)
            .OrderByDescending(x => x.Length)
            .ToList();

        var resultado = html;
        var reemplazosPaso2 = new List<(string Placeholder, string Valor)>();

        // Obtener clave canónica por variable (la del diccionario)
        string? ObtenerClaveCanonica(string codigo)
        {
            return valoresResueltos.Keys.FirstOrDefault(k =>
                string.Equals(k, codigo, StringComparison.OrdinalIgnoreCase));
        }

        // Paso 1: reemplazar cada variable por un placeholder opaco (índice) para que nombres cortos no matcheen dentro de largos
        var indicePlaceholder = 0;
        foreach (var codigo in todasLasVariables)
        {
            if (EsVariableDePlan(codigo))
                continue;

            var claveCanonica = ObtenerClaveCanonica(codigo);
            var tieneValor = claveCanonica != null;
            string reemplazo;
            if (tieneValor)
            {
                var placeholder = PREFIJO_PLACEHOLDER + indicePlaceholder + SUFIJO_PLACEHOLDER;
                reemplazosPaso2.Add((placeholder, valoresResueltos[claveCanonica!]));
                reemplazo = placeholder;
                indicePlaceholder++;
            }
            else
            {
                reemplazo = string.Empty;
            }

            resultado = resultado.Replace(codigo, reemplazo, StringComparison.OrdinalIgnoreCase);
        }

        resultado = MarcarVariablesPlan(resultado, request);

        // Paso 2: reemplazar placeholders opacos por los valores reales
        foreach (var (placeholder, valor) in reemplazosPaso2)
            resultado = resultado.Replace(placeholder, valor);

        // Placeholders con formato antiguo (clave o valor dentro) por compatibilidad con plantillas cacheadas
        foreach (var kvp in valoresResueltos)
        {
            var placeholderConClave = PREFIJO_PLACEHOLDER + kvp.Key + SUFIJO_PLACEHOLDER;
            var placeholderConValor = PREFIJO_PLACEHOLDER + kvp.Value + SUFIJO_PLACEHOLDER;
            resultado = resultado.Replace(placeholderConClave, kvp.Value);
            if (!string.IsNullOrEmpty(kvp.Value) && placeholderConValor != placeholderConClave)
                resultado = resultado.Replace(placeholderConValor, kvp.Value);
        }

        // Limpieza: si la plantilla tenía @prmdireccion seguido de "empresa" (sin espacio), queda "Valorempresa"; quitar el sufijo erróneo
        resultado = QuitarSufijoEmpresaPegadoADireccion(resultado, request.SolicitanteDireccion);
        resultado = QuitarSufijoEmpresaPegadoAIdentificacion(resultado, request.NumeroIdentificacion, request.NumeroIdentificacion2);

        // Cualquier placeholder residual se reemplaza por el texto interior, salvo el caso "SolicitanteDireccion+1" que debe mostrar DireccionAsegurada
        resultado = ReemplazoPlaceholderResidualRegex().Replace(resultado, match =>
        {
            var interior = match.Groups[1].Value;
            var solicitanteMasUno = (request.SolicitanteDireccion ?? "") + "1";
            if (!string.IsNullOrEmpty(request.DireccionAsegurada) &&
                string.Equals(interior, solicitanteMasUno, StringComparison.OrdinalIgnoreCase))
                return request.DireccionAsegurada;
            return interior;
        });

        return resultado;
    }

    /// <summary>
    /// Quita el sufijo literal "empresa" cuando queda pegado al valor de la dirección del solicitante
    /// (p. ej. plantilla con @prmdireccion seguido de "empresa" sin espacio genera "Carcelen Bajoempresa").
    /// Solo actúa cuando no hay espacio entre el valor y "empresa".
    /// </summary>
    /// <param name="html">HTML ya reemplazado</param>
    /// <param name="solicitanteDireccion">Valor usado para @prmdireccion / @prmdireccionempresa</param>
    /// <returns>HTML con el sufijo "empresa" eliminado si estaba pegado a la dirección</returns>
    private static string QuitarSufijoEmpresaPegadoADireccion(string html, string? solicitanteDireccion)
    {
        if (string.IsNullOrEmpty(solicitanteDireccion))
            return html;

        var textoErroneo = solicitanteDireccion + "empresa";
        if (!html.Contains(textoErroneo, StringComparison.OrdinalIgnoreCase))
            return html;

        return html.Replace(textoErroneo, solicitanteDireccion, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Quita el sufijo literal "empresa" cuando queda pegado al número de identificación
    /// (p. ej. plantilla con @prmidentificacion seguido de "empresa" sin espacio genera "1726568446empresa").
    /// </summary>
    private static string QuitarSufijoEmpresaPegadoAIdentificacion(string html, string? numeroIdentificacion, string? numeroIdentificacion2)
    {
        if (!string.IsNullOrEmpty(numeroIdentificacion))
        {
            var erroneo1 = numeroIdentificacion + "empresa";
            if (html.Contains(erroneo1, StringComparison.OrdinalIgnoreCase))
                html = html.Replace(erroneo1, numeroIdentificacion, StringComparison.OrdinalIgnoreCase);
        }
        if (!string.IsNullOrEmpty(numeroIdentificacion2) && numeroIdentificacion2 != numeroIdentificacion)
        {
            var erroneo2 = numeroIdentificacion2 + "empresa";
            if (html.Contains(erroneo2, StringComparison.OrdinalIgnoreCase))
                html = html.Replace(erroneo2, numeroIdentificacion2, StringComparison.OrdinalIgnoreCase);
        }
        return html;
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
    /// Coincide con placeholders residuales {{CERT_PLH_X_PLH}} para reemplazarlos por el contenido X.
    /// </summary>
    [GeneratedRegex(@"\{\{CERT_PLH_(.+?)_PLH\}\}", RegexOptions.None, matchTimeoutMilliseconds: 1000)]
    private static partial Regex ReemplazoPlaceholderResidualRegex();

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
}
