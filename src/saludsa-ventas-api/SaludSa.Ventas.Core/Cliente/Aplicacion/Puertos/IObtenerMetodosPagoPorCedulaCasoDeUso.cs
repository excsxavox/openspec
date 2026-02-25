using SaludSa.Compartido.Aplicacion.Abstracciones;
using SaludSa.Compartido.Dominio.Resultados;
using SaludSa.Ventas.Core.Cliente.Aplicacion.MetodosPago;

namespace SaludSa.Ventas.Core.Cliente.Aplicacion.Puertos;

/// <summary>
/// Caso de uso para obtener métodos de pago por cédula filtrados por compañía.
/// </summary>
public interface IObtenerMetodosPagoPorCedulaCasoDeUso
    : ICasoDeUso<ObtenerMetodosPagoPorCedulaRequest, Resultado<ConsultarMetodosPagoClienteResponse>>
{
}
