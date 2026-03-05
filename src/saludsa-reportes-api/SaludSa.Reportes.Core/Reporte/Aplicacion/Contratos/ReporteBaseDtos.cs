using System.Text.Json;
using System.Text.Json.Serialization;

namespace Reportes.Aplicacion.DTOs;

#region DTOs Base de Reportes

/// <summary>
/// DTO base para representar un reporte
/// </summary>
/// <param name="Id">Identificador único del reporte</param>
/// <param name="Titulo">Título del reporte</param>
/// <param name="Descripcion">Descripción del reporte</param>
/// <param name="FechaCreacion">Fecha en que se creó el reporte</param>
/// <param name="FechaGeneracion">Fecha en que se generó el reporte (puede ser null si aún no se ha generado)</param>
/// <param name="Estado">Estado actual del reporte</param>
public record ReporteDto(
    Guid Id,
    string Titulo,
    string Descripcion,
    DateTime FechaCreacion,
    DateTime? FechaGeneracion,
    string Estado
);

/// <summary>
/// DTO para crear un nuevo reporte
/// </summary>
/// <param name="Titulo">Título del reporte a crear</param>
/// <param name="Descripcion">Descripción del reporte a crear</param>
public record CrearReporteDto(
    string Titulo,
    string Descripcion
);

#endregion

#region DTOs para Filtros Compartidos

/// <summary>
/// Opciones disponibles para filtro de Sponsors
/// </summary>
/// <param name="Id">Identificador único del sponsor</param>
/// <param name="Codigo">Código del sponsor</param>
/// <param name="Nombre">Nombre del sponsor</param>
public record SponsorFiltroDto(
    string Id,
    string Codigo,
    string Nombre
);

/// <summary>
/// Opciones disponibles para filtro de Tipos de Producto
/// </summary>
/// <param name="Id">Identificador único del tipo de producto</param>
/// <param name="Nombre">Nombre del tipo de producto</param>
public record TipoProductoFiltroDto(
    string Id,
    string Nombre
);

/// <summary>
/// Opciones disponibles para filtro de Productos
/// </summary>
/// <param name="Id">Identificador único del producto</param>
/// <param name="Codigo">Código del producto</param>
/// <param name="Nombre">Nombre del producto</param>
/// <param name="TipoProductoId">Identificador del tipo de producto al que pertenece</param>
public record ProductoFiltroDto(
    string Id,
    string Codigo,
    string Nombre,
    string TipoProductoId
);

/// <summary>
/// Opciones disponibles para filtro de Planes
/// </summary>
/// <param name="Id">Identificador único del plan</param>
/// <param name="Codigo">Código del plan</param>
/// <param name="Nombre">Nombre del plan</param>
/// <param name="ProductoId">Identificador del producto al que pertenece</param>
public record PlanFiltroDto(
    string Id,
    string Codigo,
    string Nombre,
    string ProductoId
);

/// <summary>
/// Opciones disponibles para filtro de Agencias
/// </summary>
/// <param name="Id">Identificador único de la agencia</param>
/// <param name="Codigo">Código de la agencia</param>
/// <param name="Nombre">Nombre de la agencia</param>
/// <param name="Ciudad">Ciudad donde se encuentra la agencia</param>
/// <param name="Provincia">Provincia donde se encuentra la agencia</param>
public record AgenciaFiltroDto(
    string Id,
    string Codigo,
    string Nombre,
    string Ciudad,
    string Provincia
);

/// <summary>
/// Opciones disponibles para filtro de Ciudades
/// </summary>
/// <param name="Nombre">Nombre de la ciudad</param>
public record CiudadFiltroDto(
    string Nombre
);

/// <summary>
/// Opciones disponibles para filtro de Provincias
/// </summary>
/// <param name="Nombre">Nombre de la provincia</param>
public record ProvinciaFiltroDto(
    string Nombre
);

/// <summary>
/// Opciones disponibles para filtro de Vendedores
/// </summary>
/// <param name="Id">Identificador único del vendedor</param>
/// <param name="Codigo">Código del vendedor</param>
/// <param name="Nombre">Nombre completo del vendedor</param>
/// <param name="Cargo">Cargo o perfil del vendedor (opcional)</param>
public record VendedorFiltroDto(
    string Id,
    string Codigo,
    string Nombre,
    string? Cargo = null
);

#endregion

