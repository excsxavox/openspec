using SaludSa.Ventas.Core.Certificado.Dominio.Constantes;
using SaludSa.Ventas.Core.Cliente.Dominio.Entidades;

namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Helpers;

/// <summary>
/// Helper compartido para operaciones comunes con Interviniente
/// Elimina duplicación de código entre servicios
/// </summary>
public static class IntervinienteHelper
{
    /// <summary>
    /// Obtiene los datos de teléfono desde un interviniente.
    /// Prioriza celular, luego teléfono convencional. El teléfono es opcional para generación de certificado:
    /// si no tiene ninguno, retorna valores vacíos (cadena vacía y TipoTelefonoId 0).
    /// </summary>
    /// <param name="interviniente">El interviniente del cual obtener el teléfono</param>
    /// <returns>Tupla con (Telefono, TipoTelefonoAcronimo, TipoTelefonoId). Valores vacíos si no hay teléfono.</returns>
    /// <exception cref="InvalidOperationException">Si el interviniente es null</exception>
    public static (string Telefono, string TipoTelefonoAcronimo, int TipoTelefonoId) ObtenerDatosTelefono(
        Interviniente? interviniente)
    {
        if (interviniente == null)
        {
            throw new InvalidOperationException("No se puede obtener teléfono: el interviniente es null");
        }

        // Priorizar celular sobre teléfono convencional
        if (!string.IsNullOrWhiteSpace(interviniente.Celular))
        {
            return (interviniente.Celular.Trim(), ValoresAdicionales.Cel, 1);
        }

        if (!string.IsNullOrWhiteSpace(interviniente.Telefono))
        {
            return (interviniente.Telefono.Trim(), ValoresAdicionales.Tel, 2);
        }

        // Teléfono opcional: permitir generación de certificado sin teléfono
        return (string.Empty, string.Empty, 0);
    }

    /// <summary>
    /// Obtiene el nombre y apellido de un interviniente
    /// Maneja tanto personas como empresas
    /// </summary>
    /// <param name="interviniente">El interviniente del cual obtener nombre y apellido</param>
    /// <returns>Tupla con (Nombre, Apellido)</returns>
    public static (string? Nombre, string Apellido) ObtenerNombreYApellido(Interviniente interviniente)
    {
        var esEmpresa = !string.IsNullOrWhiteSpace(interviniente.RazonSocial);
        
        var nombre = esEmpresa
            ? interviniente.RazonSocial
            : interviniente.Nombres ?? string.Empty;
        
        // Affinity requiere que LastName siempre tenga un valor, incluso para empresas
        var apellido = esEmpresa
            ? "-" // Si es empresa, usar "-" como valor por defecto para cumplir con el requerimiento de Affinity
            : ObtenerApellidoPersona(interviniente.Apellidos);

        return (nombre, apellido);
    }

    private static string ObtenerApellidoPersona(string? apellidos)
    {
        return !string.IsNullOrWhiteSpace(apellidos) ? apellidos : "-";
    }
}
