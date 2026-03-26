using SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Contratos;
using SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Puertos;

namespace SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.CasosDeUso;

/// <summary>
/// Caso de uso para obtener empresas con filtro opcional por classification_id
/// </summary>
public class ObtenerEmpresasCasoDeUso : IObtenerEmpresasCasoDeUso
{
    private readonly IObtenerCatalogoDinamicoCasoDeUso _obtenerCatalogoDinamicoCasoDeUso;

    public ObtenerEmpresasCasoDeUso(IObtenerCatalogoDinamicoCasoDeUso obtenerCatalogoDinamicoCasoDeUso)
    {
        _obtenerCatalogoDinamicoCasoDeUso = obtenerCatalogoDinamicoCasoDeUso;
    }

    public async Task<ObtenerCatalogoDinamicoResultado> EjecutarAsync(
        ObtenerEmpresasRequest request,
        CancellationToken cancellationToken = default)
    {
        // Convertir ObtenerEmpresasRequest a ObtenerCatalogoDinamicoRequest
        var catalogoRequest = new ObtenerCatalogoDinamicoRequest(
            TipoCatalogo: "empresas",
            Parametros: new Dictionary<string, string>(),
            ClassificationId: request.ClassificationId,
            SoloActivos: (request.SoloActivos ?? true)
        );

        // Delegar al caso de uso existente
        return await _obtenerCatalogoDinamicoCasoDeUso.EjecutarAsync(catalogoRequest, cancellationToken);
    }
}

