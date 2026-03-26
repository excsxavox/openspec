using SaludSa.Compartido.Infraestructura.Servicios;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Contratos;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Puertos;
using SaludSa.Ventas.Core.Certificado.Dominio.Repositorios;
using SaludSa.Ventas.Core.Certificado.Dominio.Servicios;
using SaludSa.Ventas.Core.Certificado.Entidades;

namespace SaludSa.Ventas.Core.Certificado.Aplicacion.CasosDeUso;

/// <summary>
/// Caso de uso para obtener un certificado existente del almacenamiento
/// </summary>
public class ObtenerCertificadoExistenteCasoDeUso : IObtenerCertificadoExistenteCasoDeUso
{
    private readonly IServicioBlobStorage _servicioBlobStorage;
    private readonly IDocumentoRepositorio _documentoRepositorio;

    public ObtenerCertificadoExistenteCasoDeUso(
        IServicioBlobStorage servicioBlobStorage,
        IDocumentoRepositorio documentoRepositorio)
    {
        _servicioBlobStorage = servicioBlobStorage;
        _documentoRepositorio = documentoRepositorio;
    }

    public async Task<byte[]?> ObtenerAsync(
        Guid? idVentas,
        string numeroCertificado,
        CancellationToken cancellationToken = default)
    {
        Documento? documento = null;

        if (idVentas.HasValue && idVentas.Value != Guid.Empty)
        {
            var documentos = await _documentoRepositorio.ConsultarTodosAsync(
                new ConsultarDocumentosFiltros(
                    IdVentas: idVentas.Value,
                    NumeroCertificado: numeroCertificado),
                cancellationToken);

            documento = documentos
                .FirstOrDefault(d => d.Activo && d.NumeroCertificado == numeroCertificado);
        }
        else
        {
            documento = await _documentoRepositorio.ObtenerPorNumeroCertificadoConTrackingAsync(
                numeroCertificado,
                cancellationToken);
        }

        if (documento == null || string.IsNullOrWhiteSpace(documento.Repositorio))
        {
            return null;
        }

        var pdfBytes = await _servicioBlobStorage.DescargarCertificadoPdfAsync(
            documento.Repositorio,
            cancellationToken);

        return pdfBytes;
    }
}
