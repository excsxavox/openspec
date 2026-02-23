using SaludSa.Compartido.Dominio.Excepciones;
using SaludSa.Compartido.Grpc.Clientes;
using SaludSa.Compartido.Grpc.ConexionExterna;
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

    /// <summary>
    /// Constructor del caso de uso
    /// </summary>
    /// <param name="obtencionDatosEmpresaServicio">Servicio para obtener IdAffinity desde IdTenant</param>
    /// <param name="conexionExternaGrpcClient">Cliente gRPC para Conexión Externa</param>
    public GenerarRequerimientoCasoDeUso(
        IObtencionDatosEmpresaServicio obtencionDatosEmpresaServicio,
        IConexionExternaGrpcClient conexionExternaGrpcClient)
    {
        _obtencionDatosEmpresaServicio = obtencionDatosEmpresaServicio ?? throw new ArgumentNullException(nameof(obtencionDatosEmpresaServicio));
        _conexionExternaGrpcClient = conexionExternaGrpcClient ?? throw new ArgumentNullException(nameof(conexionExternaGrpcClient));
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

        var request = new GenerarRequerimientoRequest
        {
            CompanyId = idAffinity.ToString(),
            Identificacion = solicitud.Identificacion ?? string.Empty,
            ClientId = solicitud.ClientId?.ToString() ?? string.Empty,
            TypeRequirementId = solicitud.IdCatTipoSolicitud,
            RequesterTypeId = solicitud.IdCatTipoSolicitante,
            ContractId = solicitud.ContractId?.ToString() ?? string.Empty,
            RelationshipRequester = solicitud.RelacionConTitular ?? string.Empty,
            RequesterName = solicitud.NombreSolicitante ?? string.Empty,
            ContactPhone = contactPhone,
            Observation = solicitud.Observacion ?? string.Empty
        };

        var response = await _conexionExternaGrpcClient.GenerarRequerimientoAsync(request, cancellationToken);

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
        ValidarIdTenantEIdentificacion(idTenant, solicitud.Identificacion);
        ValidarClientIdYContractId(solicitud.ClientId, solicitud.ContractId);
        ValidarTiposCatalogo(solicitud.IdCatTipoSolicitud, solicitud.IdCatTipoSolicitante);
        ValidarSolicitanteYTelefonos(solicitud.NombreSolicitante, solicitud.RelacionConTitular, solicitud.TelefonosContacto);
    }

    private static void ValidarIdTenantEIdentificacion(Guid idTenant, string? identificacion)
    {
        if (idTenant == Guid.Empty)
            throw new ValidacionDominioException("El IdTenant no puede ser vacío");
        if (string.IsNullOrWhiteSpace(identificacion))
            throw new ValidacionDominioException("La identificación es requerida");
    }

    private static void ValidarClientIdYContractId(int? clientId, int? contractId)
    {
        if (!clientId.HasValue || clientId.Value <= 0)
            throw new ValidacionDominioException("El ClientId es requerido y debe ser mayor que cero");
        if (!contractId.HasValue || contractId.Value <= 0)
            throw new ValidacionDominioException("El ContractId es requerido y debe ser mayor que cero");
    }

    private static void ValidarTiposCatalogo(string idCatTipoSolicitud, string idCatTipoSolicitante)
    {
        if (string.IsNullOrWhiteSpace(idCatTipoSolicitud))
            throw new ValidacionDominioException("El IdCatTipoSolicitud es requerido");
        if (!int.TryParse(idCatTipoSolicitud, out var typeRequirementId) || typeRequirementId <= 0)
            throw new ValidacionDominioException("El IdCatTipoSolicitud debe ser un número entero válido mayor que cero");
        if (string.IsNullOrWhiteSpace(idCatTipoSolicitante))
            throw new ValidacionDominioException("El IdCatTipoSolicitante es requerido");
        if (!int.TryParse(idCatTipoSolicitante, out var requesterTypeId) || requesterTypeId <= 0)
            throw new ValidacionDominioException("El IdCatTipoSolicitante debe ser un número entero válido mayor que cero");
    }

    private static void ValidarSolicitanteYTelefonos(string? nombreSolicitante, string? relacionConTitular, List<TelefonoContactoDto>? telefonosContacto)
    {
        if (string.IsNullOrWhiteSpace(nombreSolicitante))
            throw new ValidacionDominioException("El NombreSolicitante es requerido");
        if (string.IsNullOrWhiteSpace(relacionConTitular))
            throw new ValidacionDominioException("La RelacionConTitular es requerida");
        if (telefonosContacto == null || telefonosContacto.Count == 0)
            throw new ValidacionDominioException("Debe proporcionar al menos un teléfono de contacto");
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

        var telefonoPrincipal = telefonos.FirstOrDefault(t => t.EsPrincipal) ?? telefonos[0];

        return $"{telefonoPrincipal.IdCatCodigoPais}{telefonoPrincipal.NumeroTelefono}";
    }
}
