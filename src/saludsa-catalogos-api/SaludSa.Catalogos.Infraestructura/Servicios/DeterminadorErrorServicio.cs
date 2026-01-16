using SaludSa.Catalogos.Nucleo.Catalogo.Dominio.Servicios;

namespace SaludSa.Catalogos.Infraestructura.Servicios;

/// <summary>
/// Implementación del servicio determinador de errores
/// </summary>
public class DeterminadorErrorServicio : IDeterminadorErrorServicio
{
    public string DeterminarCodigoError(string? mensajeError)
    {
        if (string.IsNullOrWhiteSpace(mensajeError))
        {
            return "ERROR_DESCONOCIDO";
        }

        var mensaje = mensajeError.ToLowerInvariant();

        if (EsTipoDocumentoNoEncontrado(mensaje))
            return "TIPO_DOCUMENTO_NO_ENCONTRADO";

        if (EsCatalogoNoDisponible(mensaje))
            return "CATALOGO_NO_DISPONIBLE";

        if (EsSponsorNoEncontrado(mensaje))
            return "SPONSOR_NO_ENCONTRADO";

        if (EsSponsorInactivo(mensaje))
            return "SPONSOR_INACTIVO";

        if (EsSponsorInvalido(mensaje))
            return "SPONSOR_INVALIDO";

        if (SonPlanesNoDisponibles(mensaje))
            return "PLANES_NO_DISPONIBLES";

        if (EsServicioNoDisponible(mensaje))
            return "SERVICIO_NO_DISPONIBLE";

        return "ERROR_NEGOCIO";
    }

    private static bool EsTipoDocumentoNoEncontrado(string mensaje) =>
        mensaje.Contains("tipo de documento") && (mensaje.Contains("no existe") || mensaje.Contains("not found"));

    private static bool EsCatalogoNoDisponible(string mensaje) =>
        mensaje.Contains("catálogo") && mensaje.Contains("no está disponible");

    private static bool EsSponsorNoEncontrado(string mensaje) =>
        mensaje.Contains("sponsor") && (mensaje.Contains("no existe") || mensaje.Contains("not found"));

    private static bool EsSponsorInactivo(string mensaje) =>
        mensaje.Contains("no está activo") || mensaje.Contains("inactivo");

    private static bool EsSponsorInvalido(string mensaje) =>
        mensaje.Contains("no es un sponsor") || mensaje.Contains("no es válido");

    private static bool SonPlanesNoDisponibles(string mensaje) =>
        mensaje.Contains("no se encontraron planes") || mensaje.Contains("planes no disponibles");

    private static bool EsServicioNoDisponible(string mensaje) =>
        mensaje.Contains("temporalmente no disponible") || mensaje.Contains("temporarily unavailable");

    public int DeterminarStatusCode(string codigoError)
    {
        return codigoError switch
        {
            "SPONSOR_NO_ENCONTRADO" => 404,
            "TIPO_DOCUMENTO_NO_ENCONTRADO" => 404,
            "PLANES_NO_DISPONIBLES" => 404,
            "SPONSOR_INACTIVO" => 400,
            "SPONSOR_INVALIDO" => 400,
            "VALIDACION_FALLIDA" => 400,
            "CATALOGO_NO_DISPONIBLE" => 503,
            "SERVICIO_NO_DISPONIBLE" => 503,
            _ => 500
        };
    }
}

