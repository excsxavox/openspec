using SaludSa.Compartido.Aplicacion.Abstracciones;
using SaludSa.Compartido.Dominio.Resultados;
using SaludSa.Compartido.Grpc.Contratos;
using SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Contratos;

namespace SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Puertos;

/// <summary>
/// Puerto de entrada para crear un catálogo detalle
/// </summary>
public interface ICrearCatalogoDetalleCasoDeUso : ICasoDeUso<CrearCatalogoDetalleDto, Resultado<CatalogoDetalleDto>>
{
}

