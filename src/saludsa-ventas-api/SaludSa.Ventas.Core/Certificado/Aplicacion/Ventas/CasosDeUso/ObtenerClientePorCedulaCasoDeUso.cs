using System;
using System.Linq;
using Microsoft.Extensions.Logging;
using SaludSa.Compartido.Dominio.Resultados;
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
    private readonly ILogger<ObtenerClientePorCedulaCasoDeUso> _logger;

    public ObtenerClientePorCedulaCasoDeUso(
        ConsultarIntervinientesCompletasCasoDeUso consultarIntervinientesCompletasCasoDeUso,
        ILogger<ObtenerClientePorCedulaCasoDeUso> logger)
    {
        _consultarIntervinientesCompletasCasoDeUso = consultarIntervinientesCompletasCasoDeUso 
            ?? throw new ArgumentNullException(nameof(consultarIntervinientesCompletasCasoDeUso));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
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

            if (respuesta.Datos == null || !respuesta.Datos.Any())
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
            _logger.LogError(ex, "Error al obtener cliente por cédula {Cedula}: {Mensaje}", 
                numeroIdentificacion, ex.Message);
            return Resultado<ObtenerClientePorCedulaResponse>.Fallo(
                $"Error al obtener cliente: {ex.Message}");
        }
    }
}
