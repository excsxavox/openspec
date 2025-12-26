using SaludSa.Compartido.Dominio.Resultados;
using SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Contratos;

namespace SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Puertos;

/// <summary>
/// Puerto de entrada para obtener un catálogo maestro con todos sus detalles
/// </summary>
public interface IObtenerCatalogoDetallesCasoDeUso
{
    Task<Resultado<CatalogoCompletoDto>> EjecutarAsync(string codigo, Guid? idEmpresa, CancellationToken cancellationToken = default);
}

