namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas;

/// <summary>
/// Contexto de zona del usuario expuesto en la respuesta de consulta de ventas.
/// Indica si las ventas devueltas corresponden solo a su zona o también a zonas dependientes, y qué lugares puede filtrar.
/// </summary>
/// <param name="EsSoloMiZona">True si el usuario solo ve sus propias ventas (último nivel); false si ve su zona y zonas dependientes.</param>
/// <param name="EsUltimoNivel">True si se detectó al usuario en el último nivel de jerarquía de zona (zona hoja o todos sus lugares en zonas hoja); false en caso contrario.</param>
/// <param name="Descripcion">Descripción legible del alcance: "Solo sus ventas" o "Ventas de su zona y zonas dependientes".</param>
/// <param name="IdZona">Identificador de la zona del usuario.</param>
/// <param name="IdsZonasVisibles">Identificadores de las zonas que el usuario puede ver (su zona y dependientes). Vacío cuando EsSoloMiZona es true.</param>
/// <param name="IdsLugaresVisibles">Identificadores de los lugares de venta que el usuario puede ver (su lugar y sucursales hijas). Null o vacío si no aplica filtro por lugar.</param>
public record ContextoZonaVentasDto(
    bool EsSoloMiZona,
    bool EsUltimoNivel,
    string Descripcion,
    Guid IdZona,
    IReadOnlyList<Guid> IdsZonasVisibles,
    IReadOnlyList<Guid>? IdsLugaresVisibles = null
)
{
    /// <summary>
    /// Crea el DTO a partir del contexto de zona del usuario.
    /// </summary>
    /// <param name="contexto">Contexto de zona obtenido del servicio de usuarios.</param>
    /// <returns>DTO con descripción amigable para la API.</returns>
    public static ContextoZonaVentasDto DesdeContextoUsuario(ContextoZonaUsuarioDto contexto)
    {
        if (contexto == null)
        {
            return new ContextoZonaVentasDto(
                EsSoloMiZona: true,
                EsUltimoNivel: true,
                Descripcion: "Solo sus ventas",
                IdZona: Guid.Empty,
                IdsZonasVisibles: Array.Empty<Guid>(),
                IdsLugaresVisibles: null);
        }

        var esUltimoNivel = contexto.EsUltimoNivel;
        var descripcion = esUltimoNivel
            ? "Solo sus ventas"
            : "Ventas de su zona y zonas dependientes";

        return new ContextoZonaVentasDto(
            EsSoloMiZona: esUltimoNivel,
            EsUltimoNivel: esUltimoNivel,
            Descripcion: descripcion,
            IdZona: contexto.IdZona,
            IdsZonasVisibles: contexto.IdsZonasVisibles ?? Array.Empty<Guid>(),
            IdsLugaresVisibles: contexto.IdsLugaresVisibles);
    }
}
