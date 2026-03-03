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
    /// Orden: celular → teléfono de casa → teléfono de trabajo (si se proporciona).
    /// </summary>
    /// <param name="interviniente">El interviniente del cual obtener el teléfono</param>
    /// <param name="telefonoTrabajo">Opcional. Teléfono de trabajo (Cliente.TelefonoTrabajo) si no hay celular ni casa.</param>
    public static (string Telefono, string TipoTelefonoAcronimo, int TipoTelefonoId) ObtenerDatosTelefono(
        Interviniente? interviniente,
        string? telefonoTrabajo = null)
    {
        if (interviniente == null)
        {
            throw new InvalidOperationException("No se puede obtener teléfono: el interviniente es null");
        }

        if (!string.IsNullOrWhiteSpace(interviniente.Celular))
            return (interviniente.Celular.Trim(), ValoresAdicionales.Cel, 1);
        if (!string.IsNullOrWhiteSpace(interviniente.Telefono))
            return (interviniente.Telefono.Trim(), ValoresAdicionales.Tel, 2);
        if (!string.IsNullOrWhiteSpace(telefonoTrabajo))
            return (telefonoTrabajo.Trim(), ValoresAdicionales.Tel, 2);
        return (string.Empty, ValoresAdicionales.Cel, 1);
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
