using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Contratos;

namespace SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Validaciones;

/// <summary>
/// Valida que la zonificación enviada corresponda exactamente a la jerarquía seleccionada:
/// Si JERARQUÍA = región: debe enviar exactamente 1 campo (COD. REGIÓN).
/// Si JERARQUÍA = zona: debe enviar 2 campos (COD. REGIÓN + COD. ZONA).
/// Si JERARQUÍA = agencia: debe enviar 3 campos (COD. REGIÓN + COD. ZONA + COD. AGENCIA).
/// Y así para todos los niveles. Valida que cada ID exista en la compañía y que formen cadena padre-hijo.
/// </summary>
public class ValidacionZonificacionLugaresHandler : ValidacionHandlerBase
{
    private readonly Dictionary<Guid, JerarquiaLugarDto> _lugaresPorId;
    private readonly Dictionary<Guid, int> _nivelesPorIdZona;

    public ValidacionZonificacionLugaresHandler(
        Dictionary<Guid, JerarquiaLugarDto> lugaresPorId,
        Dictionary<Guid, int> nivelesPorIdZona)
    {
        _lugaresPorId = lugaresPorId ?? throw new ArgumentNullException(nameof(lugaresPorId));
        _nivelesPorIdZona = nivelesPorIdZona ?? throw new ArgumentNullException(nameof(nivelesPorIdZona));
    }

    protected override void ValidarEspecifico(FilaCargaMasivaDto fila, List<string> errores)
    {
        if (!fila.IdJerarquia.HasValue || fila.IdJerarquia.Value == Guid.Empty)
            return; // Ya se validó en el handler de campos requeridos

        if (fila.IdsLugares == null || fila.IdsLugares.Count == 0)
            return; // Ya se validó en el handler de campos requeridos

        var nivel = ObtenerNivelJerarquia(fila.IdJerarquia.Value);
        if (!nivel.HasValue)
            return; // Esta validación ya se hizo en ValidacionJerarquiaZonaHandler

        // La zonificación debe corresponder exactamente a la jerarquía seleccionada:
        // REGIÓN = 1 campo (COD. REGIÓN), ZONA = 2 campos (COD. REGIÓN + COD. ZONA), AGENCIA = 3, etc.
        var nivelesRequeridos = nivel.Value;
        if (fila.IdsLugares.Count != nivelesRequeridos)
        {
            errores.Add($"Fila {fila.NumeroFila}: Según la jerarquía seleccionada debe enviar exactamente {nivelesRequeridos} campo(s) de zonificación (ej: REGIÓN=1, ZONA=2, AGENCIA=3). Encontrado: {fila.IdsLugares.Count}.");
            return;
        }

        // Validar que los IDs formen la cadena padre-hijo correspondiente a la zonificación
        ValidarJerarquiaLugaresDinamica(fila, nivelesRequeridos, errores);
    }

    private int? ObtenerNivelJerarquia(Guid idJerarquia)
    {
        if (_nivelesPorIdZona.TryGetValue(idJerarquia, out var nivel))
            return nivel;

        return null;
    }

    /// <summary>
    /// Valida la jerarquía de lugares: primer nivel = raíz, cada siguiente = hijo del anterior (zonificación correspondiente a la jerarquía).
    /// </summary>
    private void ValidarJerarquiaLugaresDinamica(FilaCargaMasivaDto fila, int nivelesRequeridos, List<string> errores)
    {
        JerarquiaLugarDto? lugarPadre = null;

        for (int i = 0; i < nivelesRequeridos && i < fila.IdsLugares.Count; i++)
        {
            var idLugar = fila.IdsLugares[i];
            var numeroNivel = i + 1;

            // Validar que el lugar existe por GUID
            if (!_lugaresPorId.TryGetValue(idLugar, out var lugarActual))
            {
                errores.Add($"Fila {fila.NumeroFila}: El ID de lugar ZONIFICACIÓN NIVEL {numeroNivel} '{idLugar}' no existe en los lugares disponibles de la compañía.");
                return; // No tiene sentido continuar si el lugar no existe
            }

            // Validar que el primer nivel sea un lugar raíz (sin padre)
            if (i == 0 && lugarActual.IdLugarPadre.HasValue)
            {
                errores.Add($"Fila {fila.NumeroFila}: El ID de lugar ZONIFICACIÓN NIVEL {numeroNivel} '{idLugar}' debe ser un lugar raíz (sin padre), pero tiene padre.");
                return;
            }

            // Validar que cada nivel siguiente sea hijo del anterior
            if (i > 0 && (!lugarActual.IdLugarPadre.HasValue || lugarActual.IdLugarPadre.Value != lugarPadre!.IdLugar))
            {
                errores.Add($"Fila {fila.NumeroFila}: El ID de lugar ZONIFICACIÓN NIVEL {numeroNivel} '{idLugar}' debe ser hijo directo del ID de lugar ZONIFICACIÓN NIVEL {i} '{fila.IdsLugares[i - 1]}'.");
                return;
            }

            lugarPadre = lugarActual;
        }
    }
}
