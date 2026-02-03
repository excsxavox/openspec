namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Servicios;

/// <summary>
/// Dependencias agrupadas de servicios de preparación de datos
/// </summary>
public interface IDependenciasServiciosPreparacionDatos
{
    IPreparacionDatosUbicacionServicio PreparacionDatosUbicacionServicio { get; }
    IPreparacionDatosContactoServicio PreparacionDatosContactoServicio { get; }
    IPreparacionDatosMetodoPagoServicio PreparacionDatosMetodoPagoServicio { get; }
    IPreparacionDatosFacturacionServicio PreparacionDatosFacturacionServicio { get; }
}
