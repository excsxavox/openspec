using SaludSa.Compartido.Aplicacion.Abstracciones;
using SaludSa.Compartido.Dominio.Resultados;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas;

namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Puertos;

public interface IConsultarVentasPendientesCasoDeUso
    : ICasoDeUso<ConsultarVentasPendientesRequest,
        Resultado<ConsultarVentasPendientesResponse>>
{
}