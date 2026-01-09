using SaludSa.Compartido.Dominio.Resultados;
using SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Contratos;

namespace SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Puertos;

/// <summary>
/// Puerto de entrada para crear un catálogo
/// </summary>
public interface ICrearCatalogoCasoDeUso
{
    Task<Resultado<CatalogoDto>> EjecutarAsync(
        CrearCatalogoDto dto,
        string usuarioAuditoria,
        CancellationToken cancellationToken = default);
}

