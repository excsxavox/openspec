using SaludSa.Compartido.Grpc.Clientes;
using SaludSa.Compartido.Grpc.ConexionExterna;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Certificado.Dominio.Servicios;

namespace SaludSa.Ventas.Infraestructura.Servicios;

/// <summary>
/// Servicio que implementa IServicioDependientes para consultar dependientes desde Affinity API
/// mediante la API de conexión externa usando gRPC
/// </summary>
public class ServicioDependientes : IServicioDependientes
{
    private const string CLAVE_LOG_NUMERO_CERTIFICADO = "NumeroCertificado";
    private const string CLAVE_LOG_ID_CONTRATO_AFFINITY = "IdContratoAffinity";
    private const string CLAVE_LOG_ID_AFFINITY_CLIENTE = "IdAffinityCliente";
    private const string CLAVE_LOG_MENSAJE = "Mensaje";

    private readonly IConexionExternaGrpcClient _conexionExternaGrpcClient;
    private readonly ILoggerPort _loggerEventGrid;

    /// <summary>
    /// Inicializa una nueva instancia del servicio de dependientes
    /// </summary>
    public ServicioDependientes(
        IConexionExternaGrpcClient conexionExternaGrpcClient,
        ILoggerPort loggerEventGrid)
    {
        _conexionExternaGrpcClient = conexionExternaGrpcClient ?? throw new ArgumentNullException(nameof(conexionExternaGrpcClient));
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
    }

    /// <summary>
    /// Obtiene los dependientes de un contrato desde Affinity API mediante la API de conexión externa usando gRPC
    /// </summary>
    public async Task<List<DependienteExternoDto>> ObtenerDependientesAsync(
        string numeroCertificado,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(numeroCertificado))
        {
            _loggerEventGrid.Warning(
                "Se intentó consultar dependientes con número de certificado vacío",
                new Dictionary<string, string>
                {
                    { CLAVE_LOG_NUMERO_CERTIFICADO, "null o vacío" }
                });
            return new List<DependienteExternoDto>();
        }

        try
        {
            var response = await _conexionExternaGrpcClient.ObtenerDependientesAsync(
                numeroCertificado,
                cancellationToken);

            if (!response.Exito)
            {
                _loggerEventGrid.Warning(
                    "Error al obtener dependientes desde gRPC",
                    new Dictionary<string, string>
                    {
                        { CLAVE_LOG_NUMERO_CERTIFICADO, numeroCertificado },
                        { CLAVE_LOG_MENSAJE, response.Mensaje }
                    });
                return new List<DependienteExternoDto>();
            }

            return response.Dependientes.Select(d => new DependienteExternoDto
            {
                Dependent_id = d.DependentId,
                Identification = d.Identification,
                Identification_type = d.IdentificationType,
                Names = d.Names,
                Surnames = d.Surnames,
                Birthdate = string.IsNullOrEmpty(d.Birthdate) ? null : d.Birthdate,
                Relationship = d.Relationship,
                Gender = d.Gender,
                Age = d.Age
            }).ToList();
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error inesperado al consultar dependientes desde API de conexión externa vía gRPC",
                ex,
                new Dictionary<string, string>
                {
                    { CLAVE_LOG_NUMERO_CERTIFICADO, numeroCertificado }
                });
            return new List<DependienteExternoDto>();
        }
    }

    /// <inheritdoc />
    public async Task<List<DependienteExternoDto>> ObtenerDependientesPorContratoAsync(
        int idContratoAffinity,
        CancellationToken cancellationToken = default)
    {
        if (idContratoAffinity <= 0)
        {
            _loggerEventGrid.Warning(
                "Se intentó consultar dependientes con IdContratoAffinity inválido",
                new Dictionary<string, string>
                {
                    { CLAVE_LOG_ID_CONTRATO_AFFINITY, idContratoAffinity.ToString() }
                });
            return new List<DependienteExternoDto>();
        }

        try
        {
            var response = await _conexionExternaGrpcClient.ObtenerDependientesPorContratoAsync(
                idContratoAffinity,
                cancellationToken);

            if (!response.Exito)
            {
                Console.WriteLine($"[ProductosCliente gRPC] IdContratoAffinity={idContratoAffinity} Exito=false Mensaje={response.Mensaje}");
                _loggerEventGrid.Warning(
                    "Error al obtener dependientes por contrato desde gRPC",
                    new Dictionary<string, string>
                    {
                        { CLAVE_LOG_ID_CONTRATO_AFFINITY, idContratoAffinity.ToString() },
                        { CLAVE_LOG_MENSAJE, response.Mensaje }
                    });
                return new List<DependienteExternoDto>();
            }

            Console.WriteLine($"[ProductosCliente gRPC] IdContratoAffinity={idContratoAffinity} Exito=true Dependientes={response.Dependientes.Count}");
            return response.Dependientes.Select(d => new DependienteExternoDto
            {
                Dependent_id = d.DependentId,
                Identification = d.Identification,
                Identification_type = d.IdentificationType,
                Names = d.Names,
                Surnames = d.Surnames,
                Birthdate = string.IsNullOrEmpty(d.Birthdate) ? null : d.Birthdate,
                Relationship = d.Relationship,
                Gender = d.Gender,
                Age = d.Age
            }).ToList();
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[ProductosCliente gRPC] IdContratoAffinity={idContratoAffinity} Exception: {ex.GetType().Name} Message={ex.Message}");
            _loggerEventGrid.Error(
                "Error inesperado al consultar dependientes por contrato desde API de conexión externa vía gRPC",
                ex,
                new Dictionary<string, string>
                {
                    { CLAVE_LOG_ID_CONTRATO_AFFINITY, idContratoAffinity.ToString() }
                });
            return new List<DependienteExternoDto>();
        }
    }

    /// <inheritdoc />
    public async Task<List<DependienteExternoDto>> ObtenerDependientesPorClienteAffinityAsync(
        int idAffinityCliente,
        CancellationToken cancellationToken = default)
    {
        if (idAffinityCliente <= 0)
        {
            _loggerEventGrid.Warning(
                "Se intentó consultar dependientes con IdAffinityCliente inválido",
                new Dictionary<string, string>
                {
                    { CLAVE_LOG_ID_AFFINITY_CLIENTE, idAffinityCliente.ToString() }
                });
            return new List<DependienteExternoDto>();
        }

        try
        {
            var response = await _conexionExternaGrpcClient.ObtenerDependientesPorClienteAsync(
                idAffinityCliente,
                cancellationToken);

            if (!response.Exito)
            {
                _loggerEventGrid.Warning(
                    "Error al obtener dependientes por cliente desde gRPC",
                    new Dictionary<string, string>
                    {
                        { CLAVE_LOG_ID_AFFINITY_CLIENTE, idAffinityCliente.ToString() },
                        { CLAVE_LOG_MENSAJE, response.Mensaje }
                    });
                return new List<DependienteExternoDto>();
            }

            return response.Dependientes.Select(d => new DependienteExternoDto
            {
                Dependent_id = d.DependentId,
                Identification = d.Identification,
                Identification_type = d.IdentificationType,
                Names = d.Names,
                Surnames = d.Surnames,
                Birthdate = string.IsNullOrEmpty(d.Birthdate) ? null : d.Birthdate,
                Relationship = d.Relationship,
                Gender = d.Gender,
                Age = d.Age
            }).ToList();
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error inesperado al consultar dependientes por cliente desde API de conexión externa vía gRPC",
                ex,
                new Dictionary<string, string>
                {
                    { CLAVE_LOG_ID_AFFINITY_CLIENTE, idAffinityCliente.ToString() }
                });
            return new List<DependienteExternoDto>();
        }
    }
}
