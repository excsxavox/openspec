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

        if (mensaje.Contains("tipo de documento") && (mensaje.Contains("no existe") || mensaje.Contains("not found")))
        {
            return "TIPO_DOCUMENTO_NO_ENCONTRADO";
        }

        if (mensaje.Contains("catálogo") && mensaje.Contains("no está disponible"))
        {
            return "CATALOGO_NO_DISPONIBLE";
        }

        if (mensaje.Contains("sponsor") && (mensaje.Contains("no existe") || mensaje.Contains("not found")))
        {
            return "SPONSOR_NO_ENCONTRADO";
        }

        if (mensaje.Contains("no está activo") || mensaje.Contains("inactivo"))
        {
            return "SPONSOR_INACTIVO";
        }

        if (mensaje.Contains("no es un sponsor") || mensaje.Contains("no es válido"))
        {
            return "SPONSOR_INVALIDO";
        }

        if (mensaje.Contains("no se encontraron planes") || mensaje.Contains("planes no disponibles"))
        {
            return "PLANES_NO_DISPONIBLES";
        }

        if (mensaje.Contains("temporalmente no disponible") || mensaje.Contains("temporarily unavailable"))
        {
            return "SERVICIO_NO_DISPONIBLE";
        }

        return "ERROR_NEGOCIO";
    }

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

