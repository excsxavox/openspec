using System;
using System.Linq;
using SaludSa.Compartido.Dominio.Resultados;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas;
using SaludSa.Ventas.Core.Cliente.Aplicacion.Intervinientes;
using SaludSa.Ventas.Core.Cliente.Aplicacion.Intervinientes.CasosDeUso;

namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas.CasosDeUso;

/// <summary>
/// Caso de uso para obtener información completa del cliente por cédula
/// </summary>
public class ObtenerClientePorCedulaCasoDeUso
{
    private readonly ConsultarIntervinientesCompletasCasoDeUso _consultarIntervinientesCompletasCasoDeUso;
    private readonly ILoggerPort _loggerEventGrid;

    public ObtenerClientePorCedulaCasoDeUso(
        ConsultarIntervinientesCompletasCasoDeUso consultarIntervinientesCompletasCasoDeUso,
        ILoggerPort loggerEventGrid)
    {
        _consultarIntervinientesCompletasCasoDeUso = consultarIntervinientesCompletasCasoDeUso 
            ?? throw new ArgumentNullException(nameof(consultarIntervinientesCompletasCasoDeUso));
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
    }

    public async Task<Resultado<ObtenerClientePorCedulaResponse>> EjecutarAsync(
        string numeroIdentificacion,
        Guid idCompania,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(numeroIdentificacion))
        {
            return Resultado<ObtenerClientePorCedulaResponse>.Fallo(
                "El número de identificación es requerido");
        }

        try
        {
            var request = new ConsultarIntervinientesCompletasRequest(
                IdCompania: idCompania,
                NumeroIdentificacion: numeroIdentificacion.Trim());

            var respuesta = await _consultarIntervinientesCompletasCasoDeUso.EjecutarAsync(
                request,
                null,
                null,
                cancellationToken);

            if (respuesta.Datos == null || respuesta.Datos.Count == 0)
            {
                return Resultado<ObtenerClientePorCedulaResponse>.Fallo(
                    $"No se encontró un cliente con la cédula {numeroIdentificacion}");
            }

            var clienteCompleto = respuesta.Datos.First();

            return Resultado<ObtenerClientePorCedulaResponse>.Exito(
                new ObtenerClientePorCedulaResponse(
                    ClienteCompleto: clienteCompleto,
                    Mensaje: "Cliente encontrado exitosamente"));
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al obtener cliente por cédula",
                ex,
                new Dictionary<string, string>
                {
                    { "Cedula", numeroIdentificacion },
                    { "Mensaje", ex.Message }
                });
            return Resultado<ObtenerClientePorCedulaResponse>.Fallo(
                $"Error al obtener cliente: {ex.Message}");
        }
    }
}
