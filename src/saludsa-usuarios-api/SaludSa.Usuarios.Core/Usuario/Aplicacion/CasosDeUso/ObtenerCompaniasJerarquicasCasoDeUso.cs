using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Contratos;
using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Entidades.Composite;
using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Servicios;
using SaludSa.Compartido.Dominio.Excepciones;
using Microsoft.Extensions.Logging;

namespace SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.CasosDeUso;

/// <summary>
/// Caso de uso para obtener todas las compañías de la jerarquía desde una compañía raíz
/// </summary>
public class ObtenerCompaniasJerarquicasCasoDeUso
{
    private readonly IServicioJerarquiaCompania _servicioJerarquiaCompania;
    private readonly ILogger<ObtenerCompaniasJerarquicasCasoDeUso> _logger;

    public ObtenerCompaniasJerarquicasCasoDeUso(
        IServicioJerarquiaCompania servicioJerarquiaCompania,
        ILogger<ObtenerCompaniasJerarquicasCasoDeUso> logger)
    {
        _servicioJerarquiaCompania = servicioJerarquiaCompania;
        _logger = logger;
    }

    public async Task<List<CompaniaItemDto>> EjecutarAsync(
        Guid idCompaniaRaiz,
        CancellationToken cancellationToken = default)
    {
        if (_logger.IsEnabled(LogLevel.Information))
        {
            _logger.LogInformation("Obteniendo compañías de la jerarquía para IdCompania: {IdCompania}", idCompaniaRaiz);
        }

        if (idCompaniaRaiz == Guid.Empty)
        {
            throw new ArgumentException("El ID de compañía es requerido", nameof(idCompaniaRaiz));
        }

        try
        {
            // Construir la jerarquía usando el servicio de dominio
            var jerarquia = await _servicioJerarquiaCompania.ConstruirJerarquiaAsync(idCompaniaRaiz, cancellationToken);

            // Obtener todas las compañías (incluyendo la raíz y todas las descendientes)
            var todasLasCompanias = jerarquia.ObtenerTodasLasCompanias();

            // Mapear a DTO plano
            var companiasDto = todasLasCompanias
                .Select(c => new CompaniaItemDto(
                    c.IdCompania,
                    c.CodigoCompania,
                    c.RazonSocial))
                .ToList();

            if (_logger.IsEnabled(LogLevel.Information))
            {
                var total = companiasDto.Count;
                _logger.LogInformation("Compañías obtenidas exitosamente. Total: {Total}", total);
            }

            return companiasDto;
        }
        catch (InvalidOperationException ex)
        {
            if (_logger.IsEnabled(LogLevel.Warning))
            {
                _logger.LogWarning(ex, "No se encontró la compañía con ID: {IdCompania}", idCompaniaRaiz);
            }
            throw new EntidadNoEncontradaExcepcion("Compañía", idCompaniaRaiz);
        }
    }
}

