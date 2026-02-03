using SaludSa.Ventas.Core.Certificado.Aplicacion.Servicios;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Helpers;
using SaludSa.Ventas.Core.Cliente.Dominio.Entidades;

namespace SaludSa.Ventas.Infraestructura.Servicios;

/// <summary>
/// Servicio para preparar datos de contacto
/// </summary>
public class PreparacionDatosContactoServicio : IPreparacionDatosContactoServicio
{
    private readonly IObtencionEmailContactoServicio _obtencionEmailContactoServicio;

    public PreparacionDatosContactoServicio(
        IObtencionEmailContactoServicio obtencionEmailContactoServicio)
    {
        _obtencionEmailContactoServicio = obtencionEmailContactoServicio ?? throw new ArgumentNullException(nameof(obtencionEmailContactoServicio));
    }

    public async Task<(string telefono, string tipoTelefonoAcronimo, string email)> PrepararDatosContactoAsync(
        Interviniente intervinienteTitular,
        Interviniente? intervinienteFacturacion,
        Guid idClienteTipoTitular,
        CancellationToken cancellationToken = default)
    {
        var (telefono, tipoTelefonoAcronimo, _) = IntervinienteHelper.ObtenerDatosTelefono(intervinienteTitular);
        
        var email = intervinienteTitular.CorreoElectronico ?? intervinienteFacturacion?.CorreoElectronico;
        if (string.IsNullOrWhiteSpace(email))
        {
            email = await _obtencionEmailContactoServicio.ObtenerEmailDesdeContactosAsync(idClienteTipoTitular, cancellationToken);
        }
        
        if (string.IsNullOrWhiteSpace(email))
        {
            throw new InvalidOperationException($"No se puede registrar: el correo electrónico es requerido para el cliente {idClienteTipoTitular}");
        }
        
        return (telefono, tipoTelefonoAcronimo, email);
    }
}
