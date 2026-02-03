using SaludSa.Ventas.Core.Certificado.Aplicacion.Servicios;

namespace SaludSa.Ventas.Infraestructura.Servicios.Dependencias;

/// <summary>
/// Dependencias agrupadas de servicios de obtención de datos para reducir parámetros del constructor
/// </summary>
public class DependenciasServiciosObtencionDatos : IDependenciasServiciosObtencionDatos
{
    public IObtencionDatosVentaServicio ObtencionDatosVentaServicio { get; }
    public IObtencionDatosEmpresaServicio ObtencionDatosEmpresaServicio { get; }
    public IObtencionDatosClienteServicio ObtencionDatosClienteServicio { get; }
    public IObtencionMetodosPagoServicio ObtencionMetodosPagoServicio { get; }
    public IObtencionDatosPlanServicio ObtencionDatosPlanServicio { get; }

    public DependenciasServiciosObtencionDatos(
        IObtencionDatosVentaServicio obtencionDatosVentaServicio,
        IObtencionDatosEmpresaServicio obtencionDatosEmpresaServicio,
        IObtencionDatosClienteServicio obtencionDatosClienteServicio,
        IObtencionMetodosPagoServicio obtencionMetodosPagoServicio,
        IObtencionDatosPlanServicio obtencionDatosPlanServicio)
    {
        ObtencionDatosVentaServicio = obtencionDatosVentaServicio ?? throw new ArgumentNullException(nameof(obtencionDatosVentaServicio));
        ObtencionDatosEmpresaServicio = obtencionDatosEmpresaServicio ?? throw new ArgumentNullException(nameof(obtencionDatosEmpresaServicio));
        ObtencionDatosClienteServicio = obtencionDatosClienteServicio ?? throw new ArgumentNullException(nameof(obtencionDatosClienteServicio));
        ObtencionMetodosPagoServicio = obtencionMetodosPagoServicio ?? throw new ArgumentNullException(nameof(obtencionMetodosPagoServicio));
        ObtencionDatosPlanServicio = obtencionDatosPlanServicio ?? throw new ArgumentNullException(nameof(obtencionDatosPlanServicio));
    }
}
