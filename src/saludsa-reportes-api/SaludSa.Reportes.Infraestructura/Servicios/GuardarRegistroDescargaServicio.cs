using Reportes.Aplicacion.Puertos;
using Reportes.Dominio.Repositorios;

namespace Reportes.Infraestructura.Servicios;

/// <summary>
/// Servicio que guarda el registro de descarga en la tabla DescargasReportes.
/// Persiste la información de cada exportación (tipo, usuario, secuencial, fechas).
/// </summary>
public sealed class GuardarRegistroDescargaServicio : IGuardarRegistroDescargaServicio
{
    private readonly IDescargaReporteRepositorio _repositorio;

    /// <summary>
    /// Inicializa el servicio con el repositorio de descargas.
    /// </summary>
    public GuardarRegistroDescargaServicio(IDescargaReporteRepositorio repositorio)
    {
        _repositorio = repositorio ?? throw new ArgumentNullException(nameof(repositorio));
    }

    /// <inheritdoc />
    public Task GuardarRegistroAsync(
        string tipoReporte,
        string usuario,
        int secuencial,
        DateTime? fechaDesdeFiltro = null,
        DateTime? fechaHastaFiltro = null,
        CancellationToken cancellationToken = default)
    {
        return _repositorio.GuardarRegistroAsync(
            tipoReporte,
            usuario,
            secuencial,
            fechaDesdeFiltro,
            fechaHastaFiltro,
            cancellationToken);
    }
}
