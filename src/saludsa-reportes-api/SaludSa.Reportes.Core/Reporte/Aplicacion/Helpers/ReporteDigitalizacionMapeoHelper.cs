using System.Text.Json;
using Reportes.Aplicacion.DTOs;
using SaludSa.Compartido.Utilities.Fecha;
using static Reportes.Aplicacion.DTOs.EstadoDocumentosFiltro;

namespace Reportes.Aplicacion.Helpers;

/// <summary>
/// Helper para mapear el nuevo formato de request de digitalización al formato existente
/// </summary>
public static class ReporteDigitalizacionMapeoHelper
{
    /// <summary>
    /// Datos comunes extraídos de un request nuevo para mapeo.
    /// FiltrosDinamicos se construye desde region, zona, agencia, asesor (patrón B).
    /// </summary>
    private sealed class DatosMapeoComunes
    {
        public string? FechaDesdeStr { get; init; }
        public string FechaHastaStr { get; init; } = string.Empty;
        public List<string>? Productos { get; init; }
        public List<string>? Planes { get; init; }
        public List<string>? Sponsors { get; init; }
        public string? Estado { get; init; }
        public string? IdentificacionTitular { get; init; }
        public string? Documentos { get; init; }
        public Dictionary<string, JsonElement>? FiltrosDinamicos { get; init; }
        public List<string>? GruposProducto { get; init; }
        public List<string>? SeleccionadoTodos { get; init; }
    }
    /// <summary>
    /// Convierte un ReporteDigitalizacionConsultaNuevoRequest a ReporteDigitalizacionConsultaRequest
    /// </summary>
    /// <param name="requestNuevo">Request con estructura de busqueda y filtro</param>
    /// <returns>Request en formato estándar para el caso de uso</returns>
    /// <exception cref="ArgumentException">Si fechaHasta es requerida y no está presente</exception>
    public static ReporteDigitalizacionConsultaRequest MapearARequestEstándar(
        ReporteDigitalizacionConsultaNuevoRequest requestNuevo)
    {
        ArgumentNullException.ThrowIfNull(requestNuevo);
        return CrearConsultaRequest(ExtraerDatosComunes(requestNuevo));
    }

    /// <summary>
    /// Convierte un ReporteDigitalizacionConsultaNuevoRequest a ReporteDigitalizacionExportarRequest
    /// </summary>
    /// <param name="requestNuevo">Request con estructura de busqueda y filtro</param>
    /// <returns>Request de exportación en formato estándar</returns>
    /// <exception cref="ArgumentException">Si fechaHasta es requerida y no está presente</exception>
    public static ReporteDigitalizacionExportarRequest MapearARequestExportacion(
        ReporteDigitalizacionConsultaNuevoRequest requestNuevo)
    {
        ArgumentNullException.ThrowIfNull(requestNuevo);
        return CrearExportarRequest(ExtraerDatosComunes(requestNuevo));
    }

    /// <summary>
    /// Convierte un ReporteDigitalizacionExportarNuevoRequest a ReporteDigitalizacionExportarRequest
    /// </summary>
    /// <param name="requestNuevo">Request de exportación con estructura de busqueda y filtro</param>
    /// <returns>Request de exportación en formato estándar</returns>
    /// <exception cref="ArgumentException">Si fechaHasta es requerida y no está presente</exception>
    public static ReporteDigitalizacionExportarRequest MapearARequestExportacion(
        ReporteDigitalizacionExportarNuevoRequest requestNuevo)
    {
        ArgumentNullException.ThrowIfNull(requestNuevo);
        return CrearExportarRequest(ExtraerDatosComunes(requestNuevo));
    }

    private static ReporteDigitalizacionConsultaRequest CrearConsultaRequest(DatosMapeoComunes datosComunes)
    {
        return new ReporteDigitalizacionConsultaRequest(
            datosComunes.FechaHastaStr,
            datosComunes.FechaDesdeStr,
            datosComunes.Productos,
            datosComunes.Planes,
            datosComunes.Sponsors,
            datosComunes.Estado,
            datosComunes.IdentificacionTitular,
            datosComunes.Documentos,
            datosComunes.GruposProducto,
            datosComunes.SeleccionadoTodos
        )
        {
            FiltrosDinamicos = datosComunes.FiltrosDinamicos
        };
    }

    private static ReporteDigitalizacionExportarRequest CrearExportarRequest(DatosMapeoComunes datosComunes)
    {
        return new ReporteDigitalizacionExportarRequest(
            datosComunes.FechaHastaStr,
            datosComunes.FechaDesdeStr,
            datosComunes.Productos,
            datosComunes.Planes,
            datosComunes.Sponsors,
            datosComunes.Estado,
            datosComunes.IdentificacionTitular,
            datosComunes.Documentos,
            datosComunes.GruposProducto,
            datosComunes.SeleccionadoTodos
        )
        {
            FiltrosDinamicos = datosComunes.FiltrosDinamicos
        };
    }

    /// <summary>
    /// Extrae los datos comunes de un request nuevo (consulta o exportar).
    /// Si viene en formato plano (fechaHasta en raíz), usa parámetros planos; si no, usa Busqueda/Filtro.
    /// </summary>
    private static DatosMapeoComunes ExtraerDatosComunes(IRequestDigitalizacionNuevo requestNuevo)
    {
        var usaFormatoPlano = !string.IsNullOrWhiteSpace(requestNuevo.FechaHasta);

        if (usaFormatoPlano)
        {
            var fechas = ExtraerFechasFormatoPlano(requestNuevo.FechaDesde, requestNuevo.FechaHasta);
            var sponsors = requestNuevo.Sponsors?.Count > 0 ? requestNuevo.Sponsors : null;
            var (region, zona, agencia, asesor, gruposProducto) = ExtraerZonificacionFormatoPlano(requestNuevo);
            var filtrosDinamicos = ConstruirFiltrosDinamicos(region, zona, agencia, asesor);

            return new DatosMapeoComunes
            {
                FechaDesdeStr = fechas.FechaDesdeStr,
                FechaHastaStr = fechas.FechaHastaStr,
                Productos = null,
                Planes = null,
                Sponsors = sponsors,
                Estado = null,
                IdentificacionTitular = null,
                Documentos = null,
                FiltrosDinamicos = filtrosDinamicos,
                GruposProducto = gruposProducto,
                SeleccionadoTodos = requestNuevo.SeleccionadoTodos
            };
        }

        var fechasStruct = ExtraerFechas(requestNuevo.Filtro);
        var productos = ExtraerProductos(requestNuevo.Filtro);
        var planes = ExtraerPlanes(requestNuevo.Filtro);
        var sponsorsStruct = ExtraerSponsors(requestNuevo.Busqueda);
        var estado = requestNuevo.Busqueda?.Estado;
        var identificacionTitular = requestNuevo.Busqueda?.IdentificacionTitular;
        var zonificacion = ExtraerZonificacionFormatoBusquedaFiltro(requestNuevo.Filtro);
        var filtrosDinamicosBusqueda = ConstruirFiltrosDinamicos(zonificacion.Region, zonificacion.Zona, zonificacion.Agencia, zonificacion.Asesor);

        var documentos = ExtraerDocumentos(requestNuevo.Busqueda?.Documentos);

        return new DatosMapeoComunes
        {
            FechaDesdeStr = fechasStruct.FechaDesdeStr,
            FechaHastaStr = fechasStruct.FechaHastaStr,
            Productos = productos,
            Planes = planes,
            Sponsors = sponsorsStruct,
            Estado = estado,
            IdentificacionTitular = identificacionTitular,
            Documentos = documentos,
            FiltrosDinamicos = filtrosDinamicosBusqueda,
            GruposProducto = zonificacion.GruposProducto,
            SeleccionadoTodos = requestNuevo.SeleccionadoTodos
        };
    }

    /// <summary>
    /// Construye FiltrosDinamicos desde region, zona, agencia, asesor (patrón B).
    /// Asesor se filtra por ID_VENDEDOR en el repositorio, no por ID_JSON.
    /// </summary>
    private static Dictionary<string, JsonElement>? ConstruirFiltrosDinamicos(
        List<string>? region,
        List<string>? zona,
        List<string>? agencia,
        List<string>? asesor)
    {
        var dict = new Dictionary<string, JsonElement>();
        if (region?.Count > 0) dict["region"] = JsonSerializer.SerializeToElement(region);
        if (zona?.Count > 0) dict["zona"] = JsonSerializer.SerializeToElement(zona);
        if (agencia?.Count > 0) dict["agencia"] = JsonSerializer.SerializeToElement(agencia);
        if (asesor?.Count > 0) dict["asesor"] = JsonSerializer.SerializeToElement(asesor);
        return dict.Count > 0 ? dict : null;
    }

    /// <summary>
    /// Extrae y convierte las fechas del filtro
    /// </summary>
    private static (string? FechaDesdeStr, string FechaHastaStr) ExtraerFechas(FiltroDigitalizacionDto? filtro)
    {
        string? fechaDesdeStr = null;
        if (filtro?.FechaDesde.HasValue == true)
        {
            fechaDesdeStr = Formato.DateTimeToString(filtro.FechaDesde.Value);
        }

        string fechaHastaStr;
        if (filtro != null && filtro.FechaHasta.HasValue)
        {
            fechaHastaStr = Formato.DateTimeToString(filtro.FechaHasta.Value)
                ?? throw new ArgumentException("La fecha hasta no pudo ser convertida a formato válido");
        }
        else
        {
            throw new ArgumentException("El campo 'filtro.fechaHasta' es obligatorio");
        }

        return (fechaDesdeStr, fechaHastaStr);
    }

    /// <summary>
    /// Extrae fechas del formato plano (strings dd/MM/yyyy). FechaHasta es obligatoria.
    /// </summary>
    private static (string? FechaDesdeStr, string FechaHastaStr) ExtraerFechasFormatoPlano(string? fechaDesde, string? fechaHasta)
    {
        if (string.IsNullOrWhiteSpace(fechaHasta))
            throw new ArgumentException("El campo 'fechaHasta' es obligatorio en formato plano.");
        return (string.IsNullOrWhiteSpace(fechaDesde) ? null : fechaDesde.Trim(), fechaHasta.Trim());
    }

    /// <summary>
    /// Extrae zonificación del formato plano (region, zona, sucursal, agencia, asesor, gruposProducto en raíz).
    /// </summary>
    private static (List<string>? Region, List<string>? Zona, List<string>? Agencia, List<string>? Asesor, List<string>? GruposProducto) ExtraerZonificacionFormatoPlano(
        IRequestDigitalizacionNuevo requestNuevo)
    {
        var region = requestNuevo.Region?.Count > 0 ? requestNuevo.Region : null;
        List<string>? zona;
        if (requestNuevo.Zona?.Count > 0)
            zona = requestNuevo.Zona;
        else if (requestNuevo.Sucursal?.Count > 0)
            zona = requestNuevo.Sucursal;
        else
            zona = null;
        var agencia = requestNuevo.Agencia?.Count > 0 ? requestNuevo.Agencia : null;
        var asesor = requestNuevo.Asesor?.Count > 0 ? requestNuevo.Asesor : null;
        var gruposProducto = requestNuevo.GruposProducto?.Count > 0 ? requestNuevo.GruposProducto : null;
        return (region, zona, agencia, asesor, gruposProducto);
    }

    /// <summary>
    /// Extrae zonificación del formato Busqueda/Filtro (Filtro tiene Region, Zona, Agencia, Asesor, GProducto como string).
    /// </summary>
    private static (List<string>? Region, List<string>? Zona, List<string>? Agencia, List<string>? Asesor, List<string>? GruposProducto) ExtraerZonificacionFormatoBusquedaFiltro(
        FiltroDigitalizacionDto? filtro)
    {
        return (
            StringALista(filtro?.Region),
            StringALista(filtro?.Zona),
            StringALista(filtro?.Agencia),
            StringALista(filtro?.Asesor),
            StringALista(filtro?.GProducto)
        );
    }

    private static List<string>? StringALista(string? valor)
    {
        if (string.IsNullOrWhiteSpace(valor))
            return null;
        var items = valor.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Where(s => !string.IsNullOrWhiteSpace(s))
            .ToList();
        return items.Count > 0 ? items : null;
    }

    /// <summary>
    /// Extrae los productos del filtro
    /// </summary>
    private static List<string>? ExtraerProductos(FiltroDigitalizacionDto? filtro)
    {
        if (string.IsNullOrWhiteSpace(filtro?.Productos))
            return null;
        return new List<string> { filtro.Productos };
    }

    /// <summary>
    /// Extrae los planes del filtro
    /// </summary>
    private static List<string>? ExtraerPlanes(FiltroDigitalizacionDto? filtro)
    {
        if (string.IsNullOrWhiteSpace(filtro?.Plan))
            return null;
        return new List<string> { filtro.Plan };
    }

    /// <summary>
    /// Extrae los sponsors de la búsqueda
    /// </summary>
    private static List<string>? ExtraerSponsors(BusquedaDigitalizacionDto? busqueda)
    {
        if (string.IsNullOrWhiteSpace(busqueda?.Sponsor))
            return null;
        return new List<string> { busqueda.Sponsor };
    }

    /// <summary>
    /// Extrae el filtro de documentos para DOCUMENTO_DIGITALIZADO.
    /// Solo retorna valor cuando es "todos", "digitalizados" o "pendientes".
    /// </summary>
    private static string? ExtraerDocumentos(string? documentos)
    {
        var valor = documentos?.Trim().ToLowerInvariant();
        return valor is Todos or Digitalizados or Pendientes ? valor : null;
    }

}
