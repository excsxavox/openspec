using SaludSa.Compartido.Dominio.Resultados;
using SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Contratos;

namespace SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Puertos;

/// <summary>
/// Puerto de entrada para actualizar un catálogo
/// </summary>
public interface IActualizarCatalogoCasoDeUso
{
    Task<Resultado<CatalogoDto>> EjecutarAsync(
        ActualizarCatalogoDto dto,
        string usuarioAuditoria,
        CancellationToken cancellationToken = default);
}

