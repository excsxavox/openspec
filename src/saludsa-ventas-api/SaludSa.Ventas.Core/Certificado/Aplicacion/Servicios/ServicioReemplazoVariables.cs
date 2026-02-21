using System.Text.RegularExpressions;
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

        var urlBaseCdn = _servicioImagenes.ObtenerUrlBaseCdn() ?? string.Empty;
        var diccionario = ConstructorDiccionarioVariables.Construir(request, urlBaseCdn);
        var resultado = html;

        var codigosOrdenados = catalogo.Variables
            .Where(v => v.EstaActiva)
            .OrderByDescending(v => v.CodigoVariable.Length)
            .Select(v => ConstructorDiccionarioVariables.NormalizarCodigoVariable(v.CodigoVariable))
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
}
