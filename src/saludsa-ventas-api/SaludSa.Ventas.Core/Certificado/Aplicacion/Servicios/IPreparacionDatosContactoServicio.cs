using SaludSa.Ventas.Core.Cliente.Dominio.Entidades;

namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Servicios;

/// <summary>
/// Servicio para preparar datos de contacto
/// </summary>
public interface IPreparacionDatosContactoServicio
{
    /// <summary>
    /// Prepara los datos de contacto (teléfono y email). Teléfono: celular → casa → trabajo (si se proporciona).
    /// </summary>
    /// <param name="telefonoTrabajo">Opcional. Cliente.TelefonoTrabajo para usar si no hay celular ni casa.</param>
    Task<(string telefono, string tipoTelefonoAcronimo, string email)> PrepararDatosContactoAsync(
        Interviniente intervinienteTitular,
        Interviniente? intervinienteFacturacion,
        Guid idClienteTipoTitular,
        string? telefonoTrabajo = null,
        CancellationToken cancellationToken = default);
}
