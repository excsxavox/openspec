using SaludSa.Compartido.Aplicacion.Abstracciones;
using SaludSa.Compartido.Dominio.Resultados;
using SaludSa.Ventas.Core.Cliente.Aplicacion.MetodosPago;

namespace SaludSa.Ventas.Core.Cliente.Aplicacion.Puertos;

public interface IConsultarMetodosPagoClienteCasoDeUso
    : ICasoDeUso<ConsultarMetodosPagoClienteRequest,
        Resultado<ConsultarMetodosPagoClienteResponse>>
{
}
