using SaludSa.Compartido.Dominio.Resultados;
using SaludSa.Ventas.Core.Digitalizacion.Aplicacion.Contratos;

namespace SaludSa.Ventas.Core.Digitalizacion.Aplicacion.Puertos;

/// <summary>
/// Puerto de entrada para crear la estructura de carpetas virtuales de digitalización en Blob Storage.
/// </summary>
public interface ICrearEstructuraCarpetasBlobDigitalizacionCasoDeUso
{
    /// <summary>
    /// Valida el nombre, sanitiza y crea bajo la raíz las carpetas ACTUALIZADOS, DESTINO y ELIMINADOS mediante blobs marcador.
    /// </summary>
    Task<Resultado<CrearEstructuraCarpetasBlobDigitalizacionResponse>> EjecutarAsync(
        CrearEstructuraCarpetasBlobDigitalizacionRequest solicitud,
        CancellationToken cancellationToken = default);
}
