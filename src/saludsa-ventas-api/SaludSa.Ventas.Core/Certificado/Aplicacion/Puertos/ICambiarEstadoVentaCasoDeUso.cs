using SaludSa.Compartido.Aplicacion.Abstracciones;
using SaludSa.Compartido.Dominio.Resultados;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas;

namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Puertos;

/// <summary>
/// Puerto de entrada para cambiar el estado de aceptación de una venta
/// </summary>
public interface ICambiarEstadoVentaCasoDeUso 
    : ICasoDeUso<CambiarEstadoVentaRequest, Resultado<CambiarEstadoVentaResponse>>
{
}
