using SaludSa.Ventas.Core.Certificado.Aplicacion.Servicios;

namespace SaludSa.Ventas.Infraestructura.Servicios.Dependencias;

/// <summary>
/// Dependencias agrupadas de servicios de preparación de datos para reducir parámetros del constructor
/// </summary>
public class DependenciasServiciosPreparacionDatos : IDependenciasServiciosPreparacionDatos
{
    public IPreparacionDatosUbicacionServicio PreparacionDatosUbicacionServicio { get; }
    public IPreparacionDatosContactoServicio PreparacionDatosContactoServicio { get; }
    public IPreparacionDatosMetodoPagoServicio PreparacionDatosMetodoPagoServicio { get; }
    public IPreparacionDatosFacturacionServicio PreparacionDatosFacturacionServicio { get; }

    public DependenciasServiciosPreparacionDatos(
        IPreparacionDatosUbicacionServicio preparacionDatosUbicacionServicio,
        IPreparacionDatosContactoServicio preparacionDatosContactoServicio,
        IPreparacionDatosMetodoPagoServicio preparacionDatosMetodoPagoServicio,
        IPreparacionDatosFacturacionServicio preparacionDatosFacturacionServicio)
    {
        PreparacionDatosUbicacionServicio = preparacionDatosUbicacionServicio ?? throw new ArgumentNullException(nameof(preparacionDatosUbicacionServicio));
        PreparacionDatosContactoServicio = preparacionDatosContactoServicio ?? throw new ArgumentNullException(nameof(preparacionDatosContactoServicio));
        PreparacionDatosMetodoPagoServicio = preparacionDatosMetodoPagoServicio ?? throw new ArgumentNullException(nameof(preparacionDatosMetodoPagoServicio));
        PreparacionDatosFacturacionServicio = preparacionDatosFacturacionServicio ?? throw new ArgumentNullException(nameof(preparacionDatosFacturacionServicio));
    }
}
