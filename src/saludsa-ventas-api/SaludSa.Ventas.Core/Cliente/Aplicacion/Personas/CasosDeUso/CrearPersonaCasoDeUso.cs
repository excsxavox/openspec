using Microsoft.Extensions.Logging;
using SaludSa.Compartido.Dominio.Resultados;
using SaludSa.Ventas.Core.Cliente.Aplicacion.Personas;
using SaludSa.Ventas.Core.Cliente.Dominio.Entidades;
using SaludSa.Ventas.Core.Cliente.Dominio.Repositorios;

namespace SaludSa.Ventas.Core.Cliente.Aplicacion.Personas.CasosDeUso;

/// <summary>
/// Caso de uso para crear una nueva persona
/// </summary>
public class CrearPersonaCasoDeUso
{
    private readonly IPersonaRepositorio _repositorio;
    private readonly ILogger<CrearPersonaCasoDeUso> _logger;

    public CrearPersonaCasoDeUso(
        IPersonaRepositorio repositorio,
        ILogger<CrearPersonaCasoDeUso> logger)
    {
        _repositorio = repositorio ?? throw new ArgumentNullException(nameof(repositorio));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <summary>
    /// Ejecuta la creación de una nueva persona
    /// </summary>
    public async Task<Resultado<CrearPersonaResponse>> EjecutarAsync(
        CrearPersonaRequest request,
        Guid idCompania,
        string usuarioAuditoria,
        CancellationToken cancellationToken = default)
    {
        try
        {
            // Validaciones de negocio
            if (string.IsNullOrWhiteSpace(request.NumeroIdentificacion))
            {
                return Resultado<CrearPersonaResponse>.Fallo(
                    "El número de identificación es requerido");
            }

            if (request.NumeroIdentificacion.Length > 50)
            {
                return Resultado<CrearPersonaResponse>.Fallo(
                    "El número de identificación no puede exceder 50 caracteres");
            }

            if (string.IsNullOrWhiteSpace(request.Nombres))
            {
                return Resultado<CrearPersonaResponse>.Fallo(
                    "Los nombres son requeridos");
            }

            if (request.Nombres.Length > 200)
            {
                return Resultado<CrearPersonaResponse>.Fallo(
                    "Los nombres no pueden exceder 200 caracteres");
            }

            if (string.IsNullOrWhiteSpace(request.Apellidos))
            {
                return Resultado<CrearPersonaResponse>.Fallo(
                    "Los apellidos son requeridos");
            }

            if (request.Apellidos.Length > 200)
            {
                return Resultado<CrearPersonaResponse>.Fallo(
                    "Los apellidos no pueden exceder 200 caracteres");
            }

            if (string.IsNullOrWhiteSpace(request.CorreoElectronico))
            {
                return Resultado<CrearPersonaResponse>.Fallo(
                    "El correo electrónico es requerido");
            }

            // Validar que no exista otra persona activa con el mismo número de identificación
            var personaExistente = await _repositorio.ObtenerPorNumeroIdentificacionAsync(
                request.NumeroIdentificacion,
                cancellationToken);

            if (personaExistente != null && personaExistente.Activo)
            {
                return Resultado<CrearPersonaResponse>.Fallo(
                    $"Ya existe una persona activa con el número de identificación {request.NumeroIdentificacion}");
            }

            // Crear entidad
            var persona = new Persona(
                idCompania: idCompania,
                idCatTipoIdentificacion: request.IdCatTipoIdentificacion,
                numeroIdentificacion: request.NumeroIdentificacion,
                nombres: request.Nombres,
                apellidos: request.Apellidos,
                idCatProvincia: request.IdCatProvincia,
                idCatCiudad: request.IdCatCiudad,
                direccion: request.Direccion,
                telefono: request.Telefono,
                celular: request.Celular,
                correoElectronico: request.CorreoElectronico,
                usuarioAuditoria: usuarioAuditoria);

            // Guardar en repositorio
            var personaGuardada = await _repositorio.CrearAsync(persona, cancellationToken);

            // Mapear a DTO
            var response = new CrearPersonaResponse(
                IdPersonas: personaGuardada.IdPersonas,
                NumeroIdentificacion: personaGuardada.NumeroIdentificacion,
                Nombres: personaGuardada.Nombres,
                Apellidos: personaGuardada.Apellidos,
                FechaCreacion: personaGuardada.FechaCreacion);

            _logger.LogInformation(
                "Persona creada exitosamente. IdPersonas: {IdPersonas}, NumeroIdentificacion: {NumeroIdentificacion}",
                personaGuardada.IdPersonas,
                personaGuardada.NumeroIdentificacion);

            return Resultado<CrearPersonaResponse>.Exito(response);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al crear persona: {Mensaje}", ex.Message);
            return Resultado<CrearPersonaResponse>.Fallo(
                $"Error al crear persona: {ex.Message}");
        }
    }
}
