using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Contratos;
using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Repositorios;
using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Entidades;
using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Servicios;
using SaludSa.Compartido.Dominio.Excepciones;
using SaludSa.Compartido.Infraestructura.Conexiones.Servicios;
using SaludSa.Compartido.Logging.Abstractions;

namespace SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.CasosDeUso;

/// <summary>
/// Caso de uso para obtener un usuario por su ID
/// </summary>
public class ObtenerUsuarioCasoDeUso
{
    private readonly IUsuarioRepositorio _usuarioRepositorio;
    private readonly IUsuarioZonaRepositorio _usuarioZonaRepositorio;
    private readonly IUsuarioLugarRepositorio _usuarioLugarRepositorio;
    private readonly IJerarquiaZonaRepositorio _jerarquiaZonaRepositorio;
    private readonly ILugarRepositorio _lugarRepositorio;
    private readonly IServicioPerfilUsuario _servicioPerfilUsuario;

    public ObtenerUsuarioCasoDeUso(
        IUsuarioRepositorio usuarioRepositorio,
        IUsuarioZonaRepositorio usuarioZonaRepositorio,
        IUsuarioLugarRepositorio usuarioLugarRepositorio,
        IJerarquiaZonaRepositorio jerarquiaZonaRepositorio,
        ILugarRepositorio lugarRepositorio,
        IServicioPerfilUsuario servicioPerfilUsuario)
    {
        _usuarioRepositorio = usuarioRepositorio;
        _usuarioZonaRepositorio = usuarioZonaRepositorio;
        _usuarioLugarRepositorio = usuarioLugarRepositorio;
        _jerarquiaZonaRepositorio = jerarquiaZonaRepositorio;
        _lugarRepositorio = lugarRepositorio;
        _servicioPerfilUsuario = servicioPerfilUsuario;
    }

    public async Task<UsuarioRespuesta> EjecutarAsync(
        Guid idUsuario,
        CancellationToken cancellationToken = default)
    {
        var usuario = await _usuarioRepositorio.ObtenerPorIdAsync(idUsuario, cancellationToken);

        if (usuario == null)
        {
            throw new UsuarioNoEncontradoExcepcion(idUsuario);
        }

        // Obtener zona asignada al usuario y construir jerarquía hacia arriba
        ZonaJerarquiaDto? zonaJerarquia = null;
        var usuarioZona = await _usuarioZonaRepositorio.ObtenerPorUsuarioAsync(idUsuario, cancellationToken);
        if (usuarioZona != null && usuarioZona.Activo)
        {
            zonaJerarquia = await ConstruirJerarquiaZonaHaciaArribaAsync(usuarioZona.IdZona, cancellationToken);
        }

        // Obtener lugares asignados al usuario y construir jerarquías desde la raíz hacia la hoja
        var lugaresJerarquia = new List<LugarJerarquiaDto>();
        var usuarioLugares = await _usuarioLugarRepositorio.ObtenerPorUsuarioAsync(idUsuario, cancellationToken);
        var lugaresActivos = usuarioLugares.Where(ul => ul.Activo).ToList();
        
        foreach (var usuarioLugar in lugaresActivos)
        {
            var lugarJerarquia = await ConstruirJerarquiaLugarDesdeRaizAsync(usuarioLugar.IdLugar, usuarioLugar.FechaCreacion, cancellationToken);
            if (lugarJerarquia != null)
            {
                lugaresJerarquia.Add(lugarJerarquia);
            }
        }

        // Obtener el ID del perfil activo del usuario
        var idPerfil = await _servicioPerfilUsuario.ObtenerIdPerfilAsync(idUsuario, cancellationToken);

        return new UsuarioRespuesta(
            usuario.IdUsuario,
            usuario.Correo,
            usuario.Nombre,
            usuario.Apellido,
            usuario.NombreCompleto,
            usuario.Documento,
            usuario.Tipo,
            usuario.Tipo.ToString(),
            usuario.IdCompania,
            idPerfil,
            usuario.Activo,
            usuario.FechaCreacion,
            usuario.FechaModificacion,
            zonaJerarquia,
            lugaresJerarquia,
            usuario.TipoIdentificacion,
            usuario.CodigoIdentificacion,
            usuario.IdAffinity
        );
    }

    /// <summary>
    /// Construye la jerarquía de zona hacia arriba desde la hoja hasta la raíz
    /// </summary>
    private async Task<ZonaJerarquiaDto?> ConstruirJerarquiaZonaHaciaArribaAsync(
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
    private async Task<LugarJerarquiaDto?> ConstruirJerarquiaLugarDesdeRaizAsync(
        Guid idLugarHoja,
        DateTime? fechaCreacion,
        CancellationToken cancellationToken)
    {
        // Paso 1: Encontrar la raíz subiendo por todos los padres
        var lugarActual = await _lugarRepositorio.ObtenerPorIdAsync(idLugarHoja, cancellationToken);
        if (lugarActual == null || !lugarActual.Activo)
        {
            return null;
        }

        // Construir lista de lugares desde la hoja hasta la raíz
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

        // Si solo hay un lugar, retornar sin padre
        if (lugaresHaciaRaiz.Count == 1)
        {
            var lugarUnico = lugaresHaciaRaiz[0];
            return new LugarJerarquiaDto(
                IdLugar: lugarUnico.IdLugar,
                IdZona: lugarUnico.IdZona,
                CodigoLugar: lugarUnico.CodigoLugar,
                NombreLugar: lugarUnico.NombreLugar,
                LugarPadre: null,
                FechaCreacion: fechaCreacion
            );
        }

        // Paso 2: Construir desde la hoja hacia la raíz, luego invertir para retornar la raíz
        // La lista tiene: [Hoja (índice 0), Padre (índice 1), ..., Raíz (último índice)]
        // Primero construimos: Hoja -> Padre -> ... -> Raíz
        // Luego invertimos para que la raíz tenga a sus hijos como "padres" y retornamos la raíz
        
        // Construir desde la hoja hacia la raíz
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

        return raiz;
    }
}
