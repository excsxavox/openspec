using System.Threading;
using System.Threading.Tasks;
using SaludSa.Compartido.Dominio.Resultados;
using SaludSa.Ventas.Core.Certificado.Aplicacion.MetodosPago;

namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Puertos;

public interface IActualizarMetodoPagoCasoDeUso
{
    Task<Resultado<ActualizarMetodoPagoResponse>> EjecutarAsync(
        ActualizarMetodoPagoRequest request,
        string usuarioAuditoria,
        CancellationToken cancellationToken = default);
}
