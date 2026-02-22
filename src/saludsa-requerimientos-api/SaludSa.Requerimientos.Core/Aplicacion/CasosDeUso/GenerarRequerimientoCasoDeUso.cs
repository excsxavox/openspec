using SaludSa.Compartido.Dominio.Excepciones;
using SaludSa.Compartido.Grpc.Clientes;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Requerimientos.Core.Aplicacion.Contratos;
using SaludSa.Requerimientos.Core.Puertos;

namespace SaludSa.Requerimientos.Core.Aplicacion.CasosDeUso;

/// <summary>
/// Caso de uso para generar un requerimiento en Affinity API mediante conexion-externa-api
/// </summary>
public class GenerarRequerimientoCasoDeUso
{
    private readonly IObtencionDatosEmpresaServicio _obtencionDatosEmpresaServicio;
    private readonly IConexionExternaGrpcClient _conexionExternaGrpcClient;
    private readonly ILoggerPort _loggerEventGrid;

    /// <summary>
    /// Constructor del caso de uso
    /// </summary>
    /// <param name="obtencionDatosEmpresaServicio">Servicio para obtener IdAffinity desde IdTenant</param>
    /// <param name="conexionExternaGrpcClient">Cliente gRPC para Conexión Externa</param>
    /// <param name="loggerEventGrid">Logger para Event Grid</param>
    public GenerarRequerimientoCasoDeUso(
        IObtencionDatosEmpresaServicio obtencionDatosEmpresaServicio,
        IConexionExternaGrpcClient conexionExternaGrpcClient,
        ILoggerPort loggerEventGrid)
    {
        _obtencionDatosEmpresaServicio = obtencionDatosEmpresaServicio ?? throw new ArgumentNullException(nameof(obtencionDatosEmpresaServicio));
        _conexionExternaGrpcClient = conexionExternaGrpcClient ?? throw new ArgumentNullException(nameof(conexionExternaGrpcClient));
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
    }

    /// <summary>
    /// Ejecuta la generación de requerimiento en Affinity API
    /// </summary>
    /// <param name="solicitud">Datos de la solicitud a crear</param>
    /// <param name="idTenant">IdTenant del token JWT</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>DTO con información del requerimiento generado</returns>
    /// <exception cref="ValidacionDominioException">Si hay errores de validación</exception>
    public async Task<RequerimientoGeneradoDto> EjecutarAsync(
        CrearSolicitudSolicitud solicitud,
        Guid idTenant,
        CancellationToken cancellationToken = default)
    {
        ValidarSolicitud(solicitud, idTenant);

        var idAffinity = await _obtencionDatosEmpresaServicio.ObtenerIdAffinityAsync(
            idTenant,
            cancellationToken);

        var contactPhone = ExtraerTelefonoPrincipal(solicitud.TelefonosContacto);

        var response = await _conexionExternaGrpcClient.GenerarRequerimientoAsync(
            companyId: idAffinity.ToString(),
            identificacion: solicitud.Identificacion ?? string.Empty,
            clientId: solicitud.ClientId?.ToString() ?? string.Empty,
            typeRequirementId: solicitud.IdCatTipoSolicitud,
            requesterTypeId: solicitud.IdCatTipoSolicitante,
            contractId: solicitud.ContractId?.ToString() ?? string.Empty,
            relationshipRequester: solicitud.RelacionConTitular ?? string.Empty,
            requesterName: solicitud.NombreSolicitante ?? string.Empty,
            contactPhone: contactPhone,
            observation: solicitud.Observacion ?? string.Empty,
            cancellationToken);

        if (!response.Exito)
        {
            throw new ValidacionDominioException(
                $"Error al generar requerimiento: {response.Mensaje}");
        }

        if (response.Requerimiento == null)
        {
            throw new ValidacionDominioException(
                "Error al generar requerimiento: La respuesta no contiene datos del requerimiento");
        }

        return new RequerimientoGeneradoDto(
            response.Requerimiento.RequirementFlowEventId);
    }

    /// <summary>
    /// Valida los datos de la solicitud antes de generar el requerimiento
    /// </summary>
    /// <param name="solicitud">Solicitud a validar</param>
    /// <param name="idTenant">IdTenant del token JWT</param>
    /// <exception cref="ValidacionDominioException">Si hay errores de validación</exception>
    private static void ValidarSolicitud(CrearSolicitudSolicitud solicitud, Guid idTenant)
    {
        if (idTenant == Guid.Empty)
        {
            throw new ValidacionDominioException("El IdTenant no puede ser vacío");
        }

        if (string.IsNullOrWhiteSpace(solicitud.Identificacion))
        {
            throw new ValidacionDominioException("La identificación es requerida");
        }

        if (!solicitud.ClientId.HasValue || solicitud.ClientId.Value <= 0)
        {
            throw new ValidacionDominioException("El ClientId es requerido y debe ser mayor que cero");
        }

        if (!solicitud.ContractId.HasValue || solicitud.ContractId.Value <= 0)
        {
            throw new ValidacionDominioException("El ContractId es requerido y debe ser mayor que cero");
        }

        if (string.IsNullOrWhiteSpace(solicitud.IdCatTipoSolicitud))
        {
            throw new ValidacionDominioException("El IdCatTipoSolicitud es requerido");
        }

        if (!int.TryParse(solicitud.IdCatTipoSolicitud, out var typeRequirementId) || typeRequirementId <= 0)
        {
            throw new ValidacionDominioException("El IdCatTipoSolicitud debe ser un número entero válido mayor que cero");
        }

        if (string.IsNullOrWhiteSpace(solicitud.IdCatTipoSolicitante))
        {
            throw new ValidacionDominioException("El IdCatTipoSolicitante es requerido");
        }

        if (!int.TryParse(solicitud.IdCatTipoSolicitante, out var requesterTypeId) || requesterTypeId <= 0)
        {
            throw new ValidacionDominioException("El IdCatTipoSolicitante debe ser un número entero válido mayor que cero");
        }

        if (string.IsNullOrWhiteSpace(solicitud.NombreSolicitante))
        {
            throw new ValidacionDominioException("El NombreSolicitante es requerido");
        }

        if (string.IsNullOrWhiteSpace(solicitud.RelacionConTitular))
        {
            throw new ValidacionDominioException("La RelacionConTitular es requerida");
        }

        if (solicitud.TelefonosContacto == null || solicitud.TelefonosContacto.Count == 0)
        {
            throw new ValidacionDominioException("Debe proporcionar al menos un teléfono de contacto");
        }
    }

    /// <summary>
    /// Extrae el teléfono principal de la lista de teléfonos de contacto
    /// Si no hay principal, retorna el primero de la lista
    /// </summary>
    /// <param name="telefonos">Lista de teléfonos de contacto</param>
    /// <returns>Número de teléfono formateado (código de país + número)</returns>
    private static string ExtraerTelefonoPrincipal(List<TelefonoContactoDto> telefonos)
    {
        if (telefonos == null || telefonos.Count == 0)
        {
            return string.Empty;
        }

        var telefonoPrincipal = telefonos.FirstOrDefault(t => t.EsPrincipal) ?? telefonos.First();

        return $"{telefonoPrincipal.IdCatCodigoPais}{telefonoPrincipal.NumeroTelefono}";
    }
}
