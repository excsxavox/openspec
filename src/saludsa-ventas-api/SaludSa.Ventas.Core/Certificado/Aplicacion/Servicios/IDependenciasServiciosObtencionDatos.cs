namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Servicios;

/// <summary>
/// Dependencias agrupadas de servicios de obtención de datos para casos de uso de certificados
/// </summary>
public interface IDependenciasServiciosObtencionDatos
{
    IObtencionDatosVentaServicio ObtencionDatosVentaServicio { get; }
    IObtencionDatosEmpresaServicio ObtencionDatosEmpresaServicio { get; }
    IObtencionDatosClienteServicio ObtencionDatosClienteServicio { get; }
    IObtencionMetodosPagoServicio ObtencionMetodosPagoServicio { get; }
    IObtencionDatosPlanServicio ObtencionDatosPlanServicio { get; }
}
