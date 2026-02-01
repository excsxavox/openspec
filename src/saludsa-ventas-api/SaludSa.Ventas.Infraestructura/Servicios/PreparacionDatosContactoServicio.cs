using SaludSa.Ventas.Core.Certificado.Aplicacion.Servicios;
using SaludSa.Ventas.Core.Certificado.Dominio.Constantes;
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
        var (telefono, tipoTelefonoAcronimo, _) = ObtenerDatosTelefono(intervinienteTitular);
        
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

    private static (string Telefono, string TipoTelefonoAcronimo, int TipoTelefonoId) ObtenerDatosTelefono(
        Interviniente? interviniente)
    {
        if (interviniente == null)
        {
            throw new InvalidOperationException("No se puede obtener teléfono: el interviniente es null");
        }

        // Priorizar celular sobre teléfono fijo
        if (!string.IsNullOrWhiteSpace(interviniente.Celular))
        {
            return (interviniente.Celular.Trim(), ValoresAdicionales.Cel, 1);
        }

        if (!string.IsNullOrWhiteSpace(interviniente.Telefono))
        {
            return (interviniente.Telefono.Trim(), ValoresAdicionales.Tel, 2);
        }

        throw new InvalidOperationException("No se puede obtener teléfono: el interviniente no tiene celular ni teléfono");
    }
}
