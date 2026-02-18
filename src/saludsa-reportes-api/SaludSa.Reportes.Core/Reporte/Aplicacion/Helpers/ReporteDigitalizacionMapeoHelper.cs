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
    /// Convierte un ReporteDigitalizacionConsultaNuevoRequest a ReporteDigitalizacionConsultaRequest
    /// </summary>
    /// <param name="requestNuevo">Request con estructura de busqueda y filtro</param>
    /// <returns>Request en formato estándar para el caso de uso</returns>
    /// <exception cref="ArgumentException">Si fechaHasta es requerida y no está presente</exception>
    public static ReporteDigitalizacionConsultaRequest MapearARequestEstándar(
        ReporteDigitalizacionConsultaNuevoRequest requestNuevo)
    {
        if (requestNuevo == null)
            throw new ArgumentNullException(nameof(requestNuevo));

        // Convertir fechas ISO a formato dd/MM/yyyy HH:mm:ss
        string? fechaDesdeStr = null;
        string fechaHastaStr;

        if (requestNuevo.Filtro?.FechaDesde.HasValue == true)
        {
            fechaDesdeStr = Formato.DateTimeToString(requestNuevo.Filtro.FechaDesde.Value);
        }

        if (requestNuevo.Filtro != null && requestNuevo.Filtro.FechaHasta.HasValue)
        {
            fechaHastaStr = Formato.DateTimeToString(requestNuevo.Filtro.FechaHasta.Value) 
                ?? throw new ArgumentException("La fecha hasta no pudo ser convertida a formato válido", nameof(requestNuevo));
        }
        else
        {
            throw new ArgumentException("El campo 'filtro.fechaHasta' es obligatorio", nameof(requestNuevo));
        }

        // Mapear productos (puede venir como string único o lista)
        List<string>? productos = null;
        if (!string.IsNullOrWhiteSpace(requestNuevo.Filtro.Productos))
        {
            productos = new List<string> { requestNuevo.Filtro.Productos };
        }

        // Mapear planes (puede venir como string único o lista)
        List<string>? planes = null;
        if (!string.IsNullOrWhiteSpace(requestNuevo.Filtro.Plan))
        {
            planes = new List<string> { requestNuevo.Filtro.Plan };
        }

        // Mapear sponsors (puede venir como GUID desde busqueda.sponsor)
        List<string>? sponsors = null;
        if (!string.IsNullOrWhiteSpace(requestNuevo.Busqueda?.Sponsor))
        {
            sponsors = new List<string> { requestNuevo.Busqueda.Sponsor };
        }

        // Mapear estado desde busqueda.estado
        string? estado = requestNuevo.Busqueda?.Estado;

        // Mapear identificacionTitular desde busqueda.identificacionTitular
        string? identificacionTitular = requestNuevo.Busqueda?.IdentificacionTitular;

        // Construir filtros dinámicos desde filtro (region, zona, agencia, asesor)
        var filtrosDinamicos = new Dictionary<string, JsonElement>();
        
        if (!string.IsNullOrWhiteSpace(requestNuevo.Filtro?.Region))
        {
            filtrosDinamicos["region"] = JsonSerializer.SerializeToElement(requestNuevo.Filtro.Region);
        }
        
        if (!string.IsNullOrWhiteSpace(requestNuevo.Filtro?.Zona))
        {
            filtrosDinamicos["zona"] = JsonSerializer.SerializeToElement(requestNuevo.Filtro.Zona);
        }
        
        if (!string.IsNullOrWhiteSpace(requestNuevo.Filtro?.Agencia))
        {
            filtrosDinamicos["agencia"] = JsonSerializer.SerializeToElement(requestNuevo.Filtro.Agencia);
        }
        
        if (!string.IsNullOrWhiteSpace(requestNuevo.Filtro?.Asesor))
        {
            filtrosDinamicos["asesor"] = JsonSerializer.SerializeToElement(requestNuevo.Filtro.Asesor);
        }

        // Agregar documentos a filtros dinámicos si viene en busqueda
        if (!string.IsNullOrWhiteSpace(requestNuevo.Busqueda?.Documentos))
        {
            filtrosDinamicos["documentos"] = JsonSerializer.SerializeToElement(requestNuevo.Busqueda.Documentos);
        }

        // Agregar gProducto a filtros dinámicos si viene en filtro
        if (!string.IsNullOrWhiteSpace(requestNuevo.Filtro?.GProducto))
        {
            filtrosDinamicos["gProducto"] = JsonSerializer.SerializeToElement(requestNuevo.Filtro.GProducto);
        }

        var request = new ReporteDigitalizacionConsultaRequest(
            fechaHastaStr,
            fechaDesdeStr,
            productos,
            planes,
            sponsors,
            estado,
            identificacionTitular
        )
        {
            FiltrosDinamicos = filtrosDinamicos.Count > 0 ? filtrosDinamicos : null
        };

        return request;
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
        if (requestNuevo == null)
            throw new ArgumentNullException(nameof(requestNuevo));

        // Convertir fechas ISO a formato dd/MM/yyyy HH:mm:ss
        string? fechaDesdeStr = null;
        string fechaHastaStr;

        if (requestNuevo.Filtro?.FechaDesde.HasValue == true)
        {
            fechaDesdeStr = Formato.DateTimeToString(requestNuevo.Filtro.FechaDesde.Value);
        }

        if (requestNuevo.Filtro != null && requestNuevo.Filtro.FechaHasta.HasValue)
        {
            fechaHastaStr = Formato.DateTimeToString(requestNuevo.Filtro.FechaHasta.Value) 
                ?? throw new ArgumentException("La fecha hasta no pudo ser convertida a formato válido", nameof(requestNuevo));
        }
        else
        {
            throw new ArgumentException("El campo 'filtro.fechaHasta' es obligatorio", nameof(requestNuevo));
        }

        // Mapear productos (puede venir como string único o lista)
        List<string>? productos = null;
        if (!string.IsNullOrWhiteSpace(requestNuevo.Filtro.Productos))
        {
            productos = new List<string> { requestNuevo.Filtro.Productos };
        }

        // Mapear planes (puede venir como string único o lista)
        List<string>? planes = null;
        if (!string.IsNullOrWhiteSpace(requestNuevo.Filtro.Plan))
        {
            planes = new List<string> { requestNuevo.Filtro.Plan };
        }

        // Mapear sponsors (puede venir como GUID desde busqueda.sponsor)
        List<string>? sponsors = null;
        if (!string.IsNullOrWhiteSpace(requestNuevo.Busqueda?.Sponsor))
        {
            sponsors = new List<string> { requestNuevo.Busqueda.Sponsor };
        }

        // Mapear estado desde busqueda.estado
        string? estado = requestNuevo.Busqueda?.Estado;

        // Mapear identificacionTitular desde busqueda.identificacionTitular
        string? identificacionTitular = requestNuevo.Busqueda?.IdentificacionTitular;

        // Construir filtros dinámicos desde filtro (region, zona, agencia, asesor)
        var filtrosDinamicos = new Dictionary<string, JsonElement>();
        
        if (!string.IsNullOrWhiteSpace(requestNuevo.Filtro?.Region))
        {
            filtrosDinamicos["region"] = JsonSerializer.SerializeToElement(requestNuevo.Filtro.Region);
        }
        
        if (!string.IsNullOrWhiteSpace(requestNuevo.Filtro?.Zona))
        {
            filtrosDinamicos["zona"] = JsonSerializer.SerializeToElement(requestNuevo.Filtro.Zona);
        }
        
        if (!string.IsNullOrWhiteSpace(requestNuevo.Filtro?.Agencia))
        {
            filtrosDinamicos["agencia"] = JsonSerializer.SerializeToElement(requestNuevo.Filtro.Agencia);
        }
        
        if (!string.IsNullOrWhiteSpace(requestNuevo.Filtro?.Asesor))
        {
            filtrosDinamicos["asesor"] = JsonSerializer.SerializeToElement(requestNuevo.Filtro.Asesor);
        }

        // Agregar documentos a filtros dinámicos si viene en busqueda
        if (!string.IsNullOrWhiteSpace(requestNuevo.Busqueda?.Documentos))
        {
            filtrosDinamicos["documentos"] = JsonSerializer.SerializeToElement(requestNuevo.Busqueda.Documentos);
        }

        // Agregar gProducto a filtros dinámicos si viene en filtro
        if (!string.IsNullOrWhiteSpace(requestNuevo.Filtro?.GProducto))
        {
            filtrosDinamicos["gProducto"] = JsonSerializer.SerializeToElement(requestNuevo.Filtro.GProducto);
        }

        var request = new ReporteDigitalizacionExportarRequest(
            fechaHastaStr,
            fechaDesdeStr,
            productos,
            planes,
            sponsors,
            estado,
            identificacionTitular
        )
        {
            FiltrosDinamicos = filtrosDinamicos.Count > 0 ? filtrosDinamicos : null
        };

        return request;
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
        if (requestNuevo == null)
            throw new ArgumentNullException(nameof(requestNuevo));

        // Convertir fechas ISO a formato dd/MM/yyyy HH:mm:ss
        string? fechaDesdeStr = null;
        string fechaHastaStr;

        if (requestNuevo.Filtro?.FechaDesde.HasValue == true)
        {
            fechaDesdeStr = Formato.DateTimeToString(requestNuevo.Filtro.FechaDesde.Value);
        }

        if (requestNuevo.Filtro != null && requestNuevo.Filtro.FechaHasta.HasValue)
        {
            fechaHastaStr = Formato.DateTimeToString(requestNuevo.Filtro.FechaHasta.Value) 
                ?? throw new ArgumentException("La fecha hasta no pudo ser convertida a formato válido", nameof(requestNuevo));
        }
        else
        {
            throw new ArgumentException("El campo 'filtro.fechaHasta' es obligatorio", nameof(requestNuevo));
        }

        // Mapear productos (puede venir como string único o lista)
        List<string>? productos = null;
        if (!string.IsNullOrWhiteSpace(requestNuevo.Filtro.Productos))
        {
            productos = new List<string> { requestNuevo.Filtro.Productos };
        }

        // Mapear planes (puede venir como string único o lista)
        List<string>? planes = null;
        if (!string.IsNullOrWhiteSpace(requestNuevo.Filtro.Plan))
        {
            planes = new List<string> { requestNuevo.Filtro.Plan };
        }

        // Mapear sponsors (puede venir como GUID desde busqueda.sponsor)
        List<string>? sponsors = null;
        if (!string.IsNullOrWhiteSpace(requestNuevo.Busqueda?.Sponsor))
        {
            sponsors = new List<string> { requestNuevo.Busqueda.Sponsor };
        }

        // Mapear estado desde busqueda.estado
        string? estado = requestNuevo.Busqueda?.Estado;

        // Mapear identificacionTitular desde busqueda.identificacionTitular
        string? identificacionTitular = requestNuevo.Busqueda?.IdentificacionTitular;

        // Construir filtros dinámicos desde filtro (region, zona, agencia, asesor)
        var filtrosDinamicos = new Dictionary<string, JsonElement>();
        
        if (!string.IsNullOrWhiteSpace(requestNuevo.Filtro?.Region))
        {
            filtrosDinamicos["region"] = JsonSerializer.SerializeToElement(requestNuevo.Filtro.Region);
        }
        
        if (!string.IsNullOrWhiteSpace(requestNuevo.Filtro?.Zona))
        {
            filtrosDinamicos["zona"] = JsonSerializer.SerializeToElement(requestNuevo.Filtro.Zona);
        }
        
        if (!string.IsNullOrWhiteSpace(requestNuevo.Filtro?.Agencia))
        {
            filtrosDinamicos["agencia"] = JsonSerializer.SerializeToElement(requestNuevo.Filtro.Agencia);
        }
        
        if (!string.IsNullOrWhiteSpace(requestNuevo.Filtro?.Asesor))
        {
            filtrosDinamicos["asesor"] = JsonSerializer.SerializeToElement(requestNuevo.Filtro.Asesor);
        }

        // Agregar documentos a filtros dinámicos si viene en busqueda
        if (!string.IsNullOrWhiteSpace(requestNuevo.Busqueda?.Documentos))
        {
            filtrosDinamicos["documentos"] = JsonSerializer.SerializeToElement(requestNuevo.Busqueda.Documentos);
        }

        // Agregar gProducto a filtros dinámicos si viene en filtro
        if (!string.IsNullOrWhiteSpace(requestNuevo.Filtro?.GProducto))
        {
            filtrosDinamicos["gProducto"] = JsonSerializer.SerializeToElement(requestNuevo.Filtro.GProducto);
        }

        var request = new ReporteDigitalizacionExportarRequest(
            fechaHastaStr,
            fechaDesdeStr,
            productos,
            planes,
            sponsors,
            estado,
            identificacionTitular
        )
        {
            FiltrosDinamicos = filtrosDinamicos.Count > 0 ? filtrosDinamicos : null
        };

        return request;
    }
}
