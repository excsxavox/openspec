using System.Linq;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas;
using SaludSa.Ventas.Core.Cliente.Aplicacion.Intervinientes;

namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Helpers;

public static class ValidacionVentaConClienteHelper
{
    public static List<string> ValidarCamposObligatoriosCliente(GuardarIntervinienteCompletaRequest request)
    {
        // TODOS LOS CAMPOS SON OPCIONALES - NO SE VALIDAN
        return new List<string>();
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
    /// Determina si el request corresponde a un cliente jur├¡dico (empresa)
    /// bas├índose en el tipo de identificaci├│n (RUC) o si tiene raz├│n social
    /// </summary>
    private static bool EsClienteJuridico(GuardarIntervinienteCompletaRequest request)
    {
        // Es cliente jur├¡dico si el tipo de identificaci├│n es RUC
        if (!string.IsNullOrWhiteSpace(request.IdCatTipoIdentificacion) &&
            request.IdCatTipoIdentificacion.Equals("RUC", StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        // Tambi├®n es cliente jur├¡dico si tiene raz├│n social (aunque tenga otro tipo de identificaci├│n)
        if (!string.IsNullOrWhiteSpace(request.RazonSocial))
        {
            return true;
        }

        return false;
    }

    public static List<string> ValidarCamposObligatoriosInterviniente(GuardarIntervinienteCompletaRequest request)
    {
        // TODOS LOS CAMPOS SON OPCIONALES - NO SE VALIDAN
        return new List<string>();
    }

    public static List<string> ValidarCamposObligatoriosVenta(GuardarVentaCompletaRequest request)
    {
        // TODOS LOS CAMPOS SON OPCIONALES - NO SE VALIDAN
        return new List<string>();
    }

    // Método eliminado: Los métodos de pago son opcionales, no se validan como obligatorios

    public static bool IntentarCrearVenta(CrearVentaConClienteRequest request)
    {
        return request.Venta != null;
    }
}
