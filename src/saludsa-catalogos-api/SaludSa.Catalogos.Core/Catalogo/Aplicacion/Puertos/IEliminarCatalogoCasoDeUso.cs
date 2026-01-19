using SaludSa.Compartido.Dominio.Resultados;

namespace SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Puertos;

/// <summary>
/// Puerto de entrada para eliminar un catálogo
/// </summary>
public interface IEliminarCatalogoCasoDeUso
{
    Task<Resultado<bool>> EjecutarAsync(
        Guid id,
        string usuarioAuditoria,
        CancellationToken cancellationToken = default);
}

