using System.Threading;
using System.Threading.Tasks;
using SaludSa.Compartido.Dominio.Resultados;
using SaludSa.Ventas.Core.Certificado.Aplicacion.MetodosPago;

namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Puertos;

public interface IEliminarMetodoPagoCasoDeUso
{
    Task<Resultado<EliminarMetodoPagoResponse>> EjecutarAsync(
        EliminarMetodoPagoRequest request,
        string usuarioAuditoria,
        CancellationToken cancellationToken = default);
}
