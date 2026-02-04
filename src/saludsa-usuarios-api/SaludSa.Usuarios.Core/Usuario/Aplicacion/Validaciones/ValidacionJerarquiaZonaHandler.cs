using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Contratos;

namespace SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Validaciones;

/// <summary>
/// Valida que el ID JERARQUÍA exista en las zonas disponibles de la compañía
/// </summary>
public class ValidacionJerarquiaZonaHandler : ValidacionHandlerBase
{
    private readonly Dictionary<Guid, int> _nivelesPorIdZona; // Diccionario de ID de zona -> nivel

    public ValidacionJerarquiaZonaHandler(
        Dictionary<Guid, int> nivelesPorIdZona)
    {
        _nivelesPorIdZona = nivelesPorIdZona ?? throw new ArgumentNullException(nameof(nivelesPorIdZona));
    }

    protected override void ValidarEspecifico(FilaCargaMasivaDto fila, List<string> errores)
    {
        if (!fila.IdJerarquia.HasValue || fila.IdJerarquia.Value == Guid.Empty)
            return; // Ya se validó en el handler de campos requeridos

        // Validar que el ID de zona existe en las zonas disponibles
        if (!_nivelesPorIdZona.ContainsKey(fila.IdJerarquia.Value))
        {
            errores.Add($"Fila {fila.NumeroFila}: El ID JERARQUÍA '{fila.IdJerarquia.Value}' no existe en las zonas disponibles de la compañía.");
        }
    }
}
