using System.Text.Json;
using Grpc.Core;
using SaludSa.Compartido.Grpc.Clientes;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Compartido.Utilities;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Servicios;
using SaludSa.Ventas.Core.Certificado.Dominio.Constantes;
using SaludSa.Ventas.Infraestructura.Clientes;
using SaludSa.Ventas.Infraestructura.Constantes;
using SaludSa.Ventas.Infraestructura.Servicios.Dependencias;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Helpers;
using CodigoIdentificacionHelper = SaludSa.Ventas.Core.Certificado.Aplicacion.Helpers.CodigoIdentificacionHelper;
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
        // Validar y normalizar código usando helper compartido
        var idDirecto = ConversionCodigosAffinityHelper.ValidarYNormalizarCodigo(codigoProvincia);
        if (idDirecto.HasValue)
        {
            return idDirecto.Value;
        }
        
        // La validación de null ya está incluida en ValidarYNormalizarCodigo, pero se mantiene por seguridad
        if (string.IsNullOrWhiteSpace(codigoProvincia))
        {
            return null;
        }

        try
        {
            var respuesta = await _grpcClientes.CatalogosGrpcClient.ObtenerProvinciasAsync<AffinityDtos.ProvinciaDto>(cancellationToken);
            if (!respuesta.Exito || respuesta.Datos == null || respuesta.Datos.Count == 0)
            {
                return null;
            }

            var codigoNormalizado = ConversionCodigosAffinityHelper.NormalizarCodigoParaBusqueda(codigoProvincia);

            return BuscarProvinciaEnLista(respuesta.Datos, codigoNormalizado);
        }
        catch (RpcException rpcEx) when (rpcEx.StatusCode == Grpc.Core.StatusCode.Unavailable || rpcEx.StatusCode == Grpc.Core.StatusCode.DeadlineExceeded)
        {
            ConversionCodigosAffinityHelper.ManejarExcepcionRpc(
                rpcEx,
                _loggerEventGrid,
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
            ConversionCodigosAffinityHelper.ManejarExcepcionJson(
                jsonEx,
                _loggerEventGrid,
                "Error al deserializar respuesta JSON del catálogo de provincias",
                new Dictionary<string, string> { { ClavesLoggingInfra.CodigoProvincia, codigoProvincia } });
            return null;
        }
        catch (Exception ex)
        {
            ConversionCodigosAffinityHelper.ManejarExcepcionGenerica(
                ex,
                _loggerEventGrid,
                MensajesLogging.ErrorConvertirCodigoProvincia,
                new Dictionary<string, string> { { ClavesLoggingInfra.CodigoProvincia, codigoProvincia } });
            return null;
        }
    }

    public async Task<int?> ConvertirCodigoCiudadAIdAffinityAsync(
        string codigoCiudad,
        int provinciaIdAffinity,
        CancellationToken cancellationToken = default)
    {
        // Validar y normalizar código usando helper compartido
        var idDirecto = ConversionCodigosAffinityHelper.ValidarYNormalizarCodigo(codigoCiudad);
        if (idDirecto.HasValue)
        {
            return idDirecto.Value;
        }
        
        // La validación de null ya está incluida en ValidarYNormalizarCodigo, pero se mantiene por seguridad
        if (string.IsNullOrWhiteSpace(codigoCiudad))
        {
            return null;
        }

        try
        {
            var respuesta = await _grpcClientes.CatalogosGrpcClient.ObtenerCiudadesAsync<AffinityDtos.CiudadDto>(provinciaIdAffinity, cancellationToken);
            if (!respuesta.Exito || respuesta.Datos == null || respuesta.Datos.Count == 0)
                return null;

            var codigoNormalizado = ConversionCodigosAffinityHelper.NormalizarCodigoParaBusqueda(codigoCiudad);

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
            ConversionCodigosAffinityHelper.ManejarExcepcionRpc(
                rpcEx,
                _loggerEventGrid,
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
            ConversionCodigosAffinityHelper.ManejarExcepcionJson(
                jsonEx,
                _loggerEventGrid,
                MensajesLogging.ErrorDeserializarJsonCiudades,
                new Dictionary<string, string>
                {
                    { ClavesLoggingInfra.CodigoCiudad, codigoCiudad },
                    { ClavesLoggingInfra.ProvinciaIdAffinity, provinciaIdAffinity.ToString() }
                });
            return null;
        }
        catch (Exception ex)
        {
            ConversionCodigosAffinityHelper.ManejarExcepcionGenerica(
                ex,
                _loggerEventGrid,
                MensajesLogging.ErrorConvertirCodigoCiudad,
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
        // Método helper para consolidar el patrón repetido de conversión GUID vs código
        async Task<int?> ConvertirCodigoOGuidAsync(
            string codigo,
            Func<Guid, CancellationToken, Task<int?>> convertirDesdeGuid,
            Func<string, CancellationToken, Task<int?>> convertirDesdeCodigo,
            CancellationToken ct)
        {
            if (Guid.TryParse(codigo, out var guid))
            {
                return await convertirDesdeGuid(guid, ct);
            }
            return await convertirDesdeCodigo(codigo, ct);
        }

        var provinciaId = await ConvertirCodigoOGuidAsync(
            codigoProvincia,
            ObtenerIdAffinityProvinciaDesdeGuidAsync,
            ConvertirCodigoProvinciaAIdAffinityAsync,
            cancellationToken);
        
        ValidacionesAffinityHelper.ValidarConversionExitosa(provinciaId, codigoProvincia, "provincia");

        var ciudadId = await ConvertirCodigoOGuidAsync(
            codigoCiudad,
            ObtenerIdAffinityCiudadDesdeGuidAsync,
            (codigo, ct) => ConvertirCodigoCiudadAIdAffinityAsync(codigo, provinciaId!.Value, ct),
            cancellationToken);
        
        ValidacionesAffinityHelper.ValidarConversionExitosa(ciudadId, codigoCiudad, "ciudad");

        var generoId = await ConvertirCodigoOGuidAsync(
            codigoGenero,
            ObtenerIdAffinityGeneroDesdeGuidAsync,
            ConvertirCodigoGeneroAIdAffinityAsync,
            cancellationToken);
        
        ValidacionesAffinityHelper.ValidarConversionExitosa(generoId, codigoGenero, "género");

        return (provinciaId!.Value, ciudadId!.Value, generoId!.Value);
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

            return CodigoIdentificacionHelper.BuscarCodigoIdentificacionEnLista(tiposIdentificacion, tipoIdentificacion);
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
            var idAffinity = ConvertirIdLongAInt(provincia.Id);
            if (!idAffinity.HasValue)
            {
                continue;
            }

            AgregarProvinciaParaLogging(provincia, idAffinity.Value, provinciasEncontradas);

            var resultadoPorCodigo = BuscarPorCodigo(provincia.Code, codigoNormalizado, idAffinity.Value);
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
            var idValue = ConvertirIdLongAInt(ciudad.Id);
            if (!idValue.HasValue)
            {
                continue;
            }

            AgregarCiudadParaLogging(ciudad, idValue.Value, ciudadesEncontradas);

            var resultadoPorCodigo = BuscarPorCodigo(ciudad.Code, codigoNormalizado, idValue.Value);
            if (resultadoPorCodigo.HasValue)
            {
                return resultadoPorCodigo.Value;
            }

            var resultadoPorNombre = BuscarPorNombre(ciudad.Name, codigoNormalizado, idValue.Value);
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
            var idAffinity = ConvertirIdLongAInt(genero.Id);
            if (!idAffinity.HasValue)
            {
                continue;
            }

            var resultadoPorCodigo = BuscarPorCodigo(genero.Code, codigoNormalizado, idAffinity.Value);
            if (resultadoPorCodigo.HasValue)
            {
                return resultadoPorCodigo.Value;
            }

            var resultadoPorNombre = BuscarPorNombre(genero.Name, codigoNormalizado, idAffinity.Value);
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
        var resultadoPorCodigo = BuscarPorCodigo(
            accountTypeCode, codigoNormalizado, accountTypeCategoryId);
        if (resultadoPorCodigo.HasValue)
        {
            return resultadoPorCodigo.Value;
        }

        // Buscar por nombre (account_type_name)
        var resultadoPorNombre = BuscarPorNombre(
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

    /// <summary>
    /// Convierte un ID de Affinity de long a int, validando el rango
    /// Método genérico para eliminar duplicación entre ConvertirIdAffinityLongAInt, ConvertirIdCiudadLongAInt, ConvertirIdGeneroLongAInt
    /// </summary>
    private static int? ConvertirIdLongAInt(long idLong)
    {
        if (idLong > int.MaxValue || idLong < int.MinValue)
        {
            return null;
        }
        return (int)idLong;
    }

    private static void AgregarProvinciaParaLogging(AffinityDtos.ProvinciaDto provincia, int idAffinity, List<string> provinciasEncontradas)
    {
        if (!string.IsNullOrWhiteSpace(provincia.Code) || !string.IsNullOrWhiteSpace(provincia.Name))
        {
            provinciasEncontradas.Add($"id:{idAffinity} code:{provincia.Code} name:{provincia.Name}");
        }
    }

    /// <summary>
    /// Busca un elemento por código normalizado
    /// Método genérico para eliminar duplicación entre métodos Buscar*PorCodigo
    /// </summary>
    private static int? BuscarPorCodigo(string? codeValue, string codigoNormalizado, int idAffinity)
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

    /// <summary>
    /// Busca una provincia por nombre con búsqueda flexible (contiene/está contenido)
    /// </summary>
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

    /// <summary>
    /// Busca un elemento por nombre normalizado (búsqueda exacta)
    /// Método genérico para eliminar duplicación entre métodos Buscar*PorNombre
    /// </summary>
    private static int? BuscarPorNombre(string? nameValue, string codigoNormalizado, int idAffinity)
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

    private static void AgregarCiudadParaLogging(AffinityDtos.CiudadDto ciudad, int idValue, List<string> ciudadesEncontradas)
    {
        if (!string.IsNullOrWhiteSpace(ciudad.Code) || !string.IsNullOrWhiteSpace(ciudad.Name))
        {
            ciudadesEncontradas.Add($"id:{idValue} code:{ciudad.Code ?? string.Empty} name:{ciudad.Name ?? string.Empty}");
        }
    }




    /// <summary>
    /// Obtiene el ID de Affinity desde un GUID del catálogo
    /// Método genérico para eliminar duplicación entre ObtenerIdAffinityProvinciaDesdeGuidAsync, 
    /// ObtenerIdAffinityCiudadDesdeGuidAsync y ObtenerIdAffinityGeneroDesdeGuidAsync
    /// </summary>
    private async Task<int?> ObtenerIdAffinityDesdeGuidAsync(
        Guid guidCatalogo,
        string codigoCatalogo,
        CancellationToken cancellationToken)
    {
        var codigoAffinity = await ObtenerCodigoAffinityDesdeGuidAsync(
            guidCatalogo, codigoCatalogo, cancellationToken);
        
        if (string.IsNullOrWhiteSpace(codigoAffinity))
        {
            return null;
        }

        // CodigoAffinity es directamente el ID de Affinity (ej: "2", "16", "1", "2")
        if (int.TryParse(codigoAffinity, out var idAffinity))
        {
            return idAffinity;
        }

        return null;
    }

    public async Task<int?> ObtenerIdAffinityProvinciaDesdeGuidAsync(
        Guid guidProvincia,
        CancellationToken cancellationToken = default)
    {
        return await ObtenerIdAffinityDesdeGuidAsync(guidProvincia, CodigoCatalogoProvincias, cancellationToken);
    }

    public async Task<int?> ObtenerIdAffinityCiudadDesdeGuidAsync(
        Guid guidCiudad,
        CancellationToken cancellationToken = default)
    {
        return await ObtenerIdAffinityDesdeGuidAsync(guidCiudad, CodigoCatalogoCiudades, cancellationToken);
    }

    public async Task<int?> ObtenerIdAffinityGeneroDesdeGuidAsync(
        Guid guidGenero,
        CancellationToken cancellationToken = default)
    {
        return await ObtenerIdAffinityDesdeGuidAsync(guidGenero, CodigoCatalogoGeneros, cancellationToken);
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
                JsonSerializerOptionsHelper.CaseInsensitive);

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
            var codigoEncontrado = BuscarCodigoEnJsonElement(tipoIdentificacion, codigoBuscado) 
                                   ?? BuscarNombreEnJsonElement(tipoIdentificacion, codigoBuscado);
            if (codigoEncontrado != null)
            {
                return codigoEncontrado;
            }
        }
        
        return null;
    }

    private static string? BuscarCodigoEnJsonElement(JsonElement tipoIdentificacion, string codigoBuscado)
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

    private static string? BuscarNombreEnJsonElement(JsonElement tipoIdentificacion, string codigoBuscado)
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
