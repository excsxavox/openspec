using Microsoft.Extensions.Logging;
using SaludSa.Compartido.Dominio.Resultados;
using SaludSa.Ventas.Core.Cliente.Aplicacion.Clientes;
using Entidades = SaludSa.Ventas.Core.Cliente.Dominio.Entidades;
using SaludSa.Ventas.Core.Cliente.Dominio.Repositorios;

namespace SaludSa.Ventas.Core.Cliente.Aplicacion.Clientes.CasosDeUso;

/// <summary>
/// Caso de uso para crear un nuevo cliente
/// </summary>
public class CrearClienteCasoDeUso
{
    private readonly IClienteRepositorio _repositorio;
    private readonly IPersonaRepositorio _personaRepositorio;
    private readonly ILogger<CrearClienteCasoDeUso> _logger;

    public CrearClienteCasoDeUso(
        IClienteRepositorio repositorio,
        IPersonaRepositorio personaRepositorio,
        ILogger<CrearClienteCasoDeUso> logger)
    {
        _repositorio = repositorio ?? throw new ArgumentNullException(nameof(repositorio));
        _personaRepositorio = personaRepositorio ?? throw new ArgumentNullException(nameof(personaRepositorio));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <summary>
    /// Ejecuta la creación de un nuevo cliente
    /// </summary>
    public async Task<Resultado<CrearClienteResponse>> EjecutarAsync(
        CrearClienteRequest request,
        string usuarioAuditoria,
        CancellationToken cancellationToken = default)
    {
        try
        {
            // Validar que la persona exista
            var persona = await _personaRepositorio.ObtenerPorIdAsync(
                request.IdPersonas,
                cancellationToken);

            if (persona == null)
            {
                return Resultado<CrearClienteResponse>.Fallo(
                    $"No se encontró la persona con ID {request.IdPersonas}");
            }

            if (!persona.Activo)
            {
                return Resultado<CrearClienteResponse>.Fallo(
                    "La persona está inactiva");
            }

            // Validar que no exista otro cliente activo para esta persona
            var clienteExistente = await _repositorio.ObtenerPorIdPersonaAsync(
                request.IdPersonas,
                cancellationToken);

            if (clienteExistente != null && clienteExistente.Activo)
            {
                return Resultado<CrearClienteResponse>.Fallo(
                    $"Ya existe un cliente activo para la persona con ID {request.IdPersonas}");
            }

            // Crear entidad
            var cliente = new Entidades.Cliente(
                idPersonas: request.IdPersonas,
                idCatGenero: request.IdCatGenero,
                idCatEstadoCivil: request.IdCatEstadoCivil,
                idCatNacionalidad: request.IdCatNacionalidad,
                idCatProvinciaNacimiento: request.IdCatProvinciaNacimiento,
                fechaNacimiento: request.FechaNacimiento,
                idCatProvinciaResidencia: request.IdCatProvinciaResidencia,
                idCatCiudadResidencia: request.IdCatCiudadResidencia,
                idCatOcupacion: request.IdCatOcupacion,
                nombreEmpresaTrabajo: request.NombreEmpresaTrabajo,
                idCatProvinciaTrabajo: request.IdCatProvinciaTrabajo,
                idCatCiudadTrabajo: request.IdCatCiudadTrabajo,
                telefonoTrabajo: request.TelefonoTrabajo,
                usuarioAuditoria: usuarioAuditoria);

            // Guardar en repositorio
            var clienteGuardado = await _repositorio.CrearAsync(cliente, cancellationToken);

            // Mapear a DTO
            var response = new CrearClienteResponse(
                IdClientes: clienteGuardado.IdClientes,
                IdPersonas: clienteGuardado.IdPersonas,
                FechaCreacion: clienteGuardado.FechaCreacion);

            _logger.LogInformation(
                "Cliente creado exitosamente. IdClientes: {IdClientes}, IdPersonas: {IdPersonas}",
                clienteGuardado.IdClientes,
                clienteGuardado.IdPersonas);

            return Resultado<CrearClienteResponse>.Exito(response);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al crear cliente: {Mensaje}", ex.Message);
            return Resultado<CrearClienteResponse>.Fallo(
                $"Error al crear cliente: {ex.Message}");
        }
    }
}
