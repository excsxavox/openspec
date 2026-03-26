using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Contratos;
using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Entidades.Composite;
using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Servicios;
using SaludSa.Compartido.Dominio.Excepciones;
using SaludSa.Compartido.Logging.Abstractions;

namespace SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.CasosDeUso;

/// <summary>
/// Caso de uso para obtener todas las compañías de la jerarquía desde un tenant raíz
/// </summary>
public class ObtenerCompaniasJerarquicasCasoDeUso
{
    private readonly IServicioJerarquiaCompania _servicioJerarquiaCompania;
    private readonly ILoggerPort _loggerEventGrid;

    /// <summary>
    /// Constructor del caso de uso para obtener compañías jerárquicas
    /// </summary>
    /// <param name="servicioJerarquiaCompania">Servicio de jerarquía de compañías</param>
    /// <param name="loggerEventGrid">Logger para registro de excepciones</param>
    public ObtenerCompaniasJerarquicasCasoDeUso(
        IServicioJerarquiaCompania servicioJerarquiaCompania,
        ILoggerPort loggerEventGrid)
    {
        _servicioJerarquiaCompania = servicioJerarquiaCompania ?? throw new ArgumentNullException(nameof(servicioJerarquiaCompania));
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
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
            _loggerEventGrid.Error("Error al obtener compañías jerárquicas", ex);
            throw new ErrorOperacionException("Error al obtener la jerarquía de compañías", ex);
        }
    }
}

