using System;
using SaludSa.Ventas.Core.Cliente.Dominio.Entidades;
using SaludSa.Ventas.Core.Certificado.Dominio.Constantes;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Inmuebles;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas;

namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Helpers;

/// <summary>
/// Helper compartido para métodos relacionados con la preparación de datos de bienes para Affinity.
/// </summary>
public static class DatosBienesAffinityHelper
{
    /// <summary>
    /// Construye la dirección asegurada concatenando todos los campos del inmueble (en mayúsculas, separados por espacio).
    /// Campos incluidos (en este orden): CallePrincipal, CalleSecundaria, Sector, NombreConjunto, NumeroManzana, NumeroCasa, Numeracion.
    /// Solo se incluyen valores no vacíos; NumeroCasa y Numeracion usan "S/N" si están vacíos. Usado por registro Affinity y por certificado (dirección asegurada).
    /// </summary>
    public static string ConstruirDireccionDesdeInmueble(Certificado.Entidades.Inmueble inmueble)
    {
        var partesDireccion = new List<string>();

        if (!string.IsNullOrWhiteSpace(inmueble.CallePrincipal))
            partesDireccion.Add(inmueble.CallePrincipal.Trim());

        if (!string.IsNullOrWhiteSpace(inmueble.CalleSecundaria))
            partesDireccion.Add(inmueble.CalleSecundaria.Trim());

        if (!string.IsNullOrWhiteSpace(inmueble.Sector))
            partesDireccion.Add(inmueble.Sector.Trim());

        if (!string.IsNullOrWhiteSpace(inmueble.NombreConjunto))
            partesDireccion.Add(inmueble.NombreConjunto.Trim());

        if (!string.IsNullOrWhiteSpace(inmueble.NumeroManzana))
            partesDireccion.Add(inmueble.NumeroManzana.Trim());

        // NumeroCasa: siempre incluir como 6.º campo; si está vacío se muestra "S/N"
        partesDireccion.Add(!string.IsNullOrWhiteSpace(inmueble.NumeroCasa) ? inmueble.NumeroCasa.Trim() : "S/N");

        // Numeracion: siempre incluir como 7.º campo; si está vacío se muestra "S/N"
        partesDireccion.Add(!string.IsNullOrWhiteSpace(inmueble.Numeracion) ? inmueble.Numeracion.Trim() : "S/N");

        if (partesDireccion.Count == 0)
            return "DIRECCIÓN NO ESPECIFICADA";

        return string.Join(" ", partesDireccion).ToUpperInvariant();
    }

    /// <summary>
    /// Construye la dirección del inmueble para visualización en ficha cliente: mismos campos que
    /// <see cref="ConstruirDireccionDesdeInmueble"/> pero unidos por coma y espacio, sin forzar mayúsculas.
    /// </summary>
    /// <param name="inmueble">Inmueble con componentes de dirección.</param>
    /// <returns>Dirección legible; número de casa y numeración aparecen como «S/N» si vienen vacíos (mismo criterio que <see cref="ConstruirDireccionDesdeInmueble"/>).</returns>
    public static string ConstruirDireccionDesdeInmuebleParaFicha(Certificado.Entidades.Inmueble inmueble)
    {
        var partesDireccion = new List<string>();

        if (!string.IsNullOrWhiteSpace(inmueble.CallePrincipal))
        {
            partesDireccion.Add(inmueble.CallePrincipal.Trim());
        }

        if (!string.IsNullOrWhiteSpace(inmueble.CalleSecundaria))
        {
            partesDireccion.Add(inmueble.CalleSecundaria.Trim());
        }

        if (!string.IsNullOrWhiteSpace(inmueble.Sector))
        {
            partesDireccion.Add(inmueble.Sector.Trim());
        }

        if (!string.IsNullOrWhiteSpace(inmueble.NombreConjunto))
        {
            partesDireccion.Add(inmueble.NombreConjunto.Trim());
        }

        if (!string.IsNullOrWhiteSpace(inmueble.NumeroManzana))
        {
            partesDireccion.Add(inmueble.NumeroManzana.Trim());
        }

        partesDireccion.Add(!string.IsNullOrWhiteSpace(inmueble.NumeroCasa) ? inmueble.NumeroCasa.Trim() : "S/N");
        partesDireccion.Add(!string.IsNullOrWhiteSpace(inmueble.Numeracion) ? inmueble.Numeracion.Trim() : "S/N");

        return string.Join(", ", partesDireccion);
    }

    /// <summary>
    /// Resultado con la dirección asegurada completa y los 7 campos por separado para plantillas que muestran cada campo (incl. Número de casa y Numeración).
    /// </summary>
    public sealed record DireccionAseguradaPartes(
        string Full,
        string CallePrincipal,
        string CalleSecundaria,
        string Sector,
        string NombreConjunto,
        string NumeroManzana,
        string NumeroCasa,
        string Numeracion);

    /// <summary>
    /// Construye la dirección asegurada y sus 7 partes desde el inmueble (para variables @prm por campo en plantillas).
    /// NumeroCasa y Numeracion se devuelven como "S/N" cuando están vacíos.
    /// </summary>
    public static DireccionAseguradaPartes ConstruirDireccionConPartes(Certificado.Entidades.Inmueble inmueble)
    {
        static string V(string? v) => string.IsNullOrWhiteSpace(v) ? string.Empty : v.Trim().ToUpperInvariant();
        var numeroCasa = !string.IsNullOrWhiteSpace(inmueble.NumeroCasa) ? inmueble.NumeroCasa.Trim().ToUpperInvariant() : "S/N";
        var numeracion = !string.IsNullOrWhiteSpace(inmueble.Numeracion) ? inmueble.Numeracion.Trim().ToUpperInvariant() : "S/N";
        var callePrincipal = V(inmueble.CallePrincipal);
        var calleSecundaria = V(inmueble.CalleSecundaria);
        var sector = V(inmueble.Sector);
        var nombreConjunto = V(inmueble.NombreConjunto);
        var numeroManzana = V(inmueble.NumeroManzana);
        var full = ConstruirDireccionDesdeInmueble(inmueble);
        return new DireccionAseguradaPartes(full, callePrincipal, calleSecundaria, sector, nombreConjunto, numeroManzana, numeroCasa, numeracion);
    }

    /// <summary>
    /// Construye la dirección asegurada para el certificado: formato completo (CallePrincipal, NumeroCasa, Sector, CalleSecundaria) con " Y ".
    /// Si el resultado es solo texto de placeholders (ej. "CALLE PRINCIPAL Y SECUNDARIA Y SECTOR"), retorna "DIRECCIÓN NO ESPECIFICADA".
    /// </summary>
    public static string ConstruirDireccionAseguradaParaCertificado(Certificado.Entidades.Inmueble inmueble)
    {
        var direccion = ConstruirDireccionCompleta(inmueble);
        return EsTextoPlaceholderDireccion(direccion) ? "DIRECCIÓN NO ESPECIFICADA" : direccion;
    }

    private static bool EsTextoPlaceholderDireccion(string direccion)
    {
        if (string.IsNullOrWhiteSpace(direccion)) return true;
        var n = direccion.Trim().ToUpperInvariant();
        return n == "CALLE PRINCIPAL SECUNDARIA SECTOR"
            || n == "CALLE PRINCIPAL Y SECUNDARIA Y SECTOR"
            || n == "CALLE PRINCIPAL Y SECTOR"
            || n == "CALLE PRINCIPAL SECUNDARIA";
    }

    /// <summary>
    /// Determina las coberturas y datos de bienes
    /// </summary>
    public static (bool tieneCoberturaEstructura, int? estructuraId, string? nombreNegocio) DeterminarCoberturasYBienes(
        Certificado.Entidades.Inmueble inmueble,
        Interviniente intervinienteTitular)
    {
        var tieneCoberturaEstructura = !string.IsNullOrWhiteSpace(inmueble.DetalleEstructura) || 
                                      inmueble.IdCatTipoBien?.Contains("ESTRUCTURA", StringComparison.OrdinalIgnoreCase) == true ||
                                      inmueble.IdCatTipoBien?.Contains("EDIFICACION", StringComparison.OrdinalIgnoreCase) == true;
        
        var estructuraId = tieneCoberturaEstructura ? (int?)1 : null;
        var nombreNegocio = !string.IsNullOrWhiteSpace(intervinienteTitular.RazonSocial) 
            ? intervinienteTitular.RazonSocial 
            : null;

        return (tieneCoberturaEstructura, estructuraId, nombreNegocio);
    }

    /// <summary>
    /// Obtiene datos de teléfono para bienes. Orden: celular → casa → trabajo.
    /// </summary>
    /// <param name="intervinienteTitular">Interviniente titular</param>
    /// <param name="telefonoTrabajo">Opcional. Teléfono de trabajo (Cliente.TelefonoTrabajo) si no hay celular ni casa.</param>
    public static (string telefono, int tipoTelefonoId) ObtenerDatosTelefonoParaBienes(
        Interviniente intervinienteTitular,
        string? telefonoTrabajo = null)
    {
        var (telefono, _, tipoTelefonoId) = ObtenerDatosTelefono(intervinienteTitular, telefonoTrabajo);
        return (telefono, tipoTelefonoId);
    }

    /// <summary>
    /// Obtiene datos de teléfono del interviniente. Orden: celular → casa → trabajo. Si no tiene ninguno, vacío y tipo por defecto.
    /// </summary>
    private static (string Telefono, string TipoTelefonoAcronimo, int TipoTelefonoId) ObtenerDatosTelefono(
        Interviniente? interviniente,
        string? telefonoTrabajo = null)
    {
        if (interviniente == null)
        {
            throw new InvalidOperationException("No se puede obtener teléfono: el interviniente es null");
        }

        if (!string.IsNullOrWhiteSpace(interviniente.Celular))
        {
            return (interviniente.Celular.Trim(), ValoresAdicionales.Cel, 1);
        }

        if (!string.IsNullOrWhiteSpace(interviniente.Telefono))
        {
            return (interviniente.Telefono.Trim(), ValoresAdicionales.Tel, 2);
        }

        if (!string.IsNullOrWhiteSpace(telefonoTrabajo))
        {
            return (telefonoTrabajo.Trim(), ValoresAdicionales.Tel, 2);
        }

        return (string.Empty, ValoresAdicionales.Cel, 1);
    }

    /// <summary>
    /// Construye la dirección completa del inmueble para mostrar en mensajes de error o validación
    /// Versión simplificada que usa formato " Y " como separador
    /// </summary>
    public static string ConstruirDireccionCompleta(Certificado.Entidades.Inmueble inmueble)
    {
        return ConstruirDireccionCompletaInterno(
            inmueble.CallePrincipal,
            inmueble.NumeroCasa,
            inmueble.Sector,
            inmueble.CalleSecundaria);
    }

    /// <summary>
    /// Construye la dirección completa desde un DTO de inmueble
    /// </summary>
    public static string ConstruirDireccionCompletaDesdeDto(Inmuebles.InmuebleDto inmueble)
    {
        return ConstruirDireccionCompletaInterno(
            inmueble.CallePrincipal,
            inmueble.NumeroCasa,
            inmueble.Sector,
            inmueble.CalleSecundaria);
    }

    /// <summary>
    /// Método interno genérico para construir dirección completa desde campos individuales
    /// Elimina duplicación entre ConstruirDireccionCompleta y ConstruirDireccionCompletaDesdeDto
    /// </summary>
    private static string ConstruirDireccionCompletaInterno(
        string? callePrincipal,
        string? numeroCasa,
        string? sector,
        string? calleSecundaria)
    {
        var partes = new List<string>();

        if (!string.IsNullOrWhiteSpace(callePrincipal))
            partes.Add(callePrincipal.ToUpperInvariant());

        if (!string.IsNullOrWhiteSpace(numeroCasa))
            partes.Add(numeroCasa.ToUpperInvariant());

        if (!string.IsNullOrWhiteSpace(sector))
            partes.Add(sector.ToUpperInvariant());

        if (!string.IsNullOrWhiteSpace(calleSecundaria))
            partes.Add(calleSecundaria.ToUpperInvariant());

        var direccion = string.Join(" Y ", partes);

        if (string.IsNullOrWhiteSpace(direccion))
        {
            direccion = "DIRECCIÓN NO ESPECIFICADA";
        }

        return direccion;
    }

    /// <summary>
    /// Normaliza un texto para comparación (mayúsculas, sin espacios extra)
    /// </summary>
    public static string NormalizarTexto(string texto)
    {
        if (string.IsNullOrWhiteSpace(texto))
            return string.Empty;

        return texto.Trim().ToUpperInvariant();
    }

    /// <summary>
    /// Compara si dos inmuebles tienen la misma dirección
    /// </summary>
    public static bool SonDireccionesIguales(
        Ventas.InmuebleCompletoRequest inmueble1,
        Certificado.Entidades.Inmueble inmueble2)
    {
        // Normalizar y comparar los campos principales de la dirección
        var callePrincipal1 = NormalizarTexto(inmueble1.CallePrincipal ?? string.Empty);
        var callePrincipal2 = NormalizarTexto(inmueble2.CallePrincipal ?? string.Empty);

        var numeroCasa1 = NormalizarTexto(inmueble1.NumeroCasa ?? string.Empty);
        var numeroCasa2 = NormalizarTexto(inmueble2.NumeroCasa ?? string.Empty);

        var sector1 = NormalizarTexto(inmueble1.Sector ?? string.Empty);
        var sector2 = NormalizarTexto(inmueble2.Sector ?? string.Empty);

        // Comparar provincia y ciudad
        var mismaProvincia = inmueble1.IdCatProvincia == inmueble2.IdCatProvincia;
        var mismaCiudad = inmueble1.IdCatCiudad == inmueble2.IdCatCiudad;

        // Dos direcciones son iguales si:
        // - Misma provincia y ciudad
        // - Misma calle principal
        // - Mismo número de casa
        // - Mismo sector (si ambos tienen sector)
        return mismaProvincia &&
               mismaCiudad &&
               callePrincipal1 == callePrincipal2 &&
               numeroCasa1 == numeroCasa2 &&
               (string.IsNullOrWhiteSpace(sector1) || string.IsNullOrWhiteSpace(sector2) || sector1 == sector2);
    }
}
