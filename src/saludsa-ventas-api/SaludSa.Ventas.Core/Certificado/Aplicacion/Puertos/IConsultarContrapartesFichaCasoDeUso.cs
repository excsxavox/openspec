using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas;

namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Puertos;

/// <summary>
/// Puerto de entrada para consultar la contraparte (contratante o titulares) según el rol del cliente en las ventas.
/// </summary>
public interface IConsultarContrapartesFichaCasoDeUso
{
    /// <summary>
    /// Si el cliente es titular: devuelve la información del contratante de esa venta (o la primera si no se envía idVenta).
    /// Si el cliente es contratante: devuelve la lista de titulares de las ventas asignadas.
    /// </summary>
    /// <param name="request">Request con IdCliente, Rol (titular/contratante) e IdVenta opcional.</param>
    /// <param name="cancellationToken">Token de cancelación.</param>
    /// <returns>Respuesta con Contratante (un elemento) o Titulares (lista) según el rol.</returns>
    Task<ConsultarContrapartesFichaResponse> EjecutarAsync(
        ConsultarContrapartesFichaRequest request,
        CancellationToken cancellationToken = default);
}
