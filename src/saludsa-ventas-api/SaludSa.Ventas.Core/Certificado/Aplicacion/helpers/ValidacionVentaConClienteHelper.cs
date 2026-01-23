using System.Linq;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas;
using SaludSa.Ventas.Core.Cliente.Aplicacion.Intervinientes;

namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas.Helpers;

public static class ValidacionVentaConClienteHelper
{
    public static List<string> ValidarCamposObligatoriosCliente(GuardarIntervinienteCompletaRequest request)
    {
        var camposFaltantes = new List<string>();

        ValidarIntervinienteBasico(request, camposFaltantes);
        ValidarDatosCliente(request, camposFaltantes);

        return camposFaltantes;
    }

    private static void ValidarIntervinienteBasico(GuardarIntervinienteCompletaRequest request, List<string> camposFaltantes)
    {
        if (string.IsNullOrWhiteSpace(request.NumeroIdentificacion) && string.IsNullOrWhiteSpace(request.RazonSocial))
            camposFaltantes.Add("NumeroIdentificacion o RazonSocial (al menos uno es requerido)");

        if (string.IsNullOrWhiteSpace(request.IdCatTipoIdentificacion))
            camposFaltantes.Add("IdCatTipoIdentificacion");

        if (string.IsNullOrWhiteSpace(request.RazonSocial))
        {
            if (string.IsNullOrWhiteSpace(request.Nombres))
                camposFaltantes.Add("Nombres (requerido para personas naturales)");
            if (string.IsNullOrWhiteSpace(request.Apellidos))
                camposFaltantes.Add("Apellidos (requerido para personas naturales)");
        }

        if (string.IsNullOrWhiteSpace(request.IdCatProvincia))
            camposFaltantes.Add("IdCatProvincia");

        if (string.IsNullOrWhiteSpace(request.IdCatCiudad))
            camposFaltantes.Add("IdCatCiudad");

        if (string.IsNullOrWhiteSpace(request.Direccion))
            camposFaltantes.Add("Direccion");
    }

    private static void ValidarDatosCliente(GuardarIntervinienteCompletaRequest request, List<string> camposFaltantes)
    {
        if (request.Cliente == null)
            return;

        var esClienteJuridico = EsClienteJuridico(request);

        if (!esClienteJuridico)
        {
            ValidarCamposPersonaNatural(request, camposFaltantes);
        }

        ValidarCamposComunes(request, camposFaltantes);
    }

    private static void ValidarCamposPersonaNatural(GuardarIntervinienteCompletaRequest request, List<string> camposFaltantes)
    {
        if (request.Cliente == null)
            return;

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

        if (string.IsNullOrWhiteSpace(request.Cliente.IdCatOcupacion))
            camposFaltantes.Add("Cliente.IdCatOcupacion");
    }

    private static void ValidarCamposComunes(GuardarIntervinienteCompletaRequest request, List<string> camposFaltantes)
    {
        if (request.Cliente == null)
            return;

        if (string.IsNullOrWhiteSpace(request.Cliente.IdCatProvinciaResidencia))
            camposFaltantes.Add("Cliente.IdCatProvinciaResidencia");

        if (string.IsNullOrWhiteSpace(request.Cliente.IdCatCiudadResidencia))
            camposFaltantes.Add("Cliente.IdCatCiudadResidencia");
    }

    /// <summary>
    /// Determina si el request corresponde a un cliente jurídico (empresa)
    /// basándose en el tipo de identificación (RUC) o si tiene razón social
    /// </summary>
    private static bool EsClienteJuridico(GuardarIntervinienteCompletaRequest request)
    {
        // Es cliente jurídico si el tipo de identificación es RUC
        if (!string.IsNullOrWhiteSpace(request.IdCatTipoIdentificacion) &&
            request.IdCatTipoIdentificacion.Equals("RUC", StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        // También es cliente jurídico si tiene razón social (aunque tenga otro tipo de identificación)
        if (!string.IsNullOrWhiteSpace(request.RazonSocial))
        {
            return true;
        }

        return false;
    }

    public static List<string> ValidarCamposObligatoriosInterviniente(GuardarIntervinienteCompletaRequest request)
    {
        var camposFaltantes = new List<string>();

        // Validación: Debe tener al menos NumeroIdentificacion O RazonSocial (para empresas)
        if (string.IsNullOrWhiteSpace(request.NumeroIdentificacion) && string.IsNullOrWhiteSpace(request.RazonSocial))
            camposFaltantes.Add("NumeroIdentificacion o RazonSocial (al menos uno es requerido)");

        if (string.IsNullOrWhiteSpace(request.IdCatTipoIdentificacion))
            camposFaltantes.Add("IdCatTipoIdentificacion");

        // Si es persona natural (sin RazonSocial), debe tener nombres y apellidos
        if (string.IsNullOrWhiteSpace(request.RazonSocial))
        {
            if (string.IsNullOrWhiteSpace(request.Nombres))
                camposFaltantes.Add("Nombres (requerido para personas naturales)");
            if (string.IsNullOrWhiteSpace(request.Apellidos))
                camposFaltantes.Add("Apellidos (requerido para personas naturales)");
        }
        if (string.IsNullOrWhiteSpace(request.IdCatProvincia))
            camposFaltantes.Add("IdCatProvincia");
        if (string.IsNullOrWhiteSpace(request.IdCatCiudad))
            camposFaltantes.Add("IdCatCiudad");
        if (string.IsNullOrWhiteSpace(request.Direccion))
            camposFaltantes.Add("Direccion");
        // Telefono y CorreoElectronico son opcionales - no se validan como obligatorios

        return camposFaltantes;
    }

    public static List<string> ValidarCamposObligatoriosVenta(GuardarVentaCompletaRequest request)
    {
        var camposFaltantes = new List<string>();

        // NO validar IdClienteTipoContratante, IdClienteTipoTitular, IdIntervinienteTipoFacturacion
        // porque se asignan automáticamente después de procesar los clientes

        ValidarProductosYPlan(request, camposFaltantes);
        ValidarPagoYMontos(request, camposFaltantes);
        ValidarCatalogosVenta(request, camposFaltantes);
        ValidarReferencias(request, camposFaltantes);
        ValidarMetodosPago(request, camposFaltantes);
        // Documentos e Inmuebles son opcionales - no se validan como obligatorios

        return camposFaltantes;
    }

    private static void ValidarProductosYPlan(GuardarVentaCompletaRequest request, List<string> camposFaltantes)
    {
        if (request.IdGrupoProducto <= 0)
            camposFaltantes.Add("IdGrupoProducto");
        if (request.IdProducto <= 0)
            camposFaltantes.Add("IdProducto");
        if (request.IdPlan <= 0)
            camposFaltantes.Add("IdPlan");
    }

    private static void ValidarPagoYMontos(GuardarVentaCompletaRequest request, List<string> camposFaltantes)
    {
        if (string.IsNullOrWhiteSpace(request.IdCatPeriodicidadPago))
            camposFaltantes.Add("IdCatPeriodicidadPago");
        if (request.Monto <= 0)
            camposFaltantes.Add("Monto (debe ser mayor a cero)");
        if (string.IsNullOrWhiteSpace(request.IdCatFormaPago))
            camposFaltantes.Add("IdCatFormaPago");
    }

    private static void ValidarCatalogosVenta(GuardarVentaCompletaRequest request, List<string> camposFaltantes)
    {
        if (string.IsNullOrWhiteSpace(request.IdCatEtapa))
            camposFaltantes.Add("IdCatEtapa");
        // IdCatEstado es opcional: si no se envía, se establece "PENDIENTE" por defecto
        if (string.IsNullOrWhiteSpace(request.IdCatTipoVenta))
            camposFaltantes.Add("IdCatTipoVenta");
    }

    private static void ValidarReferencias(GuardarVentaCompletaRequest request, List<string> camposFaltantes)
    {
        if (request.IdVendedor == Guid.Empty)
            camposFaltantes.Add("IdVendedor");
        if (request.IdJerarquiaZona == Guid.Empty)
            camposFaltantes.Add("IdJerarquiaZona");
        if (request.IdLugar == Guid.Empty)
            camposFaltantes.Add("IdLugar");
    }

    private static void ValidarMetodosPago(GuardarVentaCompletaRequest request, List<string> camposFaltantes)
    {
        if (request.MetodosPago == null || request.MetodosPago.Count == 0)
            camposFaltantes.Add("MetodosPago (al menos uno es requerido)");
    }

    public static bool IntentarCrearVenta(CrearVentaConClienteRequest request)
    {
        return request.Venta != null;
    }
}