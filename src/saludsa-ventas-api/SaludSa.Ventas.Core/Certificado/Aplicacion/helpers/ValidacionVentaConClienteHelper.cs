using System.Linq;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas;
using SaludSa.Ventas.Core.Cliente.Aplicacion.Personas;

namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas.Helpers;

public static class ValidacionVentaConClienteHelper
{
    public static List<string> ValidarCamposObligatoriosCliente(GuardarPersonaCompletaRequest request)
    {
        var camposFaltantes = new List<string>();
        
        if (string.IsNullOrWhiteSpace(request.NumeroIdentificacion))
            camposFaltantes.Add("NumeroIdentificacion");
        if (string.IsNullOrWhiteSpace(request.IdCatTipoIdentificacion))
            camposFaltantes.Add("IdCatTipoIdentificacion");
        if (string.IsNullOrWhiteSpace(request.Nombres))
            camposFaltantes.Add("Nombres");
        if (string.IsNullOrWhiteSpace(request.Apellidos))
            camposFaltantes.Add("Apellidos");
        if (string.IsNullOrWhiteSpace(request.IdCatProvincia))
            camposFaltantes.Add("IdCatProvincia");
        if (string.IsNullOrWhiteSpace(request.IdCatCiudad))
            camposFaltantes.Add("IdCatCiudad");
        if (string.IsNullOrWhiteSpace(request.Direccion))
            camposFaltantes.Add("Direccion");
        if (string.IsNullOrWhiteSpace(request.Telefono))
            camposFaltantes.Add("Telefono");
        if (string.IsNullOrWhiteSpace(request.CorreoElectronico))
            camposFaltantes.Add("CorreoElectronico");
        
        // Validar datos de Cliente si está presente
        if (request.Cliente != null)
        {
            if (string.IsNullOrWhiteSpace(request.Cliente.IdCatGenero))
                camposFaltantes.Add("Cliente.IdCatGenero");
            if (string.IsNullOrWhiteSpace(request.Cliente.IdCatEstadoCivil))
                camposFaltantes.Add("Cliente.IdCatEstadoCivil");
            if (string.IsNullOrWhiteSpace(request.Cliente.IdCatNacionalidad))
                camposFaltantes.Add("Cliente.IdCatNacionalidad");
            if (string.IsNullOrWhiteSpace(request.Cliente.IdCatProvinciaNacimiento))
                camposFaltantes.Add("Cliente.IdCatProvinciaNacimiento");
            if (request.Cliente.FechaNacimiento == default)
                camposFaltantes.Add("Cliente.FechaNacimiento");
            if (string.IsNullOrWhiteSpace(request.Cliente.IdCatProvinciaResidencia))
                camposFaltantes.Add("Cliente.IdCatProvinciaResidencia");
            if (string.IsNullOrWhiteSpace(request.Cliente.IdCatCiudadResidencia))
                camposFaltantes.Add("Cliente.IdCatCiudadResidencia");
            if (string.IsNullOrWhiteSpace(request.Cliente.IdCatOcupacion))
                camposFaltantes.Add("Cliente.IdCatOcupacion");
        }

        return camposFaltantes;
    }

    public static List<string> ValidarCamposObligatoriosPersona(GuardarPersonaCompletaRequest request)
    {
        var camposFaltantes = new List<string>();
        
        if (string.IsNullOrWhiteSpace(request.NumeroIdentificacion))
            camposFaltantes.Add("NumeroIdentificacion");
        if (string.IsNullOrWhiteSpace(request.IdCatTipoIdentificacion))
            camposFaltantes.Add("IdCatTipoIdentificacion");
        if (string.IsNullOrWhiteSpace(request.Nombres))
            camposFaltantes.Add("Nombres");
        if (string.IsNullOrWhiteSpace(request.Apellidos))
            camposFaltantes.Add("Apellidos");
        if (string.IsNullOrWhiteSpace(request.IdCatProvincia))
            camposFaltantes.Add("IdCatProvincia");
        if (string.IsNullOrWhiteSpace(request.IdCatCiudad))
            camposFaltantes.Add("IdCatCiudad");
        if (string.IsNullOrWhiteSpace(request.Direccion))
            camposFaltantes.Add("Direccion");
        if (string.IsNullOrWhiteSpace(request.Telefono))
            camposFaltantes.Add("Telefono");
        if (string.IsNullOrWhiteSpace(request.CorreoElectronico))
            camposFaltantes.Add("CorreoElectronico");

        return camposFaltantes;
    }

    public static List<string> ValidarCamposObligatoriosVenta(GuardarVentaCompletaRequest request)
    {
        var camposFaltantes = new List<string>();

        // NO validar IdClienteTipoContratante, IdClienteTipoTitular, IdPersonaTipoFacturacion
        // porque se asignan automáticamente después de procesar los clientes

        if (request.IdGrupoProducto <= 0)
            camposFaltantes.Add("IdGrupoProducto");
        if (request.IdProducto <= 0)
            camposFaltantes.Add("IdProducto");
        if (request.IdPlan <= 0)
            camposFaltantes.Add("IdPlan");
        if (string.IsNullOrWhiteSpace(request.IdCatPeriodicidadPago))
            camposFaltantes.Add("IdCatPeriodicidadPago");
        if (request.Monto <= 0)
            camposFaltantes.Add("Monto (debe ser mayor a cero)");
        if (string.IsNullOrWhiteSpace(request.IdCatFormaPago))
            camposFaltantes.Add("IdCatFormaPago");
        if (string.IsNullOrWhiteSpace(request.IdCatEtapa))
            camposFaltantes.Add("IdCatEtapa");
        if (string.IsNullOrWhiteSpace(request.IdCatEstado))
            camposFaltantes.Add("IdCatEstado");
        if (string.IsNullOrWhiteSpace(request.IdCatTipoVenta))
            camposFaltantes.Add("IdCatTipoVenta");
        if (request.IdVendedor == Guid.Empty)
            camposFaltantes.Add("IdVendedor");
        if (request.IdJerarquiaZona == Guid.Empty)
            camposFaltantes.Add("IdJerarquiaZona");
        if (request.IdLugar == Guid.Empty)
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
        return request.Venta != null;
    }
}