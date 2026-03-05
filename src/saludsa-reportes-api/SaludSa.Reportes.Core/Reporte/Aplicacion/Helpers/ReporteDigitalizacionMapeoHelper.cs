using System.Text.Json;
using Reportes.Aplicacion.DTOs;
using SaludSa.Compartido.Utilities.Fecha;

namespace Reportes.Aplicacion.Helpers;

/// <summary>
/// Helper para mapear el nuevo formato de request de digitalización al formato existente
/// </summary>
public static class ReporteDigitalizacionMapeoHelper
{
    /// <summary>
    /// Datos comunes extraídos de un request nuevo para mapeo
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
        public Dictionary<string, JsonElement>? FiltrosDinamicos { get; init; }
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
        var datosComunes = ExtraerDatosComunes(requestNuevo);

        return new ReporteDigitalizacionConsultaRequest(
            datosComunes.FechaHastaStr,
            datosComunes.FechaDesdeStr,
            datosComunes.Productos,
            datosComunes.Planes,
            datosComunes.Sponsors,
            datosComunes.Estado,
            datosComunes.IdentificacionTitular
        )
        {
            FiltrosDinamicos = datosComunes.FiltrosDinamicos
        };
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
        var datosComunes = ExtraerDatosComunes(requestNuevo);

        return new ReporteDigitalizacionExportarRequest(
            datosComunes.FechaHastaStr,
            datosComunes.FechaDesdeStr,
            datosComunes.Productos,
            datosComunes.Planes,
            datosComunes.Sponsors,
            datosComunes.Estado,
            datosComunes.IdentificacionTitular
        )
        {
            FiltrosDinamicos = datosComunes.FiltrosDinamicos
        };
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
        var datosComunes = ExtraerDatosComunes(requestNuevo);

        return new ReporteDigitalizacionExportarRequest(
            datosComunes.FechaHastaStr,
            datosComunes.FechaDesdeStr,
            datosComunes.Productos,
            datosComunes.Planes,
            datosComunes.Sponsors,
            datosComunes.Estado,
            datosComunes.IdentificacionTitular
        )
        {
            FiltrosDinamicos = datosComunes.FiltrosDinamicos
        };
    }

    /// <summary>
    /// Extrae los datos comunes de un request nuevo (sobrecarga para ReporteDigitalizacionConsultaNuevoRequest).
    /// Si viene en formato plano (fechaHasta/sponsors en raíz), usa esos parámetros y los filtros planos (zona, sucursal, agencia, perfiles, tipoReporte, etc.).
    /// </summary>
    private static DatosMapeoComunes ExtraerDatosComunes(ReporteDigitalizacionConsultaNuevoRequest requestNuevo)
    {
        var usaFormatoPlano = !string.IsNullOrWhiteSpace(requestNuevo.FechaHasta);

        if (usaFormatoPlano)
        {
            var fechas = ExtraerFechasFormatoPlano(requestNuevo.FechaDesde, requestNuevo.FechaHasta);
            var sponsors = requestNuevo.Sponsors?.Count > 0 ? requestNuevo.Sponsors : null;
            var filtrosDinamicos = ConstruirFiltrosDinamicosFormatoPlano(
                requestNuevo.Zona,
                requestNuevo.Sucursal,
                requestNuevo.Agencia,
                requestNuevo.Perfiles,
                requestNuevo.NombreUsuario,
                requestNuevo.SeleccionadoTodos,
                requestNuevo.TipoReporte);

            return new DatosMapeoComunes
            {
                FechaDesdeStr = fechas.FechaDesdeStr,
                FechaHastaStr = fechas.FechaHastaStr,
                Productos = null,
                Planes = null,
                Sponsors = sponsors,
                Estado = null,
                IdentificacionTitular = null,
                FiltrosDinamicos = filtrosDinamicos.Count > 0 ? filtrosDinamicos : null
            };
        }

        var fechasStruct = ExtraerFechas(requestNuevo.Filtro);
        var productos = ExtraerProductos(requestNuevo.Filtro);
        var planes = ExtraerPlanes(requestNuevo.Filtro);
        var sponsorsStruct = ExtraerSponsors(requestNuevo.Busqueda);
        var estado = requestNuevo.Busqueda?.Estado;
        var identificacionTitular = requestNuevo.Busqueda?.IdentificacionTitular;
        var filtrosDinamicosStruct = ConstruirFiltrosDinamicos(requestNuevo.Busqueda, requestNuevo.Filtro);

        return new DatosMapeoComunes
        {
            FechaDesdeStr = fechasStruct.FechaDesdeStr,
            FechaHastaStr = fechasStruct.FechaHastaStr,
            Productos = productos,
            Planes = planes,
            Sponsors = sponsorsStruct,
            Estado = estado,
            IdentificacionTitular = identificacionTitular,
            FiltrosDinamicos = filtrosDinamicosStruct.Count > 0 ? filtrosDinamicosStruct : null
        };
    }

    /// <summary>
    /// Extrae los datos comunes de un request nuevo (sobrecarga para ReporteDigitalizacionExportarNuevoRequest).
    /// Si viene en formato plano, usa los mismos criterios que para consulta.
    /// </summary>
    private static DatosMapeoComunes ExtraerDatosComunes(ReporteDigitalizacionExportarNuevoRequest requestNuevo)
    {
        var usaFormatoPlano = !string.IsNullOrWhiteSpace(requestNuevo.FechaHasta);

        if (usaFormatoPlano)
        {
            var fechas = ExtraerFechasFormatoPlano(requestNuevo.FechaDesde, requestNuevo.FechaHasta);
            var sponsors = requestNuevo.Sponsors?.Count > 0 ? requestNuevo.Sponsors : null;
            var filtrosDinamicos = ConstruirFiltrosDinamicosFormatoPlano(
                requestNuevo.Zona,
                requestNuevo.Sucursal,
                requestNuevo.Agencia,
                requestNuevo.Perfiles,
                requestNuevo.NombreUsuario,
                requestNuevo.SeleccionadoTodos,
                requestNuevo.TipoReporte);

            return new DatosMapeoComunes
            {
                FechaDesdeStr = fechas.FechaDesdeStr,
                FechaHastaStr = fechas.FechaHastaStr,
                Productos = null,
                Planes = null,
                Sponsors = sponsors,
                Estado = null,
                IdentificacionTitular = null,
                FiltrosDinamicos = filtrosDinamicos.Count > 0 ? filtrosDinamicos : null
            };
        }

        var fechasStruct = ExtraerFechas(requestNuevo.Filtro);
        var productos = ExtraerProductos(requestNuevo.Filtro);
        var planes = ExtraerPlanes(requestNuevo.Filtro);
        var sponsorsStruct = ExtraerSponsors(requestNuevo.Busqueda);
        var estado = requestNuevo.Busqueda?.Estado;
        var identificacionTitular = requestNuevo.Busqueda?.IdentificacionTitular;
        var filtrosDinamicosStruct = ConstruirFiltrosDinamicos(requestNuevo.Busqueda, requestNuevo.Filtro);

        return new DatosMapeoComunes
        {
            FechaDesdeStr = fechasStruct.FechaDesdeStr,
            FechaHastaStr = fechasStruct.FechaHastaStr,
            Productos = productos,
            Planes = planes,
            Sponsors = sponsorsStruct,
            Estado = estado,
            IdentificacionTitular = identificacionTitular,
            FiltrosDinamicos = filtrosDinamicosStruct.Count > 0 ? filtrosDinamicosStruct : null
        };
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
    /// Construye filtros dinámicos desde el formato plano (zona, sucursal, agencia, perfiles, nombreUsuario, seleccionadoTodos, tipoReporte).
    /// Las listas se serializan como JSON array para que FiltrosDinamicosHelper las procese.
    /// </summary>
    private static Dictionary<string, JsonElement> ConstruirFiltrosDinamicosFormatoPlano(
        List<string>? zona,
        List<string>? sucursal,
        List<string>? agencia,
        List<string>? perfiles,
        List<string>? nombreUsuario,
        List<string>? seleccionadoTodos,
        string? tipoReporte)
    {
        var filtrosDinamicos = new Dictionary<string, JsonElement>();

        if (zona?.Count > 0)
            filtrosDinamicos["zona"] = JsonSerializer.SerializeToElement(zona);
        if (sucursal?.Count > 0)
            filtrosDinamicos["sucursal"] = JsonSerializer.SerializeToElement(sucursal);
        if (agencia?.Count > 0)
            filtrosDinamicos["agencia"] = JsonSerializer.SerializeToElement(agencia);
        if (perfiles?.Count > 0)
            filtrosDinamicos["perfiles"] = JsonSerializer.SerializeToElement(perfiles);
        if (nombreUsuario?.Count > 0)
            filtrosDinamicos["nombreUsuario"] = JsonSerializer.SerializeToElement(nombreUsuario);
        if (seleccionadoTodos?.Count > 0)
            filtrosDinamicos["seleccionadoTodos"] = JsonSerializer.SerializeToElement(seleccionadoTodos);
        if (!string.IsNullOrWhiteSpace(tipoReporte))
            filtrosDinamicos["tipoReporte"] = JsonSerializer.SerializeToElement(tipoReporte.Trim());

        return filtrosDinamicos;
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
    /// Construye los filtros dinámicos desde busqueda y filtro
    /// </summary>
    private static Dictionary<string, JsonElement> ConstruirFiltrosDinamicos(
        BusquedaDigitalizacionDto? busqueda,
        FiltroDigitalizacionDto? filtro)
    {
        var filtrosDinamicos = new Dictionary<string, JsonElement>();

        if (!string.IsNullOrWhiteSpace(filtro?.Region))
        {
            filtrosDinamicos["region"] = JsonSerializer.SerializeToElement(filtro.Region);
        }

        if (!string.IsNullOrWhiteSpace(filtro?.Zona))
        {
            filtrosDinamicos["zona"] = JsonSerializer.SerializeToElement(filtro.Zona);
        }

        if (!string.IsNullOrWhiteSpace(filtro?.Agencia))
        {
            filtrosDinamicos["agencia"] = JsonSerializer.SerializeToElement(filtro.Agencia);
        }

        if (!string.IsNullOrWhiteSpace(filtro?.Asesor))
        {
            filtrosDinamicos["asesor"] = JsonSerializer.SerializeToElement(filtro.Asesor);
        }

        if (!string.IsNullOrWhiteSpace(busqueda?.Documentos))
        {
            filtrosDinamicos["documentos"] = JsonSerializer.SerializeToElement(busqueda.Documentos);
        }

        if (!string.IsNullOrWhiteSpace(filtro?.GProducto))
        {
            filtrosDinamicos["gProducto"] = JsonSerializer.SerializeToElement(filtro.GProducto);
        }

        return filtrosDinamicos;
    }
}
