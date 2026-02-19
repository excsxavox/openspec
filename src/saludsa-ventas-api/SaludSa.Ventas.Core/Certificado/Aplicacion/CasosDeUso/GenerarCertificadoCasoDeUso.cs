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
        var plantillas = await _servicioAffinityApi.ObtenerPlantillasCertificadoAsync(
            request.idTipoCliente,
            request.idPlan,
            request.idTipoPago,
            cancellationToken);

        return plantillas is { Count: > 0 } ? plantillas : null;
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

        return codigosVariables.Aggregate(htmlTemplate, (htmlActual, codigoVariable) =>
        {
            var valorVariable = ObtenerValorDeRequest(codigoVariable, datos);
            var valorFinal = ProcesarValorVariable(codigoVariable, valorVariable);
            
            // Log detallado para debugging cuando contratante ≠ titular y la variable está relacionada con datos del asegurado
            if (datos.idTipoCliente == 2)
            {
                var codigoLimpio = codigoVariable.Trim('[', ']', '@').ToLowerInvariant();
                if (codigoLimpio.Contains("nombre") || codigoLimpio.Contains("apellido") || 
                    codigoLimpio.Contains("identificacion") || (codigoLimpio.Contains("fecha") && codigoLimpio.Contains("nacimiento")))
                {
                    var tieneValor = !string.IsNullOrWhiteSpace(valorFinal);
                    System.Console.WriteLine($"[DEBUG] Variable procesada: '{codigoVariable}' → Valor: '{(tieneValor ? valorFinal : "VACÍO")}'");
                    Debug.WriteLine($"[DEBUG] Variable procesada: '{codigoVariable}' → Valor: '{(tieneValor ? valorFinal : "VACÍO")}'");
                    
                    if (!tieneValor)
                    {
                        System.Console.WriteLine($"[DEBUG] Variable sin valor cuando contratante ≠ titular: '{codigoVariable}' (idTipoCliente=2)");
                        Debug.WriteLine($"[DEBUG] Variable sin valor cuando contratante ≠ titular: '{codigoVariable}' (idTipoCliente=2)");
                    }
                }
            }
            
            // Reemplazar variable con compatibilidad bidireccional entre formatos con y sin corchetes
            return AplicarReemplazoBidireccional(htmlActual, codigoVariable, valorFinal);
        });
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

    private string ObtenerValorDeRequest(string codigoVariable, GenerarCertificadoRequest datos)
    {
        var codigoLimpio = codigoVariable.Trim('[', ']', '@').ToLowerInvariant();
        bool esVariableAsegurado = codigoLimpio.Contains("nombre") || codigoLimpio.Contains("apellido") || 
                                   codigoLimpio.Contains("identificacion") || 
                                   (codigoLimpio.Contains("fecha") && codigoLimpio.Contains("nacimiento"));
        
        // Mapeos especiales primero (early return)
        var valorEspecial = ObtenerValorVariableEspecial(codigoVariable, datos);
        if (valorEspecial != null)
        {
            // Log detallado cuando contratante ≠ titular y es variable relacionada con asegurado
            if (datos.idTipoCliente == 2 && esVariableAsegurado)
            {
                var tieneValor = !string.IsNullOrWhiteSpace(valorEspecial);
                System.Console.WriteLine($"[DEBUG] ObtenerValorDeRequest - Variable especial: '{codigoVariable}' → '{(tieneValor ? valorEspecial : "VACÍO")}'");
                Debug.WriteLine($"[DEBUG] ObtenerValorDeRequest - Variable especial: '{codigoVariable}' → '{(tieneValor ? valorEspecial : "VACÍO")}'");
                if (!tieneValor)
                {
                    System.Console.WriteLine($"[DEBUG]   - AseguradoNombresCompletos: {datos.AseguradoNombresCompletos ?? "NULL"}");
                    System.Console.WriteLine($"[DEBUG]   - NumeroIdentificacion2: {datos.NumeroIdentificacion2 ?? "NULL"}");
                    Debug.WriteLine($"[DEBUG]   - AseguradoNombresCompletos: {datos.AseguradoNombresCompletos ?? "NULL"}");
                    Debug.WriteLine($"[DEBUG]   - NumeroIdentificacion2: {datos.NumeroIdentificacion2 ?? "NULL"}");
                }
            }
            return valorEspecial;
        }

        // Mapeo dinámico por reflexión
        var valorReflexion = ObtenerValorPorReflexion(codigoVariable, datos);
        
        // Log detallado cuando contratante ≠ titular y es variable relacionada con asegurado
        if (datos.idTipoCliente == 2 && esVariableAsegurado)
        {
            var tieneValor = !string.IsNullOrWhiteSpace(valorReflexion);
            System.Console.WriteLine($"[DEBUG] ObtenerValorDeRequest - Variable por reflexión: '{codigoVariable}' → '{(tieneValor ? valorReflexion : "VACÍO")}'");
            Debug.WriteLine($"[DEBUG] ObtenerValorDeRequest - Variable por reflexión: '{codigoVariable}' → '{(tieneValor ? valorReflexion : "VACÍO")}'");
            if (!tieneValor)
            {
                System.Console.WriteLine($"[DEBUG]   - AseguradoNombresCompletos: {datos.AseguradoNombresCompletos ?? "NULL"}");
                System.Console.WriteLine($"[DEBUG]   - NumeroIdentificacion2: {datos.NumeroIdentificacion2 ?? "NULL"}");
                Debug.WriteLine($"[DEBUG]   - AseguradoNombresCompletos: {datos.AseguradoNombresCompletos ?? "NULL"}");
                Debug.WriteLine($"[DEBUG]   - NumeroIdentificacion2: {datos.NumeroIdentificacion2 ?? "NULL"}");
            }
        }
        
        return valorReflexion;
    }

    private string? ObtenerValorVariableEspecial(string codigoVariable, GenerarCertificadoRequest datos)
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
        return ObtenerValorIdentificacion(codigoLimpio, datos)
            ?? ObtenerValorVariableSistema(codigoVariable, datos)
            ?? ObtenerValorSolicitante(codigoLimpio, datos)
            ?? ObtenerValorAsegurado(codigoLimpio, datos);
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
        bool esTitular = codigoLimpio.EndsWith("titular", StringComparison.OrdinalIgnoreCase);
        bool esAsegurado = codigoLimpio.EndsWith("asegurado", StringComparison.OrdinalIgnoreCase);
        
        if (!esTitular && !esAsegurado)
            return null;
        
        // Extraer el nombre base de la variable (sin el sufijo)
        string nombreBase;
        if (esTitular)
        {
            nombreBase = codigoLimpio.Substring(0, codigoLimpio.Length - "titular".Length).Trim();
        }
        else // esAsegurado
        {
            nombreBase = codigoLimpio.Substring(0, codigoLimpio.Length - "asegurado".Length).Trim();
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
        
        // Mapeos comunes
        if (nombreNormalizado.Contains("nombre") || nombreNormalizado.Contains("nombrescompletos") || nombreNormalizado.Contains("nombrecompleto"))
            return datos.NombresCompletos ?? string.Empty;
        
        if (nombreNormalizado.Contains("apellido"))
            return datos.SoloApellidos ?? string.Empty;
        
        if (nombreNormalizado.Contains("identificacion") || nombreNormalizado.Contains("numeroidentificacion") || nombreNormalizado.Contains("cedula"))
            return datos.NumeroIdentificacion ?? string.Empty;
        
        if (nombreNormalizado.Contains("tipoidentificacion") || nombreNormalizado.Contains("tipoidentificacion2"))
            return datos.TipoIdentificacion ?? datos.TipoIdentificacion2 ?? string.Empty;
        
        if (nombreNormalizado.Contains("fecha") && nombreNormalizado.Contains("nacimiento"))
            return datos.FechaNacimiento?.ToString("dd/MM/yyyy") ?? string.Empty;
        
        if (nombreNormalizado.Contains("direccion"))
            return datos.SolicitanteDireccion ?? string.Empty;
        
        if (nombreNormalizado.Contains("email") || nombreNormalizado.Contains("correo"))
            return datos.SolicitanteEmail ?? string.Empty;
        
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
        
        if (nombreNormalizado.Contains("identificacion") || nombreNormalizado.Contains("numeroidentificacion") || nombreNormalizado.Contains("cedula"))
            return datos.NumeroIdentificacion2 ?? datos.NumeroIdentificacion ?? string.Empty;
        
        if (nombreNormalizado.Contains("tipoidentificacion") || nombreNormalizado.Contains("tipoidentificacion2"))
            return datos.TipoIdentificacion2 ?? datos.TipoIdentificacion ?? string.Empty;
        
        if (nombreNormalizado.Contains("fecha") && nombreNormalizado.Contains("nacimiento"))
        {
            // Para fecha de nacimiento del asegurado, necesitamos obtenerla desde NumeroIdentificacion2
            // Por ahora retornar vacío ya que no tenemos FechaNacimiento del asegurado en el request
            return string.Empty;
        }
        
        if (nombreNormalizado.Contains("email") || nombreNormalizado.Contains("correo"))
            return datos.AseguradoEmail ?? string.Empty;
        
        if (nombreNormalizado.Contains("telefono") || nombreNormalizado.Contains("tel"))
            return datos.AseguradoTelefono ?? string.Empty;
        
        if (nombreNormalizado.Contains("ciudad"))
            return datos.AseguradoCiudad ?? string.Empty;
        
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

    private static string? ObtenerValorIdentificacion(string codigoLimpio, GenerarCertificadoRequest datos)
    {
        // Cuando contratante ≠ titular (idTipoCliente == 2) y hay datos de asegurado,
        // las variables estándar de identificación deben mapearse al asegurado para "DATOS DEL ASEGURADO PRINCIPAL"
        bool contratanteDiferenteTitular = datos.idTipoCliente == 2;
        // Verificar si hay datos de asegurado: nombres completos O número de identificación diferente
        bool tieneDatosAsegurado = !string.IsNullOrWhiteSpace(datos.AseguradoNombresCompletos) || 
                                   (!string.IsNullOrWhiteSpace(datos.NumeroIdentificacion2) && 
                                    datos.NumeroIdentificacion2 != datos.NumeroIdentificacion);
        
        if (codigoLimpio == "prmidentificacion" || codigoLimpio == "prmnumeroidentificacion")
        {
            // Si contratante ≠ titular y hay datos de asegurado, mapear al asegurado
            if (contratanteDiferenteTitular && tieneDatosAsegurado)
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
            // Si contratante ≠ titular y hay datos de asegurado, mapear al asegurado
            if (contratanteDiferenteTitular && tieneDatosAsegurado)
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

    private static string? ObtenerValorSolicitante(string codigoLimpio, GenerarCertificadoRequest datos)
    {
        // Cuando contratante ≠ titular (idTipoCliente == 2) y hay datos de asegurado,
        // las variables estándar sin sufijo deben mapearse al asegurado para "DATOS DEL ASEGURADO PRINCIPAL"
        bool contratanteDiferenteTitular = datos.idTipoCliente == 2;
        // Verificar si hay datos de asegurado: nombres completos O número de identificación
        bool tieneDatosAsegurado = !string.IsNullOrWhiteSpace(datos.AseguradoNombresCompletos) || 
                                   (!string.IsNullOrWhiteSpace(datos.NumeroIdentificacion2) && 
                                    datos.NumeroIdentificacion2 != datos.NumeroIdentificacion);
        
        if (codigoLimpio == "prmnombres" || codigoLimpio == "prmnombrescompletos" || codigoLimpio == "prmnombre" || codigoLimpio == "prmsolicitante")
        {
            // Si contratante ≠ titular y hay datos de asegurado, mapear al asegurado
            if (contratanteDiferenteTitular && tieneDatosAsegurado)
            {
                // Si tenemos nombres completos del asegurado, usarlos
                if (!string.IsNullOrWhiteSpace(datos.AseguradoNombresCompletos))
                    return datos.AseguradoNombresCompletos;
                // Si no, retornar vacío (mejor que datos del contratante)
                return string.Empty;
            }
            return datos.NombresCompletos ?? string.Empty;
        }
        
        if (codigoLimpio == "prmdireccion" || codigoLimpio == "prmdireccion1" || codigoLimpio == "prmdireccionempresa" || codigoLimpio == "prmdireccionsolicitante")
            return datos.SolicitanteDireccion ?? string.Empty;
        
        // Email del solicitante (contratante) - variables específicas
        if (codigoLimpio == "prmemailsolicitante" || codigoLimpio == "prmcorreosolicitante" || codigoLimpio == "prmcorreoelectronicosolicitante")
            return datos.SolicitanteEmail ?? string.Empty;

        return null;
    }

    private static string? ObtenerValorAsegurado(string codigoLimpio, GenerarCertificadoRequest datos)
    {
        if (codigoLimpio == "prmasegurado" || codigoLimpio == "prmaseguradonombres" || codigoLimpio == "prmaseguradonombrescompletos")
            return datos.AseguradoNombresCompletos ?? string.Empty;
        
        // Email del asegurado (representante legal) - prmemail sigue siendo para asegurado
        if (codigoLimpio == "prmemail" || codigoLimpio == "prmemailasegurado" || codigoLimpio == "prmcorreoasegurado")
            return datos.AseguradoEmail ?? string.Empty;
        
        if (codigoLimpio == "prmtelefono" || codigoLimpio == "prmtelcontacto" || codigoLimpio == "prmtelefonoasegurado")
            return datos.AseguradoTelefono ?? string.Empty;
        
        if (codigoLimpio == "prmciudad" || codigoLimpio == "prmciudadasegurado")
            return datos.AseguradoCiudad ?? string.Empty;

        return null;
    }

    private static bool EsVariableDirectorio(string codigo)
    {
        var codigoLimpio = codigo.Trim('[', ']');
        return codigoLimpio.Equals("@directorio", StringComparison.OrdinalIgnoreCase);
    }

    private static bool EsVariableTipoCuenta(string codigo)
    {
        var codigoLimpio = codigo.Trim('[', ']');
        return codigoLimpio.Equals("@prmTipoCuenta", StringComparison.OrdinalIgnoreCase);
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
    /// Limpia el valor de TipoCuenta removiendo números y espacios adicionales
    /// Ejemplos: "CUENTA 14" → "CUENTA", "TRANSFERENCIA 2" → "TRANSFERENCIA", "TARJETA 5" → "TARJETA"
    /// </summary>
    private static string LimpiarTipoCuenta(string tipoCuenta)
    {
        if (string.IsNullOrWhiteSpace(tipoCuenta))
            return string.Empty;

        // Remover números usando el regex generado en tiempo de compilación
        var tipoLimpio = PatronNumeros().Replace(tipoCuenta, "")
            .Trim();

        // Remover espacios múltiples usando el regex generado en tiempo de compilación
        tipoLimpio = PatronEspaciosMultiples().Replace(tipoLimpio, " ");

        return tipoLimpio;
    }

    [GeneratedRegex(@"\d+", RegexOptions.None, matchTimeoutMilliseconds: 1000)]
    private static partial Regex PatronNumeros();

    [GeneratedRegex(@"\s+", RegexOptions.None, matchTimeoutMilliseconds: 1000)]
    private static partial Regex PatronEspaciosMultiples();


    private static string ObtenerValorPorReflexion(string codigoVariable, GenerarCertificadoRequest datos)
    {
        try
        {
            var nombreLimpio = LimpiarNombreVariable(codigoVariable);
            
            // Cuando contratante ≠ titular (idTipoCliente == 2) y hay datos de asegurado,
            // mapear propiedades principales al asegurado para "DATOS DEL ASEGURADO PRINCIPAL"
            bool contratanteDiferenteTitular = datos.idTipoCliente == 2;
            // Verificar si hay datos de asegurado: nombres completos O número de identificación diferente
            bool tieneDatosAsegurado = !string.IsNullOrWhiteSpace(datos.AseguradoNombresCompletos) || 
                                       (!string.IsNullOrWhiteSpace(datos.NumeroIdentificacion2) && 
                                        datos.NumeroIdentificacion2 != datos.NumeroIdentificacion);
            
            // Propiedades que deben mapearse al asegurado cuando contratante ≠ titular
            var propiedadesAsegurado = new[] { "soloapellidos", "apellidos", "solonombres", "nombres", "fechanacimiento", "fechadenacimiento", "nombrescompletos", "nombrecompleto" };
            var nombreLimpioLower = nombreLimpio.ToLowerInvariant();
            
            if (contratanteDiferenteTitular && tieneDatosAsegurado)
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
            
            // ANTES de buscar por reflexión, si contratante ≠ titular, interceptar propiedades principales
            // Nota: nombreLimpioLower ya está declarado arriba (línea 659), no redeclarar aquí
            if (contratanteDiferenteTitular && tieneDatosAsegurado)
            {
                // Interceptar propiedades que normalmente tienen datos del contratante
                // pero cuando contratante ≠ titular deben tener datos del asegurado
                // SoloNombres, SoloApellidos, FechaNacimiento deben mapearse al asegurado
                if (nombreLimpioLower == "solonombres" || nombreLimpioLower == "nombres" || 
                    (nombreLimpioLower.Contains("nombre") && !nombreLimpioLower.Contains("completo") && !nombreLimpioLower.Contains("solicitante")))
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
                
                if (nombreLimpioLower == "soloapellidos" || nombreLimpioLower == "apellidos" ||
                    nombreLimpioLower.Contains("apellido"))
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
                
                if (nombreLimpioLower.Contains("fechanacimiento") || nombreLimpioLower.Contains("fechadenacimiento"))
                {
                    // No tenemos FechaNacimiento del asegurado en el request actual
                    // Retornar vacío por ahora
                    return string.Empty;
                }
            }
            
            var propiedades = typeof(GenerarCertificadoRequest).GetProperties(
                System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance);

            // Buscar coincidencia exacta
            var propiedad = BuscarPropiedadExacta(propiedades, nombreLimpio)
                         ?? BuscarPropiedadParcial(propiedades, nombreLimpio)
                         ?? BuscarPropiedadPorPalabras(propiedades, nombreLimpio);

            // Si encontramos la propiedad y contratante ≠ titular, verificar si debemos usar datos del asegurado
            if (propiedad != null && contratanteDiferenteTitular && tieneDatosAsegurado)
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

            return propiedad != null ? ObtenerValorPropiedad(propiedad, datos) : string.Empty;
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
        GenerarCertificadoRequest datos)
    {
        // Cuando contratante ≠ titular, interceptar propiedades principales para mapearlas al asegurado
        bool contratanteDiferenteTitular = datos.idTipoCliente == 2;
        bool tieneDatosAsegurado = !string.IsNullOrWhiteSpace(datos.AseguradoNombresCompletos) || 
                                   (!string.IsNullOrWhiteSpace(datos.NumeroIdentificacion2) && 
                                    datos.NumeroIdentificacion2 != datos.NumeroIdentificacion);
        
        if (contratanteDiferenteTitular && tieneDatosAsegurado)
        {
            var nombrePropiedadLower = propiedad.Name.ToLowerInvariant();
            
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
        _loggerEventGrid.Debug($"MarcarVariablesPlan: Procesando plan '{nombrePlan}'");
        
        // Determinar qué plan (A, B, C, D) basándose en el nombre
        // Buscar patrones como "PLAN A", "PLAN B", "OPCIÓN A", "OPCION A", "OPCIÓN 1" (Plan A), etc.
        char? planLetra = null;
        
        // Buscar "PLAN A", "OPCIÓN A", "OPCION A", "OPCIÓN 1", "OPCION 1", o que termine en " A" o " 1"
        if (nombrePlan.Contains("PLAN A") || nombrePlan.Contains("OPCIÓN A") || nombrePlan.Contains("OPCION A") || 
            nombrePlan.Contains("OPCIÓN 1") || nombrePlan.Contains("OPCION 1") || 
            nombrePlan.EndsWith(" A") || nombrePlan.EndsWith(" 1") || nombrePlan.EndsWith(" PLAN A"))
            planLetra = 'A';
        else if (nombrePlan.Contains("PLAN B") || nombrePlan.Contains("OPCIÓN B") || nombrePlan.Contains("OPCION B") || 
                 nombrePlan.Contains("OPCIÓN 2") || nombrePlan.Contains("OPCION 2") || 
                 nombrePlan.EndsWith(" B") || nombrePlan.EndsWith(" 2") || nombrePlan.EndsWith(" PLAN B"))
            planLetra = 'B';
        else if (nombrePlan.Contains("PLAN C") || nombrePlan.Contains("OPCIÓN C") || nombrePlan.Contains("OPCION C") || 
                 nombrePlan.Contains("OPCIÓN 3") || nombrePlan.Contains("OPCION 3") || 
                 nombrePlan.EndsWith(" C") || nombrePlan.EndsWith(" 3") || nombrePlan.EndsWith(" PLAN C"))
            planLetra = 'C';
        else if (nombrePlan.Contains("PLAN D") || nombrePlan.Contains("OPCIÓN D") || nombrePlan.Contains("OPCION D") || 
                 nombrePlan.Contains("OPCIÓN 4") || nombrePlan.Contains("OPCION 4") || 
                 nombrePlan.EndsWith(" D") || nombrePlan.EndsWith(" 4") || nombrePlan.EndsWith(" PLAN D"))
            planLetra = 'D';

        if (!planLetra.HasValue)
        {
            _loggerEventGrid.Debug($"MarcarVariablesPlan: No se pudo determinar el plan desde '{nombrePlan}'");
            return html; // No se pudo determinar el plan
        }

        _loggerEventGrid.Debug($"MarcarVariablesPlan: Plan detectado: {planLetra.Value}");

        // Determinar tipo de cobertura basándose en el nombre del plan
        // Buscar palabras clave: "CONTENIDOS", "ESTRUCTURA", "EDIFICACIÓN", "CONSTRUCCIÓN", "+", "Y"
        bool esContenidos = nombrePlan.Contains("CONTENIDO") || nombrePlan.Contains("CONTENIDOS") || nombrePlan.Contains("CONTENID");
        bool esEstructura = nombrePlan.Contains("ESTRUCTURA") || nombrePlan.Contains("EDIFICACIÓN") || nombrePlan.Contains("EDIFICACION") || 
                           nombrePlan.Contains("CONSTRUCCIÓN") || nombrePlan.Contains("CONSTRUCCION") || nombrePlan.Contains("EDIFICAC");
        
        // Verificar si tiene ambos tipos (estructura + contenidos o contenidos + estructura)
        bool tieneAmbos = (esContenidos && esEstructura) || 
                          nombrePlan.Contains("+") || nombrePlan.Contains(" Y ") || nombrePlan.Contains(" Y ") ||
                          nombrePlan.Contains("ESTRUCTURA + CONTENIDOS") || nombrePlan.Contains("CONTENIDOS + ESTRUCTURA") ||
                          nombrePlan.Contains("ESTRUCTURA Y CONTENIDOS") || nombrePlan.Contains("CONTENIDOS Y ESTRUCTURA");
        
        int indicePlan = planLetra.Value - 'A'; // A=0, B=1, C=2, D=3

        // Limpiar todas las variables de plan primero (ponerlas vacías)
        for (int i = 1; i <= 4; i++)
        {
            html = AplicarReemplazoBidireccional(html, $"[@prmC{i}]", string.Empty);
            html = AplicarReemplazoBidireccional(html, $"[@prmE{i}]", string.Empty);
            html = AplicarReemplazoBidireccional(html, $"[@prmEC{i}]", string.Empty);
        }

        // Marcar la variable correspondiente con "X"
        string variableMarcada = string.Empty;
        if (tieneAmbos || (esContenidos && esEstructura))
        {
            // Estructura + Contenidos
            variableMarcada = $"@prmEC{indicePlan + 1}";
            html = AplicarReemplazoBidireccional(html, $"[{variableMarcada}]", "X");
            _loggerEventGrid.Debug($"MarcarVariablesPlan: Marcando {variableMarcada} con 'X' (Estructura + Contenidos)");
        }
        else if (esContenidos && !esEstructura)
        {
            // Solo Contenidos
            variableMarcada = $"@prmC{indicePlan + 1}";
            html = AplicarReemplazoBidireccional(html, $"[{variableMarcada}]", "X");
            _loggerEventGrid.Debug($"MarcarVariablesPlan: Marcando {variableMarcada} con 'X' (Solo Contenidos)");
        }
        else if (esEstructura && !esContenidos)
        {
            // Solo Estructura
            variableMarcada = $"@prmE{indicePlan + 1}";
            html = AplicarReemplazoBidireccional(html, $"[{variableMarcada}]", "X");
            _loggerEventGrid.Debug($"MarcarVariablesPlan: Marcando {variableMarcada} con 'X' (Solo Estructura)");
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
                _loggerEventGrid.Debug($"MarcarVariablesPlan: Marcando {variableMarcada} con 'X' (Inferido: Estructura por contexto)");
            }
            else
            {
                // Por defecto, asumir Contenidos
                variableMarcada = $"@prmC{indicePlan + 1}";
                html = AplicarReemplazoBidireccional(html, $"[{variableMarcada}]", "X");
                _loggerEventGrid.Debug($"MarcarVariablesPlan: Marcando {variableMarcada} con 'X' (Por defecto: Contenidos)");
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

    private static string AplicarReemplazoBidireccional(string html, string codigoVariable, string valorFinal)
    {
        // Reemplazar primero el formato exacto
        html = html.Replace(codigoVariable, valorFinal, StringComparison.OrdinalIgnoreCase);
        
        // Compatibilidad bidireccional entre formatos con y sin corchetes
        if (codigoVariable.StartsWith('[') && codigoVariable.EndsWith(']'))
        {
            // Si viene con corchetes, también buscar sin corchetes: [@prmX] → @prmX
            var codigoSinCorchetes = codigoVariable.TrimStart('[').TrimEnd(']');
            html = html.Replace(codigoSinCorchetes, valorFinal, StringComparison.OrdinalIgnoreCase);
        }
        else
        {
            // Si viene sin corchetes, también buscar con corchetes: @prmX → [@prmX]
            var codigoConCorchetes = $"[{codigoVariable}]";
            html = html.Replace(codigoConCorchetes, valorFinal, StringComparison.OrdinalIgnoreCase);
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
