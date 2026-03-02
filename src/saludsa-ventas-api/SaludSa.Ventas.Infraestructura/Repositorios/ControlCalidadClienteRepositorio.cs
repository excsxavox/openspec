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
/// Implementación del repositorio de controles de calidad por cliente.
/// Obtiene IdAffinity del cliente en BD y consulta vía gRPC a Conexión Externa (CustomerSupport qualityControl).
/// </summary>
public class ControlCalidadClienteRepositorio : IControlCalidadClienteRepositorio
{
    private readonly IClienteRepositorio _clienteRepositorio;
    private readonly IConexionExternaGrpcClient _conexionExternaGrpcClient;

    /// <summary>
    /// Inicializa el repositorio con el repositorio de clientes y el cliente gRPC de Conexión Externa.
    /// </summary>
    public ControlCalidadClienteRepositorio(
        IClienteRepositorio clienteRepositorio,
        IConexionExternaGrpcClient conexionExternaGrpcClient)
    {
        _clienteRepositorio = clienteRepositorio ?? throw new ArgumentNullException(nameof(clienteRepositorio));
        _conexionExternaGrpcClient = conexionExternaGrpcClient ?? throw new ArgumentNullException(nameof(conexionExternaGrpcClient));
    }

    /// <summary>
    /// Obtiene los controles de calidad de un cliente. Resuelve IdAffinity desde idCliente y llama a CustomerSupport vía gRPC.
    /// </summary>
    public async Task<List<ControlCalidadClienteDto>> ConsultarPorIdClienteAsync(
        Guid idCliente,
        CancellationToken cancellationToken = default)
    {
        var cliente = await _clienteRepositorio.ObtenerPorIdAsync(idCliente, cancellationToken);
        if (cliente == null || !cliente.IdAffinity.HasValue)
            return new List<ControlCalidadClienteDto>();

        var idAffinity = cliente.IdAffinity.Value.ToString();
        var respuesta = await _conexionExternaGrpcClient.ObtenerControlCalidadCustomerSupportAsync(idAffinity, cancellationToken);
        var lista = respuesta?.Registros?.ToList() ?? new List<ControlCalidadCustomerSupportDto>();
        return lista.Select(r => MapToControlCalidadClienteDto(idCliente, r)).ToList();
    }

    private static ControlCalidadClienteDto MapToControlCalidadClienteDto(Guid idCliente, ControlCalidadCustomerSupportDto r)
    {
        var id = CrearGuidDeterminista("ControlCalidad-" + (r.Title ?? "") + (r.EntryDate ?? ""));
        var fechaEvaluacion = DateTime.TryParse(r.EntryDate, CultureInfo.InvariantCulture, out var f) ? f : (DateTime?)null;
        var descripcion = string.IsNullOrWhiteSpace(r.Observation) ? r.Title : r.Observation;
        return new ControlCalidadClienteDto(
            Id: id,
            IdCliente: idCliente,
            Descripcion: string.IsNullOrWhiteSpace(descripcion) ? null : descripcion,
            Estado: null,
            FechaEvaluacion: fechaEvaluacion);
    }

    private static Guid CrearGuidDeterminista(string nombre)
    {
        var hash = SHA256.HashData(Encoding.UTF8.GetBytes(nombre));
        return new Guid(hash.AsSpan(0, 16));
    }
}
