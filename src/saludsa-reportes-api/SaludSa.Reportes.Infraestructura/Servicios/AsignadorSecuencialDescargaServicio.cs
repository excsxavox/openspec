using Reportes.Aplicacion.Puertos;
using Reportes.Dominio.Repositorios;

namespace Reportes.Infraestructura.Servicios;

/// <summary>
/// Servicio que obtiene el último número secuencial y asigna el siguiente para un tipo de reporte.
/// Usa el repositorio para la operación atómica en base de datos.
/// </summary>
public sealed class AsignadorSecuencialDescargaServicio : IAsignadorSecuencialDescargaServicio
{
    private readonly IDescargaReporteRepositorio _repositorio;

    /// <summary>
    /// Inicializa el servicio con el repositorio de descargas.
    /// </summary>
    public AsignadorSecuencialDescargaServicio(IDescargaReporteRepositorio repositorio)
    {
        _repositorio = repositorio ?? throw new ArgumentNullException(nameof(repositorio));
    }

    /// <inheritdoc />
    public Task<int> ObtenerSiguienteSecuencialAsync(
        string tipoReporte,
        string usuario,
        DateTime? fechaDesdeFiltro = null,
        DateTime? fechaHastaFiltro = null,
        CancellationToken cancellationToken = default)
    {
        return _repositorio.AsignarSiguienteSecuencialAsync(
            tipoReporte,
            usuario,
            fechaDesdeFiltro,
            fechaHastaFiltro,
            cancellationToken);
    }
}
