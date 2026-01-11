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
        if (request.IdCatTipoIdentificacion == Guid.Empty)
            camposFaltantes.Add("IdCatTipoIdentificacion");
        if (string.IsNullOrWhiteSpace(request.Nombres))
            camposFaltantes.Add("Nombres");
        if (string.IsNullOrWhiteSpace(request.Apellidos))
            camposFaltantes.Add("Apellidos");
        if (request.IdCatProvincia == Guid.Empty)
            camposFaltantes.Add("IdCatProvincia");
        if (request.IdCatCiudad == Guid.Empty)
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
            if (request.Cliente.IdCatGenero == Guid.Empty)
                camposFaltantes.Add("Cliente.IdCatGenero");
            if (request.Cliente.IdCatEstadoCivil == Guid.Empty)
                camposFaltantes.Add("Cliente.IdCatEstadoCivil");
            if (request.Cliente.IdCatNacionalidad == Guid.Empty)
                camposFaltantes.Add("Cliente.IdCatNacionalidad");
            if (request.Cliente.IdCatProvinciaNacimiento == Guid.Empty)
                camposFaltantes.Add("Cliente.IdCatProvinciaNacimiento");
            if (request.Cliente.FechaNacimiento == default)
                camposFaltantes.Add("Cliente.FechaNacimiento");
            if (request.Cliente.IdCatProvinciaResidencia == Guid.Empty)
                camposFaltantes.Add("Cliente.IdCatProvinciaResidencia");
            if (request.Cliente.IdCatCiudadResidencia == Guid.Empty)
                camposFaltantes.Add("Cliente.IdCatCiudadResidencia");
            if (request.Cliente.IdCatOcupacion == Guid.Empty)
                camposFaltantes.Add("Cliente.IdCatOcupacion");
        }

        return camposFaltantes;
    }

    public static List<string> ValidarCamposObligatoriosPersona(GuardarPersonaCompletaRequest request)
    {
        var camposFaltantes = new List<string>();
        
        if (string.IsNullOrWhiteSpace(request.NumeroIdentificacion))
            camposFaltantes.Add("NumeroIdentificacion");
        if (request.IdCatTipoIdentificacion == Guid.Empty)
            camposFaltantes.Add("IdCatTipoIdentificacion");
        if (string.IsNullOrWhiteSpace(request.Nombres))
            camposFaltantes.Add("Nombres");
        if (string.IsNullOrWhiteSpace(request.Apellidos))
            camposFaltantes.Add("Apellidos");
        if (request.IdCatProvincia == Guid.Empty)
            camposFaltantes.Add("IdCatProvincia");
        if (request.IdCatCiudad == Guid.Empty)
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
        if (request.IdCatPeriodicidadPago == Guid.Empty)
            camposFaltantes.Add("IdCatPeriodicidadPago");
        if (request.Monto <= 0)
            camposFaltantes.Add("Monto (debe ser mayor a cero)");
        if (request.IdCatFormaPago == Guid.Empty)
            camposFaltantes.Add("IdCatFormaPago");
        if (request.IdCatEtapa == Guid.Empty)
            camposFaltantes.Add("IdCatEtapa");
        if (request.IdCatEstado == Guid.Empty)
            camposFaltantes.Add("IdCatEstado");
        if (request.IdCatTipoVenta == Guid.Empty)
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