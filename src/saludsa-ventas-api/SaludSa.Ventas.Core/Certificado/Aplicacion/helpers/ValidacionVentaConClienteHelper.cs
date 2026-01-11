// SaludSa.Ventas.Core/Certificado/Aplicacion/Ventas/Helpers/ValidacionVentaConClienteHelper.cs
using System.Linq;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas;

namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas.Helpers;

public static class ValidacionVentaConClienteHelper
{
    public static List<string> ValidarCamposObligatoriosCliente(ClienteVentaRequest request)
    {
        var camposFaltantes = new List<string>();
        
        if (string.IsNullOrWhiteSpace(request.NumeroIdentificacion))
            camposFaltantes.Add("NumeroIdentificacion");
        if (!request.IdCatTipoIdentificacion.HasValue)
            camposFaltantes.Add("IdCatTipoIdentificacion");
        if (string.IsNullOrWhiteSpace(request.Nombres))
            camposFaltantes.Add("Nombres");
        if (string.IsNullOrWhiteSpace(request.Apellidos))
            camposFaltantes.Add("Apellidos");
        if (!request.IdCatProvincia.HasValue)
            camposFaltantes.Add("IdCatProvincia");
        if (!request.IdCatCiudad.HasValue)
            camposFaltantes.Add("IdCatCiudad");
        if (string.IsNullOrWhiteSpace(request.Direccion))
            camposFaltantes.Add("Direccion");
        if (string.IsNullOrWhiteSpace(request.Telefono))
            camposFaltantes.Add("Telefono");
        if (string.IsNullOrWhiteSpace(request.CorreoElectronico))
            camposFaltantes.Add("CorreoElectronico");
        if (!request.IdCatGenero.HasValue)
            camposFaltantes.Add("IdCatGenero");
        if (!request.IdCatEstadoCivil.HasValue)
            camposFaltantes.Add("IdCatEstadoCivil");
        if (!request.IdCatNacionalidad.HasValue)
            camposFaltantes.Add("IdCatNacionalidad");
        if (!request.IdCatProvinciaNacimiento.HasValue)
            camposFaltantes.Add("IdCatProvinciaNacimiento");
        if (!request.FechaNacimiento.HasValue)
            camposFaltantes.Add("FechaNacimiento");
        if (!request.IdCatProvinciaResidencia.HasValue)
            camposFaltantes.Add("IdCatProvinciaResidencia");
        if (!request.IdCatCiudadResidencia.HasValue)
            camposFaltantes.Add("IdCatCiudadResidencia");
        if (!request.IdCatOcupacion.HasValue)
            camposFaltantes.Add("IdCatOcupacion");

        return camposFaltantes;
    }

    public static List<string> ValidarCamposObligatoriosVenta(CrearVentaConClienteRequest request)
    {
        var camposFaltantes = new List<string>();

        if (!request.IdGrupoProducto.HasValue)
            camposFaltantes.Add("IdGrupoProducto");
        if (!request.IdProducto.HasValue)
            camposFaltantes.Add("IdProducto");
        if (!request.IdPlan.HasValue)
            camposFaltantes.Add("IdPlan");
        if (!request.IdCatPeriodicidadPago.HasValue || request.IdCatPeriodicidadPago == Guid.Empty)
            camposFaltantes.Add("IdCatPeriodicidadPago");
        if (!request.Monto.HasValue || request.Monto <= 0)
            camposFaltantes.Add("Monto (debe ser mayor a cero)");
        if (!request.IdCatFormaPago.HasValue || request.IdCatFormaPago == Guid.Empty)
            camposFaltantes.Add("IdCatFormaPago");
        if (!request.IdCatEtapa.HasValue || request.IdCatEtapa == Guid.Empty)
            camposFaltantes.Add("IdCatEtapa");
        if (!request.IdCatEstado.HasValue || request.IdCatEstado == Guid.Empty)
            camposFaltantes.Add("IdCatEstado");
        if (!request.IdCatTipoVenta.HasValue || request.IdCatTipoVenta == Guid.Empty)
            camposFaltantes.Add("IdCatTipoVenta");
        if (!request.IdVendedor.HasValue || request.IdVendedor == Guid.Empty)
            camposFaltantes.Add("IdVendedor");
        if (!request.IdJerarquiaZona.HasValue || request.IdJerarquiaZona == Guid.Empty)
            camposFaltantes.Add("IdJerarquiaZona");
        if (!request.IdLugar.HasValue || request.IdLugar == Guid.Empty)
            camposFaltantes.Add("IdLugar");
        if (request.MetodosPago == null || !request.MetodosPago.Any())
            camposFaltantes.Add("MetodosPago (al menos uno es requerido)");
        if (request.Documentos == null || !request.Documentos.Any())
            camposFaltantes.Add("Documentos (al menos uno es requerido)");
        if (request.Inmuebles == null || !request.Inmuebles.Any())
            camposFaltantes.Add("Inmuebles (al menos uno es requerido)");

        return camposFaltantes;
    }

    public static bool IntentarCrearVenta(CrearVentaConClienteRequest request)
    {
        return request.IdGrupoProducto.HasValue ||
               request.IdProducto.HasValue ||
               request.IdPlan.HasValue ||
               request.Monto.HasValue ||
               request.IdVendedor.HasValue ||
               (request.MetodosPago != null && request.MetodosPago.Any()) ||
               (request.Documentos != null && request.Documentos.Any()) ||
               (request.Inmuebles != null && request.Inmuebles.Any());
    }
}