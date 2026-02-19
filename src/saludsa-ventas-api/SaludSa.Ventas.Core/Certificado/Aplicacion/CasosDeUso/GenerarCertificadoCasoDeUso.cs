using System.Diagnostics;
using System.Linq;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.Extensions.Logging;
using SaludSa.Compartido.Dominio.Resultados;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Contratos;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Puertos;
using SaludSa.Ventas.Core.Certificado.Dominio.Servicios;

namespace SaludSa.Ventas.Core.Certificado.Aplicacion.CasosDeUso;

/// <summary>
/// Caso de uso para generar certificados con datos reales
/// </summary>
public partial class GenerarCertificadoCasoDeUso : IGenerarCertificadoCasoDeUso
{
    private readonly IServicioAffinityApi _servicioAffinityApi;
    private readonly IServicioCatalogos _servicioCatalogos;
    private readonly ICatalogoCertificadosServicio _catalogoCertificadosServicio;
    private readonly IServicioImagenes _servicioImagenes;
    private readonly ILoggerPort _loggerEventGrid;

    public GenerarCertificadoCasoDeUso(
        IServicioAffinityApi servicioAffinityApi,
        IServicioCatalogos servicioCatalogos,
        ICatalogoCertificadosServicio catalogoCertificadosServicio,
        IServicioImagenes servicioImagenes,
        ILoggerPort loggerEventGrid)
    {
        _servicioAffinityApi = servicioAffinityApi;
        _servicioCatalogos = servicioCatalogos;
        _catalogoCertificadosServicio = catalogoCertificadosServicio ?? throw new ArgumentNullException(nameof(catalogoCertificadosServicio));
        _servicioImagenes = servicioImagenes;
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
    }

    public async Task<Resultado<GenerarCertificadoResponse>> EjecutarAsync(
        GenerarCertificadoRequest request,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var htmlTemplates = await ObtenerPlantillasAsync(request, cancellationToken);
            if (htmlTemplates == null || htmlTemplates.Count == 0)
            {
                return Resultado<GenerarCertificadoResponse>.Fallo(
                    "No se encontraron plantillas de certificado configuradas para esta venta. Por favor, contacte al administrador del sistema.");
            }

            var catalogoVariables = await ObtenerCatalogoVariablesAsync(cancellationToken);
            if (catalogoVariables == null)
            {
                return Resultado<GenerarCertificadoResponse>.Fallo(
                    "No se pudo obtener el catálogo de variables CERTIFICADOS");
            }

            request = await EnriquecerRequestConCoberturasAsync(request, cancellationToken);

            var (plantillasHtml, variablesEncontradas) = await ProcesarPlantillasAsync(
                htmlTemplates, catalogoVariables, request, cancellationToken);

            var response = new GenerarCertificadoResponse(
                PlantillasHtml: plantillasHtml,
                TotalPlantillas: plantillasHtml.Count,
                VariablesReemplazadas: variablesEncontradas?.Count ?? 0,
                VariablesEncontradas: variablesEncontradas ?? new List<string>()
            );

            return Resultado<GenerarCertificadoResponse>.Exito(response);
        }
        catch (Exception ex)
        {
            return Resultado<GenerarCertificadoResponse>.Fallo($"Error al generar certificado: {ex.Message}");
        }
    }

    #region Obtención de Datos

    private async Task<List<string>?> ObtenerPlantillasAsync(
        GenerarCertificadoRequest request,
        CancellationToken cancellationToken)
    {
        try
        {
            var plantillas = await _servicioAffinityApi.ObtenerPlantillasCertificadoAsync(
                request.idTipoCliente,
                request.idPlan,
                request.idTipoPago,
                cancellationToken);

            if (plantillas != null && plantillas.Count > 0)
            {
                return plantillas;
            }
            
            return null;
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al obtener plantillas de certificado desde Affinity",
                ex,
                new Dictionary<string, string>
                {
                    { "idTipoCliente", request.idTipoCliente.ToString() },
                    { "idPlan", request.idPlan.ToString() },
                    { "idTipoPago", request.idTipoPago.ToString() }
                });
            
            throw;
        }
    }

    private async Task<CatalogoCompleto?> ObtenerCatalogoVariablesAsync(CancellationToken cancellationToken)
    {
        try
        {
            var catalogo = await _catalogoCertificadosServicio.ObtenerCatalogoAsync(cancellationToken);

            if (catalogo == null || catalogo.Variables.Count == 0)
            {
                return null;
            }

            return catalogo;
        }
        catch (Exception)
        {
            return null;
        }
    }

    private async Task<GenerarCertificadoRequest> EnriquecerRequestConCoberturasAsync(
        GenerarCertificadoRequest request,
        CancellationToken cancellationToken)
    {
        if (!string.IsNullOrWhiteSpace(request.HtmlCoberturas))
            return request;

        // Si idEmpresa es null, no se pueden obtener coberturas automáticamente
        if (!request.idEmpresa.HasValue)
        {
            return request with { HtmlCoberturas = string.Empty };
        }

        var coberturasHtml = await ObtenerCoberturasAutomaticamenteAsync(
            request.idPlan, request.idEmpresa.Value, cancellationToken);

        return request with { HtmlCoberturas = coberturasHtml ?? string.Empty };
    }

    private async Task<string?> ObtenerCoberturasAutomaticamenteAsync(
        long planId,
        long empresaId,
        CancellationToken cancellationToken)
    {
        try
        {
            var plan = await _servicioCatalogos.ObtenerPlanPorIdAsync(planId, empresaId, cancellationToken);
            if (plan == null)
                return null;

            if (!string.IsNullOrWhiteSpace(plan.HtmlCoberturas))
                return ExtraerFilasTablaCoberturas(plan.HtmlCoberturas);

            if (plan.Coberturas is { Count: > 0 })
                return ConvertirCoberturasAHtml(plan.Coberturas);

            return null;
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al obtener coberturas automáticamente",
                ex,
                new Dictionary<string, string>
                {
                    { "PlanId", planId.ToString() },
                    { "EmpresaId", empresaId.ToString() }
                });
            return null;
        }
    }

    #endregion

    #region Procesamiento de Plantillas

    private async Task<(List<string> Plantillas, List<string>? Variables)> ProcesarPlantillasAsync(
        List<string> htmlTemplates,
        CatalogoCompleto catalogoVariables,
        GenerarCertificadoRequest request,
        CancellationToken cancellationToken)
    {
        var plantillasHtml = new List<string>();
        List<string>? variablesEncontradas = null;

        foreach (var htmlTemplate in htmlTemplates)
        {
            var htmlProcesado = await ProcesarPlantillaIndividualAsync(
                htmlTemplate, catalogoVariables, request, cancellationToken);

            plantillasHtml.Add(htmlProcesado);

            variablesEncontradas ??= catalogoVariables.Variables
                .Select(v => v.CodigoVariable)
                .ToList();
        }

        return (plantillasHtml, variablesEncontradas);
    }

    private async Task<string> ProcesarPlantillaIndividualAsync(
        string htmlTemplate,
        CatalogoCompleto catalogoVariables,
        GenerarCertificadoRequest request,
        CancellationToken cancellationToken)
    {
        // PRIMERO limpiar el HTML para que los caracteres escapados se conviertan a normales
        var htmlProcesado = LimpiarHtml(htmlTemplate);
        
        // LUEGO reemplazar variables (ahora los corchetes están sin escapar)
        htmlProcesado = ReemplazarVariablesDinamicamente(htmlProcesado, catalogoVariables, request);
        htmlProcesado = ReemplazarVariablesEspeciales(htmlProcesado, request);
        htmlProcesado = ReemplazarNumeroCertificado(htmlProcesado, request.NumeroCertificado);
        htmlProcesado = CorregirTablaFirmas(htmlProcesado);
        // Limpiar variables no reemplazadas que quedaron con corchetes (ej: [MARÍA RICAURTETitular])
        htmlProcesado = LimpiarVariablesNoReemplazadas(htmlProcesado);
        // Eliminar corchetes alrededor de valores reemplazados (ej: [MARÍA RICAURTE] → MARÍA RICAURTE)
        htmlProcesado = EliminarCorchetesValoresReemplazados(htmlProcesado);
        // Agregar marca de agua ANTES de procesar imágenes para que también se convierta a Base64
        htmlProcesado = AgregarMarcaAguaSiEsPreventa(htmlProcesado, request.EstadoVentaCodigo, _servicioImagenes.ObtenerUrlMarcaAgua());
        // Procesar TODAS las imágenes (incluyendo la marca de agua recién agregada) y convertirlas a Base64
        htmlProcesado = await _servicioImagenes.ProcesarImagenesEnHtmlAsync(htmlProcesado, cancellationToken);

        return htmlProcesado;
    }

    #endregion

    #region Reemplazo de Variables

    private string ReemplazarVariablesDinamicamente(
        string htmlTemplate, 
        CatalogoCompleto catalogo,
        GenerarCertificadoRequest datos)
    {
        // CRÍTICO: Ordenar por longitud DESCENDENTE para evitar reemplazos parciales
        // Ej: [@prmTipoIdentificacion2] debe procesarse ANTES que [@prmTipoIdentificacion]
        var codigosVariables = catalogo.Variables
            .Where(v => v.EstaActiva)
            .OrderByDescending(v => v.CodigoVariable.Length)
            .Select(v => v.CodigoVariable)
            .ToList();

        var htmlResultado = htmlTemplate;
        
        foreach (var codigoVariable in codigosVariables)
        {
            var codigoBase = codigoVariable.Trim('[', ']', '@').Trim();
            
            // Para variables que pueden aparecer múltiples veces con diferentes contextos (como @prmAsegurado),
            // procesar cada ocurrencia por separado
            if (codigoBase.Equals("prmAsegurado", StringComparison.OrdinalIgnoreCase) ||
                codigoBase.Equals("prmciudad", StringComparison.OrdinalIgnoreCase) ||
                codigoBase.Equals("prmtelefono", StringComparison.OrdinalIgnoreCase))
            {
                htmlResultado = ReemplazarVariableConMultiplesOcurrencias(htmlResultado, codigoVariable, codigoBase, datos);
            }
            else
            {
                // Para otras variables, procesar normalmente
                var contextoSeccion = DetectarSeccionVariable(htmlResultado, codigoVariable);
                var valorVariable = ObtenerValorDeRequestConContexto(codigoVariable, datos, contextoSeccion);
                var valorFinal = ProcesarValorVariable(codigoVariable, valorVariable);
                
                htmlResultado = AplicarReemplazoBidireccional(htmlResultado, codigoVariable, valorFinal, _loggerEventGrid);
            }
        }
        
        return htmlResultado;
    }
    
    /// <summary>
    /// Reemplaza una variable que puede aparecer múltiples veces con diferentes contextos
    /// Procesa cada ocurrencia por separado para detectar el contexto correcto
    /// </summary>
    private string ReemplazarVariableConMultiplesOcurrencias(
        string html,
        string codigoVariable,
        string codigoBase,
        GenerarCertificadoRequest datos)
    {
        // Buscar todas las ocurrencias de la variable en el HTML
        var patronBusqueda = $@"\[\s*@?\s*{Regex.Escape(codigoBase)}\s*\]|@?\s*{Regex.Escape(codigoBase)}(?=\s|>|</|$|[^a-zA-Z0-9])";
        var regexBusqueda = new Regex(patronBusqueda, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
        var matches = regexBusqueda.Matches(html);
        
        if (matches.Count == 0)
            return html;
        
        // Procesar de atrás hacia adelante para mantener los índices correctos
        for (int i = matches.Count - 1; i >= 0; i--)
        {
            var match = matches[i];
            var indiceVariable = match.Index;
            
            // Obtener contexto específico para esta ocurrencia
            var contextoSeccion = DetectarSeccionVariableEnPosicion(html, codigoVariable, indiceVariable);
            var valorVariable = ObtenerValorDeRequestConContexto(codigoVariable, datos, contextoSeccion);
            var valorFinal = ProcesarValorVariable(codigoVariable, valorVariable);
            
            // Reemplazar esta ocurrencia específica
            var textoAntes = html.Substring(0, match.Index);
            var textoMatch = match.Value;
            var textoDespues = html.Substring(match.Index + match.Length);
            
            html = textoAntes + valorFinal + textoDespues;
            
            _loggerEventGrid.Info(
                "Variable reemplazada en ocurrencia múltiple",
                new Dictionary<string, string>
                {
                    { "CodigoVariable", codigoVariable },
                    { "Ocurrencia", (i + 1).ToString() },
                    { "TotalOcurrencias", matches.Count.ToString() },
                    { "ContextoSeccion", contextoSeccion },
                    { "ValorFinal", valorFinal ?? "null" }
                });
        }
        
        return html;
    }
    
    /// <summary>
    /// Detecta la sección de una variable en una posición específica del HTML
    /// </summary>
    private static string DetectarSeccionVariableEnPosicion(string html, string codigoVariable, int indiceVariable)
    {
        // Buscar contexto alrededor de esta posición específica
        var inicioContexto = Math.Max(0, indiceVariable - 300);
        var finContexto = Math.Min(html.Length, indiceVariable + codigoVariable.Length + 300);
        var contexto = html.Substring(inicioContexto, finContexto - inicioContexto).ToLowerInvariant();
        
        var codigoBase = codigoVariable.Trim('[', ']', '@').Trim();
        
        // Buscar específicamente "Nombre del solicitante:" antes de la variable (columna izquierda)
        // Buscar también variantes como "nombre del solicitante" sin los dos puntos
        var indiceSolicitante = contexto.IndexOf("nombre del solicitante", StringComparison.OrdinalIgnoreCase);
        if (indiceSolicitante < 0)
            indiceSolicitante = contexto.IndexOf("nombre solicitante", StringComparison.OrdinalIgnoreCase);
        
        var indiceAsegurado = contexto.IndexOf("nombre asegurado", StringComparison.OrdinalIgnoreCase);
        if (indiceAsegurado < 0)
            indiceAsegurado = contexto.IndexOf("nombre del asegurado", StringComparison.OrdinalIgnoreCase);
        
        var indiceVariableEnContexto = indiceVariable - inicioContexto;
        
        // Si encontramos ambos, determinar cuál está más cerca de la variable
        // También verificar que el índice encontrado esté ANTES de la variable
        if (indiceSolicitante >= 0 && indiceAsegurado >= 0)
        {
            var distanciaSolicitante = indiceVariableEnContexto - indiceSolicitante;
            var distanciaAsegurado = indiceVariableEnContexto - indiceAsegurado;
            
            // Solo considerar si están antes de la variable (distancia positiva)
            if (distanciaSolicitante > 0 && distanciaAsegurado > 0)
            {
                // El que esté más cerca es el correcto
                if (distanciaSolicitante < distanciaAsegurado)
                    return "solicitante";
                else
                    return "asegurado_principal";
            }
            else if (distanciaSolicitante > 0)
            {
                return "solicitante";
            }
            else if (distanciaAsegurado > 0)
            {
                return "asegurado_principal";
            }
        }
        
        // Si solo encontramos "Nombre del solicitante" ANTES de la variable, mapear a solicitante
        if (indiceSolicitante >= 0)
        {
            var distanciaSolicitante = indiceVariableEnContexto - indiceSolicitante;
            if (distanciaSolicitante > 0 && distanciaSolicitante < 200) // Está antes y cerca
            {
                return "solicitante";
            }
        }
        
        // Si solo encontramos "Nombre asegurado" ANTES de la variable, mapear a asegurado
        if (indiceAsegurado >= 0)
        {
            var distanciaAsegurado = indiceVariableEnContexto - indiceAsegurado;
            if (distanciaAsegurado > 0 && distanciaAsegurado < 200) // Está antes y cerca
            {
                return "asegurado_principal";
            }
        }
        
        // Para otras variables en esta sección, verificar si están en la columna derecha (asegurado)
        if (contexto.Contains("ciudad:") || contexto.Contains("teléfono/celular:") || contexto.Contains("telefono/celular:"))
        {
            var indiceCiudad = contexto.IndexOf("ciudad:", StringComparison.OrdinalIgnoreCase);
            var indiceTelefono = contexto.IndexOf("teléfono/celular:", StringComparison.OrdinalIgnoreCase);
            if (indiceTelefono < 0)
                indiceTelefono = contexto.IndexOf("telefono/celular:", StringComparison.OrdinalIgnoreCase);
            
            if ((indiceCiudad >= 0 && indiceVariableEnContexto > indiceCiudad) ||
                (indiceTelefono >= 0 && indiceVariableEnContexto > indiceTelefono))
            {
                return "asegurado_principal";
            }
        }
        
        // Si la variable contiene "asegurado" en su nombre, mapear a asegurado
        if (codigoBase.Contains("asegurado", StringComparison.OrdinalIgnoreCase))
        {
            return "asegurado_principal";
        }
        
        // Por defecto, usar datos del solicitante
        return "solicitante";
    }

    private static string ProcesarValorVariable(string codigoVariable, string? valor)
    {
        var valorFinal = valor ?? string.Empty;

        if (EsVariableCoberturas(codigoVariable) && !string.IsNullOrWhiteSpace(valorFinal))
        {
            valorFinal = ExtraerFilasTablaCoberturas(valorFinal);
        }

        return valorFinal;
    }

    private static bool EsVariableCoberturas(string codigoVariable)
    {
        var codigoLimpio = codigoVariable.Trim('[', ']');
        return codigoLimpio.Equals("@prmCoberturas", StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Detecta en qué sección del certificado está una variable basándose en el contexto HTML
    /// </summary>
    private static string DetectarSeccionVariable(string html, string codigoVariable)
    {
        // Buscar la variable con diferentes formatos posibles
        var codigoBase = codigoVariable.Trim('[', ']', '@').Trim();
        var patronBusqueda = $@"\[\s*@?\s*{Regex.Escape(codigoBase)}\s*\]";
        var regexBusqueda = new Regex(patronBusqueda, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
        var match = regexBusqueda.Match(html);
        
        if (!match.Success)
        {
            // Intentar buscar sin corchetes
            var patronSinCorchetes = $@"@?\s*{Regex.Escape(codigoBase)}(?=\s|>|</|$|[^a-zA-Z0-9])";
            var regexSinCorchetes = new Regex(patronSinCorchetes, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
            match = regexSinCorchetes.Match(html);
        }
        
        if (!match.Success)
            return "desconocida";
        
        var indiceVariable = match.Index;
        
        // Buscar contexto antes y después de la variable (300 caracteres en cada dirección para mejor detección)
        var inicioContexto = Math.Max(0, indiceVariable - 300);
        var finContexto = Math.Min(html.Length, indiceVariable + match.Length + 300);
        var contexto = html.Substring(inicioContexto, finContexto - inicioContexto).ToLowerInvariant();
        
        // Detectar secciones clave - buscar patrones más específicos primero
        // Buscar "DATOS DEL INMUEBLE ASEGURADO" - para bienes, el inmueble está asegurado a nombre del asegurado
        if (contexto.Contains("datos del inmueble asegurado") || 
            contexto.Contains("inmueble asegurado"))
        {
            return "asegurado_principal";
        }
        
        // Buscar "INFORMACIÓN GENERAL DE LA PÓLIZA" - puede contener datos del solicitante y asegurado
        // IMPORTANTE: Esta sección tiene dos columnas - izquierda (solicitante) y derecha (asegurado)
        if (contexto.Contains("información general de la póliza") || 
            contexto.Contains("informacion general de la poliza"))
        {
            // Buscar específicamente "Nombre del solicitante:" antes de la variable (columna izquierda)
            var indiceSolicitante = contexto.IndexOf("nombre del solicitante", StringComparison.OrdinalIgnoreCase);
            var indiceAsegurado = contexto.IndexOf("nombre asegurado", StringComparison.OrdinalIgnoreCase);
            var indiceVariableEnContexto = indiceVariable - inicioContexto;
            
            // Si encontramos ambos, determinar cuál está más cerca de la variable
            if (indiceSolicitante >= 0 && indiceAsegurado >= 0)
            {
                var distanciaSolicitante = Math.Abs(indiceVariableEnContexto - indiceSolicitante);
                var distanciaAsegurado = Math.Abs(indiceVariableEnContexto - indiceAsegurado);
                
                if (distanciaSolicitante < distanciaAsegurado)
                    return "solicitante";
                else
                    return "asegurado_principal";
            }
            
            // Si solo encontramos "Nombre del solicitante", mapear a solicitante
            if (indiceSolicitante >= 0 && (indiceAsegurado < 0 || indiceSolicitante < indiceAsegurado))
            {
                return "solicitante";
            }
            
            // Si solo encontramos "Nombre asegurado", mapear a asegurado
            if (indiceAsegurado >= 0)
            {
                return "asegurado_principal";
            }
            
            // Para otras variables en esta sección, verificar si están en la columna derecha (asegurado)
            // Las variables en la columna derecha suelen estar después de "Nombre asegurado:", "Ciudad:", "Teléfono/celular:"
            if (contexto.Contains("ciudad:") || contexto.Contains("teléfono/celular:") || contexto.Contains("telefono/celular:"))
            {
                // Verificar si la variable está después de estas etiquetas (columna derecha = asegurado)
                var indiceCiudad = contexto.IndexOf("ciudad:", StringComparison.OrdinalIgnoreCase);
                var indiceTelefono = contexto.IndexOf("teléfono/celular:", StringComparison.OrdinalIgnoreCase);
                if (indiceTelefono < 0)
                    indiceTelefono = contexto.IndexOf("telefono/celular:", StringComparison.OrdinalIgnoreCase);
                
                if ((indiceCiudad >= 0 && indiceVariableEnContexto > indiceCiudad) ||
                    (indiceTelefono >= 0 && indiceVariableEnContexto > indiceTelefono))
                {
                    return "asegurado_principal";
                }
            }
            
            // Si la variable contiene "asegurado" en su nombre, mapear a asegurado
            if (codigoBase.Contains("asegurado", StringComparison.OrdinalIgnoreCase))
            {
                return "asegurado_principal";
            }
            
            // Si contiene "solicitante" en su nombre, mapear a solicitante
            if (codigoBase.Contains("solicitante", StringComparison.OrdinalIgnoreCase))
            {
                return "solicitante";
            }
            
            // Por defecto en información general, si no hay contexto específico, usar datos del solicitante
            return "solicitante";
        }
        
        // Buscar "DATOS DEL ASEGURADO PRINCIPAL" o "DATOS DEL ASEGURADO" antes de la variable
        if (contexto.Contains("datos del asegurado principal") || 
            contexto.Contains("asegurado principal") ||
            (contexto.Contains("datos del asegurado") && !contexto.Contains("solicitante")))
        {
            return "asegurado_principal";
        }
        
        // Buscar "DATOS DEL SOLICITANTE" o "SOLICITANTE" antes de la variable
        if (contexto.Contains("datos del solicitante") || 
            contexto.Contains("solicitante") ||
            (contexto.Contains("contratante") && !contexto.Contains("asegurado")))
        {
            return "solicitante";
        }
        
        // Buscar "TITULAR" pero solo si no está en contexto de asegurado
        if (contexto.Contains("titular") && !contexto.Contains("asegurado"))
        {
            return "titular";
        }
        
        // Si la variable tiene sufijo "Asegurado" o "AseguradoPrincipal", mapear a asegurado
        if (codigoBase.Contains("asegurado", StringComparison.OrdinalIgnoreCase))
        {
            return "asegurado_principal";
        }
        
        // Si la variable tiene sufijo "Titular" o "Solicitante", mapear según corresponda
        if (codigoBase.Contains("titular", StringComparison.OrdinalIgnoreCase))
        {
            return "titular";
        }
        
        if (codigoBase.Contains("solicitante", StringComparison.OrdinalIgnoreCase))
        {
            return "solicitante";
        }
        
        return "desconocida";
    }
    
    private string ObtenerValorDeRequestConContexto(string codigoVariable, GenerarCertificadoRequest datos, string contextoSeccion)
    {
        // Si contratante == titular (idTipoCliente != 2), usar los mismos datos en ambas secciones
        // Si contratante ≠ titular (idTipoCliente == 2), diferenciar según la sección
        bool contratanteDiferenteTitular = datos.idTipoCliente == 2;
        bool tieneDatosAsegurado = !string.IsNullOrWhiteSpace(datos.AseguradoNombresCompletos) || 
                                   (!string.IsNullOrWhiteSpace(datos.NumeroIdentificacion2) && 
                                    datos.NumeroIdentificacion2 != datos.NumeroIdentificacion);
        
        // IMPORTANTE: El contexto tiene prioridad sobre el nombre de la variable
        // Si estamos en la sección del solicitante, usar datos del solicitante (incluso para @prmAsegurado)
        // Si estamos en la sección del asegurado, usar datos del asegurado
        
        var codigoLimpio = codigoVariable.Trim('[', ']', '@').ToLowerInvariant();
        bool esVariableAsegurado = codigoLimpio.Contains("asegurado") || codigoLimpio == "prmruc";
        
        // Determinar si debemos mapear al asegurado:
        // 1. Si estamos explícitamente en la sección del asegurado Y hay datos de asegurado
        // 2. Si NO estamos en la sección del solicitante Y la variable es específica de asegurado Y hay datos de asegurado
        bool debeMapearAsegurado = false;
        
        if (contextoSeccion == "asegurado_principal" && tieneDatosAsegurado)
        {
            // Estamos en la sección del asegurado, mapear al asegurado
            debeMapearAsegurado = true;
        }
        else if (contextoSeccion == "solicitante")
        {
            // Estamos en la sección del solicitante, NO mapear al asegurado (usar datos del solicitante)
            debeMapearAsegurado = false;
        }
        else if (contextoSeccion != "solicitante" && esVariableAsegurado && tieneDatosAsegurado)
        {
            // No estamos en la sección del solicitante, la variable es de asegurado y hay datos
            debeMapearAsegurado = true;
        }
        
        _loggerEventGrid.Debug(
            "Determinando mapeo de variable",
            new Dictionary<string, string>
            {
                { "CodigoVariable", codigoVariable },
                { "ContextoSeccion", contextoSeccion },
                { "EsVariableAsegurado", esVariableAsegurado.ToString() },
                { "TieneDatosAsegurado", tieneDatosAsegurado.ToString() },
                { "DebeMapearAsegurado", debeMapearAsegurado.ToString() }
            });
        
        return ObtenerValorDeRequest(codigoVariable, datos, debeMapearAsegurado);
    }
    
    private string ObtenerValorDeRequest(string codigoVariable, GenerarCertificadoRequest datos, bool forzarMapeoAsegurado = false)
    {
        var codigoLimpio = codigoVariable.Trim('[', ']', '@').ToLowerInvariant();
        bool esVariableAsegurado = codigoLimpio.Contains("nombre") || codigoLimpio.Contains("apellido") || 
                                   codigoLimpio.Contains("identificacion") || 
                                   (codigoLimpio.Contains("fecha") && codigoLimpio.Contains("nacimiento"));
        
        // Mapeos especiales primero (early return) - pasar contexto de sección
        var valorEspecial = ObtenerValorVariableEspecial(codigoVariable, datos, forzarMapeoAsegurado);
        if (valorEspecial != null)
        {
            _loggerEventGrid.Debug(
                "Valor obtenido desde mapeo especial",
                new Dictionary<string, string>
                {
                    { "CodigoVariable", codigoVariable },
                    { "CodigoLimpio", codigoLimpio },
                    { "ValorEspecial", valorEspecial },
                    { "ForzarMapeoAsegurado", forzarMapeoAsegurado.ToString() }
                });
            return valorEspecial;
        }

        // Mapeo dinámico por reflexión (usar contexto de sección)
        var valorReflexion = ObtenerValorPorReflexion(codigoVariable, datos, forzarMapeoAsegurado);
        
        _loggerEventGrid.Debug(
            "Valor obtenido desde reflexión",
            new Dictionary<string, string>
            {
                { "CodigoVariable", codigoVariable },
                { "CodigoLimpio", codigoLimpio },
                { "ValorReflexion", valorReflexion ?? "null" },
                { "ForzarMapeoAsegurado", forzarMapeoAsegurado.ToString() }
            });
        
        return valorReflexion;
    }

    private string? ObtenerValorVariableEspecial(string codigoVariable, GenerarCertificadoRequest datos, bool forzarMapeoAsegurado = false)
    {
        var codigoLimpio = codigoVariable.Trim('[', ']', '@').ToLowerInvariant();
        
        // Variables con sufijos "Titular" y "Asegurado" - deben procesarse primero
        // Variables con "Titular" → datos del contratante (solicitante)
        // Variables con "Asegurado" → datos del titular (asegurado)
        var valorConSufijo = ObtenerValorVariableConSufijoTitularOAsegurado(codigoVariable, codigoLimpio, datos);
        if (valorConSufijo != null)
            return valorConSufijo;
        
        // Variables de plan (prmC1-C4, prmE1-E4, prmEC1-EC4) se manejan en ReemplazarVariablesEspeciales
        // pero también las buscamos aquí por si acaso
        var valorPlan = ObtenerValorVariablePlan(codigoLimpio, datos);
        if (valorPlan != null)
            return valorPlan;
        
        // MAPEOS EXPLÍCITOS CRÍTICOS (evitar confusión por reflexión)
        // Pasar contexto de sección para mapeo correcto
        return ObtenerValorIdentificacion(codigoLimpio, datos, forzarMapeoAsegurado)
            ?? ObtenerValorVariableSistema(codigoVariable, datos)
            ?? ObtenerValorSolicitante(codigoLimpio, datos, forzarMapeoAsegurado)
            ?? ObtenerValorAsegurado(codigoLimpio, datos, forzarMapeoAsegurado);
    }

    /// <summary>
    /// Obtiene el valor de variables con sufijos "Titular" o "Asegurado"
    /// Variables con "Titular" → datos del contratante (solicitante)
    /// Variables con "Asegurado" → datos del titular (asegurado)
    /// </summary>
    private static string? ObtenerValorVariableConSufijoTitularOAsegurado(
        string codigoVariableOriginal, 
        string codigoLimpio, 
        GenerarCertificadoRequest datos)
    {
        // Buscar sufijos "titular" o "asegurado" (case insensitive)
        // Buscar en cualquier posición, no solo al final, para manejar casos como "prmNombresTitular"
        var codigoLower = codigoLimpio.ToLowerInvariant();
        
        int indiceTitular = codigoLower.LastIndexOf("titular", StringComparison.OrdinalIgnoreCase);
        int indiceAsegurado = codigoLower.LastIndexOf("asegurado", StringComparison.OrdinalIgnoreCase);
        
        bool esTitular = indiceTitular >= 0 && (indiceTitular + "titular".Length == codigoLower.Length || 
                                                 indiceTitular + "titular".Length < codigoLower.Length && 
                                                 !char.IsLetterOrDigit(codigoLower[indiceTitular + "titular".Length]));
        bool esAsegurado = indiceAsegurado >= 0 && (indiceAsegurado + "asegurado".Length == codigoLower.Length || 
                                                     indiceAsegurado + "asegurado".Length < codigoLower.Length && 
                                                     !char.IsLetterOrDigit(codigoLower[indiceAsegurado + "asegurado".Length]));
        
        // Si ambos están presentes, priorizar "asegurado" sobre "titular"
        if (esAsegurado && esTitular && indiceAsegurado > indiceTitular)
        {
            esTitular = false;
        }
        
        if (!esTitular && !esAsegurado)
            return null;
        
        // Extraer el nombre base de la variable (sin el sufijo)
        string nombreBase;
        if (esTitular)
        {
            nombreBase = codigoLimpio.Substring(0, indiceTitular).Trim();
        }
        else // esAsegurado
        {
            nombreBase = codigoLimpio.Substring(0, indiceAsegurado).Trim();
        }
        
        // Mapear según el sufijo
        if (esTitular)
        {
            // Variables con "Titular" → datos del contratante (solicitante)
            return MapearVariableBaseASolicitante(nombreBase, datos);
        }
        else // esAsegurado
        {
            // Variables con "Asegurado" → datos del titular (asegurado)
            return MapearVariableBaseAAsegurado(nombreBase, datos);
        }
    }
    
    /// <summary>
    /// Mapea una variable base a los datos del solicitante (contratante)
    /// </summary>
    private static string MapearVariableBaseASolicitante(string nombreBase, GenerarCertificadoRequest datos)
    {
        // Normalizar nombre base para comparación
        var nombreNormalizado = nombreBase.ToLowerInvariant();
        
        // Mapeos específicos primero (más específicos primero)
        if (nombreNormalizado == "prmsolonombres" || nombreNormalizado == "solonombres")
            return datos.SoloNombres ?? string.Empty;
        
        if (nombreNormalizado == "prmsoloapellidos" || nombreNormalizado == "soloapellidos")
            return datos.SoloApellidos ?? string.Empty;
        
        // Mapeos comunes
        if (nombreNormalizado.Contains("nombre") || nombreNormalizado.Contains("nombrescompletos") || nombreNormalizado.Contains("nombrecompleto"))
            return datos.NombresCompletos ?? string.Empty;
        
        if (nombreNormalizado.Contains("apellido"))
            return datos.SoloApellidos ?? string.Empty;
        
        // IMPORTANTE: Verificar "tipoidentificacion" ANTES de "identificacion" 
        // porque "tipoidentificacion" contiene "identificacion" y causaría un mapeo incorrecto
        if (nombreNormalizado.Contains("tipoidentificacion"))
        {
            // Manejar tipoidentificacion2 específicamente
            if (nombreNormalizado.Contains("tipoidentificacion2") || nombreNormalizado.EndsWith("2"))
                return datos.TipoIdentificacion2 ?? datos.TipoIdentificacion ?? string.Empty;
            return datos.TipoIdentificacion ?? datos.TipoIdentificacion2 ?? string.Empty;
        }
        
        if (nombreNormalizado.Contains("identificacion") || nombreNormalizado.Contains("numeroidentificacion") || nombreNormalizado.Contains("cedula"))
            return datos.NumeroIdentificacion ?? string.Empty;
        
        if (nombreNormalizado.Contains("fecha") && nombreNormalizado.Contains("nacimiento"))
            return datos.FechaNacimiento?.ToString("dd/MM/yyyy") ?? string.Empty;
        
        if (nombreNormalizado.Contains("direccion"))
            return datos.SolicitanteDireccion ?? string.Empty;
        
        if (nombreNormalizado.Contains("email") || nombreNormalizado.Contains("correo"))
            return datos.SolicitanteEmail ?? string.Empty;
        
        if (nombreNormalizado.Contains("tipocuenta") || nombreNormalizado.Contains("tipocuenta"))
            return LimpiarTipoCuenta(datos.TipoCuenta ?? string.Empty);
        
        // Si no hay mapeo específico, intentar con reflexión usando NombresCompletos como fallback
        return datos.NombresCompletos ?? string.Empty;
    }
    
    /// <summary>
    /// Mapea una variable base a los datos del asegurado (titular)
    /// </summary>
    private static string MapearVariableBaseAAsegurado(string nombreBase, GenerarCertificadoRequest datos)
    {
        // Normalizar nombre base para comparación
        var nombreNormalizado = nombreBase.ToLowerInvariant();
        
        // Mapeos específicos primero (más específicos primero)
        if (nombreNormalizado == "prmsolonombres" || nombreNormalizado == "solonombres")
        {
            // Extraer solo nombres desde AseguradoNombresCompletos
            if (!string.IsNullOrWhiteSpace(datos.AseguradoNombresCompletos))
            {
                var partes = datos.AseguradoNombresCompletos.Split(' ', StringSplitOptions.RemoveEmptyEntries);
                if (partes.Length > 0)
                {
                    var mitad = Math.Max(1, partes.Length / 2);
                    return string.Join(" ", partes.Take(mitad));
                }
            }
            return string.Empty;
        }
        
        if (nombreNormalizado == "prmsoloapellidos" || nombreNormalizado == "soloapellidos")
        {
            // Extraer solo apellidos desde AseguradoNombresCompletos
            if (!string.IsNullOrWhiteSpace(datos.AseguradoNombresCompletos))
            {
                var partes = datos.AseguradoNombresCompletos.Split(' ', StringSplitOptions.RemoveEmptyEntries);
                if (partes.Length > 1)
                {
                    return string.Join(" ", partes.Skip(Math.Max(1, partes.Length / 2)));
                }
            }
            return string.Empty;
        }
        
        // Mapeos comunes
        if (nombreNormalizado.Contains("nombre") || nombreNormalizado.Contains("nombrescompletos") || nombreNormalizado.Contains("nombrecompleto"))
            return datos.AseguradoNombresCompletos ?? string.Empty;
        
        // Extraer nombres y apellidos del asegurado si están disponibles
        if (nombreNormalizado.Contains("apellido"))
        {
            // Intentar extraer apellidos desde AseguradoNombresCompletos
            if (!string.IsNullOrWhiteSpace(datos.AseguradoNombresCompletos))
            {
                var partes = datos.AseguradoNombresCompletos.Split(' ', StringSplitOptions.RemoveEmptyEntries);
                if (partes.Length > 1)
                {
                    // Asumir que los últimos elementos son apellidos
                    return string.Join(" ", partes.Skip(Math.Max(1, partes.Length / 2)));
                }
            }
            return string.Empty;
        }
        
        // IMPORTANTE: Verificar "tipoidentificacion" ANTES de "identificacion" 
        // porque "tipoidentificacion" contiene "identificacion" y causaría un mapeo incorrecto
        if (nombreNormalizado.Contains("tipoidentificacion"))
        {
            // Manejar tipoidentificacion2 específicamente
            if (nombreNormalizado.Contains("tipoidentificacion2") || nombreNormalizado.EndsWith("2"))
                return datos.TipoIdentificacion2 ?? datos.TipoIdentificacion ?? string.Empty;
            return datos.TipoIdentificacion2 ?? datos.TipoIdentificacion ?? string.Empty;
        }
        
        if (nombreNormalizado.Contains("identificacion") || nombreNormalizado.Contains("numeroidentificacion") || nombreNormalizado.Contains("cedula"))
            return datos.NumeroIdentificacion2 ?? datos.NumeroIdentificacion ?? string.Empty;
        
        if (nombreNormalizado.Contains("fecha") && nombreNormalizado.Contains("nacimiento"))
        {
            // Para fecha de nacimiento del asegurado, usar FechaNacimiento del request
            // Si contratante != titular, puede que necesitemos obtenerla desde otra fuente
            // Por ahora usar FechaNacimiento disponible
            return datos.FechaNacimiento?.ToString("dd/MM/yyyy") ?? string.Empty;
        }
        
        if (nombreNormalizado.Contains("email") || nombreNormalizado.Contains("correo"))
            return datos.AseguradoEmail ?? string.Empty;
        
        if (nombreNormalizado.Contains("telefono") || nombreNormalizado.Contains("tel"))
            return datos.AseguradoTelefono ?? string.Empty;
        
        if (nombreNormalizado.Contains("ciudad"))
            return datos.AseguradoCiudad ?? string.Empty;
        
        if (nombreNormalizado.Contains("tipocuenta") || nombreNormalizado.Contains("tipocuenta"))
            return LimpiarTipoCuenta(datos.TipoCuenta ?? string.Empty);
        
        // Si no hay mapeo específico, intentar con AseguradoNombresCompletos como fallback
        return datos.AseguradoNombresCompletos ?? string.Empty;
    }

    /// <summary>
    /// Obtiene el valor de las variables de plan (prmC1-C4, prmE1-E4, prmEC1-EC4)
    /// Estas variables se marcan con "X" en ReemplazarVariablesEspeciales, pero también las buscamos aquí
    /// </summary>
    private static string? ObtenerValorVariablePlan(string codigoLimpio, GenerarCertificadoRequest datos)
    {
        // Las variables de plan se procesan en ReemplazarVariablesEspeciales
        // Este método está aquí por si alguna variable no se procesó correctamente
        // Retornamos null para que se procese en ReemplazarVariablesEspeciales
        if (codigoLimpio.StartsWith("prmc") || codigoLimpio.StartsWith("prme") || codigoLimpio.StartsWith("prmec"))
        {
            // Estas variables se manejan en ReemplazarVariablesEspeciales
            return null;
        }

        return null;
    }

    private static string? ObtenerValorIdentificacion(string codigoLimpio, GenerarCertificadoRequest datos, bool forzarMapeoAsegurado = false)
    {
        // Solo mapear al asegurado si estamos explícitamente en su sección
        bool tieneDatosAsegurado = !string.IsNullOrWhiteSpace(datos.AseguradoNombresCompletos) || 
                                   (!string.IsNullOrWhiteSpace(datos.NumeroIdentificacion2) && 
                                    datos.NumeroIdentificacion2 != datos.NumeroIdentificacion);
        
        if (codigoLimpio == "prmidentificacion" || codigoLimpio == "prmnumeroidentificacion" || codigoLimpio == "prmruc")
        {
            // Solo mapear al asegurado si estamos en su sección
            if (forzarMapeoAsegurado && tieneDatosAsegurado)
            {
                // Usar NumeroIdentificacion2 que contiene los datos del titular cuando contratante ≠ titular
                if (!string.IsNullOrWhiteSpace(datos.NumeroIdentificacion2))
                    return datos.NumeroIdentificacion2;
                return string.Empty;
            }
            return datos.NumeroIdentificacion ?? string.Empty;
        }
        
        if (codigoLimpio == "prmtipoidentificacion")
        {
            // Solo mapear al asegurado si estamos en su sección
            if (forzarMapeoAsegurado && tieneDatosAsegurado)
            {
                // Usar TipoIdentificacion2 que contiene el tipo del titular cuando contratante ≠ titular
                if (!string.IsNullOrWhiteSpace(datos.TipoIdentificacion2))
                    return datos.TipoIdentificacion2;
                return datos.TipoIdentificacion ?? string.Empty;
            }
            return datos.TipoIdentificacion ?? string.Empty;
        }
        
        if (codigoLimpio == "prmtipoidentificacion2")
            return datos.TipoIdentificacion2 ?? datos.TipoIdentificacion ?? string.Empty;
        
        if (codigoLimpio == "prmnumeroidentificacion2" || codigoLimpio == "prmidentificacion2")
            return datos.NumeroIdentificacion2 ?? datos.NumeroIdentificacion ?? string.Empty;

        return null;
    }

    private string? ObtenerValorVariableSistema(string codigoVariable, GenerarCertificadoRequest datos)
    {
        if (EsVariableDirectorio(codigoVariable))
            return _servicioImagenes.ObtenerUrlBaseCdn();

        if (EsVariableCoberturas(codigoVariable))
            return datos.HtmlCoberturas ?? string.Empty;

        if (EsVariableTipoCuenta(codigoVariable))
            return LimpiarTipoCuenta(datos.TipoCuenta ?? string.Empty);

        if (EsVariableNumeroCuenta(codigoVariable))
            return datos.NumeroCuenta ?? string.Empty;

        if (EsVariableFecha(codigoVariable))
            return DateTime.Now.ToString("dd/MM/yyyy");

        if (EsVariablePlan(codigoVariable))
            return datos.NombrePlan ?? string.Empty;

        return null;
    }

    private static string? ObtenerValorSolicitante(string codigoLimpio, GenerarCertificadoRequest datos, bool forzarMapeoAsegurado = false)
    {
        // Solo mapear al asegurado si estamos explícitamente en su sección
        // Si estamos en la sección del solicitante, siempre usar datos del contratante
        bool tieneDatosAsegurado = !string.IsNullOrWhiteSpace(datos.AseguradoNombresCompletos) || 
                                   (!string.IsNullOrWhiteSpace(datos.NumeroIdentificacion2) && 
                                    datos.NumeroIdentificacion2 != datos.NumeroIdentificacion);
        
        if (codigoLimpio == "prmnombres" || codigoLimpio == "prmnombrescompletos" || codigoLimpio == "prmnombre" || codigoLimpio == "prmsolicitante")
        {
            // Solo mapear al asegurado si estamos en su sección
            if (forzarMapeoAsegurado && tieneDatosAsegurado)
            {
                if (!string.IsNullOrWhiteSpace(datos.AseguradoNombresCompletos))
                    return datos.AseguradoNombresCompletos;
                return string.Empty;
            }
            return datos.NombresCompletos ?? string.Empty;
        }
        
        // Mapear apellidos al asegurado solo si estamos en su sección
        if (codigoLimpio == "prmapellidos" || codigoLimpio == "prmsoloapellidos")
        {
            if (forzarMapeoAsegurado && tieneDatosAsegurado)
            {
                if (!string.IsNullOrWhiteSpace(datos.AseguradoNombresCompletos))
                {
                    var partes = datos.AseguradoNombresCompletos.Split(' ', StringSplitOptions.RemoveEmptyEntries);
                    if (partes.Length > 1)
                    {
                        return string.Join(" ", partes.Skip(Math.Max(1, partes.Length / 2)));
                    }
                }
                return string.Empty;
            }
            return datos.SoloApellidos ?? string.Empty;
        }
        
        // Mapear solo nombres al asegurado solo si estamos en su sección
        if (codigoLimpio == "prmsolonombres")
        {
            if (forzarMapeoAsegurado && tieneDatosAsegurado)
            {
                if (!string.IsNullOrWhiteSpace(datos.AseguradoNombresCompletos))
                {
                    var partes = datos.AseguradoNombresCompletos.Split(' ', StringSplitOptions.RemoveEmptyEntries);
                    if (partes.Length > 0)
                    {
                        var mitad = Math.Max(1, partes.Length / 2);
                        return string.Join(" ", partes.Take(mitad));
                    }
                }
                return string.Empty;
            }
            return datos.SoloNombres ?? string.Empty;
        }
        
        if (codigoLimpio == "prmdireccion" || codigoLimpio == "prmdireccion1" || codigoLimpio == "prmdireccionempresa" || codigoLimpio == "prmdireccionsolicitante")
            return datos.SolicitanteDireccion ?? string.Empty;
        
        // Email del solicitante (contratante) - variables específicas
        if (codigoLimpio == "prmemailsolicitante" || codigoLimpio == "prmcorreosolicitante" || codigoLimpio == "prmcorreoelectronicosolicitante")
            return datos.SolicitanteEmail ?? string.Empty;
        
        // RUC (número de identificación para empresas) - mapear igual que identificación
        if (codigoLimpio == "prmrucempresa")
        {
            // Para bienes, usar el número de identificación del contratante (empresa)
            return datos.NumeroIdentificacion ?? string.Empty;
        }

        return null;
    }

    private static string? ObtenerValorAsegurado(string codigoLimpio, GenerarCertificadoRequest datos, bool forzarMapeoAsegurado = false)
    {
        bool contratanteDiferenteTitular = datos.idTipoCliente == 2;
        bool tieneDatosAsegurado = !string.IsNullOrWhiteSpace(datos.AseguradoNombresCompletos);
        
        if (codigoLimpio == "prmasegurado" || codigoLimpio == "prmaseguradonombres" || codigoLimpio == "prmaseguradonombrescompletos")
        {
            // IMPORTANTE: @prmAsegurado puede aparecer en dos contextos:
            // 1. Después de "Nombre del solicitante:" → usar datos del solicitante (NombresCompletos)
            // 2. Después de "Nombre asegurado:" → usar datos del asegurado (AseguradoNombresCompletos o NombresCompletos)
            
            // Si estamos forzando mapeo al asegurado (estamos en la sección del asegurado)
            if (forzarMapeoAsegurado)
            {
                // Si hay datos específicos del asegurado, usarlos
                if (tieneDatosAsegurado && !string.IsNullOrWhiteSpace(datos.AseguradoNombresCompletos))
                    return datos.AseguradoNombresCompletos;
                // Si contratante == titular, usar los mismos datos
                if (!contratanteDiferenteTitular)
                    return datos.NombresCompletos ?? string.Empty;
                // Si contratante != titular pero no hay datos de asegurado, usar datos del titular
                return datos.NombresCompletos ?? string.Empty;
            }
            
            // Si NO estamos forzando mapeo al asegurado (estamos en la sección del solicitante)
            // Esto significa que @prmAsegurado aparece después de "Nombre del solicitante:"
            // Usar datos del solicitante/contratante
            return datos.NombresCompletos ?? string.Empty;
        }
        
        // Email del asegurado (representante legal) - prmemail sigue siendo para asegurado
        if (codigoLimpio == "prmemail" || codigoLimpio == "prmemailasegurado" || codigoLimpio == "prmcorreoasegurado")
        {
            // Si hay datos específicos del asegurado y forzarMapeoAsegurado es true, usar AseguradoEmail
            if (forzarMapeoAsegurado && !string.IsNullOrWhiteSpace(datos.AseguradoEmail))
                return datos.AseguradoEmail;
            // Si contratante == titular, usar el mismo email
            if (!contratanteDiferenteTitular)
                return datos.SolicitanteEmail ?? string.Empty;
            // Si contratante != titular, usar AseguradoEmail
            return datos.AseguradoEmail ?? datos.SolicitanteEmail ?? string.Empty;
        }
        
        if (codigoLimpio == "prmtelefono" || codigoLimpio == "prmtelcontacto" || codigoLimpio == "prmtelefonoasegurado")
        {
            // Si estamos forzando mapeo al asegurado, usar AseguradoTelefono
            if (forzarMapeoAsegurado)
            {
                if (!string.IsNullOrWhiteSpace(datos.AseguradoTelefono))
                    return datos.AseguradoTelefono;
                // Si no hay teléfono del asegurado, retornar vacío
                return string.Empty;
            }
            
            // Si hay teléfono del asegurado disponible, usarlo (puede estar en la sección del asegurado)
            if (!string.IsNullOrWhiteSpace(datos.AseguradoTelefono))
                return datos.AseguradoTelefono;
            
            // Si no hay datos específicos del asegurado, retornar vacío
            return string.Empty;
        }
        
        if (codigoLimpio == "prmciudad" || codigoLimpio == "prmciudadasegurado")
        {
            // Si estamos forzando mapeo al asegurado, usar AseguradoCiudad
            if (forzarMapeoAsegurado)
            {
                if (!string.IsNullOrWhiteSpace(datos.AseguradoCiudad))
                    return datos.AseguradoCiudad;
                // Si no hay ciudad del asegurado pero hay datos del solicitante, intentar obtener ciudad desde otra fuente
                // Por ahora retornar vacío si no hay datos específicos del asegurado
                return string.Empty;
            }
            
            // Si hay ciudad del asegurado disponible, usarla (puede estar en la sección del asegurado)
            if (!string.IsNullOrWhiteSpace(datos.AseguradoCiudad))
                return datos.AseguradoCiudad;
            
            // Si no hay datos específicos del asegurado, retornar vacío
            return string.Empty;
        }
        
        // RUC del asegurado (para bienes, el RUC es del representante legal/asegurado)
        if (codigoLimpio == "prmruc")
        {
            // Si hay datos de asegurado y forzarMapeoAsegurado es true, usar NumeroIdentificacion2
            if (forzarMapeoAsegurado && !string.IsNullOrWhiteSpace(datos.NumeroIdentificacion2))
                return datos.NumeroIdentificacion2;
            // Si contratante == titular, usar el mismo número de identificación
            if (!contratanteDiferenteTitular)
                return datos.NumeroIdentificacion ?? string.Empty;
            // Si contratante != titular, usar NumeroIdentificacion2 que es del titular/asegurado
            return datos.NumeroIdentificacion2 ?? datos.NumeroIdentificacion ?? string.Empty;
        }

        return null;
    }

    private static bool EsVariableDirectorio(string codigo)
    {
        var codigoLimpio = codigo.Trim('[', ']');
        return codigoLimpio.Equals("@directorio", StringComparison.OrdinalIgnoreCase);
    }

    private static bool EsVariableTipoCuenta(string codigo)
    {
        var codigoLimpio = codigo.Trim('[', ']', '@').ToLowerInvariant();
        // Detectar variables como @prmTipoCuenta, @prmTipoCuentaTitular, @prmTipoCuentaAsegurado, etc.
        return codigoLimpio.Contains("tipocuenta");
    }

    private static bool EsVariableNumeroCuenta(string codigo)
    {
        var codigoLimpio = codigo.Trim('[', ']');
        return codigoLimpio.Equals("@prmNCuenta", StringComparison.OrdinalIgnoreCase);
    }

    private static bool EsVariableFecha(string codigo)
    {
        var codigoLimpio = codigo.Trim('[', ']');
        return codigoLimpio.Equals("@prmFecha", StringComparison.OrdinalIgnoreCase);
    }

    private static bool EsVariablePlan(string codigo)
    {
        var codigoLimpio = codigo.Trim('[', ']');
        return codigoLimpio.Equals("@prmPlan", StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Convierte el valor de TipoCuenta a descripción completa
    /// Ejemplos: "CUENTA 1" → "CUENTA AHORROS", "CUENTA 2" → "CUENTA CORRIENTE", 
    /// "AHORROS" → "CUENTA AHORROS", "CORRIENTE" → "CUENTA CORRIENTE",
    /// "TARJETA 13" → "TARJETA MASTER CARD", "TARJETA 14" → "TARJETA VISA"
    /// </summary>
    private static string LimpiarTipoCuenta(string tipoCuenta)
    {
        if (string.IsNullOrWhiteSpace(tipoCuenta))
            return string.Empty;

        var tipoNormalizado = tipoCuenta.Trim().ToUpperInvariant();

        // Mapeo de account_type_id a nombres según catálogo de Affinity
        var mapeoTiposCuenta = new Dictionary<string, string>
        {
            // CUENTA (account_type_category_id = 1) - Formato con número
            { "CUENTA 1", "CUENTA AHORROS" },
            { "CUENTA 2", "CUENTA CORRIENTE" },
            { "CUENTA 17", "CUENTA DIGITAL" },
            // CUENTA - Solo tipo sin prefijo
            { "AHORROS", "CUENTA AHORROS" },
            { "CORRIENTE", "CUENTA CORRIENTE" },
            { "DIGITAL", "CUENTA DIGITAL" },
            // TARJETA (account_type_category_id = 2) - Formato con número
            { "TARJETA 13", "TARJETA MASTER CARD" },
            { "TARJETA 14", "TARJETA VISA" },
            // TARJETA - Solo tipo sin prefijo
            { "MASTER CARD", "TARJETA MASTER CARD" },
            { "MASTERCARD", "TARJETA MASTER CARD" },
            { "VISA", "TARJETA VISA" }
        };

        // Buscar coincidencia exacta primero
        if (mapeoTiposCuenta.TryGetValue(tipoNormalizado, out var descripcionCompleta))
        {
            return descripcionCompleta;
        }

        // Si no hay coincidencia exacta, intentar extraer categoría y número
        var match = PatronTipoCuentaConNumero().Match(tipoNormalizado);
        if (match.Success)
        {
            var categoria = match.Groups["categoria"].Value;
            var numeroStr = match.Groups["numero"].Value;

            // Mapeo por categoría y número
            var clave = $"{categoria} {numeroStr}";
            if (mapeoTiposCuenta.TryGetValue(clave, out descripcionCompleta))
            {
                return descripcionCompleta;
            }

            // Si no está en el mapeo pero tiene formato válido, mantener la categoría
            // y agregar el número como descripción genérica
            return tipoNormalizado;
        }

        // Si solo viene "CUENTA" sin número, retornar "CUENTA" (no podemos determinar el tipo)
        if (tipoNormalizado == "CUENTA")
        {
            return "CUENTA";
        }

        // Si solo viene "TARJETA" sin número, retornar "TARJETA" (no podemos determinar el tipo)
        if (tipoNormalizado == "TARJETA")
        {
            return "TARJETA";
        }

        // Si no coincide con ningún patrón conocido, limpiar números y espacios múltiples
        var tipoLimpio = PatronNumeros().Replace(tipoCuenta, "").Trim();
        tipoLimpio = PatronEspaciosMultiples().Replace(tipoLimpio, " ");
        
        // Si después de limpiar queda solo "CUENTA" o "TARJETA", retornarlo tal cual
        var tipoLimpioNormalizado = tipoLimpio.ToUpperInvariant();
        if (tipoLimpioNormalizado == "CUENTA" || tipoLimpioNormalizado == "TARJETA")
        {
            return tipoLimpioNormalizado;
        }
        
        return tipoLimpio;
    }

    [GeneratedRegex(@"\d+", RegexOptions.None, matchTimeoutMilliseconds: 1000)]
    private static partial Regex PatronNumeros();

    [GeneratedRegex(@"\s+", RegexOptions.None, matchTimeoutMilliseconds: 1000)]
    private static partial Regex PatronEspaciosMultiples();

    [GeneratedRegex(@"^(?<categoria>CUENTA|TARJETA)\s+(?<numero>\d+)$", RegexOptions.IgnoreCase, matchTimeoutMilliseconds: 1000)]
    private static partial Regex PatronTipoCuentaConNumero();


    private static string ObtenerValorPorReflexion(string codigoVariable, GenerarCertificadoRequest datos, bool forzarMapeoAsegurado = false)
    {
        try
        {
            var nombreLimpio = LimpiarNombreVariable(codigoVariable);
            
            // Solo mapear al asegurado si:
            // 1. Estamos en la sección "DATOS DEL ASEGURADO PRINCIPAL" (forzarMapeoAsegurado = true)
            // 2. O si contratante ≠ titular y hay datos de asegurado (comportamiento legacy para compatibilidad)
            bool contratanteDiferenteTitular = datos.idTipoCliente == 2;
            bool tieneDatosAsegurado = !string.IsNullOrWhiteSpace(datos.AseguradoNombresCompletos) || 
                                       (!string.IsNullOrWhiteSpace(datos.NumeroIdentificacion2) && 
                                        datos.NumeroIdentificacion2 != datos.NumeroIdentificacion);
            
            // Solo aplicar mapeo al asegurado si estamos explícitamente en su sección
            // Si forzarMapeoAsegurado es false, usar datos del contratante (comportamiento normal)
            var nombreLimpioLower = nombreLimpio.ToLowerInvariant();
            
            if (forzarMapeoAsegurado && tieneDatosAsegurado)
            {
                // Para nombres completos, usar AseguradoNombresCompletos
                if ((nombreLimpioLower.Contains("nombrescompletos") || nombreLimpioLower.Contains("nombrecompleto") || 
                     nombreLimpioLower == "nombres" || nombreLimpioLower == "nombre") &&
                    !nombreLimpioLower.Contains("solicitante"))
                {
                    if (!string.IsNullOrWhiteSpace(datos.AseguradoNombresCompletos))
                        return datos.AseguradoNombresCompletos;
                    return string.Empty;
                }
                
                // Para apellidos, intentar extraer desde AseguradoNombresCompletos
                if (nombreLimpioLower.Contains("apellido"))
                {
                    if (!string.IsNullOrWhiteSpace(datos.AseguradoNombresCompletos))
                    {
                        var partes = datos.AseguradoNombresCompletos.Split(' ', StringSplitOptions.RemoveEmptyEntries);
                        if (partes.Length > 1)
                        {
                            // Asumir que los últimos elementos son apellidos
                            return string.Join(" ", partes.Skip(Math.Max(1, partes.Length / 2)));
                        }
                    }
                    return string.Empty;
                }
                
                // Para nombres (sin apellidos), extraer desde AseguradoNombresCompletos
                if (nombreLimpioLower.Contains("solonombres") || (nombreLimpioLower.Contains("nombres") && !nombreLimpioLower.Contains("completos")))
                {
                    if (!string.IsNullOrWhiteSpace(datos.AseguradoNombresCompletos))
                    {
                        var partes = datos.AseguradoNombresCompletos.Split(' ', StringSplitOptions.RemoveEmptyEntries);
                        if (partes.Length > 0)
                        {
                            // Asumir que el primer elemento o la primera mitad son nombres
                            var mitad = Math.Max(1, partes.Length / 2);
                            return string.Join(" ", partes.Take(mitad));
                        }
                    }
                    return string.Empty;
                }
                
                // Para fecha de nacimiento, no tenemos el dato del asegurado en el request
                // Retornar vacío por ahora
                if (nombreLimpioLower.Contains("fecha") && nombreLimpioLower.Contains("nacimiento"))
                {
                    return string.Empty;
                }
            }
            
            // Continuar con búsqueda por reflexión normal (datos del contratante por defecto)
            var propiedades = typeof(GenerarCertificadoRequest).GetProperties(
                System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance);

            // Buscar coincidencia exacta
            var propiedad = BuscarPropiedadExacta(propiedades, nombreLimpio)
                         ?? BuscarPropiedadParcial(propiedades, nombreLimpio)
                         ?? BuscarPropiedadPorPalabras(propiedades, nombreLimpio);

            // Si encontramos la propiedad y estamos en la sección del asegurado, usar sus datos
            if (propiedad != null && forzarMapeoAsegurado && tieneDatosAsegurado)
            {
                var nombrePropiedadLower = propiedad.Name.ToLowerInvariant();
                
                // Si la propiedad es SoloNombres, SoloApellidos o FechaNacimiento, usar datos del asegurado
                if (nombrePropiedadLower == "solonombres" || nombrePropiedadLower == "nombres")
                {
                    if (!string.IsNullOrWhiteSpace(datos.AseguradoNombresCompletos))
                    {
                        var partes = datos.AseguradoNombresCompletos.Split(' ', StringSplitOptions.RemoveEmptyEntries);
                        if (partes.Length > 0)
                        {
                            var mitad = Math.Max(1, partes.Length / 2);
                            return string.Join(" ", partes.Take(mitad));
                        }
                    }
                    return string.Empty;
                }
                
                if (nombrePropiedadLower == "soloapellidos" || nombrePropiedadLower == "apellidos")
                {
                    if (!string.IsNullOrWhiteSpace(datos.AseguradoNombresCompletos))
                    {
                        var partes = datos.AseguradoNombresCompletos.Split(' ', StringSplitOptions.RemoveEmptyEntries);
                        if (partes.Length > 1)
                        {
                            return string.Join(" ", partes.Skip(Math.Max(1, partes.Length / 2)));
                        }
                    }
                    return string.Empty;
                }
                
                if (nombrePropiedadLower == "fechanacimiento")
                {
                    // No tenemos FechaNacimiento del asegurado
                    return string.Empty;
                }
            }

            return propiedad != null ? ObtenerValorPropiedad(propiedad, datos, forzarMapeoAsegurado) : string.Empty;
        }
        catch
        {
            return string.Empty;
        }
    }

    private static string LimpiarNombreVariable(string codigoVariable) =>
        codigoVariable
            .Replace("[", "")
            .Replace("]", "")
            .Replace("@prm", "")
            .Replace("@", "")
            .Trim();

    private static System.Reflection.PropertyInfo? BuscarPropiedadExacta(
        System.Reflection.PropertyInfo[] propiedades,
        string nombre) =>
        propiedades.FirstOrDefault(p => p.Name.Equals(nombre, StringComparison.OrdinalIgnoreCase));

    private static System.Reflection.PropertyInfo? BuscarPropiedadParcial(
        System.Reflection.PropertyInfo[] propiedades,
        string nombre) =>
        propiedades.FirstOrDefault(p =>
            p.Name.Contains(nombre, StringComparison.OrdinalIgnoreCase) ||
            nombre.Contains(p.Name, StringComparison.OrdinalIgnoreCase));

    private static System.Reflection.PropertyInfo? BuscarPropiedadPorPalabras(
        System.Reflection.PropertyInfo[] propiedades,
        string nombre)
    {
        var palabrasVariable = SepararPorMayusculas(nombre);

        return propiedades.FirstOrDefault(p =>
        {
            var palabrasPropiedad = SepararPorMayusculas(p.Name);
            return palabrasPropiedad.Any(pp =>
                palabrasVariable.Any(pv => pp.Equals(pv, StringComparison.OrdinalIgnoreCase)));
        });
    }

    private static string ObtenerValorPropiedad(
        System.Reflection.PropertyInfo propiedad,
        GenerarCertificadoRequest datos,
        bool forzarMapeoAsegurado = false)
    {
        // Solo interceptar propiedades para mapearlas al asegurado si estamos en su sección
        bool tieneDatosAsegurado = !string.IsNullOrWhiteSpace(datos.AseguradoNombresCompletos) || 
                                   (!string.IsNullOrWhiteSpace(datos.NumeroIdentificacion2) && 
                                    datos.NumeroIdentificacion2 != datos.NumeroIdentificacion);
        
        var nombrePropiedadLower = propiedad.Name.ToLowerInvariant();
        
        if (forzarMapeoAsegurado && tieneDatosAsegurado)
        {
            // Interceptar SoloNombres, SoloApellidos, FechaNacimiento para mapearlos al asegurado
            if (nombrePropiedadLower == "solonombres")
            {
                if (!string.IsNullOrWhiteSpace(datos.AseguradoNombresCompletos))
                {
                    var partes = datos.AseguradoNombresCompletos.Split(' ', StringSplitOptions.RemoveEmptyEntries);
                    if (partes.Length > 0)
                    {
                        var mitad = Math.Max(1, partes.Length / 2);
                        return string.Join(" ", partes.Take(mitad));
                    }
                }
                return string.Empty;
            }
            
            if (nombrePropiedadLower == "soloapellidos")
            {
                if (!string.IsNullOrWhiteSpace(datos.AseguradoNombresCompletos))
                {
                    var partes = datos.AseguradoNombresCompletos.Split(' ', StringSplitOptions.RemoveEmptyEntries);
                    if (partes.Length > 1)
                    {
                        return string.Join(" ", partes.Skip(Math.Max(1, partes.Length / 2)));
                    }
                }
                return string.Empty;
            }
            
            if (nombrePropiedadLower == "fechanacimiento")
            {
                // No tenemos FechaNacimiento del asegurado en el request
                return string.Empty;
            }
        }
        
        var valor = propiedad.GetValue(datos);
        if (valor == null)
            return string.Empty;

        // Aplicar LimpiarTipoCuenta si la propiedad es TipoCuenta
        if (nombrePropiedadLower.Contains("tipocuenta"))
        {
            var valorString = valor.ToString() ?? string.Empty;
            return LimpiarTipoCuenta(valorString);
        }

        return valor switch
        {
            DateTime fecha => fecha.ToString("dd/MM/yyyy"),
            decimal numero => numero.ToString("F2"),
            double numero => numero.ToString("F2"),
            float numero => numero.ToString("F2"),
            _ => valor.ToString() ?? string.Empty
        };
    }

    private static List<string> SepararPorMayusculas(string texto)
    {
        if (string.IsNullOrWhiteSpace(texto))
            return new List<string>();

        var palabras = new List<string>();
        var palabraActual = new StringBuilder();

        foreach (var caracter in texto)
        {
            if (char.IsUpper(caracter) && palabraActual.Length > 0)
            {
                palabras.Add(palabraActual.ToString());
                palabraActual.Clear();
            }
            palabraActual.Append(caracter);
        }

        if (palabraActual.Length > 0)
            palabras.Add(palabraActual.ToString());

        return palabras;
    }

    #endregion

    #region Número de Certificado y Marca de Agua

    private const string EstadoPreventa = "PREVENTA";

    /// <summary>
    /// Reemplaza el placeholder del número de certificado en el HTML.
    /// Busca "Nro. de Certificado: __________" y lo reemplaza con el número proporcionado.
    /// </summary>
    private static string ReemplazarNumeroCertificado(string html, string? numeroCertificado)
    {
        if (string.IsNullOrEmpty(html) || string.IsNullOrWhiteSpace(numeroCertificado))
        {
            return html;
        }

        // Patrones posibles del placeholder del número de certificado
        var patrones = new[]
        {
            "Nro. de Certificado: __________",
            "Nro. de Certificado:__________",
            "Nro de Certificado: __________",
            "Nro de Certificado:__________",
            "N° de Certificado: __________",
            "N° de Certificado:__________",
            "No. de Certificado: __________",
            "No. de Certificado:__________"
        };

        var htmlResultado = html;
        foreach (var patron in patrones.Where(p => htmlResultado.Contains(p, StringComparison.OrdinalIgnoreCase)))
        {
            htmlResultado = htmlResultado.Replace(
                patron, 
                $"Nro. de Certificado: {numeroCertificado}", 
                StringComparison.OrdinalIgnoreCase);
        }

        return htmlResultado;
    }

    /// <summary>
    /// Agrega una marca de agua al HTML si el estado de la venta es diferente de PREVENTA.
    /// La marca de agua se posiciona en el centro de cada página.
    /// Solo los certificados con estado PREVENTA NO llevan marca de agua.
    /// </summary>
    private static string AgregarMarcaAguaSiEsPreventa(string html, string? estadoVentaCodigo, string urlMarcaAgua)
    {
        if (string.IsNullOrEmpty(html))
        {
            return html;
        }

        // Si el estado ES "PREVENTA", NO agregar marca de agua
        if (!string.IsNullOrWhiteSpace(estadoVentaCodigo) && 
            estadoVentaCodigo.Equals(EstadoPreventa, StringComparison.OrdinalIgnoreCase))
        {
            return html;
        }

        // Si el estado es diferente de PREVENTA (o no viene), agregar marca de agua
        // Si no hay URL de marca de agua configurada, no agregar nada
        if (string.IsNullOrWhiteSpace(urlMarcaAgua))
        {
            return html;
        }

        // CSS para la marca de agua centrada en cada página (detrás del contenido)
        var cssMarcaAgua = $@"
<style>
.marca-agua-preventa {{
    position: fixed;
    top: 50%;
    left: 50%;
    transform: translate(-50%, -50%);
    opacity: 0.3;
    z-index: -1;
    pointer-events: none;
    width: 400px;
    height: auto;
}}
body {{
    position: relative;
    z-index: 1;
}}
@media print {{
    .marca-agua-preventa {{
        position: fixed;
        top: 50%;
        left: 50%;
        transform: translate(-50%, -50%);
        opacity: 0.3;
        z-index: -1;
        -webkit-print-color-adjust: exact;
        print-color-adjust: exact;
    }}
    body {{
        position: relative;
        z-index: 1;
    }}
}}
</style>";

        // Elemento HTML de la imagen de marca de agua
        var imgMarcaAgua = $@"<img src=""{urlMarcaAgua}"" class=""marca-agua-preventa"" alt=""PREVENTA"" />";

        // Insertar el CSS después de <head> o al inicio del HTML
        if (html.Contains("<head>", StringComparison.OrdinalIgnoreCase))
        {
            html = html.Replace("<head>", $"<head>{cssMarcaAgua}", StringComparison.OrdinalIgnoreCase);
        }
        else if (html.Contains("<html>", StringComparison.OrdinalIgnoreCase))
        {
            html = html.Replace("<html>", $"<html><head>{cssMarcaAgua}</head>", StringComparison.OrdinalIgnoreCase);
        }
        else
        {
            // Si no hay estructura HTML estándar, agregar al inicio
            html = cssMarcaAgua + html;
        }

        // Insertar la imagen después de <body> o al final
        if (html.Contains("<body", StringComparison.OrdinalIgnoreCase))
        {
            var indexBodyCierre = html.IndexOf('>', html.IndexOf("<body", StringComparison.OrdinalIgnoreCase));
            if (indexBodyCierre > 0)
            {
                html = html.Insert(indexBodyCierre + 1, imgMarcaAgua);
            }
        }
        else
        {
            // Si no hay <body>, agregar al final
            html += imgMarcaAgua;
        }

        return html;
    }

    #endregion

    #region Variables Especiales y Limpieza

    private string ReemplazarVariablesEspeciales(string html, GenerarCertificadoRequest datos)
    {
        if (string.IsNullOrEmpty(html))
            return html;

        _loggerEventGrid.Info(
            "Iniciando ReemplazarVariablesEspeciales",
            new Dictionary<string, string>
            {
                { "NombrePlan", datos.NombrePlan ?? "null" },
                { "IdPlan", datos.idPlan.ToString() },
                { "IdTipoCliente", datos.idTipoCliente.ToString() }
            });

        // [@directorio] → URL base del CDN
        var baseUrl = _servicioImagenes.ObtenerUrlBaseCdn();
        if (!string.IsNullOrWhiteSpace(baseUrl))
        {
            html = AplicarReemplazoBidireccional(html, "[@directorio]", baseUrl);
        }

        // [@prmFecha] → Fecha actual automática (SIEMPRE se reemplaza)
        var fechaActual = DateTime.Now.ToString("dd/MM/yyyy");
        html = AplicarReemplazoBidireccional(html, "[@prmFecha]", fechaActual);

        // [@prmTipoIdentificacion2] → Versión corta del tipo de identificación
        var tipoId2 = datos.TipoIdentificacion2 ?? datos.TipoIdentificacion ?? string.Empty;
        // Usar método de reemplazo bidireccional para mantener consistencia
        html = AplicarReemplazoBidireccional(html, "[@prmTipoIdentificacion2]", tipoId2);

        // [@prmTipoCuenta] → Tipo de cuenta con descripción completa (CUENTA AHORROS, CUENTA CORRIENTE, etc.)
        var tipoCuentaLimpio = LimpiarTipoCuenta(datos.TipoCuenta ?? string.Empty);
        html = AplicarReemplazoBidireccional(html, "[@prmTipoCuenta]", tipoCuentaLimpio);

        // Marcar variables de plan (prmC1-C4, prmE1-E4, prmEC1-EC4) con "X" según el plan seleccionado
        html = MarcarVariablesPlan(html, datos);

        return html;
    }

    /// <summary>
    /// Marca las variables de plan con "X" según el plan seleccionado
    /// Variables: @prmC1-C4 (Contenidos Plan A-D), @prmE1-E4 (Estructura Plan A-D), @prmEC1-EC4 (Estructura+Contenidos Plan A-D)
    /// </summary>
    private string MarcarVariablesPlan(string html, GenerarCertificadoRequest datos)
    {
        if (string.IsNullOrWhiteSpace(datos.NombrePlan))
        {
            _loggerEventGrid.Debug("MarcarVariablesPlan: NombrePlan está vacío, no se pueden marcar variables de plan");
            return html;
        }

        var nombrePlan = datos.NombrePlan.Trim().ToUpperInvariant();
        _loggerEventGrid.Info(
            "MarcarVariablesPlan: Iniciando procesamiento",
            new Dictionary<string, string>
            {
                { "NombrePlan", nombrePlan },
                { "NombrePlanLength", nombrePlan.Length.ToString() }
            });
        
        // Determinar qué plan (A, B, C, D) basándose en el nombre
        // Buscar patrones como "PLAN A", "PLAN B", "OPCIÓN A", "OPCION A", "OPCIÓN 1" (Plan A), etc.
        char? planLetra = null;
        
        // Buscar "PLAN A", "OPCIÓN A", "OPCION A", "OPCIÓN 1", "OPCION 1", o que termine en " A" o " 1"
        // También buscar solo "A" al final o después de espacios
        if (nombrePlan.Contains("PLAN A") || nombrePlan.Contains("OPCIÓN A") || nombrePlan.Contains("OPCION A") || 
            nombrePlan.Contains("OPCIÓN 1") || nombrePlan.Contains("OPCION 1") || 
            nombrePlan.EndsWith(" A") || nombrePlan.EndsWith(" 1") || nombrePlan.EndsWith(" PLAN A") ||
            nombrePlan.EndsWith("A") && !nombrePlan.EndsWith("LA") && !nombrePlan.EndsWith("DA") ||
            Regex.IsMatch(nombrePlan, @"\bA\b") && !nombrePlan.Contains("PLAN B") && !nombrePlan.Contains("PLAN C") && !nombrePlan.Contains("PLAN D"))
        {
            planLetra = 'A';
        }
        else if (nombrePlan.Contains("PLAN B") || nombrePlan.Contains("OPCIÓN B") || nombrePlan.Contains("OPCION B") || 
                 nombrePlan.Contains("OPCIÓN 2") || nombrePlan.Contains("OPCION 2") || 
                 nombrePlan.EndsWith(" B") || nombrePlan.EndsWith(" 2") || nombrePlan.EndsWith(" PLAN B") ||
                 nombrePlan.EndsWith("B") && !nombrePlan.EndsWith("LAB") ||
                 Regex.IsMatch(nombrePlan, @"\bB\b"))
        {
            planLetra = 'B';
        }
        else if (nombrePlan.Contains("PLAN C") || nombrePlan.Contains("OPCIÓN C") || nombrePlan.Contains("OPCION C") || 
                 nombrePlan.Contains("OPCIÓN 3") || nombrePlan.Contains("OPCION 3") || 
                 nombrePlan.EndsWith(" C") || nombrePlan.EndsWith(" 3") || nombrePlan.EndsWith(" PLAN C") ||
                 nombrePlan.EndsWith("C") ||
                 Regex.IsMatch(nombrePlan, @"\bC\b"))
        {
            planLetra = 'C';
        }
        else if (nombrePlan.Contains("PLAN D") || nombrePlan.Contains("OPCIÓN D") || nombrePlan.Contains("OPCION D") || 
                 nombrePlan.Contains("OPCIÓN 4") || nombrePlan.Contains("OPCION 4") || 
                 nombrePlan.EndsWith(" D") || nombrePlan.EndsWith(" 4") || nombrePlan.EndsWith(" PLAN D") ||
                 nombrePlan.EndsWith("D") ||
                 Regex.IsMatch(nombrePlan, @"\bD\b"))
        {
            planLetra = 'D';
        }

        if (!planLetra.HasValue)
        {
            _loggerEventGrid.Warning(
                "MarcarVariablesPlan: No se pudo determinar el plan",
                new Dictionary<string, string>
                {
                    { "NombrePlan", nombrePlan },
                    { "NombrePlanLength", nombrePlan.Length.ToString() }
                });
            return html; // No se pudo determinar el plan
        }

        _loggerEventGrid.Info(
            "MarcarVariablesPlan: Plan detectado",
            new Dictionary<string, string>
            {
                { "NombrePlan", nombrePlan },
                { "PlanLetra", planLetra.Value.ToString() },
                { "IsContentCovered", datos.IsContentCovered?.ToString() ?? "null" },
                { "IsStructureCovered", datos.IsStructureCovered?.ToString() ?? "null" }
            });

        // Determinar tipo de cobertura basándose en las propiedades del catálogo (más confiable)
        // Si tenemos las propiedades del catálogo, usarlas directamente
        bool esContenidos = false;
        bool esEstructura = false;
        
        if (datos.IsContentCovered.HasValue || datos.IsStructureCovered.HasValue)
        {
            // Usar propiedades del catálogo (más confiable)
            esContenidos = datos.IsContentCovered == true;
            esEstructura = datos.IsStructureCovered == true;
            
            _loggerEventGrid.Info(
                "MarcarVariablesPlan: Usando propiedades del catálogo",
                new Dictionary<string, string>
                {
                    { "IsContentCovered", esContenidos.ToString() },
                    { "IsStructureCovered", esEstructura.ToString() }
                });
        }
        else
        {
            // Fallback: determinar tipo de cobertura basándose en el nombre del plan
            // Buscar palabras clave: "CONTENIDOS", "ESTRUCTURA", "EDIFICACIÓN", "CONSTRUCCIÓN", "+", "Y"
            esContenidos = nombrePlan.Contains("CONTENIDO") || nombrePlan.Contains("CONTENIDOS") || nombrePlan.Contains("CONTENID");
            esEstructura = nombrePlan.Contains("ESTRUCTURA") || nombrePlan.Contains("EDIFICACIÓN") || nombrePlan.Contains("EDIFICACION") || 
                           nombrePlan.Contains("CONSTRUCCIÓN") || nombrePlan.Contains("CONSTRUCCION") || nombrePlan.Contains("EDIFICAC");
            
            _loggerEventGrid.Info(
                "MarcarVariablesPlan: Usando detección por nombre del plan (fallback)",
                new Dictionary<string, string>
                {
                    { "EsContenidos", esContenidos.ToString() },
                    { "EsEstructura", esEstructura.ToString() }
                });
        }
        
        // Verificar si tiene ambos tipos (estructura + contenidos o contenidos + estructura)
        bool tieneAmbos = esContenidos && esEstructura;
        
        int indicePlan = planLetra.Value - 'A'; // A=0, B=1, C=2, D=3

        // Limpiar todas las variables de plan primero (ponerlas vacías)
        // Intentar con ambos formatos: [@prmC1] y @prmC1
        for (int i = 1; i <= 4; i++)
        {
            html = AplicarReemplazoBidireccional(html, $"[@prmC{i}]", string.Empty);
            html = AplicarReemplazoBidireccional(html, $"@prmC{i}", string.Empty);
            html = AplicarReemplazoBidireccional(html, $"[@prmE{i}]", string.Empty);
            html = AplicarReemplazoBidireccional(html, $"@prmE{i}", string.Empty);
            html = AplicarReemplazoBidireccional(html, $"[@prmEC{i}]", string.Empty);
            html = AplicarReemplazoBidireccional(html, $"@prmEC{i}", string.Empty);
        }

        // Marcar la variable correspondiente con "X"
        // Intentar con ambos formatos: [@prmC1] y @prmC1
        string variableMarcada = string.Empty;
        if (tieneAmbos || (esContenidos && esEstructura))
        {
            // Estructura + Contenidos
            variableMarcada = $"@prmEC{indicePlan + 1}";
            html = AplicarReemplazoBidireccional(html, $"[{variableMarcada}]", "X");
            html = AplicarReemplazoBidireccional(html, variableMarcada, "X");
            _loggerEventGrid.Info(
                "MarcarVariablesPlan: Marcando variable (Estructura + Contenidos)",
                new Dictionary<string, string>
                {
                    { "VariableMarcada", variableMarcada },
                    { "PlanLetra", planLetra.Value.ToString() }
                });
        }
        else if (esContenidos && !esEstructura)
        {
            // Solo Contenidos
            variableMarcada = $"@prmC{indicePlan + 1}";
            html = AplicarReemplazoBidireccional(html, $"[{variableMarcada}]", "X");
            html = AplicarReemplazoBidireccional(html, variableMarcada, "X");
            _loggerEventGrid.Info(
                "MarcarVariablesPlan: Marcando variable (Solo Contenidos)",
                new Dictionary<string, string>
                {
                    { "VariableMarcada", variableMarcada },
                    { "PlanLetra", planLetra.Value.ToString() }
                });
        }
        else if (esEstructura && !esContenidos)
        {
            // Solo Estructura
            variableMarcada = $"@prmE{indicePlan + 1}";
            html = AplicarReemplazoBidireccional(html, $"[{variableMarcada}]", "X");
            html = AplicarReemplazoBidireccional(html, variableMarcada, "X");
            _loggerEventGrid.Info(
                "MarcarVariablesPlan: Marcando variable (Solo Estructura)",
                new Dictionary<string, string>
                {
                    { "VariableMarcada", variableMarcada },
                    { "PlanLetra", planLetra.Value.ToString() }
                });
        }
        else
        {
            // Si no se puede determinar, intentar inferir desde el contexto
            // Por defecto, si tiene "EDIFICACIÓN" o "CONSTRUCCIÓN", es Estructura
            if (nombrePlan.Contains("EDIFICACIÓN") || nombrePlan.Contains("EDIFICACION") || 
                nombrePlan.Contains("CONSTRUCCIÓN") || nombrePlan.Contains("CONSTRUCCION"))
            {
                variableMarcada = $"@prmE{indicePlan + 1}";
                html = AplicarReemplazoBidireccional(html, $"[{variableMarcada}]", "X");
                html = AplicarReemplazoBidireccional(html, variableMarcada, "X");
                _loggerEventGrid.Info(
                    "MarcarVariablesPlan: Marcando variable (Inferido: Estructura por contexto)",
                    new Dictionary<string, string>
                    {
                        { "VariableMarcada", variableMarcada },
                        { "PlanLetra", planLetra.Value.ToString() }
                    });
            }
            else
            {
                // Por defecto, asumir Contenidos
                variableMarcada = $"@prmC{indicePlan + 1}";
                html = AplicarReemplazoBidireccional(html, $"[{variableMarcada}]", "X");
                html = AplicarReemplazoBidireccional(html, variableMarcada, "X");
                _loggerEventGrid.Info(
                    "MarcarVariablesPlan: Marcando variable (Por defecto: Contenidos)",
                    new Dictionary<string, string>
                    {
                        { "VariableMarcada", variableMarcada },
                        { "PlanLetra", planLetra.Value.ToString() }
                    });
            }
        }

        return html;
    }

    private static string LimpiarHtml(string html)
    {
        if (string.IsNullOrEmpty(html))
            return html;

        var htmlLimpio = html
            .Replace("\\r\\n", "\n")
            .Replace("\\r", "\n")
            .Replace("\\n", "\n")
            .Replace("\\t", "\t")
            .Replace("\\\"", "\"")
            .Replace("\\'", "'");

        htmlLimpio = LimpiarSaltosLineaRegex().Replace(htmlLimpio, "\n\n");

        return htmlLimpio.Trim();
    }

    /// <summary>
    /// Limpia variables no reemplazadas que quedaron con corchetes.
    /// Busca patrones como [TEXTO] donde TEXTO contiene palabras comunes de variables (Titular, Asegurado, etc.)
    /// y los elimina para evitar que aparezcan en el certificado final.
    /// Solo elimina si el contenido parece ser una variable no reemplazada (no empieza con @ y contiene sufijos conocidos).
    /// </summary>
    private static string LimpiarVariablesNoReemplazadas(string html)
    {
        if (string.IsNullOrEmpty(html))
            return html;

        // Patrón para encontrar corchetes con contenido que parece una variable no reemplazada
        // Busca [CONTENIDO] donde CONTENIDO:
        // - NO empieza con @ (que sería una variable válida del catálogo)
        // - Contiene palabras clave como Titular o Asegurado al final
        // - Puede contener texto antes del sufijo (ej: [MARÍA RICAURTETitular])
        var patron = @"\[([^@\[\]]*(?:Titular|Asegurado|Titular2|Asegurado2)[^\[\]]*)\]";
        
        try
        {
            var htmlLimpio = Regex.Replace(
                html, 
                patron, 
                string.Empty, 
                RegexOptions.IgnoreCase | RegexOptions.Multiline);
            
            return htmlLimpio;
        }
        catch
        {
            // Si hay error en el regex, retornar el HTML original
            return html;
        }
    }

    /// <summary>
    /// Elimina corchetes alrededor de valores reemplazados que quedaron después del reemplazo de variables.
    /// Busca patrones como [VALOR] donde VALOR no es una variable del catálogo (no empieza con @prm o @directorio)
    /// y elimina los corchetes, dejando solo el valor.
    /// Ejemplo: [MARÍA RICAURTE] → MARÍA RICAURTE
    /// No elimina corchetes de variables del catálogo que aún no se han reemplazado (como [@prmX] o [@directorio]).
    /// </summary>
    private static string EliminarCorchetesValoresReemplazados(string html)
    {
        if (string.IsNullOrEmpty(html))
            return html;

        try
        {
            // Patrón para encontrar corchetes con contenido que NO es una variable del catálogo
            // Busca [CONTENIDO] donde CONTENIDO:
            // - NO empieza con @ (que sería una variable válida del catálogo como @prmX o @directorio)
            // - Puede contener texto, números, espacios, caracteres especiales, etc.
            // Usamos un lookahead negativo para evitar reemplazar dentro de atributos HTML como src="[@directorio]/imagen.png"
            
            // Patrón que busca [CONTENIDO] donde CONTENIDO no empieza con @
            // Excluye casos donde el corchete está dentro de atributos HTML (src="...", href="...", etc.)
            var patron = @"\[([^@\[\]]+?)\](?![^<]*[""']\s*>)";
            
            var htmlLimpio = Regex.Replace(
                html,
                patron,
                match =>
                {
                    var contenido = match.Groups[1].Value;
                    // Verificar que no sea una variable del catálogo que quedó sin reemplazar
                    // (por si acaso hay alguna variable que empiece con algo que no sea @)
                    if (contenido.TrimStart().StartsWith("prm", StringComparison.OrdinalIgnoreCase) ||
                        contenido.TrimStart().StartsWith("directorio", StringComparison.OrdinalIgnoreCase))
                    {
                        // Es una variable del catálogo, mantener los corchetes
                        return match.Value;
                    }
                    // Es un valor reemplazado, eliminar los corchetes
                    return contenido;
                },
                RegexOptions.IgnoreCase | RegexOptions.Multiline);
            
            return htmlLimpio;
        }
        catch
        {
            // Si hay error en el regex, retornar el HTML original
            return html;
        }
    }

    [GeneratedRegex(@"\n{3,}", RegexOptions.Multiline, matchTimeoutMilliseconds: 1000)]
    private static partial Regex LimpiarSaltosLineaRegex();

    [GeneratedRegex(@"<thead[^>]*>.*?</thead>", RegexOptions.Singleline | RegexOptions.IgnoreCase, matchTimeoutMilliseconds: 1000)]
    private static partial Regex EliminarTheadRegex();

    [GeneratedRegex(@"width:\s*15px", RegexOptions.IgnoreCase, matchTimeoutMilliseconds: 1000)]
    private static partial Regex Width15PxRegex();

    [GeneratedRegex(@"width:\s*25px", RegexOptions.IgnoreCase, matchTimeoutMilliseconds: 1000)]
    private static partial Regex Width25PxRegex();

    [GeneratedRegex(@"width:\s*24px", RegexOptions.IgnoreCase, matchTimeoutMilliseconds: 1000)]
    private static partial Regex Width24PxRegex();

    [GeneratedRegex(@"width:\s*13px", RegexOptions.IgnoreCase, matchTimeoutMilliseconds: 1000)]
    private static partial Regex Width13PxRegex();

    [GeneratedRegex(@"<tbody[^>]*>(.*?)</tbody>", RegexOptions.Singleline | RegexOptions.IgnoreCase, matchTimeoutMilliseconds: 1000)]
    private static partial Regex TbodyRegex();

    [GeneratedRegex(@"<tr[^>]*>.*?</tr>", RegexOptions.Singleline | RegexOptions.IgnoreCase, matchTimeoutMilliseconds: 1000)]
    private static partial Regex TrRegex();

    [GeneratedRegex(@"(<table[^>]*>[\s\S]*?Seguros\s+Atlántida[\s\S]*?Asegurado[\s\S]*?</table>)", RegexOptions.IgnoreCase, matchTimeoutMilliseconds: 1000)]
    private static partial Regex TablaFirmasRegex();

    private static string AplicarReemplazoBidireccional(string html, string codigoVariable, string valorFinal, ILoggerPort? logger = null)
    {
        var htmlOriginal = html;
        
        // Normalizar el código de variable: remover espacios y normalizar formato
        var codigoNormalizado = codigoVariable.Trim();
        
        // Extraer el código base sin corchetes ni @
        var codigoBase = codigoNormalizado.TrimStart('[').TrimEnd(']').TrimStart('@').Trim();
        
        // Normalizar valorFinal - si es null, convertir a string vacío para permitir reemplazo
        var valorParaReemplazar = valorFinal ?? string.Empty;
        
        // Si el valor está vacío, loguear pero aún así intentar reemplazar (para limpiar variables vacías)
        if (string.IsNullOrWhiteSpace(valorParaReemplazar))
        {
            // Verificar si la variable existe en el HTML
            var patronBusqueda = $@"\[\s*@?\s*{Regex.Escape(codigoBase)}\s*\]|@?\s*{Regex.Escape(codigoBase)}(?=\s|>|</|$|[^a-zA-Z0-9])";
            var regexBusqueda = new Regex(patronBusqueda, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
            if (regexBusqueda.IsMatch(html) && logger != null)
            {
                logger.Debug(
                    "Variable encontrada en HTML con valor vacío - se reemplazará con cadena vacía",
                    new Dictionary<string, string>
                    {
                        { "CodigoVariable", codigoVariable },
                        { "CodigoBase", codigoBase }
                    });
            }
        }
        
        // Generar todas las variantes posibles del código de variable
        var variantes = new List<string>();
        
        // Variante 1: Formato exacto tal como viene
        variantes.Add(codigoNormalizado);
        
        // Variante 2: Con corchetes [@prmX] o [prmX]
        if (!codigoNormalizado.StartsWith('[') || !codigoNormalizado.EndsWith(']'))
        {
            variantes.Add($"[{codigoNormalizado}]");
            // También agregar con @ si no lo tiene
            if (!codigoNormalizado.Contains('@'))
            {
                variantes.Add($"[@{codigoNormalizado}]");
            }
        }
        
        // Variante 3: Sin corchetes @prmX o prmX
        if (codigoNormalizado.StartsWith('[') && codigoNormalizado.EndsWith(']'))
        {
            var sinCorchetes = codigoNormalizado.TrimStart('[').TrimEnd(']');
            variantes.Add(sinCorchetes);
            // Si no tiene @, agregar versión con @
            if (!sinCorchetes.StartsWith('@'))
            {
                variantes.Add($"@{sinCorchetes}");
            }
        }
        
        // Variante 4: Sin @ al inicio pero con corchetes [prmX]
        if (codigoNormalizado.Contains('@'))
        {
            var sinArroba = codigoNormalizado.Replace("@", "").Trim();
            if (!string.IsNullOrEmpty(sinArroba))
            {
                if (!variantes.Contains(sinArroba))
                    variantes.Add(sinArroba);
                if (!sinArroba.StartsWith('['))
                {
                    if (!variantes.Contains($"[{sinArroba}]"))
                        variantes.Add($"[{sinArroba}]");
                }
            }
        }
        
        // Variante 5: Con espacios alrededor: [ @prmX ], [ prmX ], etc.
        if (codigoNormalizado.StartsWith('[') && codigoNormalizado.EndsWith(']'))
        {
            var contenido = codigoNormalizado.TrimStart('[').TrimEnd(']');
            variantes.Add($"[ {contenido} ]");
            variantes.Add($"[{contenido} ]");
            variantes.Add($"[ {contenido}]");
        }
        else
        {
            variantes.Add($"[ {codigoNormalizado} ]");
            variantes.Add($"[{codigoNormalizado} ]");
            variantes.Add($"[ {codigoNormalizado}]");
        }
        
        // Variante 6: Solo el código base sin nada
        variantes.Add(codigoBase);
        variantes.Add($"[{codigoBase}]");
        variantes.Add($"@{codigoBase}");
        variantes.Add($"[@{codigoBase}]");
        
        // PRIMERO: Intentar reemplazo directo con el código exacto del catálogo (más rápido y preciso)
        // Esto maneja casos donde el formato coincide exactamente
        if (html.Contains(codigoNormalizado, StringComparison.OrdinalIgnoreCase))
        {
            html = html.Replace(codigoNormalizado, valorParaReemplazar, StringComparison.OrdinalIgnoreCase);
            if (html != htmlOriginal)
            {
                if (logger != null)
                {
                    logger.Debug(
                        "Variable reemplazada con formato exacto del catálogo",
                        new Dictionary<string, string>
                        {
                            { "CodigoVariable", codigoVariable },
                            { "CodigoNormalizado", codigoNormalizado },
                            { "ValorReemplazado", valorParaReemplazar }
                        });
                }
                return html;
            }
        }
        
        // SEGUNDO: Aplicar reemplazo para cada variante usando expresiones regulares (case-insensitive)
        // IMPORTANTE: Procesar de más específico a menos específico (orden inverso por longitud)
        foreach (var variante in variantes.Distinct().OrderByDescending(v => v.Length))
        {
            // Escapar caracteres especiales para regex
            var varianteEscapada = Regex.Escape(variante);
            var regexVariante = new Regex(varianteEscapada, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
            
            if (regexVariante.IsMatch(html))
            {
                var htmlAntesVariante = html;
                html = regexVariante.Replace(html, valorParaReemplazar);
                // Si se hizo el reemplazo, salir del bucle para evitar reemplazos múltiples
                if (html != htmlAntesVariante)
                {
                    if (logger != null)
                    {
                        logger.Debug(
                            "Variable reemplazada con variante",
                            new Dictionary<string, string>
                            {
                                { "CodigoVariable", codigoVariable },
                                { "Variante", variante },
                                { "ValorReemplazado", valorParaReemplazar }
                            });
                    }
                    break;
                }
            }
        }
        
        // TERCERO: Si aún no se reemplazó, intentar con expresión regular más flexible para buscar variantes con espacios opcionales
        if (html == htmlOriginal)
        {
            // Patrón más flexible que busca el código base con cualquier combinación de corchetes, @ y espacios
            // Ejemplos que debe encontrar: [@prmX], [ @prmX ], [prmX], @prmX, prmX, [ prmX ], etc.
            // Buscar patrones con corchetes primero: [@prmX], [ @prmX ], [prmX], [ prmX ]
            var patronConCorchetes = $@"\[\s*@?\s*{Regex.Escape(codigoBase)}\s*\]";
            var regexConCorchetes = new Regex(patronConCorchetes, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
            
            if (regexConCorchetes.IsMatch(html))
            {
                html = regexConCorchetes.Replace(html, valorParaReemplazar);
                if (logger != null && html != htmlOriginal)
                {
                    logger.Debug(
                        "Variable reemplazada con patrón flexible (con corchetes)",
                        new Dictionary<string, string>
                        {
                            { "CodigoVariable", codigoVariable },
                            { "CodigoBase", codigoBase },
                            { "ValorReemplazado", valorParaReemplazar }
                        });
                }
            }
            else
            {
                // Si no se encontró con corchetes, buscar sin corchetes pero con límites de palabra
                // Buscar @prmX o prmX pero asegurarse de que no sea parte de otra palabra
                var patronSinCorchetes = $@"@?\s*{Regex.Escape(codigoBase)}(?=\s|>|</|$|[^a-zA-Z0-9])";
                var regexSinCorchetes = new Regex(patronSinCorchetes, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
                
                if (regexSinCorchetes.IsMatch(html))
                {
                    html = regexSinCorchetes.Replace(html, valorParaReemplazar);
                    if (logger != null && html != htmlOriginal)
                    {
                        logger.Debug(
                            "Variable reemplazada con patrón flexible (sin corchetes)",
                            new Dictionary<string, string>
                            {
                                { "CodigoVariable", codigoVariable },
                                { "CodigoBase", codigoBase },
                                { "ValorReemplazado", valorParaReemplazar }
                            });
                    }
                }
            }
        }
        
        // Si no se hizo ningún reemplazo y el HTML original contenía alguna variante, loguear
        if (logger != null && html == htmlOriginal)
        {
            var variantesEncontradas = variantes.Where(v => htmlOriginal.Contains(v, StringComparison.OrdinalIgnoreCase)).ToList();
            if (variantesEncontradas.Any())
            {
                logger.Warning(
                    "No se pudo reemplazar variable aunque existe en HTML",
                    new Dictionary<string, string>
                    {
                        { "CodigoVariable", codigoVariable },
                        { "CodigoBase", codigoBase },
                        { "VariantesEncontradas", string.Join(", ", variantesEncontradas) },
                        { "VariantesIntentadas", string.Join(", ", variantes) },
                        { "ValorFinal", valorFinal ?? "null" },
                        { "ValorFinalLength", (valorFinal?.Length ?? 0).ToString() }
                    });
            }
        }
        
        return html;
    }

    #endregion

    #region Procesamiento de Coberturas

    private static string ConvertirCoberturasAHtml(List<Cobertura> coberturas)
    {
        var sb = new StringBuilder();

        foreach (var cobertura in coberturas)
        {
            sb.Append("<tr>");
            sb.Append($"<td style=\"border: 1px solid #000; padding: 2pt;\">{WebUtility.HtmlEncode(cobertura.Nombre)}</td>");
            sb.Append($"<td style=\"border: 1px solid #000; padding: 2pt; text-align: center;\">{WebUtility.HtmlEncode(cobertura.Limite)}</td>");

            if (!string.IsNullOrWhiteSpace(cobertura.AseguradoCubierto))
            {
                sb.Append($"<td style=\"border: 1px solid #000; padding: 2pt; text-align: center;\">{WebUtility.HtmlEncode(cobertura.AseguradoCubierto)}</td>");
            }

            sb.Append("</tr>");
        }

        return sb.ToString();
    }

    private static string ExtraerFilasTablaCoberturas(string htmlCoberturas)
    {
        if (string.IsNullOrWhiteSpace(htmlCoberturas))
            return string.Empty;

        try
        {
            var htmlLimpio = EliminarThead(htmlCoberturas.Trim());
            return ExtraerFilasDelContenido(htmlLimpio);
                    }
                    catch
                    {
            return htmlCoberturas.Trim();
        }
    }

    private static string EliminarThead(string html) =>
        EliminarTheadRegex().Replace(html, "");

    private static string ExtraerFilasDelContenido(string html)
    {
        // Intentar extraer del tbody primero
        var tbodyMatch = TbodyRegex().Match(html);
        var contenido = tbodyMatch.Success ? tbodyMatch.Groups[1].Value.Trim() : html;
        return ExtraerFilasSinHeaders(contenido);
    }

    private static string ExtraerFilasSinHeaders(string contenido)
    {
        var filas = TrRegex().Matches(contenido);

        if (filas.Count == 0)
            return contenido;

        var filasSinHeaders = filas.Cast<Match>()
            .Where(fila => !fila.Value.Contains("<th", StringComparison.OrdinalIgnoreCase))
            .Select(fila => fila.Value)
            .ToList();

        var resultado = string.Join(string.Empty, filasSinHeaders);
        return !string.IsNullOrEmpty(resultado) ? resultado : contenido;
    }

    #endregion

    #region Corrección de Tabla de Firmas

    private static string CorregirTablaFirmas(string html)
    {
        if (!ContieneTablaFirmas(html))
            return html;

        var matchTabla = TablaFirmasRegex().Match(html);

        if (!matchTabla.Success)
            return html;

        var tablaCorregida = CorregirAnchosTabla(matchTabla.Value);
        return html.Replace(matchTabla.Value, tablaCorregida);
    }

    private static bool ContieneTablaFirmas(string html) =>
        html.Contains("Seguros Atlántida", StringComparison.OrdinalIgnoreCase) &&
        html.Contains("Asegurado", StringComparison.OrdinalIgnoreCase);

    private static string CorregirAnchosTabla(string tabla) =>
        NormalizarAnchosColumnas(tabla);

    private const string AnchoMinimoColumna = "width: 50px";

    private static string NormalizarAnchosColumnas(string tabla)
    {
        if (string.IsNullOrEmpty(tabla))
            return tabla;

        // Normalizar anchos pequeños a un ancho mínimo estándar o eliminarlos
        // Los anchos muy pequeños (13px, 15px, 24px, 25px) pueden causar problemas de renderizado
        var tablaNormalizada = Width13PxRegex().Replace(tabla, AnchoMinimoColumna);
        tablaNormalizada = Width15PxRegex().Replace(tablaNormalizada, AnchoMinimoColumna);
        tablaNormalizada = Width24PxRegex().Replace(tablaNormalizada, AnchoMinimoColumna);
        tablaNormalizada = Width25PxRegex().Replace(tablaNormalizada, AnchoMinimoColumna);

        return tablaNormalizada;
    }

    #endregion
}
