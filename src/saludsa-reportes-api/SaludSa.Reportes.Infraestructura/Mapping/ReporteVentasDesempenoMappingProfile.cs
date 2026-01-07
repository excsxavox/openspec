using AutoMapper;
using Reportes.Aplicacion.DTOs;
using Reportes.Infraestructura.Entidades;

namespace Reportes.Infraestructura.Mapping;

/// <summary>
/// Perfil de AutoMapper para Reporte de Ventas y Desempeño
/// Nota: Este perfil está preparado para futuros mapeos si es necesario.
/// Actualmente, los DTOs se crean directamente desde la consulta agregada en el repositorio.
/// </summary>
public class ReporteVentasDesempenoMappingProfile : Profile
{
    public ReporteVentasDesempenoMappingProfile()
    {
        // Mapeo preparado para futuras necesidades
        // Actualmente no se usa porque los DTOs se crean directamente en la consulta LINQ
    }
}

