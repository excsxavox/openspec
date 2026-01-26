using SaludSa.Compartido.Aplicacion.Abstracciones;
using SaludSa.Compartido.Dominio.Resultados;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas;

namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Puertos;

/// <summary>
/// Interfaz para el caso de uso de consultar ventas completas con validaciones y paginación
/// </summary>
public interface IConsultarVentasCompletasCasoDeUso
    : ICasoDeUso<
        ConsultarVentasCompletasOrquestadoRequest,
        Resultado<ConsultarVentasCompletasResponseDto>>
{
}
