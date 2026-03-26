using Reportes.Aplicacion.DTOs;
using Reportes.Dominio.Entidades;
using Reportes.Dominio.Repositorios;

namespace Reportes.Aplicacion.CasosUso;

public class CrearReporteCasoUso
{
    private readonly IReporteRepositorio _repositorio;

    public CrearReporteCasoUso(IReporteRepositorio repositorio)
    {
        _repositorio = repositorio;
    }

    public async Task<ReporteDto> EjecutarAsync(CrearReporteDto dto, CancellationToken cancellationToken = default)
    {
        var reporte = new Reporte(dto.Titulo, dto.Descripcion);
        
        await _repositorio.AgregarAsync(reporte, cancellationToken);

        return new ReporteDto(
            reporte.Id,
            reporte.Titulo,
            reporte.Descripcion,
            reporte.FechaCreacion,
            reporte.FechaGeneracion,
            reporte.Estado
        );
    }
}
