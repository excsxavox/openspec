using System.Globalization;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Contratos;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Helpers;

namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Servicios;

/// <summary>
/// Construye el diccionario completo de variables con sus resolutores lazy para el reemplazo en plantillas HTML.
/// Centraliza toda la lógica de resolución de valores: datos personales, pago, coberturas, imágenes, etc.
/// </summary>
internal static class ConstructorDiccionarioVariables
{
    private const string FORMATO_FECHA = "dd/MM/yyyy";
    private const string TARJETA = "TARJETA";

    /// <summary>
    /// Construye el diccionario completo de variables con sus resolutores lazy.
    /// Cada entrada mapea @variableEnMinusculas a una función que devuelve el valor.
    /// </summary>
    /// <param name="request">Request con los datos del certificado</param>
    /// <param name="urlBaseCdn">URL base del CDN para imágenes</param>
    /// <param name="htmlPlantilla">HTML de la plantilla actual. Si la plantilla solo tiene @prmNCuenta y no @prmNTarjeta, en @prmNCuenta se mostrará el número (cuenta o tarjeta); si tiene ambas variables, cada una es independiente.</param>
    /// <returns>Diccionario con todas las variables mapeadas a funciones de resolución</returns>
    internal static Dictionary<string, Func<string>> Construir(GenerarCertificadoRequest request, string urlBaseCdn, string? htmlPlantilla = null)
    {
        bool plantillaTieneVariableTarjeta = !string.IsNullOrEmpty(htmlPlantilla) &&
            htmlPlantilla.Contains("prmntarjeta", StringComparison.OrdinalIgnoreCase);

        string ResolverPrmNcuenta()
        {
            if (!plantillaTieneVariableTarjeta)
                return request.NumeroCuenta ?? string.Empty;
            return EsTipoCuenta(request.TipoCuenta) ? (request.NumeroCuenta ?? string.Empty) : string.Empty;
        }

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
            ["@prmgenero"] = () => request.Genero ?? string.Empty,

            ["@prmnombrestitular"] = () => request.NombresCompletos ?? string.Empty,
            ["@prmidentificaciontitular"] = () => request.NumeroIdentificacion ?? string.Empty,
            ["@prmtipoidentificaciontitular"] = () => request.TipoIdentificacion ?? string.Empty,

            ["@prmnombresasegurado"] = () => request.AseguradoNombresCompletos ?? request.NombresCompletos ?? string.Empty,
            ["@prmsolonombresasegurado"] = () => ExtraerNombresDesdeNombreCompleto(
                request.AseguradoNombresCompletos ?? request.NombresCompletos),
            ["@prmsoloapellidosasegurado"] = () => ExtraerApellidosDesdeNombreCompleto(
                request.AseguradoNombresCompletos ?? request.NombresCompletos),
            ["@prmidentificacionasegurado"] = () => request.NumeroIdentificacion2 ?? request.NumeroIdentificacion ?? string.Empty,
            ["@prmnumeroidentificacionasegurado"] = () => request.NumeroIdentificacion2 ?? request.NumeroIdentificacion ?? string.Empty,
            ["@prmtipoidentificacionasegurado2"] = () => request.TipoIdentificacion2 ?? request.TipoIdentificacion ?? string.Empty,
            ["@prmfechanacimientoasegurado"] = () => request.FechaNacimiento?.ToString(FORMATO_FECHA) ?? string.Empty,

            ["@prmplan"] = () => request.NombrePlan ?? string.Empty,
            ["[@prmplan]"] = () => request.NombrePlan ?? string.Empty,
            ["@prmprecio"] = () => request.PrecioMensual?.ToString("F2", CultureInfo.InvariantCulture) ?? string.Empty,
            ["@prmvalorprima"] = () => request.PrecioMensual?.ToString("F2", CultureInfo.InvariantCulture) ?? string.Empty,
            ["@prmnpoliza"] = () => request.NumeroPoliza ?? string.Empty,
            ["@prmnumeropoliza"] = () => request.NumeroPoliza ?? string.Empty,
            ["@prmtipocuenta"] = () => LimpiarTipoCuenta(request.TipoCuenta ?? string.Empty),
            // @prmNCuenta: si la plantilla NO tiene @prmNTarjeta, mostrar aquí el número (cuenta o tarjeta); si tiene ambas variables, solo cuenta en @prmNCuenta y tarjeta en @prmNTarjeta
            ["@prmncuenta"] = () => ResolverPrmNcuenta(),

            ["@prmasegurado"] = () => ResolverAsegurado(request),
            // Nombre del asegurado para el saludo "Estimado (a) ..." (no usar @prmnombres ahí, que es el solicitante/contratante)
            ["@prmnombreparaestimado"] = () => ResolverAsegurado(request),
            // Si el solicitante es la razón social (empresa), el correo debe ser el de la empresa; si no tiene, va vacío (no usar asegurado).
            ["@prmemail"] = () => ResolverEmailSolicitante(request),
            ["@prmtelefono"] = () => request.AseguradoTelefono ?? string.Empty,
            ["@prmtelcontacto"] = () => request.AseguradoTelefono ?? string.Empty,
            ["@prmciudad"] = () => request.AseguradoCiudad ?? string.Empty,
            ["@prmprovincia"] = () => request.Provincia ?? string.Empty,
            ["@prmdireccion"] = () => request.SolicitanteDireccion ?? string.Empty,
            ["@prmdireccion1"] = () => ResolverDireccionAseguradaOPrndireccion1(request),
            ["@prmdireccion2"] = () => ResolverDireccionAseguradaOPrndireccion1(request),
            ["@prmdireccionempresa"] = () => request.SolicitanteDireccion ?? string.Empty,
            ["@prmdireccionasegurada"] = () => ResolverDireccionAsegurada(request),
            ["@direccionasegurada"] = () => ResolverDireccionAsegurada(request),
            ["@prmcalleprincipalasegurada"] = () => request.DireccionCallePrincipal ?? string.Empty,
            ["@prmcallesecundariaasegurada"] = () => request.DireccionCalleSecundaria ?? string.Empty,
            ["@prmsectorasegurado"] = () => request.DireccionSector ?? string.Empty,
            ["@prmnombreconjuntoasegurado"] = () => request.DireccionNombreConjunto ?? string.Empty,
            ["@prmnumeromanzanaasegurado"] = () => request.DireccionNumeroManzana ?? string.Empty,
            ["@prmnumerocasaasegurado"] = () => request.DireccionNumeroCasa ?? string.Empty,
            ["@prmnumero_casa"] = () => request.DireccionNumeroCasa ?? string.Empty,
            ["@prmnumerocasa"] = () => request.DireccionNumeroCasa ?? string.Empty,
            ["@prmnumeracionasegurado"] = () => request.DireccionNumeracion ?? string.Empty,
            ["@prmnumeracion"] = () => request.DireccionNumeracion ?? string.Empty,
            ["@prmnumero_7"] = () => request.DireccionNumeracion ?? string.Empty,
            ["@direccion_asegurada"] = () => ResolverDireccionAsegurada(request),
            ["@prmdireccion_asegurada"] = () => ResolverDireccionAsegurada(request),
            // Dirección riesgo: mismo valor que dirección asegurada, con fallback a solicitante cuando campos vienen nulos (para que la línea siempre muestre algo)
            ["@prmdireccionriesgo"] = () => ResolverDireccionAseguradaOPrndireccion1(request),
            ["@direccionriesgo"] = () => ResolverDireccionAseguradaOPrndireccion1(request),
            ["@prmdireccion_riesgo"] = () => ResolverDireccionAseguradaOPrndireccion1(request),
            ["@direccion_riesgo"] = () => ResolverDireccionAseguradaOPrndireccion1(request),
            ["@prmdirecciondelriesgo"] = () => ResolverDireccionAseguradaOPrndireccion1(request),
            ["@direcciondelriesgo"] = () => ResolverDireccionAseguradaOPrndireccion1(request),
            ["@prmdireccionriesgoasegurar"] = () => ResolverDireccionAseguradaOPrndireccion1(request),
            ["@direccionriesgoasegurar"] = () => ResolverDireccionAseguradaOPrndireccion1(request),
            ["@prmdireccion_riesgo_asegurar"] = () => ResolverDireccionAseguradaOPrndireccion1(request),
            ["@direcciondelriesgoasegurar"] = () => ResolverDireccionAseguradaOPrndireccion1(request),
            ["@prmruc"] = () => request.NumeroIdentificacion ?? string.Empty,
            ["@prmrucempresa"] = () => request.NumeroIdentificacion ?? string.Empty,
            ["@prmempresa"] = () => request.RazonSocial ?? string.Empty,
            // Nombre de la compañía: razón social (Interviniente) cuando existe; si no, nombres completos
            ["@prmnombreempresa"] = () => request.RazonSocial ?? request.NombresCompletos ?? string.Empty,
            ["@prmgironegocio"] = () => request.GiroNegocio ?? string.Empty,
            ["@prmgiro_negocio"] = () => request.GiroNegocio ?? string.Empty, // Variante con guión bajo (plantilla/catálogo)
            ["@prmcodigogironegocio"] = () => string.Empty, // Código giro: no disponible en Interviniente por ahora
            ["@prmtid"] = () => request.TipoIdentificacion ?? string.Empty,
            ["@prmnombreasesor"] = () => request.NombreAsesor ?? string.Empty,
            ["@prmasesor"] = () => request.NombreAsesor ?? string.Empty,
            ["@prmciudadagencia"] = () => request.CiudadAgencia ?? string.Empty,
            ["@prmdirsucursal1"] = () => request.SolicitanteDireccion ?? string.Empty,
            ["@prmtipoestructura"] = () => request.TipoEstructura ?? string.Empty,
            ["@prmfirma"] = () => $"{urlBaseCdn}/firmaatlantida.png",
            ["@prmntarjeta"] = () => EsTipoTarjeta(request.TipoCuenta) ? (request.NumeroCuenta ?? string.Empty) : string.Empty,
            ["@prmestarjeta"] = () => EsTipoTarjeta(request.TipoCuenta) ? "X" : string.Empty,
            ["@prmestarmastercard"] = () => EsMarcaTarjeta(request.TipoCuenta, "MASTER"),
            ["@prmestarvisa"] = () => EsMarcaTarjeta(request.TipoCuenta, "VISA"),
            ["@prmesctaahorro"] = () => EsMarcaCuenta(request.TipoCuenta, "AHORRO"),
            ["@prmesctacorriente"] = () => EsMarcaCuenta(request.TipoCuenta, "CORRIENTE"),
            ["@prmmensual"] = () => EsFormaPago(request.NombrePlan, "MENSUAL"),
            ["@prmanual"] = () => EsFormaPago(request.NombrePlan, "ANUAL"),
            ["@prmformapago"] = () => DeterminarFormaPago(request.NombrePlan),
            ["@prmfechainiciovigencia"] = () => string.Empty,
            ["@prmfechafinvigencia"] = () => request.FechaFinVigencia?.ToString(FORMATO_FECHA) ?? string.Empty,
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
    /// Resuelve la dirección asegurada del inmueble para reemplazo en plantillas (7 campos: calle principal, secundaria, sector, conjunto, manzana, número de casa, numeración).
    /// Si DireccionAsegurada viene llena se usa; si no, se reconstruye desde los 7 campos individuales.
    /// </summary>
    /// <param name="request">Request con los datos del certificado</param>
    /// <returns>Dirección asegurada del inmueble (7 partes) o cadena vacía si no aplica</returns>
    internal static string ResolverDireccionAsegurada(GenerarCertificadoRequest request)
    {
        var full = request.DireccionAsegurada?.Trim();
        if (!string.IsNullOrWhiteSpace(full))
            return full;

        // Fallback: reconstruir desde los 7 campos (incl. Número de casa y Numeración)
        var partes = new List<string>();
        if (!string.IsNullOrWhiteSpace(request.DireccionCallePrincipal)) partes.Add(request.DireccionCallePrincipal.Trim());
        if (!string.IsNullOrWhiteSpace(request.DireccionCalleSecundaria)) partes.Add(request.DireccionCalleSecundaria.Trim());
        if (!string.IsNullOrWhiteSpace(request.DireccionSector)) partes.Add(request.DireccionSector.Trim());
        if (!string.IsNullOrWhiteSpace(request.DireccionNombreConjunto)) partes.Add(request.DireccionNombreConjunto.Trim());
        if (!string.IsNullOrWhiteSpace(request.DireccionNumeroManzana)) partes.Add(request.DireccionNumeroManzana.Trim());
        partes.Add(!string.IsNullOrWhiteSpace(request.DireccionNumeroCasa) ? request.DireccionNumeroCasa.Trim() : "S/N");
        partes.Add(!string.IsNullOrWhiteSpace(request.DireccionNumeracion) ? request.DireccionNumeracion.Trim() : "S/N");
        if (partes.Count == 0)
            return string.Empty;
        return string.Join(" ", partes).ToUpperInvariant();
    }

    /// <summary>
    /// Resuelve el valor para @prmdireccion1 (usado en plantillas para "Dirección asegurada").
    /// Para bienes devuelve la dirección del inmueble; para personas devuelve la del solicitante como fallback.
    /// </summary>
    /// <param name="request">Request con los datos del certificado</param>
    /// <returns>Dirección asegurada del inmueble si existe, si no la dirección del solicitante</returns>
    internal static string ResolverDireccionAseguradaOPrndireccion1(GenerarCertificadoRequest request)
    {
        var asegurada = ResolverDireccionAsegurada(request);
        return !string.IsNullOrWhiteSpace(asegurada)
            ? asegurada
            : (request.SolicitanteDireccion ?? string.Empty);
    }

    /// <summary>
    /// Resuelve el nombre completo del asegurado, priorizando los datos específicos del asegurado
    /// sobre los datos del titular
    /// </summary>
    /// <param name="request">Request con los datos del certificado</param>
    /// <returns>Nombre completo del asegurado o del titular como respaldo</returns>
    internal static string ResolverAsegurado(GenerarCertificadoRequest request)
    {
        if (!string.IsNullOrWhiteSpace(request.AseguradoNombresCompletos))
            return request.AseguradoNombresCompletos;
        return request.NombresCompletos ?? string.Empty;
    }

    /// <summary>
    /// Resuelve el email para el certificado: si el solicitante es la razón social (empresa), usa solo el correo de la empresa; si no tiene, vacío. Si es persona, permite fallback a asegurado.
    /// </summary>
    internal static string ResolverEmailSolicitante(GenerarCertificadoRequest request)
    {
        if (!string.IsNullOrWhiteSpace(request.RazonSocial))
            return request.SolicitanteEmail ?? string.Empty;
        return request.SolicitanteEmail ?? request.AseguradoEmail ?? string.Empty;
    }

    /// <summary>
    /// Procesa el HTML de coberturas extrayendo las filas de la tabla para insertar en la plantilla
    /// </summary>
    /// <param name="htmlCoberturas">HTML crudo con la tabla de coberturas</param>
    /// <returns>Filas de la tabla de coberturas extraídas, o cadena vacía si no hay coberturas</returns>
    internal static string ProcesarCoberturas(string? htmlCoberturas)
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
    internal static string EsMarcaCuenta(string? tipoCuenta, string tipo)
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
    internal static string EsMarcaTarjeta(string? tipoCuenta, string marcaTarjeta)
    {
        if (string.IsNullOrWhiteSpace(tipoCuenta))
            return string.Empty;
        return tipoCuenta.Contains(marcaTarjeta, StringComparison.OrdinalIgnoreCase) ? "X" : string.Empty;
    }

    /// <summary>
    /// Determina si el tipo de cuenta corresponde a una cuenta bancaria (ahorros, corriente, digital)
    /// </summary>
    /// <param name="tipoCuenta">Tipo de cuenta del request</param>
    /// <returns>True si es una cuenta bancaria, false si es tarjeta o desconocido</returns>
    internal static bool EsTipoCuenta(string? tipoCuenta)
    {
        if (string.IsNullOrWhiteSpace(tipoCuenta))
            return false;
        var tipo = tipoCuenta.ToUpperInvariant();
        return tipo.Contains("AHORRO") || tipo.Contains("CORRIENTE") || tipo.Contains("DIGITAL")
               || tipo == "1" || tipo == "2" || tipo == "17"
               || (tipo.Contains("CUENTA") && !tipo.Contains(TARJETA));
    }

    /// <summary>
    /// Determina si el tipo de cuenta corresponde a una tarjeta de crédito (Visa, Mastercard)
    /// </summary>
    /// <param name="tipoCuenta">Tipo de cuenta del request</param>
    /// <returns>True si es una tarjeta de crédito, false si es cuenta o desconocido</returns>
    internal static bool EsTipoTarjeta(string? tipoCuenta)
    {
        if (string.IsNullOrWhiteSpace(tipoCuenta))
            return false;
        var tipo = tipoCuenta.ToUpperInvariant();
        return tipo.Contains("VISA") || tipo.Contains("MASTER") || tipo.Contains(TARJETA)
               || tipo == "13" || tipo == "14";
    }

    /// <summary>
    /// Determina si la forma de pago del plan coincide con la frecuencia especificada,
    /// inferida desde el nombre del plan
    /// </summary>
    /// <param name="nombrePlan">Nombre del plan (ej: "PLAN A ANUAL CONTENIDO")</param>
    /// <param name="frecuencia">Frecuencia a verificar: "MENSUAL" o "ANUAL"</param>
    /// <returns>"X" si coincide, cadena vacía en caso contrario</returns>
    internal static string EsFormaPago(string? nombrePlan, string frecuencia)
    {
        if (string.IsNullOrWhiteSpace(nombrePlan))
            return string.Empty;
        return nombrePlan.Contains(frecuencia, StringComparison.OrdinalIgnoreCase) ? "X" : string.Empty;
    }

    /// <summary>
    /// Determina la forma de pago legible a partir del nombre del plan
    /// </summary>
    /// <param name="nombrePlan">Nombre del plan (ej: "PLAN A MENSUAL CONTENIDO")</param>
    /// <returns>"MENSUAL", "ANUAL" o cadena vacía si no se puede determinar</returns>
    internal static string DeterminarFormaPago(string? nombrePlan)
    {
        if (string.IsNullOrWhiteSpace(nombrePlan))
            return string.Empty;
        if (nombrePlan.Contains("MENSUAL", StringComparison.OrdinalIgnoreCase))
            return "MENSUAL";
        if (nombrePlan.Contains("ANUAL", StringComparison.OrdinalIgnoreCase))
            return "ANUAL";
        return string.Empty;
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
            TARJETA => TARJETA,
            _ => tipoNormalizado
        };
    }
}
