using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Contratos;

namespace SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Validaciones;

/// <summary>
/// Valida que los campos requeridos no estén vacíos.
/// Los campos de jerarquía y zonificación son opcionales si la compañía no tiene zonas/lugares asignados
/// </summary>
public class ValidacionCamposRequeridosHandler : ValidacionHandlerBase
{
    private readonly bool _tieneZonasDisponibles;
    private readonly bool _tieneLugaresDisponibles;

    /// <summary>
    /// Constructor que permite indicar si hay zonas y lugares disponibles para la compañía
    /// </summary>
    /// <param name="tieneZonasDisponibles">Indica si la compañía tiene zonas asignadas</param>
    /// <param name="tieneLugaresDisponibles">Indica si la compañía tiene lugares asignados</param>
    public ValidacionCamposRequeridosHandler(
        bool tieneZonasDisponibles = false,
        bool tieneLugaresDisponibles = false)
    {
        _tieneZonasDisponibles = tieneZonasDisponibles;
        _tieneLugaresDisponibles = tieneLugaresDisponibles;
    }

    protected override void ValidarEspecifico(FilaCargaMasivaDto fila, List<string> errores)
    {
        if (string.IsNullOrWhiteSpace(fila.Nombres))
            errores.Add($"Fila {fila.NumeroFila}: El campo NOMBRES* es requerido");

        if (string.IsNullOrWhiteSpace(fila.Apellidos))
            errores.Add($"Fila {fila.NumeroFila}: El campo APELLIDOS* es requerido");

        if (string.IsNullOrWhiteSpace(fila.TipoIdentificacion))
            errores.Add($"Fila {fila.NumeroFila}: El campo TIPO IDENTIFICACIÓN* es requerido");

        if (string.IsNullOrWhiteSpace(fila.Identificacion))
            errores.Add($"Fila {fila.NumeroFila}: El campo IDENTIFICACIÓN* es requerido");

        if (string.IsNullOrWhiteSpace(fila.Email))
            errores.Add($"Fila {fila.NumeroFila}: El campo EMAIL* es requerido");

        if (!fila.IdPerfil.HasValue || fila.IdPerfil.Value == Guid.Empty)
            errores.Add($"Fila {fila.NumeroFila}: El campo IDPERFIL* es requerido");

        // Solo validar jerarquía si la compañía tiene zonas asignadas
        if (_tieneZonasDisponibles && (!fila.IdJerarquia.HasValue || fila.IdJerarquia.Value == Guid.Empty))
        {
            errores.Add($"Fila {fila.NumeroFila}: El campo ID JERARQUÍA* es requerido porque la compañía tiene zonas asignadas");
        }

        // Solo validar zonificación si la compañía tiene lugares asignados
        if (_tieneLugaresDisponibles && (fila.IdsLugares == null || fila.IdsLugares.Count == 0))
        {
            errores.Add($"Fila {fila.NumeroFila}: Al menos un campo de ZONIFICACIÓN* (ID de lugar) es requerido porque la compañía tiene lugares asignados");
        }
    }
}
