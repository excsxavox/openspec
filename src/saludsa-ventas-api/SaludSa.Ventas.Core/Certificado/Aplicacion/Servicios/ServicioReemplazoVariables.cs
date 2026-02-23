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
    private readonly ILogger<ServicioReemplazoVariables>? _logger;

    /// <summary>
    /// Inicializa el servicio de reemplazo de variables
    /// </summary>
    /// <param name="servicioImagenes">Servicio de imágenes para obtener URL base CDN</param>
    /// <param name="logger">Logger opcional para depuración (dirección, etc.)</param>
    public ServicioReemplazoVariables(IServicioImagenes servicioImagenes, ILogger<ServicioReemplazoVariables>? logger = null)
    {
        _servicioImagenes = servicioImagenes ?? throw new ArgumentNullException(nameof(servicioImagenes));
        _logger = logger;
    }

    /// <inheritdoc />
    public string ReemplazarVariables(string html, CatalogoCompleto catalogo, GenerarCertificadoRequest request)
    {
        if (string.IsNullOrEmpty(html))
            return html;

        LogRequestDesdeFront(request);

        html = MarcarPlanMultirriesgoAlInicio(html, request);

        _logger?.LogInformation(
            "[Certificado.Direccion] Reemplazo variables - SolicitanteDireccion={SolicitanteDireccion}, DireccionAsegurada={DireccionAsegurada}",
            request.SolicitanteDireccion ?? "(null)",
            request.DireccionAsegurada ?? "(null)");

        var numIdLen = (request.NumeroIdentificacion ?? "").Length;
        var tipoIdentificacionHint = numIdLen == 13 ? "RUC" : (numIdLen == 10 ? "Cedula" : "Otro");
        _logger?.LogInformation(
            "[Certificado.Tipo] NombrePlan={NombrePlan}, NumeroIdentificacionLen={NumIdLen}, TipoIdentificacionHint={TipoHint}",
            request.NombrePlan ?? "(null)",
            numIdLen,
            tipoIdentificacionHint);

        var urlBaseCdn = _servicioImagenes.ObtenerUrlBaseCdn() ?? string.Empty;
        var diccionario = ConstructorDiccionarioVariables.Construir(request, urlBaseCdn);

        // Resolver todos los valores una sola vez (evita que un valor con @ sea reemplazado por otra variable del catálogo, p. ej. @saludsa dentro del email)
        var valoresResueltos = diccionario
            .Where(kvp => !EsVariableDePlan(kvp.Key))
            .ToDictionary(kvp => kvp.Key, kvp => kvp.Value(), StringComparer.OrdinalIgnoreCase);

        const string PREFIJO_PLACEHOLDER = "{{CERT_PLH_";
        const string SUFIJO_PLACEHOLDER = "_PLH}}";

        var todasLasVariables = ObtenerTodasLasVariablesOrdenadas(catalogo, diccionario);
        var (resultadoPaso1, reemplazosPaso2) = AplicarPlaceholdersOpacos(html, todasLasVariables, valoresResueltos, PREFIJO_PLACEHOLDER, SUFIJO_PLACEHOLDER);

        var resultado = MarcarVariablesPlan(resultadoPaso1, request);
        LogPlanSeleccionado(request);
        resultado = AplicarValoresPlaceholders(resultado, reemplazosPaso2, valoresResueltos, PREFIJO_PLACEHOLDER, SUFIJO_PLACEHOLDER);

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

        // Si la plantilla usa la misma variable para "Dirección" y "Dirección del riesgo", corregir la línea del riesgo para que muestre DireccionAsegurada
        resultado = CorregirDireccionRiesgoAsegurar(resultado, request.SolicitanteDireccion, request.DireccionAsegurada);

        return resultado;
    }

    /// <summary>
    /// Obtiene la lista de códigos de variable (activas del catálogo + del diccionario no inactivas) ordenada por longitud descendente.
    /// </summary>
    private static List<string> ObtenerTodasLasVariablesOrdenadas(
        CatalogoCompleto catalogo,
        IReadOnlyDictionary<string, Func<string>> diccionario)
    {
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
        return codigosCatalogoActivas
            .Union(diccionario.Keys.Where(k => !codigosCatalogoInactivas.Contains(k)), StringComparer.OrdinalIgnoreCase)
            .OrderByDescending(x => x.Length)
            .ToList();
    }

    /// <summary>
    /// Reemplaza cada variable por un placeholder opaco (índice) para que nombres cortos no matcheen dentro de largos.
    /// </summary>
    private static (string Resultado, List<(string Placeholder, string Valor)> ReemplazosPaso2) AplicarPlaceholdersOpacos(
        string html,
        List<string> todasLasVariables,
        IReadOnlyDictionary<string, string> valoresResueltos,
        string prefijoPlaceholder,
        string sufijoPlaceholder)
    {
        var resultado = html;
        var reemplazosPaso2 = new List<(string Placeholder, string Valor)>();
        var indicePlaceholder = 0;

        foreach (var codigo in todasLasVariables)
        {
            if (EsVariableDePlan(codigo))
                continue;

            var claveCanonica = valoresResueltos.Keys.FirstOrDefault(k =>
                string.Equals(k, codigo, StringComparison.OrdinalIgnoreCase));
            if (claveCanonica != null)
            {
                var placeholder = prefijoPlaceholder + indicePlaceholder + sufijoPlaceholder;
                reemplazosPaso2.Add((placeholder, valoresResueltos[claveCanonica]));
                resultado = resultado.Replace(codigo, placeholder, StringComparison.OrdinalIgnoreCase);
                indicePlaceholder++;
            }
            else
            {
                resultado = resultado.Replace(codigo, string.Empty, StringComparison.OrdinalIgnoreCase);
            }
        }

        return (resultado, reemplazosPaso2);
    }

    /// <summary>
    /// Aplica los valores reales a los placeholders opacos y a los de formato antiguo (compatibilidad con plantillas cacheadas).
    /// </summary>
    private static string AplicarValoresPlaceholders(
        string html,
        List<(string Placeholder, string Valor)> reemplazosPaso2,
        IReadOnlyDictionary<string, string> valoresResueltos,
        string prefijoPlaceholder,
        string sufijoPlaceholder)
    {
        var resultado = html;
        foreach (var (placeholder, valor) in reemplazosPaso2)
            resultado = resultado.Replace(placeholder, valor);

        foreach (var kvp in valoresResueltos)
        {
            var placeholderConClave = prefijoPlaceholder + kvp.Key + sufijoPlaceholder;
            resultado = resultado.Replace(placeholderConClave, kvp.Value);
            if (!string.IsNullOrEmpty(kvp.Value))
            {
                var placeholderConValor = prefijoPlaceholder + kvp.Value + sufijoPlaceholder;
                if (placeholderConValor != placeholderConClave)
                    resultado = resultado.Replace(placeholderConValor, kvp.Value);
            }
        }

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
    /// Corrige la línea "Dirección del riesgo a asegurar" cuando la plantilla usa la misma variable que la dirección del solicitante:
    /// reemplaza el valor del solicitante por la dirección asegurada (inmueble) en esa línea.
    /// </summary>
    /// <param name="html">HTML ya reemplazado.</param>
    /// <param name="solicitanteDireccion">Dirección del solicitante (ej. Carcelen Bajo).</param>
    /// <param name="direccionAsegurada">Dirección del riesgo/inmueble a asegurar.</param>
    /// <returns>HTML con la corrección aplicada si aplica.</returns>
    private static string CorregirDireccionRiesgoAsegurar(string html, string? solicitanteDireccion, string? direccionAsegurada)
    {
        if (string.IsNullOrEmpty(direccionAsegurada) || string.IsNullOrEmpty(solicitanteDireccion)
            || string.Equals(solicitanteDireccion, direccionAsegurada, StringComparison.Ordinal))
            return html;

        const string label = "Dirección del riesgo a asegurar";
        var labelIdx = html.IndexOf(label, StringComparison.OrdinalIgnoreCase);
        if (labelIdx < 0)
            return html;

        var addrIdx = html.IndexOf(solicitanteDireccion, labelIdx, StringComparison.Ordinal);
        if (addrIdx < 0)
            return html;

        return html.Remove(addrIdx, solicitanteDireccion.Length).Insert(addrIdx, direccionAsegurada);
    }

    /// <summary>
    /// Determina si una variable es de tipo plan (C1-4, E1-4, EC1-4) que se manejan en MarcarVariablesPlan
    /// </summary>
    private static bool EsVariableDePlan(string codigoNormalizado)
    {
        var codigo = codigoNormalizado.ToLowerInvariant();
        return VariablePlanRegex().IsMatch(codigo);
    }

    [GeneratedRegex(@"^@prm(c[1-4]|e[1-4]|ec[1-4]|ce[1-4]|se[1-4]|planbasico|planmedio|planfull|plan1|plan2|plan3|plan)$", RegexOptions.IgnoreCase, matchTimeoutMilliseconds: 1000)]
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
        var variablesMultirriesgo = ObtenerVariablesPlanMultirriesgoAMarcar(request);
        if (variablesMultirriesgo.Count > 0)
        {
            foreach (var variable in variablesMultirriesgo)
                html = html.Replace(variable, "X", StringComparison.OrdinalIgnoreCase);
            return LimpiarTodasVariablesPlan(html);
        }

        var planLetra = DeterminarLetraPlan(request);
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
    /// Marca @prmPlan (y variantes) con "X" al inicio del procesamiento, antes de placeholders y catálogo,
    /// para que la plantilla Multirriesgo muestre el plan seleccionado sin que ningún paso posterior lo borre.
    /// Incluye variables por columna (@prmC1/@prmEC1 = Básico, @prmC2/@prmEC2 = Medio, @prmC3/@prmEC3 = Full) por si la tabla usa una por celda.
    /// </summary>
    private static string MarcarPlanMultirriesgoAlInicio(string html, GenerarCertificadoRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.NombrePlan))
            return html;
        var nombrePlan = request.NombrePlan.Trim().ToUpperInvariant();
        var variables = ObtenerVariablesPlanMultirriesgoAMarcar(request);
        if (variables.Count == 0)
            return html;
        foreach (var variable in variables)
            html = html.Replace(variable, "X", StringComparison.OrdinalIgnoreCase);
        return html;
    }

    /// <summary>
    /// Devuelve las variables de plan Multirriesgo a marcar con "X".
    /// La tabla tiene dos filas: "Estructura + contenidos" (CE1/CE2/CE3) y "Contenidos" (SE1/SE2/SE3).
    /// Usa lo que envía el front: IsStructureCovered → CE; solo IsContentCovered → SE. Si no vienen, se infiere del nombre del plan.
    /// </summary>
    private static IReadOnlyList<string> ObtenerVariablesPlanMultirriesgoAMarcar(GenerarCertificadoRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.NombrePlan))
            return Array.Empty<string>();

        var nombrePlan = request.NombrePlan.Trim().ToUpperInvariant();
        const string variableComun = "@prmPlan";
        const string variableComunConCorchetes = "[@prmPlan]";

        // Lo que envía el front: IsStructureCovered = Estructura+contenidos (CE), solo IsContentCovered = Contenidos (SE).
        // Si el nombre del plan indica "CON EDIFICACIÓN" o "ESTRUCTURA", priorizar CE por si el catálogo no envía bien los flags.
        bool usarFilaContenidos; // false = fila CE (Estructura+contenidos), true = fila SE (Contenidos)
        if (request.IsStructureCovered == true)
            usarFilaContenidos = false; // Estructura + contenidos → CE
        else if (nombrePlan.Contains("CON EDIFICACIÓN", StringComparison.OrdinalIgnoreCase)
                 || nombrePlan.Contains("ESTRUCTURA", StringComparison.OrdinalIgnoreCase))
            usarFilaContenidos = false; // Nombre indica Estructura+contenidos → CE
        else if (request.IsContentCovered == true)
            usarFilaContenidos = true;  // Solo Contenidos / Sin edificación → SE
        else
            usarFilaContenidos = nombrePlan.Contains("SIN EDIFICACIÓN", StringComparison.OrdinalIgnoreCase); // fallback por nombre

        if (nombrePlan.Contains("PLAN FULL"))
        {
            if (usarFilaContenidos)
                return new[] { variableComun, variableComunConCorchetes, "@prmPlanFull", "@prmPlan3", "@prmSE3", "[@prmSE3]" };
            return new[] { variableComun, variableComunConCorchetes, "@prmPlanFull", "@prmPlan3", "@prmC3", "@prmEC3", "@prmCE3", "[@prmCE3]" };
        }
        if (nombrePlan.Contains("PLAN MEDIO"))
        {
            if (usarFilaContenidos)
                return new[] { variableComun, variableComunConCorchetes, "@prmPlanMedio", "@prmPlan2", "@prmSE2", "[@prmSE2]" };
            return new[] { variableComun, variableComunConCorchetes, "@prmPlanMedio", "@prmPlan2", "@prmC2", "@prmEC2", "@prmCE2", "[@prmCE2]" };
        }
        if (nombrePlan.Contains("PLAN BÁSICO") || nombrePlan.Contains("PLAN BASICO"))
        {
            if (usarFilaContenidos)
                return new[] { variableComun, variableComunConCorchetes, "@prmPlanBasico", "@prmPlan1", "@prmSE1", "[@prmSE1]" };
            return new[] { variableComun, variableComunConCorchetes, "@prmPlanBasico", "@prmPlan1", "@prmC1", "@prmEC1", "@prmCE1", "[@prmCE1]" };
        }
        return Array.Empty<string>();
    }

    /// <summary>
    /// Indica si el plan es Multirriesgo (Básico/Medio/Full) para no confundir con Plan A/B/C/D.
    /// </summary>
    private static string? DeterminarVariablePlanMultirriesgo(GenerarCertificadoRequest request)
    {
        var list = ObtenerVariablesPlanMultirriesgoAMarcar(request);
        return list.Count > 0 ? list[0] : null;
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
        html = html.Replace("@prmPlanBasico", string.Empty, StringComparison.OrdinalIgnoreCase);
        html = html.Replace("@prmPlanMedio", string.Empty, StringComparison.OrdinalIgnoreCase);
        html = html.Replace("@prmPlanFull", string.Empty, StringComparison.OrdinalIgnoreCase);
        html = html.Replace("@prmPlan1", string.Empty, StringComparison.OrdinalIgnoreCase);
        html = html.Replace("@prmPlan2", string.Empty, StringComparison.OrdinalIgnoreCase);
        html = html.Replace("@prmPlan3", string.Empty, StringComparison.OrdinalIgnoreCase);
        html = html.Replace("@prmPlan", string.Empty, StringComparison.OrdinalIgnoreCase);
        html = html.Replace("[@prmPlan]", string.Empty, StringComparison.OrdinalIgnoreCase);
        for (int i = 1; i <= 4; i++)
        {
            html = html.Replace($"@prmCE{i}", string.Empty, StringComparison.OrdinalIgnoreCase);
            html = html.Replace($"@prmSE{i}", string.Empty, StringComparison.OrdinalIgnoreCase);
            html = html.Replace($"[@prmCE{i}]", string.Empty, StringComparison.OrdinalIgnoreCase);
            html = html.Replace($"[@prmSE{i}]", string.Empty, StringComparison.OrdinalIgnoreCase);
        }
        return html;
    }

    /// <summary>
    /// Registra cómo llega el request desde el front (o enricher): plan, coberturas y datos usados para marcar CE/SE.
    /// </summary>
    private void LogRequestDesdeFront(GenerarCertificadoRequest request)
    {
        if (_logger == null)
            return;
        _logger.LogInformation(
            "[Certificado.Request] Como envia el front - NombrePlan={NombrePlan}, idPlan={IdPlan}, IdGrupoProducto={IdGrupoProducto}, IsStructureCovered={IsStructureCovered}, IsContentCovered={IsContentCovered}, SolicitanteDireccion={SolicitanteDireccion}, DireccionAsegurada={DireccionAsegurada}",
            request.NombrePlan ?? "(null)",
            request.idPlan,
            request.IdGrupoProducto,
            request.IsStructureCovered.HasValue ? request.IsStructureCovered.Value.ToString() : "(null)",
            request.IsContentCovered.HasValue ? request.IsContentCovered.Value.ToString() : "(null)",
            request.SolicitanteDireccion ?? "(null)",
            request.DireccionAsegurada ?? "(null)");
    }

    /// <summary>
    /// Registra en log si el plan seleccionado es tipo Hogar (Plan A/B/C/D) o otro (ej. Multirriesgo Básico/Medio/Full).
    /// </summary>
    private void LogPlanSeleccionado(GenerarCertificadoRequest request)
    {
        if (_logger == null || string.IsNullOrWhiteSpace(request.NombrePlan))
            return;
        var nombrePlan = request.NombrePlan.Trim().ToUpperInvariant();
        var variableMultirriesgo = DeterminarVariablePlanMultirriesgo(request);
        if (variableMultirriesgo != null)
        {
            _logger.LogInformation(
                "[Certificado.Plan] NombrePlan={NombrePlan}, PlanMultirriesgo=Si, VariableMarcada={Variable}",
                request.NombrePlan,
                variableMultirriesgo);
            return;
        }
        var planLetra = DeterminarLetraPlan(request);
        if (planLetra.HasValue)
        {
            var (esContenidos, esEstructura) = DeterminarTipoCobertura(request, nombrePlan);
            var prefijo = ObtenerPrefijoPlan(esContenidos, esEstructura, nombrePlan);
            int indicePlan = planLetra.Value - 'A';
            var variableMarcada = $"@prm{prefijo}{indicePlan + 1}";
            _logger.LogInformation(
                "[Certificado.Plan] NombrePlan={NombrePlan}, PlanHogarA-D=Si, VariableMarcada={Variable}",
                request.NombrePlan,
                variableMarcada);
        }
        else
        {
            _logger.LogInformation(
                "[Certificado.Plan] NombrePlan={NombrePlan}, PlanHogarA-D=No, PlanMultirriesgo=No (sin mapeo)",
                request.NombrePlan);
        }
    }

    /// <summary>
    /// Determina la letra del plan (A, B, C o D) para plantilla Hogar.
    /// No devuelve 'B' para "PLAN BÁSICO" (Multirriesgo); ese caso se trata aparte.
    /// </summary>
    private static char? DeterminarLetraPlan(GenerarCertificadoRequest request)
    {
        if (DeterminarVariablePlanMultirriesgo(request) != null)
            return null;
        var nombrePlan = (request.NombrePlan ?? "").Trim().ToUpperInvariant();
        foreach (var letra in new[] { 'A', 'B', 'C', 'D' })
        {
            if (nombrePlan.Contains($"PLAN {letra} "))
                return letra;
            if (nombrePlan.EndsWith($"PLAN {letra}", StringComparison.OrdinalIgnoreCase))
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
