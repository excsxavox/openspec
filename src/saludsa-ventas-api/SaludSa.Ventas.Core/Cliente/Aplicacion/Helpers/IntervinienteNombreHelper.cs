using SaludSa.Ventas.Core.Cliente.Dominio.Entidades;

namespace SaludSa.Ventas.Core.Cliente.Aplicacion.Helpers;

/// <summary>
/// Helper para construcción de nombres completos de intervinientes.
/// Centraliza la lógica de construcción de nombres para evitar duplicación.
/// </summary>
public static class IntervinienteNombreHelper
{
    private const string SinNombre = "Sin nombre";
    private const string SeparadorNombres = " ";

    /// <summary>
    /// Construye el nombre completo del interviniente.
    /// Prioriza RazonSocial para empresas, luego combina Nombres + Apellidos para personas naturales.
    /// </summary>
    /// <param name="interviniente">Interviniente del cual construir el nombre</param>
    /// <returns>Nombre completo: RazonSocial si existe, sino "Nombres Apellidos", sino "Sin nombre"</returns>
    public static string ConstruirNombreCompleto(Interviniente? interviniente)
    {
        if (interviniente == null)
        {
            return SinNombre;
        }

        if (!string.IsNullOrWhiteSpace(interviniente.RazonSocial))
        {
            return interviniente.RazonSocial;
        }

        var partes = new List<string>();

        if (!string.IsNullOrWhiteSpace(interviniente.Nombres))
        {
            partes.Add(interviniente.Nombres);
        }

        if (!string.IsNullOrWhiteSpace(interviniente.Apellidos))
        {
            partes.Add(interviniente.Apellidos);
        }

        return partes.Count > 0 ? string.Join(SeparadorNombres, partes) : SinNombre;
    }
}
