using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Contratos;
using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Entidades;
using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Repositorios;

namespace SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.CasosDeUso.Helpers;

/// <summary>
/// Helper compartido para construcción de jerarquías de zona y lugar
/// Elimina duplicación de código entre ActualizarUsuarioCasoDeUso, CrearUsuarioCasoDeUso y ObtenerUsuarioCasoDeUso
/// </summary>
public class JerarquiaHelper
{
    private readonly IJerarquiaZonaRepositorio _jerarquiaZonaRepositorio;
    private readonly ILugarRepositorio _lugarRepositorio;

    public JerarquiaHelper(
        IJerarquiaZonaRepositorio jerarquiaZonaRepositorio,
        ILugarRepositorio lugarRepositorio)
    {
        _jerarquiaZonaRepositorio = jerarquiaZonaRepositorio;
        _lugarRepositorio = lugarRepositorio;
    }

    /// <summary>
    /// Construye la jerarquía de zona hacia arriba desde la hoja hasta la raíz
    /// </summary>
    /// <param name="idZona">ID de la zona desde donde comenzar</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>DTO de jerarquía de zona o null si la zona no existe o está inactiva</returns>
    public async Task<ZonaJerarquiaDto?> ConstruirJerarquiaZonaHaciaArribaAsync(
        Guid idZona,
        CancellationToken cancellationToken)
    {
        var zona = await _jerarquiaZonaRepositorio.ObtenerPorIdAsync(idZona, cancellationToken);
        
        if (zona == null || !zona.Activo)
        {
            return null;
        }

        var dto = new ZonaJerarquiaDto(
            IdZona: zona.IdZona,
            TipoZona: zona.TipoZona,
            NombreZona: zona.NombreZona,
            RutaZona: zona.RutaZona,
            Nivel: zona.Nivel,
            ZonaPadre: null
        );

        // Si tiene padre, construir recursivamente hacia arriba
        if (zona.IdZonaPadre.HasValue)
        {
            dto = dto with { ZonaPadre = await ConstruirJerarquiaZonaHaciaArribaAsync(zona.IdZonaPadre.Value, cancellationToken) };
        }

        return dto;
    }

    /// <summary>
    /// Construye la jerarquía de lugar desde la raíz hacia la hoja
    /// Primero encuentra la raíz subiendo por los padres, luego construye hacia abajo hasta la hoja original
    /// </summary>
    /// <param name="idLugarHoja">ID del lugar hoja desde donde comenzar</param>
    /// <param name="fechaCreacion">Fecha de creación del lugar (solo se asigna al nivel raíz)</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>DTO de jerarquía de lugar o null si el lugar no existe o está inactivo</returns>
    public async Task<LugarJerarquiaDto?> ConstruirJerarquiaLugarDesdeRaizAsync(
        Guid idLugarHoja,
        DateTime? fechaCreacion,
        CancellationToken cancellationToken)
    {
        // Paso 1: Obtener lista de lugares desde la hoja hasta la raíz
        var lugaresHaciaRaiz = await ObtenerLugaresHaciaRaizAsync(idLugarHoja, cancellationToken);
        
        if (lugaresHaciaRaiz.Count == 0)
        {
            return null;
        }

        // Paso 2: Si solo hay un lugar, retornar sin padre
        if (lugaresHaciaRaiz.Count == 1)
        {
            return CrearLugarJerarquiaDtoUnico(lugaresHaciaRaiz[0], fechaCreacion);
        }

        // Paso 3: Construir jerarquía desde la hoja hacia la raíz
        var hoja = ConstruirJerarquiaDesdeHojaHaciaRaiz(lugaresHaciaRaiz);

        // Paso 4: Construir jerarquía desde la raíz hacia la hoja (invertida)
        return ConstruirJerarquiaDesdeRaizHaciaHoja(hoja, fechaCreacion);
    }

    /// <summary>
    /// Obtiene la lista de lugares desde la hoja hasta la raíz subiendo por los padres
    /// </summary>
    /// <param name="idLugarHoja">ID del lugar hoja</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Lista de lugares desde la hoja (índice 0) hasta la raíz (último índice)</returns>
    private async Task<List<Lugar>> ObtenerLugaresHaciaRaizAsync(
        Guid idLugarHoja,
        CancellationToken cancellationToken)
    {
        var lugarActual = await _lugarRepositorio.ObtenerPorIdAsync(idLugarHoja, cancellationToken);
        if (lugarActual == null || !lugarActual.Activo)
        {
            return new List<Lugar>();
        }

        var lugaresHaciaRaiz = new List<Lugar>();
        var lugar = lugarActual;
        
        while (lugar != null)
        {
            lugaresHaciaRaiz.Add(lugar);
            if (lugar.IdLugarPadre.HasValue)
            {
                lugar = await _lugarRepositorio.ObtenerPorIdAsync(lugar.IdLugarPadre.Value, cancellationToken);
                if (lugar == null || !lugar.Activo)
                {
                    break;
                }
            }
            else
            {
                break; // Llegamos a la raíz
            }
        }

        return lugaresHaciaRaiz;
    }

    /// <summary>
    /// Crea un DTO de jerarquía de lugar para el caso especial de un solo lugar
    /// </summary>
    /// <param name="lugarUnico">El lugar único</param>
    /// <param name="fechaCreacion">Fecha de creación</param>
    /// <returns>DTO de jerarquía de lugar sin padre</returns>
    private static LugarJerarquiaDto CrearLugarJerarquiaDtoUnico(Lugar lugarUnico, DateTime? fechaCreacion)
    {
        return new LugarJerarquiaDto(
            IdLugar: lugarUnico.IdLugar,
            IdZona: lugarUnico.IdZona,
            CodigoLugar: lugarUnico.CodigoLugar,
            NombreLugar: lugarUnico.NombreLugar,
            LugarPadre: null,
            FechaCreacion: fechaCreacion
        );
    }

    /// <summary>
    /// Construye la jerarquía desde la hoja hacia la raíz
    /// La lista tiene: [Hoja (índice 0), Padre (índice 1), ..., Raíz (último índice)]
    /// </summary>
    /// <param name="lugaresHaciaRaiz">Lista de lugares desde la hoja hasta la raíz</param>
    /// <returns>DTO de la hoja con referencia al padre</returns>
    private static LugarJerarquiaDto ConstruirJerarquiaDesdeHojaHaciaRaiz(List<Lugar> lugaresHaciaRaiz)
    {
        LugarJerarquiaDto? hoja = null;
        for (int i = 0; i < lugaresHaciaRaiz.Count; i++)
        {
            var lugarDto = lugaresHaciaRaiz[i];
            hoja = new LugarJerarquiaDto(
                IdLugar: lugarDto.IdLugar,
                IdZona: lugarDto.IdZona,
                CodigoLugar: lugarDto.CodigoLugar,
                NombreLugar: lugarDto.NombreLugar,
                LugarPadre: hoja, // El elemento anterior es el padre
                FechaCreacion: null // Los niveles anidados no tienen FechaCreacion
            );
        }
        
        return hoja!;
    }

    /// <summary>
    /// Construye la jerarquía desde la raíz hacia la hoja (invertida)
    /// Recopila todos los elementos y los reconstruye desde la raíz hacia la hoja
    /// </summary>
    /// <param name="hoja">DTO de la hoja con referencia al padre</param>
    /// <param name="fechaCreacion">Fecha de creación (solo se asigna al nivel raíz)</param>
    /// <returns>DTO de la raíz con referencia a los hijos</returns>
    private static LugarJerarquiaDto ConstruirJerarquiaDesdeRaizHaciaHoja(LugarJerarquiaDto hoja, DateTime? fechaCreacion)
    {
        // Recopilar todos los elementos desde la hoja hasta la raíz
        var elementos = new List<LugarJerarquiaDto>();
        var temp = hoja;
        while (temp != null)
        {
            elementos.Add(temp);
            temp = temp.LugarPadre;
        }

        // Construir desde la raíz (último elemento) hacia la hoja (primer elemento)
        // Cada elemento apunta al siguiente como "padre" para que la raíz se muestre primero
        LugarJerarquiaDto? raiz = null;
        for (int i = elementos.Count - 1; i >= 0; i--)
        {
            var elemento = elementos[i];
            // Solo el nivel raíz (último elemento) tiene FechaCreacion, los demás tienen null
            var esRaiz = i == elementos.Count - 1;
            raiz = new LugarJerarquiaDto(
                IdLugar: elemento.IdLugar,
                IdZona: elemento.IdZona,
                CodigoLugar: elemento.CodigoLugar,
                NombreLugar: elemento.NombreLugar,
                LugarPadre: raiz, // El elemento anterior será el "padre" (aunque sea hijo conceptualmente)
                FechaCreacion: esRaiz ? fechaCreacion : null
            );
        }

        return raiz!;
    }
}
