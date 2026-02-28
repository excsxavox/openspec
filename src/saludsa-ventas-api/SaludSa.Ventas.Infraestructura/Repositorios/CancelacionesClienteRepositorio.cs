using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using SaludSa.Compartido.Grpc.Clientes;
using SaludSa.Compartido.Grpc.ConexionExterna;
using SaludSa.Ventas.Core.Cliente.Dominio.Repositorios;
using SaludSa.Ventas.Core.GestionFichaCliente.Aplicacion.Contratos;
using SaludSa.Ventas.Core.GestionFichaCliente.Dominio.Repositorios;

namespace SaludSa.Ventas.Infraestructura.Repositorios;

/// <summary>
/// Implementación del repositorio de cancelaciones por cliente.
/// Obtiene IdAffinity del cliente en BD y consulta vía gRPC a Conexión Externa (CustomerSupport cancellation).
/// </summary>
public class CancelacionesClienteRepositorio : ICancelacionesClienteRepositorio
{
    private readonly IClienteRepositorio _clienteRepositorio;
    private readonly IConexionExternaGrpcClient _conexionExternaGrpcClient;

    /// <summary>
    /// Inicializa el repositorio con el repositorio de clientes y el cliente gRPC de Conexión Externa.
    /// </summary>
    public CancelacionesClienteRepositorio(
        IClienteRepositorio clienteRepositorio,
        IConexionExternaGrpcClient conexionExternaGrpcClient)
    {
        _clienteRepositorio = clienteRepositorio ?? throw new ArgumentNullException(nameof(clienteRepositorio));
        _conexionExternaGrpcClient = conexionExternaGrpcClient ?? throw new ArgumentNullException(nameof(conexionExternaGrpcClient));
    }

    /// <summary>
    /// Obtiene las cancelaciones de un cliente. Resuelve IdAffinity desde idCliente y llama a CustomerSupport vía gRPC.
    /// </summary>
    public async Task<List<CancelacionClienteDto>> ConsultarPorIdClienteAsync(
        Guid idCliente,
        CancellationToken cancellationToken = default)
    {
        var cliente = await _clienteRepositorio.ObtenerPorIdAsync(idCliente, cancellationToken);
        if (cliente == null || !cliente.IdAffinity.HasValue)
            return new List<CancelacionClienteDto>();

        var idAffinity = cliente.IdAffinity.Value.ToString();
        var respuesta = await _conexionExternaGrpcClient.ObtenerCancelacionesCustomerSupportAsync(idAffinity, cancellationToken);
        var lista = respuesta?.Cancelaciones?.ToList() ?? new List<CancelacionCustomerSupportDto>();
        return lista.Select(c => MapToCancelacionClienteDto(idCliente, c)).ToList();
    }

    private static CancelacionClienteDto MapToCancelacionClienteDto(Guid idCliente, CancelacionCustomerSupportDto c)
    {
        var id = CrearGuidDeterminista("Cancelacion-" + (c.Title ?? "") + (c.EventDate ?? ""));
        var fechaCancelacion = DateTime.TryParse(c.EventDate, CultureInfo.InvariantCulture, out var f) ? f : (DateTime?)null;
        return new CancelacionClienteDto(
            Id: id,
            IdCliente: idCliente,
            NumeroPoliza: string.IsNullOrWhiteSpace(c.Title) ? null : c.Title,
            Motivo: string.IsNullOrWhiteSpace(c.Reason) ? null : c.Reason,
            FechaCancelacion: fechaCancelacion);
    }

    private static Guid CrearGuidDeterminista(string nombre)
    {
        var hash = SHA256.HashData(Encoding.UTF8.GetBytes(nombre));
        return new Guid(hash.AsSpan(0, 16));
    }
}
