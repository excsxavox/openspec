using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Contratos;
using SaludSa.Ventas.Core.Certificado.Entidades;
using SaludSa.Ventas.Core.Cliente.Dominio.Entidades;
using SaludSa.Ventas.Core.Cliente.Dominio.Repositorios;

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
        string? SolicitanteDireccion,
        string? SolicitanteEmail);

    /// <summary>
    /// Obtiene los datos del contratante y representante legal cuando el plan es de bienes
    /// </summary>
    public static async Task<DatosBienesResult> ObtenerDatosBienesAsync(
        Venta venta,
        IContactoRepositorio contactoRepositorio,
        IClienteRepositorio clienteRepositorio,
        IIntervinienteRepositorio intervinienteRepositorio,
        Func<string, CancellationToken, Task<Guid?>> obtenerGuidTipoContactoAsync,
        ILoggerPort loggerEventGrid,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(venta);
        ArgumentNullException.ThrowIfNull(contactoRepositorio);
        ArgumentNullException.ThrowIfNull(clienteRepositorio);
        ArgumentNullException.ThrowIfNull(intervinienteRepositorio);
        ArgumentNullException.ThrowIfNull(obtenerGuidTipoContactoAsync);
        ArgumentNullException.ThrowIfNull(loggerEventGrid);

        if (venta.IdClienteTipoContratante == Guid.Empty)
        {
            return new DatosBienesResult(null, null, null, null, null, null, null);
        }

        var (solicitanteDireccion, solicitanteEmail) = await ObtenerDatosIntervinienteContratanteAsync(
            venta, clienteRepositorio, intervinienteRepositorio, loggerEventGrid, cancellationToken);
        var (aseguradoNombresCompletos, aseguradoEmail, aseguradoTelefono) = await ObtenerDatosRepresentanteLegalAsync(
            venta, contactoRepositorio, obtenerGuidTipoContactoAsync, loggerEventGrid, cancellationToken);

        return new DatosBienesResult(
            null, // datosContratante se obtiene en el caso de uso usando el servicio
            aseguradoNombresCompletos,
            aseguradoEmail,
            aseguradoTelefono,
            null, // aseguradoCiudad - no se obtiene actualmente
            solicitanteDireccion,
            solicitanteEmail);
    }

    /// <summary>
    /// Obtiene la dirección y email del interviniente del contratante
    /// </summary>
    private static async Task<(string? direccion, string? email)> ObtenerDatosIntervinienteContratanteAsync(
        Venta venta,
        IClienteRepositorio clienteRepositorio,
        IIntervinienteRepositorio intervinienteRepositorio,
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
            return (null, null);
        }

        var intervinienteContratante = await intervinienteRepositorio.ObtenerPorIdAsync(clienteContratante.IdIntervinientes, cancellationToken);
        
        if (intervinienteContratante == null)
        {
            return (null, null);
        }

        loggerEventGrid.Info(
            "Datos del interviniente contratante obtenidos",
            new Dictionary<string, string>
            {
                { "SolicitanteDireccion", intervinienteContratante.Direccion ?? "null" },
                { "SolicitanteEmail", intervinienteContratante.CorreoElectronico ?? "null" },
                { ClaveLoggingIdVentas, venta.IdVentas.ToString() }
            });
        return (intervinienteContratante.Direccion, intervinienteContratante.CorreoElectronico);
    }

    /// <summary>
    /// Obtiene los datos del representante legal desde los contactos del cliente contratante
    /// </summary>
    private static async Task<(string? nombresCompletos, string? email, string? telefono)> ObtenerDatosRepresentanteLegalAsync(
        Venta venta,
        IContactoRepositorio contactoRepositorio,
        Func<string, CancellationToken, Task<Guid?>> obtenerGuidTipoContactoAsync,
        ILoggerPort loggerEventGrid,
        CancellationToken cancellationToken)
    {
        Console.WriteLine($"[DEBUG] ObtenerDatosRepresentanteLegalAsync - Iniciando para IdVentas: {venta.IdVentas}");
        Guid? guidRepresentanteLegal = null;
        try
        {
            Console.WriteLine($"[DEBUG] Obteniendo GUID de REPRESENTANTE_LEGAL...");
            guidRepresentanteLegal = await obtenerGuidTipoContactoAsync("REPRESENTANTE_LEGAL", cancellationToken);
            Console.WriteLine($"[DEBUG] GUID obtenido: {guidRepresentanteLegal?.ToString() ?? "null"}");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[DEBUG] ERROR al obtener GUID de REPRESENTANTE_LEGAL: {ex.GetType().Name} - {ex.Message}");
            Console.WriteLine($"[DEBUG] StackTrace: {ex.StackTrace}");
            loggerEventGrid.Warning(
                "Error al obtener GUID de REPRESENTANTE_LEGAL, continuando sin datos del representante legal",
                new Dictionary<string, string>
                {
                    { ClaveLoggingIdVentas, venta.IdVentas.ToString() },
                    { "TipoExcepcion", ex.GetType().Name },
                    { ClaveLoggingMensaje, ex.Message }
                });
            return (null, null, null);
        }

        if (!guidRepresentanteLegal.HasValue)
        {
            loggerEventGrid.Info(
                "No se pudo obtener GUID de REPRESENTANTE_LEGAL",
                new Dictionary<string, string>
                {
                    { ClaveLoggingIdVentas, venta.IdVentas.ToString() }
                });
            return (null, null, null);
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
            return (null, null, null);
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
            return (null, null, null);
        }

        var nombresCompletos = ContactoHelper.ConstruirNombreCompletoDesdeContacto(contactoRepresentanteLegal);
        loggerEventGrid.Info(
            "Datos del representante legal obtenidos",
            new Dictionary<string, string>
            {
                { "AseguradoNombresCompletos", nombresCompletos ?? "null" },
                { "AseguradoEmail", contactoRepresentanteLegal.Correo ?? "null" },
                { "AseguradoTelefono", contactoRepresentanteLegal.Telefonos ?? "null" },
                { ClaveLoggingIdVentas, venta.IdVentas.ToString() }
            });
        
        return (nombresCompletos, contactoRepresentanteLegal.Correo, contactoRepresentanteLegal.Telefonos);
    }
}
