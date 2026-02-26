using System.Linq;
using System.Text.Json;
using Grpc.Core;
using SaludSa.Compartido.Grpc.Clientes;
using SaludSa.Compartido.Grpc.Contratos;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Compartido.Utilities;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Contratos;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Servicios;
using SaludSa.Ventas.Core.Cliente.Dominio.Entidades;
using SaludSa.Ventas.Infraestructura.Constantes;
using SaludSa.Ventas.Infraestructura.Servicios.Dependencias;

namespace SaludSa.Ventas.Infraestructura.Servicios;

/// <summary>
/// Implementación del servicio para obtener datos de cliente
/// </summary>
public class ObtencionDatosClienteServicio : IObtencionDatosClienteServicio
{
    private const string CodigoCatalogoTiposIdentificacion = "TIPOS_IDENTIFICACION";
    private const string CodigoCatalogoGeneros = "GENEROS";
    private const string CodigoCatalogoProvincias = "PROVINCIAS";
    
    
    private readonly DependenciasRepositoriosVenta _repositorios;
    private readonly ICatalogosGrpcClient _catalogosGrpcClient;
    private readonly ILoggerPort _loggerEventGrid;

    public ObtencionDatosClienteServicio(
        DependenciasRepositoriosVenta repositorios,
        ICatalogosGrpcClient catalogosGrpcClient,
        ILoggerPort loggerEventGrid)
    {
        _repositorios = repositorios ?? throw new ArgumentNullException(nameof(repositorios));
        _catalogosGrpcClient = catalogosGrpcClient ?? throw new ArgumentNullException(nameof(catalogosGrpcClient));
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
    }

    public async Task<DatosCliente> ObtenerDatosClienteAsync(Guid idCliente, CancellationToken cancellationToken = default)
    {
        var cliente = await ObtenerClienteOThrowAsync(idCliente, cancellationToken);
        var interviniente = await ObtenerIntervinienteOThrowAsync(cliente.IdIntervinientes, cancellationToken);
        var nombresCompletos = ObtenerNombresCompletosDesdeInterviniente(interviniente);

        // Secuencial para evitar uso concurrente del mismo DbContext en el flujo de certificados
        var tipoIdentificacionValor = await ObtenerValorDesdeGuidAsync(
            interviniente.IdCatTipoIdentificacion,
            CodigoCatalogoTiposIdentificacion,
            cancellationToken);
        var generoValor = await ObtenerValorDesdeGuidAsync(
            cliente.IdCatGenero,
            CodigoCatalogoGeneros,
            cancellationToken);
        var provinciaValor = await ObtenerValorDesdeGuidAsync(
            interviniente.IdCatProvincia,
            CodigoCatalogoProvincias,
            cancellationToken);

        return new DatosCliente
        {
            Nombres = interviniente.Nombres,
            Apellidos = interviniente.Apellidos,
            NombresCompletos = nombresCompletos,
            RazonSocial = interviniente.RazonSocial,
            GiroNegocio = interviniente.GiroNegocio,
            NumeroIdentificacion = interviniente.NumeroIdentificacion,
            TipoIdentificacion = tipoIdentificacionValor,
            TipoIdentificacion2 = tipoIdentificacionValor,
            FechaNacimiento = cliente.FechaNacimiento,
            Genero = generoValor,
            Provincia = provinciaValor
        };
    }

    /// <summary>
    /// Obtiene el cliente por ID o lanza si no existe.
    /// </summary>
    private async Task<Cliente> ObtenerClienteOThrowAsync(Guid idCliente, CancellationToken cancellationToken)
    {
        var cliente = await _repositorios.ClienteRepositorio.ObtenerPorIdAsync(idCliente, cancellationToken);
        if (cliente == null)
        {
            throw new InvalidOperationException($"No se encontró el cliente con ID {idCliente}");
        }

        return cliente;
    }

    /// <summary>
    /// Obtiene el interviniente por ID o lanza si no existe.
    /// </summary>
    private async Task<Interviniente> ObtenerIntervinienteOThrowAsync(
        Guid idInterviniente,
        CancellationToken cancellationToken)
    {
        var interviniente = await _repositorios.IntervinienteRepositorio.ObtenerPorIdAsync(
            idInterviniente, cancellationToken);
        if (interviniente == null)
        {
            throw new InvalidOperationException($"No se encontró el interviniente con ID {idInterviniente}");
        }

        return interviniente;
    }

    /// <summary>
    /// Obtiene los nombres completos del interviniente.
    /// Considera "Sin nombre"/"Sin apellido" o solo números como vacío para usar razón social.
    /// </summary>
    private static string? ObtenerNombresCompletosDesdeInterviniente(Interviniente interviniente)
    {
        var nombres = interviniente.Nombres?.Trim();
        var apellidos = interviniente.Apellidos?.Trim();
        var nombresSinDefinir = string.IsNullOrWhiteSpace(nombres) || nombres.Equals("Sin nombre", StringComparison.OrdinalIgnoreCase);
        var apellidosSinDefinir = string.IsNullOrWhiteSpace(apellidos) || apellidos.Equals("Sin apellido", StringComparison.OrdinalIgnoreCase);
        var textoNombresApellidos = $"{interviniente.Nombres} {interviniente.Apellidos}".Trim();
        var esSoloNumeros = textoNombresApellidos.Length > 0 && textoNombresApellidos.All(char.IsDigit);
        var esIgualAIdentificacion = !string.IsNullOrWhiteSpace(interviniente.NumeroIdentificacion)
            && textoNombresApellidos.Trim().Equals(interviniente.NumeroIdentificacion.Trim(), StringComparison.Ordinal);
        var consideradosVacios = (nombresSinDefinir && apellidosSinDefinir) || esSoloNumeros || esIgualAIdentificacion;

        if (consideradosVacios && !string.IsNullOrWhiteSpace(interviniente.RazonSocial))
        {
            return interviniente.RazonSocial;
        }

        if (!string.IsNullOrWhiteSpace(interviniente.Nombres) || !string.IsNullOrWhiteSpace(interviniente.Apellidos))
        {
            if (esSoloNumeros || esIgualAIdentificacion)
            {
                return interviniente.RazonSocial;
            }

            return textoNombresApellidos;
        }

        return interviniente.RazonSocial;
    }

    /// <summary>
    /// Obtiene el Valor desde un GUID de IdCatalogoDetalles consultando el catálogo completo
    /// </summary>
    private async Task<string?> ObtenerValorDesdeGuidAsync(
        string? idCatalogoDetalles,
        string codigoCatalogo,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(idCatalogoDetalles))
        {
            return null;
        }

        // Intentar parsear como GUID
        if (!Guid.TryParse(idCatalogoDetalles, out var guidCatalogoDetalles))
        {
            // Si no es un GUID, retornar null
            return null;
        }

        try
        {
            var respuesta = await _catalogosGrpcClient.ObtenerCatalogoPorCodigoAsync(
                codigoCatalogo,
                idEmpresa: null,
                cancellationToken);

            if (!respuesta.Exito || string.IsNullOrWhiteSpace(respuesta.DatosJson))
            {
                return null;
            }

            // Deserializar el catálogo completo
            var catalogoCompleto = JsonSerializer.Deserialize<CatalogoCompletoDto>(
                respuesta.DatosJson,
                JsonSerializerOptionsHelper.CaseInsensitive);

            if (catalogoCompleto?.Detalles == null || catalogoCompleto.Detalles.Count == 0)
            {
                return null;
            }

            // Buscar el detalle que coincida con el GUID
            var detalle = catalogoCompleto.Detalles.FirstOrDefault(d => 
                d.IdCatalogoDetalles == guidCatalogoDetalles && d.Activo);

            if (detalle == null)
            {
                return null;
            }

            // Retornar el Valor del catálogo (ej: "Cédula")
            return string.IsNullOrWhiteSpace(detalle.Valor) ? null : detalle.Valor;
        }
        catch (JsonException jsonEx)
        {
            _loggerEventGrid.Error(
                $"Error al deserializar respuesta del catálogo '{codigoCatalogo}'",
                jsonEx,
                new Dictionary<string, string>
                {
                    { ClavesLogging.CodigoCatalogo, codigoCatalogo },
                    { ClavesLogging.IdCatalogoDetalles, idCatalogoDetalles }
                });
            return null;
        }
        catch (RpcException rpcEx)
        {
            _loggerEventGrid.Error(
                $"Error gRPC al obtener catálogo '{codigoCatalogo}'",
                rpcEx,
                new Dictionary<string, string>
                {
                    { ClavesLogging.CodigoCatalogo, codigoCatalogo },
                    { ClavesLogging.IdCatalogoDetalles, idCatalogoDetalles },
                    { ClavesLogging.StatusCode, rpcEx.StatusCode.ToString() },
                    { ClavesLogging.StatusDetail, rpcEx.Status.Detail ?? string.Empty }
                });
            return null;
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                $"Error al obtener valor del catálogo '{codigoCatalogo}'",
                ex,
                new Dictionary<string, string>
                {
                    { ClavesLogging.CodigoCatalogo, codigoCatalogo },
                    { ClavesLogging.IdCatalogoDetalles, idCatalogoDetalles }
                });
            return null;
        }
    }
}
