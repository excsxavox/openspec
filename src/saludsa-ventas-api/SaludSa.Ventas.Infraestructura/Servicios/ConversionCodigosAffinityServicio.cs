using System.Text.Json;
using Grpc.Core;
using SaludSa.Compartido.Grpc.Clientes;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Servicios;
using SaludSa.Ventas.Core.Certificado.Dominio.Constantes;
using SaludSa.Ventas.Infraestructura.Clientes;
using SaludSa.Ventas.Infraestructura.Constantes;
using SaludSa.Ventas.Infraestructura.Servicios.Dependencias;
using ClavesLoggingInfra = SaludSa.Ventas.Infraestructura.Constantes.ClavesLogging;
using ClavesJsonInfra = SaludSa.Ventas.Infraestructura.Constantes.ClavesJson;

namespace SaludSa.Ventas.Infraestructura.Servicios;

/// <summary>
/// Servicio para convertir códigos de catálogo a IDs de Affinity
/// </summary>
public class ConversionCodigosAffinityServicio : IConversionCodigosAffinityServicio
{
    private const string CodigoCatalogoProvincias = "PROVINCIAS";
    private const string CodigoCatalogoCiudades = "CIUDADES";
    private const string CodigoCatalogoGeneros = "GENEROS";
    private const string CodigoCatalogoTiposIdentificacion = "TIPOS_IDENTIFICACION";
    
    private static readonly JsonSerializerOptions JsonSerializerOptionsCaseInsensitive = new()
    {
        PropertyNameCaseInsensitive = true
    };
    
    private readonly DependenciasGrpcClientes _grpcClientes;
    private readonly ILoggerPort _loggerEventGrid;

    public ConversionCodigosAffinityServicio(
        DependenciasGrpcClientes grpcClientes,
        ILoggerPort loggerEventGrid)
    {
        _grpcClientes = grpcClientes ?? throw new ArgumentNullException(nameof(grpcClientes));
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
    }

    public async Task<int?> ConvertirCodigoProvinciaAIdAffinityAsync(
        string codigoProvincia,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(codigoProvincia))
        {
            return null;
        }

        // Validar que no se esté pasando un GUID directamente
        if (Guid.TryParse(codigoProvincia, out _))
        {
            return null; // Retornar null para que el código superior maneje el error
        }

        // Si es un número, podría ser directamente el ID de Affinity
        if (int.TryParse(codigoProvincia, out var idAffinityDirecto) && idAffinityDirecto > 0)
        {
            return idAffinityDirecto;
        }

        try
        {
            var respuesta = await _grpcClientes.CatalogosGrpcClient.ObtenerProvinciasAsync<AffinityDtos.ProvinciaDto>(cancellationToken);
            if (!respuesta.Exito || respuesta.Datos == null || respuesta.Datos.Count == 0)
            {
                return null;
            }

            var codigoNormalizado = codigoProvincia.Trim().ToUpperInvariant();

            return BuscarProvinciaEnLista(respuesta.Datos, codigoNormalizado);
        }
        catch (RpcException rpcEx) when (rpcEx.StatusCode == Grpc.Core.StatusCode.Unavailable || rpcEx.StatusCode == Grpc.Core.StatusCode.DeadlineExceeded)
        {
            _loggerEventGrid.Warning(
                MensajesLogging.ServicioCatalogosNoDisponibleGrpc,
                new Dictionary<string, string>
                {
                    { ClavesLoggingInfra.CodigoProvincia, codigoProvincia },
                    { ClavesLoggingInfra.StatusCode, rpcEx.StatusCode.ToString() },
                    { ClavesLoggingInfra.StatusDetail, rpcEx.Status.Detail ?? string.Empty }
                });
            return null;
        }
        catch (JsonException jsonEx)
        {
            _loggerEventGrid.Error(
                "Error al deserializar respuesta JSON del catálogo de provincias",
                jsonEx,
                new Dictionary<string, string> { { ClavesLoggingInfra.CodigoProvincia, codigoProvincia } });
            return null;
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                MensajesLogging.ErrorConvertirCodigoProvincia,
                ex,
                new Dictionary<string, string> { { ClavesLoggingInfra.CodigoProvincia, codigoProvincia } });
            return null;
        }
    }

    public async Task<int?> ConvertirCodigoCiudadAIdAffinityAsync(
        string codigoCiudad,
        int provinciaIdAffinity,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(codigoCiudad))
        {
            return null;
        }

        // Validar que no se esté pasando un GUID directamente
        if (Guid.TryParse(codigoCiudad, out _))
        {
            return null; // Retornar null para que el código superior maneje el error
        }

        // Si es un número, podría ser directamente el ID de Affinity
        if (int.TryParse(codigoCiudad, out var idAffinityDirecto) && idAffinityDirecto > 0)
        {
            return idAffinityDirecto;
        }

        try
        {
            var respuesta = await _grpcClientes.CatalogosGrpcClient.ObtenerCiudadesAsync<AffinityDtos.CiudadDto>(provinciaIdAffinity, cancellationToken);
            if (!respuesta.Exito || respuesta.Datos == null || respuesta.Datos.Count == 0)
                return null;

            var codigoNormalizado = codigoCiudad.Trim().ToUpperInvariant();

            // Buscar por código o nombre
            // Nota: El JSON puede venir con 'id' como long, pero Affinity espera int en los requests
            var resultado = BuscarCiudadEnLista(respuesta.Datos, codigoNormalizado);
            if (resultado.HasValue)
            {
                return resultado.Value;
            }

            return null;
        }
        catch (RpcException rpcEx) when (rpcEx.StatusCode == Grpc.Core.StatusCode.Unavailable || rpcEx.StatusCode == Grpc.Core.StatusCode.DeadlineExceeded)
        {
            _loggerEventGrid.Warning(
                MensajesLogging.ServicioCatalogosNoDisponibleGrpc,
                new Dictionary<string, string>
                {
                    { ClavesLoggingInfra.CodigoCiudad, codigoCiudad },
                    { ClavesLoggingInfra.ProvinciaIdAffinity, provinciaIdAffinity.ToString() },
                    { ClavesLoggingInfra.StatusCode, rpcEx.StatusCode.ToString() },
                    { ClavesLoggingInfra.StatusDetail, rpcEx.Status.Detail ?? string.Empty }
                });
            return null;
        }
        catch (JsonException jsonEx)
        {
            _loggerEventGrid.Error(
                MensajesLogging.ErrorDeserializarJsonCiudades,
                jsonEx,
                new Dictionary<string, string>
                {
                    { ClavesLoggingInfra.CodigoCiudad, codigoCiudad },
                    { ClavesLoggingInfra.ProvinciaIdAffinity, provinciaIdAffinity.ToString() }
                });
            return null;
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                MensajesLogging.ErrorConvertirCodigoCiudad,
                ex,
                new Dictionary<string, string>
                {
                    { ClavesLoggingInfra.CodigoCiudad, codigoCiudad },
                    { ClavesLoggingInfra.ProvinciaIdAffinity, provinciaIdAffinity.ToString() }
                });
            return null;
        }
    }

    public async Task<int?> ConvertirCodigoGeneroAIdAffinityAsync(
        string codigoGenero,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(codigoGenero))
        {
            return null;
        }

        try
        {
            var respuesta = await _grpcClientes.CatalogosGrpcClient.ObtenerGenerosAsync<AffinityDtos.GeneroDto>(cancellationToken);
            if (!respuesta.Exito || respuesta.Datos == null || respuesta.Datos.Count == 0)
            {
                return null;
            }

            var codigoNormalizado = codigoGenero.Trim().ToUpperInvariant();

            var resultado = BuscarGeneroEnLista(respuesta.Datos, codigoNormalizado);
            if (resultado.HasValue)
            {
                return resultado.Value;
            }

            return null;
        }
        catch (RpcException rpcEx) when (rpcEx.StatusCode == Grpc.Core.StatusCode.Unavailable || rpcEx.StatusCode == Grpc.Core.StatusCode.DeadlineExceeded)
        {
            _loggerEventGrid.Warning(
                MensajesLogging.ServicioCatalogosNoDisponibleGrpc,
                new Dictionary<string, string>
                {
                    { ClavesLoggingInfra.CodigoGenero, codigoGenero },
                    { ClavesLoggingInfra.StatusCode, rpcEx.StatusCode.ToString() },
                    { ClavesLoggingInfra.StatusDetail, rpcEx.Status.Detail ?? string.Empty }
                });
            return null;
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al convertir código de género a ID de Affinity",
                ex,
                new Dictionary<string, string> { { ClavesLoggingInfra.CodigoGenero, codigoGenero } });
            return null;
        }
    }

    public async Task<int?> ConvertirCodigoTipoCuentaAIdAffinityAsync(
        string? codigoTipoCuenta,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(codigoTipoCuenta))
        {
            return null;
        }

        try
        {
            var respuesta = await _grpcClientes.CatalogosGrpcClient.ObtenerTiposCuentaAsync<AffinityDtos.TipoCuentaDto>(cancellationToken);
            if (!respuesta.Exito || respuesta.Datos == null || respuesta.Datos.Count == 0)
            {
                return null;
            }

            var codigoNormalizado = codigoTipoCuenta.Trim().ToUpperInvariant();

            // Iterar sobre la lista de tipos de cuenta
            // El campo que debe usarse para Affinity es account_type_category_id (no account_type_id)
            foreach (var tipoCuenta in respuesta.Datos)
            {
                var resultado = BuscarTipoCuentaEnCatalogo(tipoCuenta, codigoNormalizado);
                if (resultado.HasValue)
                {
                    return resultado.Value;
                }
            }

            return null;
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al convertir código de tipo de cuenta a ID de Affinity",
                ex,
                new Dictionary<string, string> { { ClavesLoggingInfra.CodigoTipoCuenta, codigoTipoCuenta ?? string.Empty } });
            return null;
        }
    }

    public async Task<(int provinciaId, int ciudadId, int generoId)> ConvertirCodigosAIdsAffinityAsync(
        string codigoProvincia,
        string codigoCiudad,
        string codigoGenero,
        CancellationToken cancellationToken = default)
    {
        int? provinciaId;
        
        // Si es un GUID, obtener directamente CodigoAffinity desde CatalogoDetalles
        if (Guid.TryParse(codigoProvincia, out var guidProvincia))
        {
            provinciaId = await ObtenerIdAffinityProvinciaDesdeGuidAsync(guidProvincia, cancellationToken);
        }
        else
        {
            // Si es código, buscar en el catálogo de Affinity
            provinciaId = await ConvertirCodigoProvinciaAIdAffinityAsync(codigoProvincia, cancellationToken);
        }
        
        ValidarConversionExitosa(provinciaId, codigoProvincia, "provincia");

        int? ciudadId;
        
        // Si es un GUID, obtener directamente CodigoAffinity desde CatalogoDetalles
        if (Guid.TryParse(codigoCiudad, out var guidCiudad))
        {
            ciudadId = await ObtenerIdAffinityCiudadDesdeGuidAsync(guidCiudad, cancellationToken);
        }
        else
        {
            // Si es código, buscar en el catálogo de Affinity
            ciudadId = await ConvertirCodigoCiudadAIdAffinityAsync(codigoCiudad, provinciaId.Value, cancellationToken);
        }
        
        ValidarConversionExitosa(ciudadId, codigoCiudad, "ciudad");

        int? generoId;
        
        // Si es un GUID, obtener directamente CodigoAffinity desde CatalogoDetalles
        if (Guid.TryParse(codigoGenero, out var guidGenero))
        {
            generoId = await ObtenerIdAffinityGeneroDesdeGuidAsync(guidGenero, cancellationToken);
        }
        else
        {
            // Si es código, buscar en el catálogo de Affinity
            generoId = await ConvertirCodigoGeneroAIdAffinityAsync(codigoGenero, cancellationToken);
        }
        
        ValidarConversionExitosa(generoId, codigoGenero, "género");

        return (provinciaId.Value, ciudadId.Value, generoId.Value);
    }

    public async Task<string?> ObtenerCodigoIdentificacionDesdeCatalogoAsync(
        string? tipoIdentificacion,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(tipoIdentificacion))
        {
            return null;
        }

        try
        {
            // Si es un GUID, obtener directamente CodigoAffinity desde CatalogoDetalles
            if (Guid.TryParse(tipoIdentificacion, out var guidTipoIdentificacion))
            {
                return await ObtenerCodigoAffinityDesdeGuidAsync(
                    guidTipoIdentificacion, CodigoCatalogoTiposIdentificacion, cancellationToken);
            }

            // Si es código o nombre, buscar en la lista de tipos de identificación
            var tiposIdentificacion = await ObtenerTiposIdentificacionDesdeCatalogoAsync(cancellationToken);
            if (tiposIdentificacion == null)
            {
                return null;
            }

            return BuscarCodigoIdentificacionEnLista(tiposIdentificacion, tipoIdentificacion);
        }
        catch (RpcException rpcEx) when (rpcEx.StatusCode == Grpc.Core.StatusCode.Unavailable || rpcEx.StatusCode == Grpc.Core.StatusCode.DeadlineExceeded)
        {
            LogWarningServicioNoDisponible(tipoIdentificacion, rpcEx);
            return null;
        }
        catch (JsonException jsonEx)
        {
            LogErrorDeserializacion(tipoIdentificacion, jsonEx);
            return null;
        }
        catch (Exception ex)
        {
            LogErrorObtenerCodigo(tipoIdentificacion, ex);
            return null;
        }
    }


    private static int? BuscarProvinciaEnLista(
        List<AffinityDtos.ProvinciaDto> provincias,
        string codigoNormalizado)
    {
        var provinciasEncontradas = new List<string>();

        foreach (var provincia in provincias)
        {
            var idAffinity = ConvertirIdAffinityLongAInt(provincia.Id);
            if (!idAffinity.HasValue)
            {
                continue;
            }

            AgregarProvinciaParaLogging(provincia, idAffinity.Value, provinciasEncontradas);

            var resultadoPorCodigo = BuscarProvinciaPorCodigo(provincia.Code, codigoNormalizado, idAffinity.Value);
            if (resultadoPorCodigo.HasValue)
            {
                return resultadoPorCodigo.Value;
            }

            var resultadoPorNombre = BuscarProvinciaPorNombre(provincia.Name, codigoNormalizado, idAffinity.Value);
            if (resultadoPorNombre.HasValue)
            {
                return resultadoPorNombre.Value;
            }
        }

        return null;
    }

    private static int? BuscarCiudadEnLista(
        List<AffinityDtos.CiudadDto> ciudades,
        string codigoNormalizado)
    {
        var ciudadesEncontradas = new List<string>();

        foreach (var ciudad in ciudades)
        {
            var idValue = ConvertirIdCiudadLongAInt(ciudad.Id);
            if (!idValue.HasValue)
            {
                continue;
            }

            AgregarCiudadParaLogging(ciudad, idValue.Value, ciudadesEncontradas);

            var resultadoPorCodigo = BuscarCiudadPorCodigo(ciudad.Code, codigoNormalizado, idValue.Value);
            if (resultadoPorCodigo.HasValue)
            {
                return resultadoPorCodigo.Value;
            }

            var resultadoPorNombre = BuscarCiudadPorNombre(ciudad.Name, codigoNormalizado, idValue.Value);
            if (resultadoPorNombre.HasValue)
            {
                return resultadoPorNombre.Value;
            }
        }

        return null;
    }

    private static int? BuscarGeneroEnLista(
        List<AffinityDtos.GeneroDto> generos,
        string codigoNormalizado)
    {
        foreach (var genero in generos)
        {
            var idAffinity = ConvertirIdGeneroLongAInt(genero.Id);
            if (!idAffinity.HasValue)
            {
                continue;
            }

            var resultadoPorCodigo = BuscarGeneroPorCodigo(genero.Code, codigoNormalizado, idAffinity.Value);
            if (resultadoPorCodigo.HasValue)
            {
                return resultadoPorCodigo.Value;
            }

            var resultadoPorNombre = BuscarGeneroPorNombre(genero.Name, codigoNormalizado, idAffinity.Value);
            if (resultadoPorNombre.HasValue)
            {
                return resultadoPorNombre.Value;
            }
        }

        return null;
    }

    private static int? BuscarTipoCuentaEnCatalogo(
        AffinityDtos.TipoCuentaDto tipoCuenta,
        string codigoNormalizado)
    {
        var accountTypeCode = tipoCuenta.AccountTypeCode;
        var accountTypeName = tipoCuenta.AccountTypeName;
        var accountTypeCategoryIdLong = tipoCuenta.AccountTypeCategoryId;
        var accountTypeIdLong = tipoCuenta.AccountTypeId;

        // Convertir long a int (los IDs de Affinity normalmente caben en int)
        if (accountTypeCategoryIdLong > int.MaxValue || accountTypeCategoryIdLong < int.MinValue)
        {
            return null;
        }

        var accountTypeCategoryId = (int)accountTypeCategoryIdLong;

        // Buscar por código (account_type_code)
        var resultadoPorCodigo = BuscarTipoCuentaPorCodigo(
            accountTypeCode, codigoNormalizado, accountTypeCategoryId);
        if (resultadoPorCodigo.HasValue)
        {
            return resultadoPorCodigo.Value;
        }

        // Buscar por nombre (account_type_name)
        var resultadoPorNombre = BuscarTipoCuentaPorNombre(
            accountTypeName, codigoNormalizado, accountTypeCategoryId);
        if (resultadoPorNombre.HasValue)
        {
            return resultadoPorNombre.Value;
        }

        // Buscar por account_type_id como string
        if (codigoNormalizado == accountTypeIdLong.ToString())
        {
            return accountTypeCategoryId;
        }

        return null;
    }

    private static int? ConvertirIdAffinityLongAInt(long idAffinityLong)
    {
        if (idAffinityLong > int.MaxValue || idAffinityLong < int.MinValue)
        {
            return null;
        }
        return (int)idAffinityLong;
    }

    private static int? ConvertirIdCiudadLongAInt(long idCiudadLong)
    {
        if (idCiudadLong > int.MaxValue || idCiudadLong < int.MinValue)
        {
            return null;
        }
        return (int)idCiudadLong;
    }

    private static int? ConvertirIdGeneroLongAInt(long idGeneroLong)
    {
        if (idGeneroLong > int.MaxValue || idGeneroLong < int.MinValue)
        {
            return null;
        }
        return (int)idGeneroLong;
    }

    private static void AgregarProvinciaParaLogging(AffinityDtos.ProvinciaDto provincia, int idAffinity, List<string> provinciasEncontradas)
    {
        if (!string.IsNullOrWhiteSpace(provincia.Code) || !string.IsNullOrWhiteSpace(provincia.Name))
        {
            provinciasEncontradas.Add($"id:{idAffinity} code:{provincia.Code} name:{provincia.Name}");
        }
    }

    private static int? BuscarProvinciaPorCodigo(string? codeValue, string codigoNormalizado, int idAffinity)
    {
        if (string.IsNullOrWhiteSpace(codeValue))
        {
            return null;
        }

        var codeNormalizado = codeValue.Trim().ToUpperInvariant();
        if (codeNormalizado.Equals(codigoNormalizado, StringComparison.OrdinalIgnoreCase))
        {
            return idAffinity;
        }
        
        return null;
    }

    private static int? BuscarProvinciaPorNombre(string? nameValue, string codigoNormalizado, int idAffinity)
    {
        if (string.IsNullOrWhiteSpace(nameValue))
        {
            return null;
        }

        var nameNormalizado = nameValue.Trim().ToUpperInvariant();
        if (nameNormalizado.Equals(codigoNormalizado, StringComparison.OrdinalIgnoreCase) ||
            nameNormalizado.Contains(codigoNormalizado, StringComparison.OrdinalIgnoreCase) ||
            codigoNormalizado.Contains(nameNormalizado, StringComparison.OrdinalIgnoreCase))
        {
            return idAffinity;
        }
        
        return null;
    }

    private static void AgregarCiudadParaLogging(AffinityDtos.CiudadDto ciudad, int idValue, List<string> ciudadesEncontradas)
    {
        if (!string.IsNullOrWhiteSpace(ciudad.Code) || !string.IsNullOrWhiteSpace(ciudad.Name))
        {
            ciudadesEncontradas.Add($"id:{idValue} code:{ciudad.Code ?? string.Empty} name:{ciudad.Name ?? string.Empty}");
        }
    }

    private static int? BuscarCiudadPorCodigo(string? codeValue, string codigoNormalizado, int idValue)
    {
        if (string.IsNullOrWhiteSpace(codeValue))
        {
            return null;
        }

        var codeNormalizadoEncontrado = codeValue.Trim().ToUpperInvariant();
        if (codeNormalizadoEncontrado.Equals(codigoNormalizado, StringComparison.OrdinalIgnoreCase))
        {
            return idValue;
        }
        
        return null;
    }

    private static int? BuscarCiudadPorNombre(string? nameValue, string codigoNormalizado, int idValue)
    {
        if (string.IsNullOrWhiteSpace(nameValue))
        {
            return null;
        }

        var nameNormalizado = nameValue.Trim().ToUpperInvariant();
        if (nameNormalizado.Equals(codigoNormalizado, StringComparison.OrdinalIgnoreCase))
        {
            return idValue;
        }
        
        return null;
    }

    private static int? BuscarGeneroPorCodigo(string? codeValue, string codigoNormalizado, int idAffinity)
    {
        if (string.IsNullOrWhiteSpace(codeValue))
        {
            return null;
        }

        var codeNormalizadoEncontrado = codeValue.Trim().ToUpperInvariant();
        if (codeNormalizadoEncontrado.Equals(codigoNormalizado, StringComparison.OrdinalIgnoreCase))
        {
            return idAffinity;
        }

        return null;
    }

    private static int? BuscarGeneroPorNombre(string? nameValue, string codigoNormalizado, int idAffinity)
    {
        if (string.IsNullOrWhiteSpace(nameValue))
        {
            return null;
        }

        var nameNormalizado = nameValue.Trim().ToUpperInvariant();
        if (nameNormalizado.Equals(codigoNormalizado, StringComparison.OrdinalIgnoreCase))
        {
            return idAffinity;
        }

        return null;
    }

    private static int? BuscarTipoCuentaPorCodigo(
        string? accountTypeCode,
        string codigoNormalizado,
        int accountTypeCategoryId)
    {
        if (string.IsNullOrWhiteSpace(accountTypeCode))
        {
            return null;
        }

        var codeNormalizadoEncontrado = accountTypeCode.Trim().ToUpperInvariant();
        if (codeNormalizadoEncontrado.Equals(codigoNormalizado, StringComparison.OrdinalIgnoreCase))
        {
            return accountTypeCategoryId;
        }

        return null;
    }

    private static int? BuscarTipoCuentaPorNombre(
        string? accountTypeName,
        string codigoNormalizado,
        int accountTypeCategoryId)
    {
        if (string.IsNullOrWhiteSpace(accountTypeName))
        {
            return null;
        }

        var nameNormalizado = accountTypeName.Trim().ToUpperInvariant();
        if (nameNormalizado.Equals(codigoNormalizado, StringComparison.OrdinalIgnoreCase))
        {
            return accountTypeCategoryId;
        }

        return null;
    }

    private static void ValidarConversionExitosa(int? idNullable, string codigo, string tipo)
    {
        if (!idNullable.HasValue)
        {
            throw new InvalidOperationException(
                $"No se pudo convertir el código de {tipo} '{codigo}' a ID de Affinity. " +
                $"El servicio de catálogos puede no estar disponible o el código no existe en el catálogo.");
        }
    }

    public async Task<int?> ObtenerIdAffinityProvinciaDesdeGuidAsync(
        Guid guidProvincia,
        CancellationToken cancellationToken = default)
    {
        var codigoAffinity = await ObtenerCodigoAffinityDesdeGuidAsync(
            guidProvincia, CodigoCatalogoProvincias, cancellationToken);
        
        if (string.IsNullOrWhiteSpace(codigoAffinity))
        {
            return null;
        }

        // CodigoAffinity es directamente el ID de Affinity (ej: "2")
        if (int.TryParse(codigoAffinity, out var idAffinity))
        {
            return idAffinity;
        }

        return null;
    }

    public async Task<int?> ObtenerIdAffinityCiudadDesdeGuidAsync(
        Guid guidCiudad,
        CancellationToken cancellationToken = default)
    {
        var codigoAffinity = await ObtenerCodigoAffinityDesdeGuidAsync(
            guidCiudad, CodigoCatalogoCiudades, cancellationToken);
        
        if (string.IsNullOrWhiteSpace(codigoAffinity))
        {
            return null;
        }

        // CodigoAffinity es directamente el ID de Affinity (ej: "16")
        if (int.TryParse(codigoAffinity, out var idAffinity))
        {
            return idAffinity;
        }

        return null;
    }

    public async Task<int?> ObtenerIdAffinityGeneroDesdeGuidAsync(
        Guid guidGenero,
        CancellationToken cancellationToken = default)
    {
        var codigoAffinity = await ObtenerCodigoAffinityDesdeGuidAsync(
            guidGenero, CodigoCatalogoGeneros, cancellationToken);
        
        if (string.IsNullOrWhiteSpace(codigoAffinity))
        {
            return null;
        }

        // CodigoAffinity es directamente el ID de Affinity (ej: "1" para masculino, "2" para femenino)
        if (int.TryParse(codigoAffinity, out var idAffinity))
        {
            return idAffinity;
        }

        return null;
    }

    public async Task<string?> ObtenerCodigoAffinityDesdeGuidAsync(
        Guid idCatalogoDetalles,
        string codigoCatalogo,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var respuesta = await _grpcClientes.CatalogosGrpcClient.ObtenerCatalogoPorCodigoAsync(
                codigoCatalogo,
                idEmpresa: null,
                cancellationToken);

            if (!respuesta.Exito || string.IsNullOrWhiteSpace(respuesta.DatosJson))
            {
                return null;
            }

            // Deserializar el catálogo completo
            var catalogoCompleto = JsonSerializer.Deserialize<SaludSa.Compartido.Grpc.Contratos.CatalogoCompletoDto>(
                respuesta.DatosJson,
                JsonSerializerOptionsCaseInsensitive);

            if (catalogoCompleto?.Detalles == null || catalogoCompleto.Detalles.Count == 0)
            {
                return null;
            }

            // Buscar el detalle que coincida con el GUID
            var detalle = catalogoCompleto.Detalles.FirstOrDefault(d => 
                d.IdCatalogoDetalles == idCatalogoDetalles);

            if (detalle == null)
            {
                _loggerEventGrid.Warning(
                    $"No se encontró el registro en el catálogo '{codigoCatalogo}' con el GUID especificado",
                    new Dictionary<string, string>
                    {
                        { ClavesLoggingInfra.CodigoCatalogo, codigoCatalogo },
                        { ClavesLoggingInfra.IdCatalogoDetalles, idCatalogoDetalles.ToString() },
                        { "TotalDetallesEnCatalogo", catalogoCompleto.Detalles.Count.ToString() }
                    });
                return null;
            }

            // Si el registro está inactivo, aún así retornamos el CodigoAffinity si existe
            if (!detalle.Activo)
            {
                _loggerEventGrid.Warning(
                    $"El registro en el catálogo '{codigoCatalogo}' con el GUID especificado está inactivo, pero se retornará el CodigoAffinity si existe",
                    new Dictionary<string, string>
                    {
                        { ClavesLoggingInfra.CodigoCatalogo, codigoCatalogo },
                        { ClavesLoggingInfra.IdCatalogoDetalles, idCatalogoDetalles.ToString() },
                        { "NombreDetalle", detalle.Valor ?? "N/A" },
                        { "Activo", detalle.Activo.ToString() }
                    });
            }

            if (string.IsNullOrWhiteSpace(detalle.CodigoAffinity))
            {
                _loggerEventGrid.Warning(
                    $"El registro en el catálogo '{codigoCatalogo}' con el GUID especificado no tiene CodigoAffinity configurado",
                    new Dictionary<string, string>
                    {
                        { ClavesLoggingInfra.CodigoCatalogo, codigoCatalogo },
                        { ClavesLoggingInfra.IdCatalogoDetalles, idCatalogoDetalles.ToString() },
                        { "NombreDetalle", detalle.Valor ?? "N/A" },
                        { "Activo", detalle.Activo.ToString() }
                    });
                return null;
            }

            return detalle.CodigoAffinity;
        }
        catch (JsonException jsonEx)
        {
            _loggerEventGrid.Error(
                $"Error al deserializar respuesta del catálogo '{codigoCatalogo}'",
                jsonEx,
                new Dictionary<string, string>
                {
                    { ClavesLoggingInfra.CodigoCatalogo, codigoCatalogo },
                    { ClavesLoggingInfra.IdCatalogoDetalles, idCatalogoDetalles.ToString() }
                });
            return null;
        }
        catch (RpcException rpcEx)
        {
            // Detectar errores SSL específicos
            if (rpcEx.StatusCode == Grpc.Core.StatusCode.Internal && 
                rpcEx.Status.Detail?.Contains("SSL", StringComparison.OrdinalIgnoreCase) == true)
            {
                // Log adicional para errores SSL
            }
            
            _loggerEventGrid.Error(
                $"Error gRPC al obtener catálogo '{codigoCatalogo}'",
                rpcEx,
                new Dictionary<string, string>
                {
                    { ClavesLoggingInfra.CodigoCatalogo, codigoCatalogo },
                    { ClavesLoggingInfra.IdCatalogoDetalles, idCatalogoDetalles.ToString() },
                    { ClavesLoggingInfra.StatusCode, rpcEx.StatusCode.ToString() },
                    { ClavesLoggingInfra.StatusDetail, rpcEx.Status.Detail ?? ValoresAdicionales.Null },
                    { "InnerExceptionType", rpcEx.InnerException?.GetType().Name ?? "N/A" },
                    { "InnerExceptionMessage", rpcEx.InnerException?.Message ?? "N/A" }
                });
            return null;
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                $"Error inesperado al obtener CodigoAffinity desde GUID",
                ex,
                new Dictionary<string, string>
                {
                    { ClavesLoggingInfra.CodigoCatalogo, codigoCatalogo },
                    { ClavesLoggingInfra.IdCatalogoDetalles, idCatalogoDetalles.ToString() }
                });
            return null;
        }
    }

    private async Task<List<JsonElement>?> ObtenerTiposIdentificacionDesdeCatalogoAsync(CancellationToken cancellationToken)
    {
        var respuesta = await _grpcClientes.CatalogosGrpcClient.ObtenerTiposIdentificacionAsync<JsonElement>(cancellationToken);
        
        if (!respuesta.Exito || respuesta.Datos == null)
        {
            return null;
        }
        
        return respuesta.Datos;
    }

    private static string? BuscarCodigoIdentificacionEnLista(List<JsonElement> tiposIdentificacion, string codigoBuscado)
    {
        foreach (var tipoIdentificacion in tiposIdentificacion)
        {
            var codigoEncontrado = BuscarPorCodigo(tipoIdentificacion, codigoBuscado) 
                                   ?? BuscarPorNombre(tipoIdentificacion, codigoBuscado);
            if (codigoEncontrado != null)
            {
                return codigoEncontrado;
            }
        }
        
        return null;
    }

    private static string? BuscarPorCodigo(JsonElement tipoIdentificacion, string codigoBuscado)
    {
        if (!tipoIdentificacion.TryGetProperty(ClavesJsonInfra.Code, out var codeElement))
        {
            return null;
        }
        
        var codeValue = codeElement.GetString();
        return codeValue?.Equals(codigoBuscado, StringComparison.OrdinalIgnoreCase) == true 
            ? codeValue 
            : null;
    }

    private static string? BuscarPorNombre(JsonElement tipoIdentificacion, string codigoBuscado)
    {
        if (!tipoIdentificacion.TryGetProperty(ClavesJsonInfra.Name, out var nameElement))
        {
            return null;
        }
        
        var nameValue = nameElement.GetString();
        if (nameValue?.Equals(codigoBuscado, StringComparison.OrdinalIgnoreCase) != true)
        {
            return null;
        }
        
        // Si encontramos por nombre, retornar el código
        if (tipoIdentificacion.TryGetProperty(ClavesJsonInfra.Code, out var codeFromName))
        {
            return codeFromName.GetString();
        }
        
        return null;
    }

    private void LogWarningServicioNoDisponible(string? codigoTipoIdentificacion, RpcException rpcEx)
    {
        _loggerEventGrid.Warning(
            MensajesLogging.ServicioCatalogosNoDisponibleGrpc,
            new Dictionary<string, string>
            {
                { ClavesLoggingInfra.CodigoTipoIdentificacion, codigoTipoIdentificacion ?? string.Empty },
                { ClavesLoggingInfra.StatusCode, rpcEx.StatusCode.ToString() },
                { ClavesLoggingInfra.StatusDetail, rpcEx.Status.Detail ?? string.Empty }
            });
    }

    private void LogErrorDeserializacion(string? codigoTipoIdentificacion, JsonException jsonEx)
    {
        _loggerEventGrid.Error(
            MensajesLogging.ErrorDeserializarJsonTiposIdentificacion,
            jsonEx,
            new Dictionary<string, string> { { ClavesLoggingInfra.CodigoTipoIdentificacion, codigoTipoIdentificacion ?? string.Empty } });
    }

    private void LogErrorObtenerCodigo(string? codigoTipoIdentificacion, Exception ex)
    {
        _loggerEventGrid.Error(
            MensajesLogging.ErrorObtenerCodigoIdentificacion,
            ex,
            new Dictionary<string, string> { { ClavesLoggingInfra.CodigoTipoIdentificacion, codigoTipoIdentificacion ?? string.Empty } });
    }
}
