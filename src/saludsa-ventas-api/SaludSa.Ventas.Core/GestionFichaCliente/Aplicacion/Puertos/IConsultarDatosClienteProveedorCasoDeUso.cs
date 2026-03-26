using SaludSa.Ventas.Core.GestionFichaCliente.Aplicacion.Contratos;

namespace SaludSa.Ventas.Core.GestionFichaCliente.Aplicacion.Puertos;

/// <summary>
/// Puerto de entrada para consultar datos básicos del cliente para el proveedor.
/// </summary>
public interface IConsultarDatosClienteProveedorCasoDeUso
{
    /// <summary>
    /// Ejecuta la consulta de datos del cliente para el proveedor.
    /// </summary>
    /// <param name="request">Request con el número de identificación del cliente.</param>
    /// <param name="cancellationToken">Token de cancelación.</param>
    /// <returns>Datos básicos del cliente o null si no se encuentra.</returns>
    Task<DatosClienteProveedorResponse?> EjecutarAsync(
        ConsultarDatosClienteProveedorRequest request,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Obtiene el contacto del titular de la venta asociada al IdContratoAffinity.
    /// Equivalente al SQL: Ventas join Clientes join Contactos where IdContratoAffinity = valor.
    /// </summary>
    /// <param name="idContratoAffinity">Identificador del contrato en Affinity.</param>
    /// <param name="cancellationToken">Token de cancelación.</param>
    /// <returns>Contacto (Correo, Telefonos) del titular de la venta o null si no se encuentra.</returns>
    Task<ContactoVentaClienteResponse?> ObtenerContactoVentaClienteAsync(
        long idContratoAffinity,
        CancellationToken cancellationToken = default);
}

