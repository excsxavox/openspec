using System.Threading;
using System.Threading.Tasks;
using SaludSa.Compartido.Dominio.Resultados;
using SaludSa.Ventas.Core.Cliente.Aplicacion.MetodosPago;

namespace SaludSa.Ventas.Core.Cliente.Aplicacion.Puertos;

public interface IActualizarMetodoPagoClienteCasoDeUso
{
    Task<Resultado<ActualizarMetodoPagoClienteResponse>> EjecutarAsync(
        ActualizarMetodoPagoClienteRequest request,
        string usuarioAuditoria,
        CancellationToken cancellationToken = default);
}
