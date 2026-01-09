using SaludSa.Compartido.Aplicacion.Abstracciones;
using SaludSa.Compartido.Dominio.Resultados;
using SaludSa.Ventas.Core.Certificado.Aplicacion.MetodosPago;

namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Puertos;

public interface IAgregarMetodoPagoCasoDeUso
    : ICasoDeUso<AgregarMetodoPagoRequest,
        Resultado<AgregarMetodoPagoResponse>>
{
}
