using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Contratos;
using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Entidades.Composite;
using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Servicios;
using SaludSa.Compartido.Dominio.Excepciones;
using Microsoft.Extensions.Logging;

namespace SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.CasosDeUso;

/// <summary>
/// Caso de uso para obtener todas las compañías de la jerarquía desde un tenant raíz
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

    /// <summary>
    /// Obtiene todas las compañías de la jerarquía desde un tenant raíz
    /// </summary>
    /// <param name="idCompaniaRaiz">ID del tenant raíz (IdTenant de CompaniaNegocio)</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Lista de todas las compañías de la jerarquía</returns>
    public async Task<List<CompaniaItemDto>> EjecutarAsync(
        Guid idCompaniaRaiz,
        CancellationToken cancellationToken = default)
    {
        if (idCompaniaRaiz == Guid.Empty)
        {
            throw new ArgumentException("El ID del tenant es requerido", nameof(idCompaniaRaiz));
        }

        try
        {
            // Construir la jerarquía usando el servicio de dominio
            // NOTA: idCompaniaRaiz es realmente un IdTenant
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

            return companiasDto;
        }
        catch (InvalidOperationException ex)
        {
            if (_logger.IsEnabled(LogLevel.Warning))
            {
                _logger.LogWarning(ex, "No se encontró la relación de negocio (tenant) con ID: {IdTenant}", idCompaniaRaiz);
            }
            throw new EntidadNoEncontradaException("Relación de Negocio (Tenant)", idCompaniaRaiz);
        }
    }
}

