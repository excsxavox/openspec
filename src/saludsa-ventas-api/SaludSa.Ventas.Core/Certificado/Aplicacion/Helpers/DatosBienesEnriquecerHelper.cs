using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Contratos;
using SaludSa.Ventas.Core.Certificado.Entidades;
using SaludSa.Ventas.Core.Cliente.Dominio.Entidades;
using SaludSa.Ventas.Core.Cliente.Dominio.Repositorios;
using SaludSa.Ventas.Core.Shared.Aplicacion.Helpers;

namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Helpers;

/// <summary>
/// Helper para obtener datos de bienes (contratante, interviniente y representante legal)
/// Reduce la complejidad cognitiva y el tamaño de la clase EnriquecerCertificadoRequestDesdeVentaCasoDeUso
/// </summary>
public static class DatosBienesEnriquecerHelper
{
    private const string ClaveLoggingIdVentas = "IdVentas";
    private const string ClaveLoggingMensaje = "Mensaje";

    /// <summary>
    /// Resultado de la obtención de datos para planes de bienes
    /// </summary>
    public sealed record DatosBienesResult(
        DatosCliente? DatosContratante,
        string? AseguradoNombresCompletos,
        string? AseguradoEmail,
        string? AseguradoTelefono,
        string? AseguradoCiudad,
        string? AseguradoIdentificacion,
        string? SolicitanteDireccion,
        string? SolicitanteEmail);

    /// <summary>
    /// Agrupa los repositorios necesarios para obtener datos de bienes
    /// </summary>
    public sealed record RepositoriosBienes(
        IContactoRepositorio ContactoRepositorio,
        IClienteRepositorio ClienteRepositorio,
        IIntervinienteRepositorio IntervinienteRepositorio);

    /// <summary>
    /// Obtiene los datos del contratante y representante legal cuando el plan es de bienes.
    /// </summary>
    public static async Task<DatosBienesResult> ObtenerDatosBienesAsync(
        Venta venta,
        RepositoriosBienes repositorios,
        Func<string, CancellationToken, Task<Guid?>> obtenerGuidTipoContactoAsync,
        Func<string?, CancellationToken, Task<string?>>? obtenerNombreCiudadAsync,
        ILoggerPort loggerEventGrid,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(venta);
        ArgumentNullException.ThrowIfNull(repositorios);
        ArgumentNullException.ThrowIfNull(obtenerGuidTipoContactoAsync);
        ArgumentNullException.ThrowIfNull(loggerEventGrid);

        if (venta.IdClienteTipoContratante == Guid.Empty)
        {
            return new DatosBienesResult(null, null, null, null, null, null, null, null);
        }

        var (solicitanteDireccion, solicitanteEmail, aseguradoCiudad, telefonoInterviniente) = await ObtenerDatosIntervinienteContratanteAsync(
            venta, repositorios.ClienteRepositorio, repositorios.IntervinienteRepositorio, obtenerNombreCiudadAsync, loggerEventGrid, cancellationToken);
        var (aseguradoNombresCompletos, aseguradoEmail, aseguradoTelefono, aseguradoIdentificacion) = await ObtenerDatosRepresentanteLegalAsync(
            venta, repositorios.ContactoRepositorio, obtenerGuidTipoContactoAsync, loggerEventGrid, cancellationToken);
        // Si el contacto REPRESENTANTE_LEGAL no tiene teléfono, usar el del interviniente (Clientes.Intervinientes.Telefono/Celular)
        var telefonoParaCertificado = !string.IsNullOrWhiteSpace(aseguradoTelefono) ? aseguradoTelefono : telefonoInterviniente;
        // Si sigue vacío, tomar el primer teléfono de cualquier contacto del cliente contratante (Clientes.Contactos)
        if (string.IsNullOrWhiteSpace(telefonoParaCertificado))
        {
            telefonoParaCertificado = await ObtenerPrimerTelefonoDesdeContactosClienteAsync(
                venta.IdClienteTipoContratante,
                repositorios.ContactoRepositorio,
                cancellationToken);
        }

        return new DatosBienesResult(
            null, // datosContratante se obtiene en el caso de uso usando el servicio
            aseguradoNombresCompletos,
            aseguradoEmail,
            telefonoParaCertificado,
            aseguradoCiudad,
            aseguradoIdentificacion,
            solicitanteDireccion,
            solicitanteEmail);
    }

    /// <summary>
    /// Obtiene la dirección, email, ciudad y teléfono del interviniente del contratante (tabla Clientes.Intervinientes).
    /// </summary>
    private static async Task<(string? direccion, string? email, string? ciudad, string? telefono)> ObtenerDatosIntervinienteContratanteAsync(
        Venta venta,
        IClienteRepositorio clienteRepositorio,
        IIntervinienteRepositorio intervinienteRepositorio,
        Func<string?, CancellationToken, Task<string?>>? obtenerNombreCiudadAsync,
        ILoggerPort loggerEventGrid,
        CancellationToken cancellationToken)
    {
        var clienteContratante = await clienteRepositorio.ObtenerPorIdAsync(venta.IdClienteTipoContratante, cancellationToken);
        
        if (clienteContratante == null || clienteContratante.IdIntervinientes == Guid.Empty)
        {
            loggerEventGrid.Info(
                "Cliente contratante no tiene interviniente",
                new Dictionary<string, string>
                {
                    { "IdClienteTipoContratante", venta.IdClienteTipoContratante.ToString() },
                    { ClaveLoggingIdVentas, venta.IdVentas.ToString() },
                    { "ClienteContratanteEsNull", (clienteContratante == null).ToString() },
                    { "IdIntervinientes", clienteContratante?.IdIntervinientes.ToString() ?? "null" }
                });
            return (null, null, null, null);
        }

        var intervinienteContratante = await intervinienteRepositorio.ObtenerPorIdAsync(clienteContratante.IdIntervinientes, cancellationToken);
        
        if (intervinienteContratante == null)
        {
            return (null, null, null, null);
        }

        // Celular → casa → oficina (TelefonoTrabajo) para certificado/Affinity
        string? telefonoRaw;
        if (!string.IsNullOrWhiteSpace(intervinienteContratante.Celular))
        {
            telefonoRaw = intervinienteContratante.Celular;
        }
        else if (!string.IsNullOrWhiteSpace(intervinienteContratante.Telefono))
        {
            telefonoRaw = intervinienteContratante.Telefono;
        }
        else
        {
            telefonoRaw = clienteContratante.TelefonoTrabajo;
        }
        var telefono = TelefonosJsonHelper.ObtenerPrimerTelefono(telefonoRaw)
            ?? (string.IsNullOrWhiteSpace(telefonoRaw) ? null : telefonoRaw.Trim());

        // Obtener nombre de ciudad desde catálogo si está disponible
        string? nombreCiudad = null;
        if (obtenerNombreCiudadAsync != null && !string.IsNullOrWhiteSpace(intervinienteContratante.IdCatCiudad))
        {
            try
            {
                nombreCiudad = await obtenerNombreCiudadAsync(intervinienteContratante.IdCatCiudad, cancellationToken);
            }
            catch (Exception ex)
            {
                loggerEventGrid.Warning(
                    "Error al obtener nombre de ciudad desde catálogo",
                    new Dictionary<string, string>
                    {
                        { ClaveLoggingIdVentas, venta.IdVentas.ToString() },
                        { "IdCatCiudad", intervinienteContratante.IdCatCiudad ?? "null" },
                        { ClaveLoggingMensaje, ex.Message }
                    });
            }
        }

        return (intervinienteContratante.Direccion, intervinienteContratante.CorreoElectronico, nombreCiudad, telefono);
    }

    /// <summary>
    /// Obtiene los datos del representante legal desde los contactos del cliente contratante
    /// </summary>
    private static async Task<(string? nombresCompletos, string? email, string? telefono, string? identificacion)> ObtenerDatosRepresentanteLegalAsync(
        Venta venta,
        IContactoRepositorio contactoRepositorio,
        Func<string, CancellationToken, Task<Guid?>> obtenerGuidTipoContactoAsync,
        ILoggerPort loggerEventGrid,
        CancellationToken cancellationToken)
    {
        Guid? guidRepresentanteLegal = null;
        try
        {
            guidRepresentanteLegal = await obtenerGuidTipoContactoAsync("REPRESENTANTE_LEGAL", cancellationToken);
        }
        catch (Exception ex)
        {
            loggerEventGrid.Warning(
                "Error al obtener GUID de REPRESENTANTE_LEGAL, continuando sin datos del representante legal",
                new Dictionary<string, string>
                {
                    { ClaveLoggingIdVentas, venta.IdVentas.ToString() },
                    { "TipoExcepcion", ex.GetType().Name },
                    { ClaveLoggingMensaje, ex.Message }
                });
            return (null, null, null, null);
        }

        if (!guidRepresentanteLegal.HasValue)
        {
            loggerEventGrid.Info(
                "No se pudo obtener GUID de REPRESENTANTE_LEGAL",
                new Dictionary<string, string>
                {
                    { ClaveLoggingIdVentas, venta.IdVentas.ToString() }
                });
            return (null, null, null, null);
        }

        var contactosContratante = await contactoRepositorio.ConsultarTodosAsync(
            venta.IdClienteTipoContratante,
            new ConsultarContactosFiltros(),
            cancellationToken);
        
        if (contactosContratante == null || contactosContratante.Count == 0)
        {
            loggerEventGrid.Info(
                "No se encontraron contactos para el cliente contratante",
                new Dictionary<string, string>
                {
                    { ClaveLoggingIdVentas, venta.IdVentas.ToString() },
                    { "TotalContactos", "0" }
                });
            return (null, null, null, null);
        }
        
        var contactoRepresentanteLegal = contactosContratante
            .FirstOrDefault(c => c.Activo && 
                Guid.TryParse(c.IdCatTipoContacto, out var guidTipoContacto) && 
                guidTipoContacto == guidRepresentanteLegal.Value);
        
        if (contactoRepresentanteLegal == null)
        {
            loggerEventGrid.Info(
                "No se encontró contacto REPRESENTANTE_LEGAL",
                new Dictionary<string, string>
                {
                    { ClaveLoggingIdVentas, venta.IdVentas.ToString() },
                    { "TotalContactos", contactosContratante.Count.ToString() }
                });
            return (null, null, null, null);
        }

        var nombresCompletos = ContactoHelper.ConstruirNombreCompletoDesdeContacto(contactoRepresentanteLegal);
        var aseguradoTelefono = TelefonosJsonHelper.ObtenerPrimerTelefono(contactoRepresentanteLegal.Telefonos);
        loggerEventGrid.Info(
            "Datos del representante legal obtenidos",
            new Dictionary<string, string>
            {
                { "AseguradoNombresCompletos", nombresCompletos ?? "null" },
                { "AseguradoEmail", contactoRepresentanteLegal.Correo ?? "null" },
                { "AseguradoTelefono", aseguradoTelefono ?? "null" },
                { "AseguradoIdentificacion", contactoRepresentanteLegal.Identificacion ?? "null" },
                { ClaveLoggingIdVentas, venta.IdVentas.ToString() }
            });

        return (nombresCompletos, contactoRepresentanteLegal.Correo, aseguradoTelefono, contactoRepresentanteLegal.Identificacion);
    }

    /// <summary>
    /// Obtiene el primer teléfono disponible de cualquier contacto del cliente (tabla Clientes.Contactos).
    /// Se usa como fallback cuando el representante legal y el interviniente no tienen teléfono.
    /// </summary>
    private static async Task<string?> ObtenerPrimerTelefonoDesdeContactosClienteAsync(
        Guid idCliente,
        IContactoRepositorio contactoRepositorio,
        CancellationToken cancellationToken)
    {
        var contactos = await contactoRepositorio.ConsultarTodosAsync(
            idCliente,
            new ConsultarContactosFiltros(),
            cancellationToken);
        if (contactos == null)
            return null;
        foreach (var c in contactos)
        {
            var tel = TelefonosJsonHelper.ObtenerPrimerTelefono(c.Telefonos);
            if (!string.IsNullOrWhiteSpace(tel))
                return tel;
        }
        return null;
    }
}
