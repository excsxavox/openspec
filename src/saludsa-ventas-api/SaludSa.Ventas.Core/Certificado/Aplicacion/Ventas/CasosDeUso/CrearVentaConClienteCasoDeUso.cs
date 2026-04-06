using System;
using System.Collections.Generic;
using System.Linq;
using SaludSa.Compartido.Dominio.Resultados;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Servicios;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Helpers;
using SaludSa.Ventas.Core.Certificado.Dominio.Constantes;
using SaludSa.Ventas.Core.Certificado.Dominio.Servicios;
using SaludSa.Ventas.Core.Cliente.Aplicacion.Contactos;
using SaludSa.Ventas.Core.Cliente.Aplicacion.Intervinientes;
using SaludSa.Ventas.Core.Cliente.Dominio.Entidades;
using SaludSa.Ventas.Core.Cliente.Dominio.Repositorios;
using SaludSa.Ventas.Core.Shared.Aplicacion.Helpers;
using ClienteEntity = SaludSa.Ventas.Core.Cliente.Dominio.Entidades.Cliente;
using DatosInterviniente = SaludSa.Ventas.Core.Cliente.Dominio.Entidades.DatosInterviniente;

namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas.CasosDeUso;

/// <summary>
/// Caso de uso para crear venta con contratante, titular y facturación
/// Si ya existe una persona con el mismo número de identificación, usa la existente
/// </summary>
public class CrearVentaConClienteCasoDeUso
{
    private const string ValorPorDefectoNoAplica = "NO_APLICA";
    private const long IdSponsorAffinityPorDefecto = 9L;

    private readonly ProcesadorClienteHelper _procesadorCliente;
    private readonly CreadorVentaCompletaHelper _creadorVentaCompleta;
    private readonly IServicioCatalogos _servicioCatalogos;
    private readonly IServicioUsuarios _servicioUsuarios;
    private readonly IEnriquecerCertificadoRequestDesdeVentaConRegistroServicio _registroPersonaAffinityPostVenta;
    private readonly CrearVentaConClienteRepositoriosCliente _repositoriosCliente;

    /// <summary>
    /// Crea el caso de uso de venta con cliente.
    /// </summary>
    /// <param name="servicioUsuarios">Resuelve sponsor (IdAffinity) por compañía para catálogo de planes.</param>
    /// <param name="repositoriosCliente">Repositorios de interviniente, cliente y contacto.</param>
    public CrearVentaConClienteCasoDeUso(
        ProcesadorClienteHelper procesadorCliente,
        CreadorVentaCompletaHelper creadorVentaCompleta,
        IServicioCatalogos servicioCatalogos,
        IServicioUsuarios servicioUsuarios,
        IEnriquecerCertificadoRequestDesdeVentaConRegistroServicio registroPersonaAffinityPostVenta,
        CrearVentaConClienteRepositoriosCliente repositoriosCliente)
    {
        _procesadorCliente = procesadorCliente ?? throw new ArgumentNullException(nameof(procesadorCliente));
        _creadorVentaCompleta = creadorVentaCompleta ?? throw new ArgumentNullException(nameof(creadorVentaCompleta));
        _servicioCatalogos = servicioCatalogos ?? throw new ArgumentNullException(nameof(servicioCatalogos));
        _servicioUsuarios = servicioUsuarios ?? throw new ArgumentNullException(nameof(servicioUsuarios));
        _registroPersonaAffinityPostVenta = registroPersonaAffinityPostVenta ?? throw new ArgumentNullException(nameof(registroPersonaAffinityPostVenta));
        _repositoriosCliente = repositoriosCliente ?? throw new ArgumentNullException(nameof(repositoriosCliente));
    }

    public async Task<Resultado<CrearVentaConClienteResponse>> EjecutarAsync(
        CrearVentaConClienteRequest request,
        Guid idCompania,
        string usuarioAuditoria,
        CancellationToken cancellationToken = default)
    {
        var clientesInfo = await ProcesarClientesAsync(request, idCompania, usuarioAuditoria, cancellationToken);
        if (clientesInfo.EsFallido)
            return Resultado<CrearVentaConClienteResponse>.Fallo(clientesInfo.Errores);

        var info = clientesInfo.Valor!;
        return await ProcesarVentaSiExisteAsync(request, info, idCompania, usuarioAuditoria, cancellationToken);
    }

    private async Task<Resultado<(ClienteInfo? Contratante, ClienteInfo Titular, ClienteInfo Facturacion, Guid? IdIntervinienteEmpresa)>> ProcesarClientesAsync(
        CrearVentaConClienteRequest request,
        Guid idCompania,
        string usuarioAuditoria,
        CancellationToken cancellationToken)
    {
        var validacionInicial = ValidarContratanteOEmpresa(request);
        if (validacionInicial != null)
            return validacionInicial;

        var esMismoInterviniente = EsMismoIntervinienteEnTodos(request);

        var resultadoContratante = await ProcesarContratanteOEmpresaAsync(
            request, idCompania, usuarioAuditoria, cancellationToken);
        if (resultadoContratante.EsFallido)
            return Resultado<(ClienteInfo?, ClienteInfo, ClienteInfo, Guid?)>.Fallo(resultadoContratante.Errores);

        var (contratanteInfo, idIntervinienteEmpresa) = resultadoContratante.Valor!;

        var titularInfo = await ProcesarTitularConReutilizacionAsync(
            request, contratanteInfo, esMismoInterviniente, idCompania, usuarioAuditoria, cancellationToken);
        if (titularInfo.EsFallido)
            return Resultado<(ClienteInfo?, ClienteInfo, ClienteInfo, Guid?)>.Fallo(titularInfo.Errores);

        var facturacionInfo = await ProcesarFacturacionConReutilizacionAsync(
            request, contratanteInfo, esMismoInterviniente, idCompania, usuarioAuditoria, cancellationToken);
        if (facturacionInfo.EsFallido)
            return Resultado<(ClienteInfo?, ClienteInfo, ClienteInfo, Guid?)>.Fallo(facturacionInfo.Errores);

        return Resultado<(ClienteInfo?, ClienteInfo, ClienteInfo, Guid?)>.Exito(
            (contratanteInfo, titularInfo.Valor!, facturacionInfo.Valor!, idIntervinienteEmpresa));
    }

    /// <summary>
    /// Valida que venga Contratante O Empresa (al menos uno)
    /// </summary>
    private static Resultado<(ClienteInfo?, ClienteInfo, ClienteInfo, Guid?)>? ValidarContratanteOEmpresa(
        CrearVentaConClienteRequest request)
    {
        if (request.Contratante == null && request.Empresa == null)
        {
            return Resultado<(ClienteInfo?, ClienteInfo, ClienteInfo, Guid?)>.Fallo(
                "Debe proporcionarse Contratante o Empresa");
        }
        return null;
    }

    /// <summary>
    /// Procesa el contratante o empresa según lo que venga en el request
    /// </summary>
    private async Task<Resultado<(ClienteInfo? ContratanteInfo, Guid? IdIntervinienteEmpresa)>> ProcesarContratanteOEmpresaAsync(
        CrearVentaConClienteRequest request,
        Guid idCompania,
        string usuarioAuditoria,
        CancellationToken cancellationToken)
    {
        if (request.Contratante != null)
        {
            return await ProcesarContratanteAsync(request.Contratante, idCompania, usuarioAuditoria, cancellationToken);
        }

        if (request.Empresa != null)
        {
            return await ProcesarEmpresaComoContratanteAsync(request.Empresa, idCompania, cancellationToken);
        }

        return Resultado<(ClienteInfo?, Guid?)>.Fallo("Debe proporcionarse Contratante o Empresa");
    }

    /// <summary>
    /// Procesa el contratante (crea interviniente + cliente)
    /// </summary>
    private async Task<Resultado<(ClienteInfo? ContratanteInfo, Guid? IdIntervinienteEmpresa)>> ProcesarContratanteAsync(
        ClienteIntervinienteRequest contratanteRequest,
        Guid idCompania,
        string usuarioAuditoria,
        CancellationToken cancellationToken)
    {
        var contratante = await ProcesarYGuardarClienteAsync(
            contratanteRequest, TipoCliente.Contratante, idCompania, usuarioAuditoria, cancellationToken);
        
        if (contratante.EsFallido)
            return Resultado<(ClienteInfo?, Guid?)>.Fallo(contratante.Errores);

        return Resultado<(ClienteInfo?, Guid?)>.Exito((contratante.Valor!, null));
    }

    /// <summary>
    /// Procesa la empresa como contratante (solo crea interviniente, NO cliente)
    /// </summary>
    private async Task<Resultado<(ClienteInfo? ContratanteInfo, Guid? IdIntervinienteEmpresa)>> ProcesarEmpresaComoContratanteAsync(
        IntervinienteFacturacionRequest empresaRequest,
        Guid idCompania,
        CancellationToken cancellationToken)
    {
        var empresa = await ProcesarEmpresaAsync(empresaRequest, idCompania, cancellationToken);
        if (empresa.EsFallido)
            return Resultado<(ClienteInfo?, Guid?)>.Fallo(empresa.Errores);

        var idIntervinienteEmpresa = empresa.Valor!;
        var intervinienteEmpresa = await _repositoriosCliente.IntervinienteRepositorio.ObtenerPorIdAsync(
            idIntervinienteEmpresa, cancellationToken);
        
        var contratanteInfo = new ClienteInfo
        {
            IdCliente = Guid.Empty,
            IdInterviniente = idIntervinienteEmpresa,
            ClienteCreado = false,
            EsActualizacion = false,
            IntervinienteExistente = intervinienteEmpresa,
            Tipo = TipoCliente.Contratante
        };

        return Resultado<(ClienteInfo?, Guid?)>.Exito((contratanteInfo, idIntervinienteEmpresa));
    }

    /// <summary>
    /// Procesa el titular con lógica de reutilización si es el mismo interviniente
    /// </summary>
    private async Task<Resultado<ClienteInfo>> ProcesarTitularConReutilizacionAsync(
        CrearVentaConClienteRequest request,
        ClienteInfo? contratanteInfo,
        bool esMismoInterviniente,
        Guid idCompania,
        string usuarioAuditoria,
        CancellationToken cancellationToken)
    {
        if (esMismoInterviniente && contratanteInfo != null)
        {
            var intervinienteCargado = await AsegurarIntervinienteCargadoAsync(contratanteInfo, cancellationToken);
            return Resultado<ClienteInfo>.Exito(CrearClienteInfoReutilizado(
                contratanteInfo, intervinienteCargado, TipoCliente.Titular));
        }

        // Titular es opcional - si no viene, crear ClienteInfo vacío
        if (request.Titular == null)
        {
            return Resultado<ClienteInfo>.Exito(new ClienteInfo
            {
                IdCliente = Guid.Empty,
                IdInterviniente = Guid.Empty,
                ClienteCreado = false,
                EsActualizacion = false,
                IntervinienteExistente = null,
                Tipo = TipoCliente.Titular
            });
        }

        return await ProcesarTitularAsync(
            request.Titular, contratanteInfo, idCompania, usuarioAuditoria, cancellationToken);
    }

    /// <summary>
    /// Procesa la facturación con lógica de reutilización si es el mismo interviniente
    /// </summary>
    private async Task<Resultado<ClienteInfo>> ProcesarFacturacionConReutilizacionAsync(
        CrearVentaConClienteRequest request,
        ClienteInfo? contratanteInfo,
        bool esMismoInterviniente,
        Guid idCompania,
        string usuarioAuditoria,
        CancellationToken cancellationToken)
    {
        if (esMismoInterviniente && contratanteInfo != null)
        {
            var intervinienteCargado = await AsegurarIntervinienteCargadoAsync(contratanteInfo, cancellationToken);
            return Resultado<ClienteInfo>.Exito(CrearClienteInfoReutilizado(
                contratanteInfo, intervinienteCargado, TipoCliente.Facturacion));
        }

        // Facturación es opcional - si no viene, crear ClienteInfo vacío
        if (request.Facturacion == null)
        {
            return Resultado<ClienteInfo>.Exito(new ClienteInfo
            {
                IdCliente = Guid.Empty,
                IdInterviniente = Guid.Empty,
                ClienteCreado = false,
                EsActualizacion = false,
                IntervinienteExistente = null,
                Tipo = TipoCliente.Facturacion
            });
        }

        return await ProcesarFacturacionAsync(
            request.Facturacion, contratanteInfo, idCompania, usuarioAuditoria, cancellationToken);
    }

    /// <summary>
    /// Asegura que el interviniente esté cargado en memoria
    /// </summary>
    private async Task<Interviniente?> AsegurarIntervinienteCargadoAsync(
        ClienteInfo contratanteInfo,
        CancellationToken cancellationToken)
    {
        if (contratanteInfo.IntervinienteExistente != null)
            return contratanteInfo.IntervinienteExistente;

        if (contratanteInfo.IdInterviniente != Guid.Empty)
        {
            return await _repositoriosCliente.IntervinienteRepositorio.ObtenerPorIdAsync(
                contratanteInfo.IdInterviniente, cancellationToken);
        }

        return null;
    }

    /// <summary>
    /// Crea un ClienteInfo reutilizando el interviniente del contratante
    /// </summary>
    private static ClienteInfo CrearClienteInfoReutilizado(
        ClienteInfo contratanteInfo,
        Interviniente? intervinienteCargado,
        TipoCliente tipoCliente)
    {
        return new ClienteInfo
        {
            IdCliente = contratanteInfo.IdCliente,
            IdInterviniente = contratanteInfo.IdInterviniente,
            ClienteCreado = false,
            EsActualizacion = false,
            IntervinienteExistente = intervinienteCargado,
            Tipo = tipoCliente
        };
    }

    /// <summary>
    /// Detecta si titular, facturación y contratante tienen el mismo numeroIdentificacion
    /// </summary>
    private static bool EsMismoIntervinienteEnTodos(CrearVentaConClienteRequest request)
    {
        string? numeroIdentificacionContratante = null;
        string? numeroIdentificacionTitular = null;
        string? numeroIdentificacionFacturacion = null;

        // Obtener numeroIdentificacion del contratante
        if (request.Contratante?.IntervinienteCompleto?.NumeroIdentificacion != null)
        {
            numeroIdentificacionContratante = request.Contratante.IntervinienteCompleto.NumeroIdentificacion.Trim();
        }

        // Obtener numeroIdentificacion del titular
        if (request.Titular?.IntervinienteCompleto?.NumeroIdentificacion != null)
        {
            numeroIdentificacionTitular = request.Titular.IntervinienteCompleto.NumeroIdentificacion.Trim();
        }

        // Obtener numeroIdentificacion de facturación
        if (request.Facturacion?.IntervinienteCompleto?.NumeroIdentificacion != null)
        {
            numeroIdentificacionFacturacion = request.Facturacion.IntervinienteCompleto.NumeroIdentificacion.Trim();
        }

        // Si no hay contratante, no se puede determinar
        if (string.IsNullOrWhiteSpace(numeroIdentificacionContratante))
        {
            return false;
        }

        // Verificar si todos tienen el mismo numeroIdentificacion
        bool titularIgual = string.IsNullOrWhiteSpace(numeroIdentificacionTitular) || 
                           numeroIdentificacionTitular == numeroIdentificacionContratante;
        bool facturacionIgual = string.IsNullOrWhiteSpace(numeroIdentificacionFacturacion) || 
                               numeroIdentificacionFacturacion == numeroIdentificacionContratante;

        return titularIgual && facturacionIgual;
    }

    /// <summary>
    /// Procesa la empresa: solo crea interviniente (sin cliente)
    /// Retorna el ID del interviniente creado o existente
    /// </summary>
    private async Task<Resultado<Guid>> ProcesarEmpresaAsync(
        IntervinienteFacturacionRequest empresaRequest,
        Guid idCompania,
        CancellationToken cancellationToken)
    {
        // Si viene IdIntervinientes, usar ese
        if (empresaRequest.IdIntervinientes.HasValue && empresaRequest.IdIntervinientes.Value != Guid.Empty)
        {
            var intervinienteExistente = await _repositoriosCliente.IntervinienteRepositorio.ObtenerPorIdAsync(
                empresaRequest.IdIntervinientes.Value, cancellationToken);

            if (intervinienteExistente == null || !intervinienteExistente.Activo)
            {
                return Resultado<Guid>.Fallo(
                    $"No se encontró el interviniente empresa con ID {empresaRequest.IdIntervinientes.Value}");
            }

            return Resultado<Guid>.Exito(intervinienteExistente.IdIntervinientes);
        }

        // Si viene IntervinienteCompleto, crear nuevo interviniente
        if (empresaRequest.IntervinienteCompleto == null)
        {
            return Resultado<Guid>.Fallo(
                "Debe enviarse IdIntervinientes o IntervinienteCompleto para la empresa");
        }

        // Crear solo interviniente (sin cliente)
        var resultadoInterviniente = await _procesadorCliente.ProcesarIntervinienteFacturacionAsync(
            empresaRequest, idCompania, cancellationToken);

        if (resultadoInterviniente.EsFallido)
            return Resultado<Guid>.Fallo(resultadoInterviniente.Errores);

        return Resultado<Guid>.Exito(resultadoInterviniente.Valor!.IdInterviniente);
    }

    /// <summary>
    /// Procesa el titular: solo crea interviniente (sin cliente)
    /// Si es la misma persona que el contratante, reutiliza el interviniente del contratante
    /// </summary>
    private async Task<Resultado<ClienteInfo>> ProcesarTitularAsync(
        ClienteIntervinienteRequest titularRequest,
        ClienteInfo? contratanteInfo,
        Guid idCompania,
        string usuarioAuditoria,
        CancellationToken cancellationToken)
    {
        // Si no hay contratante, procesar titular como persona independiente
        if (contratanteInfo == null)
        {
            return await ProcesarTitularDiferenteAsync(
                titularRequest, null, idCompania, usuarioAuditoria, cancellationToken);
        }

        // Verificar si es la misma persona que el contratante (por IdIntervinientes)
        if (EsMismoIntervinientePorId(titularRequest, contratanteInfo))
        {
            return CrearClienteInfoMismoContratante(contratanteInfo);
        }

        // Verificar si es la misma persona por número de identificación
        if (EsMismoIntervinientePorIdentificacion(titularRequest, contratanteInfo))
        {
            return CrearClienteInfoMismoContratante(contratanteInfo);
        }

        // Procesar titular como persona diferente
        return await ProcesarTitularDiferenteAsync(
            titularRequest, contratanteInfo, idCompania, usuarioAuditoria, cancellationToken);
    }

    /// <summary>
    /// Verifica si el titular es el mismo interviniente que el contratante por ID
    /// </summary>
    private static bool EsMismoIntervinientePorId(
        ClienteIntervinienteRequest titularRequest,
        ClienteInfo? contratanteInfo)
    {
        if (contratanteInfo == null)
            return false;

        return titularRequest.IdIntervinientes.HasValue &&
               titularRequest.IdIntervinientes.Value == contratanteInfo.IdInterviniente &&
               contratanteInfo.IdInterviniente != Guid.Empty;
    }

    /// <summary>
    /// Verifica si el titular es la misma persona que el contratante por número de identificación
    /// </summary>
    private static bool EsMismoIntervinientePorIdentificacion(
        ClienteIntervinienteRequest titularRequest,
        ClienteInfo? contratanteInfo)
    {
        if (contratanteInfo == null)
            return false;

        var numeroIdentificacionTitular = titularRequest.IntervinienteCompleto?.NumeroIdentificacion?.Trim();
        var numeroIdentificacionContratante = contratanteInfo.IntervinienteExistente?.NumeroIdentificacion?.Trim();

        return !string.IsNullOrWhiteSpace(numeroIdentificacionTitular) &&
               !string.IsNullOrWhiteSpace(numeroIdentificacionContratante) &&
               numeroIdentificacionTitular.Equals(numeroIdentificacionContratante, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Crea ClienteInfo cuando el titular es la misma persona que el contratante/empresa
    /// Si viene Empresa (sin cliente), el titular también tendrá IdCliente = Guid.Empty
    /// </summary>
    private static Resultado<ClienteInfo> CrearClienteInfoMismoContratante(ClienteInfo contratanteInfo)
    {
        return Resultado<ClienteInfo>.Exito(new ClienteInfo
        {
            IdCliente = contratanteInfo.IdCliente, // Puede ser Guid.Empty si viene Empresa
            IdInterviniente = contratanteInfo.IdInterviniente,
            ClienteCreado = false,
            EsActualizacion = false,
            IntervinienteExistente = contratanteInfo.IntervinienteExistente,
            Tipo = TipoCliente.Titular
        });
    }

    /// <summary>
    /// Procesa el titular cuando es una persona diferente al contratante
    /// </summary>
    private async Task<Resultado<ClienteInfo>> ProcesarTitularDiferenteAsync(
        ClienteIntervinienteRequest titularRequest,
        ClienteInfo? contratanteInfo,
        Guid idCompania,
        string usuarioAuditoria,
        CancellationToken cancellationToken)
    {
        // Procesar interviniente del titular
        var resultado = await _procesadorCliente.ProcesarClienteAsync(
            titularRequest, TipoCliente.Titular, idCompania, cancellationToken);

        if (resultado.EsFallido)
            return Resultado<ClienteInfo>.Fallo(resultado.Errores);

        var titularInfo = resultado.Valor!;

        // Verificar nuevamente si después de procesar resultó ser el mismo interviniente (solo si hay contratante)
        if (contratanteInfo != null && EsMismoIntervinienteDespuesDeProcesar(titularInfo, contratanteInfo))
        {
            return CrearClienteInfoMismoContratante(contratanteInfo);
        }

        // Procesar cliente para el titular (si aplica)
        return await ProcesarClienteTitularAsync(
            titularRequest, titularInfo, idCompania, usuarioAuditoria, cancellationToken);
    }

    /// <summary>
    /// Verifica si después de procesar, el titular resultó ser el mismo interviniente que el contratante
    /// </summary>
    private static bool EsMismoIntervinienteDespuesDeProcesar(
        ClienteInfo titularInfo,
        ClienteInfo? contratanteInfo)
    {
        if (contratanteInfo == null)
            return false;

        // Verificar por IdIntervinientes
        if (titularInfo.IdInterviniente == contratanteInfo.IdInterviniente &&
            contratanteInfo.IdInterviniente != Guid.Empty)
        {
            return true;
        }

        // Verificar por entidad Interviniente
        if (titularInfo.IntervinienteExistente != null &&
            contratanteInfo.IntervinienteExistente != null &&
            titularInfo.IntervinienteExistente.IdIntervinientes == contratanteInfo.IntervinienteExistente.IdIntervinientes)
        {
            return true;
        }

        return false;
    }

    /// <summary>
    /// Procesa el cliente del titular cuando es persona diferente
    /// </summary>
    private async Task<Resultado<ClienteInfo>> ProcesarClienteTitularAsync(
        ClienteIntervinienteRequest titularRequest,
        ClienteInfo titularInfo,
        Guid idCompania,
        string usuarioAuditoria,
        CancellationToken cancellationToken)
    {
        // Si viene IntervinienteCompleto, crear cliente para el titular
        if (titularRequest.IntervinienteCompleto != null)
        {
            var resultadoGuardar = await GuardarClienteAsync(
                titularRequest.IntervinienteCompleto,
                titularInfo,
                idCompania,
                usuarioAuditoria,
                cancellationToken);

            if (resultadoGuardar.EsFallido)
                return Resultado<ClienteInfo>.Fallo(resultadoGuardar.Errores);

            return Resultado<ClienteInfo>.Exito(resultadoGuardar.Valor!);
        }

        // Si solo viene IdIntervinientes, verificar si tiene cliente asociado
        if (titularInfo.IdCliente == Guid.Empty && titularInfo.IntervinienteExistente != null)
        {
            return await ObtenerOCrearClienteParaTitularAsync(
                titularRequest, titularInfo, idCompania, usuarioAuditoria, cancellationToken);
        }

        return Resultado<ClienteInfo>.Exito(titularInfo);
    }

    /// <summary>
    /// Obtiene o crea cliente para el titular cuando solo viene IdIntervinientes
    /// </summary>
    private async Task<Resultado<ClienteInfo>> ObtenerOCrearClienteParaTitularAsync(
        ClienteIntervinienteRequest titularRequest,
        ClienteInfo titularInfo,
        Guid idCompania,
        string usuarioAuditoria,
        CancellationToken cancellationToken)
    {
        // Buscar si ya existe un cliente para este interviniente
        var clienteExistente = await _repositoriosCliente.ClienteRepositorio.ObtenerPorIdIntervinienteAsync(
            titularInfo.IntervinienteExistente!.IdIntervinientes, cancellationToken);

        if (clienteExistente != null)
        {
            return Resultado<ClienteInfo>.Exito(new ClienteInfo
            {
                IdCliente = clienteExistente.IdClientes,
                IdInterviniente = titularInfo.IdInterviniente,
                ClienteCreado = false,
                EsActualizacion = false,
                IntervinienteExistente = titularInfo.IntervinienteExistente,
                Tipo = TipoCliente.Titular
            });
        }

        // Si no existe y viene IntervinienteCompleto, crear cliente
        if (titularRequest.IntervinienteCompleto != null)
        {
            var resultadoGuardar = await GuardarClienteAsync(
                titularRequest.IntervinienteCompleto,
                titularInfo,
                idCompania,
                usuarioAuditoria,
                cancellationToken);

            if (resultadoGuardar.EsFallido)
                return Resultado<ClienteInfo>.Fallo(resultadoGuardar.Errores);

            return Resultado<ClienteInfo>.Exito(resultadoGuardar.Valor!);
        }

        return Resultado<ClienteInfo>.Exito(titularInfo);
    }

    private async Task<Resultado<ClienteInfo>> ProcesarYGuardarClienteAsync(
        ClienteIntervinienteRequest clienteRequest,
        TipoCliente tipoCliente,
        Guid idCompania,
        string usuarioAuditoria,
        CancellationToken cancellationToken)
    {
        var resultado = await _procesadorCliente.ProcesarClienteAsync(
            clienteRequest, tipoCliente, idCompania, cancellationToken);

        if (resultado.EsFallido)
            return Resultado<ClienteInfo>.Fallo(resultado.Errores);

        var clienteInfo = resultado.Valor!;

        // Solo el CONTRATANTE crea/actualiza cliente en la tabla Clientes
        // Si viene IntervinienteCompleto, siempre guardar/actualizar (tanto si es nuevo como si existe)
        if (tipoCliente == TipoCliente.Contratante && clienteRequest.IntervinienteCompleto != null)
        {
            var resultadoGuardar = await GuardarClienteAsync(
                clienteRequest.IntervinienteCompleto,
                clienteInfo,
                idCompania,
                usuarioAuditoria,
                cancellationToken);

            if (resultadoGuardar.EsFallido)
                return Resultado<ClienteInfo>.Fallo(resultadoGuardar.Errores);

            clienteInfo = resultadoGuardar.Valor!;
        }
        else if (tipoCliente == TipoCliente.Titular && clienteRequest.IntervinienteCompleto != null)
        {
            // Titular solo crea/obtiene interviniente, NO crea cliente
            var resultadoInterviniente = await GuardarSoloIntervinienteAsync(
                clienteRequest.IntervinienteCompleto,
                clienteInfo,
                idCompania,
                usuarioAuditoria,
                cancellationToken);

            if (resultadoInterviniente.EsFallido)
                return Resultado<ClienteInfo>.Fallo(resultadoInterviniente.Errores);

            clienteInfo = resultadoInterviniente.Valor!;
        }

        return Resultado<ClienteInfo>.Exito(clienteInfo);
    }

    /// <summary>
    /// Procesa la facturación: crea interviniente y cliente si es diferente del contratante
    /// Si es la misma persona que el contratante, reutiliza el interviniente y cliente del contratante
    /// </summary>
    private async Task<Resultado<ClienteInfo>> ProcesarFacturacionAsync(
        IntervinienteFacturacionRequest facturacionRequest,
        ClienteInfo? contratanteInfo,
        Guid idCompania,
        string usuarioAuditoria,
        CancellationToken cancellationToken)
    {
        // Si no hay contratante, procesar facturación como persona independiente
        if (contratanteInfo == null)
        {
            return await ProcesarFacturacionDiferenteAsync(
                facturacionRequest, null, idCompania, usuarioAuditoria, cancellationToken);
        }

        // Verificar si es la misma persona que el contratante (por IdIntervinientes)
        if (EsMismoIntervinienteFacturacionPorId(facturacionRequest, contratanteInfo))
        {
            return CrearClienteInfoFacturacionMismoContratante(contratanteInfo);
        }

        // Verificar si es la misma persona por identificación/nombre/razón social
        if (EsMismoIntervinienteFacturacionPorDatos(facturacionRequest, contratanteInfo))
        {
            return CrearClienteInfoFacturacionMismoContratante(contratanteInfo);
        }

        // Procesar facturación como persona diferente
        return await ProcesarFacturacionDiferenteAsync(
            facturacionRequest, contratanteInfo, idCompania, usuarioAuditoria, cancellationToken);
    }

    /// <summary>
    /// Verifica si el facturador es el mismo interviniente que el contratante por ID
    /// </summary>
    private static bool EsMismoIntervinienteFacturacionPorId(
        IntervinienteFacturacionRequest facturacionRequest,
        ClienteInfo contratanteInfo)
    {
        return facturacionRequest.IdIntervinientes.HasValue &&
               facturacionRequest.IdIntervinientes.Value == contratanteInfo.IdInterviniente &&
               contratanteInfo.IdInterviniente != Guid.Empty;
    }

    /// <summary>
    /// Verifica si el facturador es la misma persona que el contratante por datos (identificación, razón social, nombres/apellidos)
    /// </summary>
    private static bool EsMismoIntervinienteFacturacionPorDatos(
        IntervinienteFacturacionRequest facturacionRequest,
        ClienteInfo contratanteInfo)
    {
        if (facturacionRequest.IntervinienteCompleto == null ||
            contratanteInfo.IntervinienteExistente == null)
        {
            return false;
        }

        var facturacion = facturacionRequest.IntervinienteCompleto;
        var contratante = contratanteInfo.IntervinienteExistente;

        var numeroIdentificacionFacturacion = facturacion.NumeroIdentificacion?.Trim();
        var numeroIdentificacionContratante = contratante.NumeroIdentificacion?.Trim();

        // Verificar por número de identificación si ambos lo tienen
        if (!string.IsNullOrWhiteSpace(numeroIdentificacionFacturacion) &&
            !string.IsNullOrWhiteSpace(numeroIdentificacionContratante))
        {
            return numeroIdentificacionFacturacion == numeroIdentificacionContratante;
        }

        // Si no hay número de identificación, verificar por razón social o nombres/apellidos
        if (string.IsNullOrWhiteSpace(numeroIdentificacionFacturacion) &&
            string.IsNullOrWhiteSpace(numeroIdentificacionContratante))
        {
            // Verificar por razón social (empresa)
            var razonSocialFacturacion = facturacion.RazonSocial?.Trim();
            var razonSocialContratante = contratante.RazonSocial?.Trim();

            if (!string.IsNullOrWhiteSpace(razonSocialFacturacion) &&
                !string.IsNullOrWhiteSpace(razonSocialContratante) &&
                razonSocialFacturacion.Equals(razonSocialContratante, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }

            // Verificar por nombres y apellidos (persona natural)
            var nombresFacturacion = facturacion.Nombres?.Trim();
            var apellidosFacturacion = facturacion.Apellidos?.Trim();
            var nombresContratante = contratante.Nombres?.Trim();
            var apellidosContratante = contratante.Apellidos?.Trim();

            return !string.IsNullOrWhiteSpace(nombresFacturacion) &&
                   !string.IsNullOrWhiteSpace(apellidosFacturacion) &&
                   !string.IsNullOrWhiteSpace(nombresContratante) &&
                   !string.IsNullOrWhiteSpace(apellidosContratante) &&
                   nombresFacturacion.Equals(nombresContratante, StringComparison.OrdinalIgnoreCase) &&
                   apellidosFacturacion.Equals(apellidosContratante, StringComparison.OrdinalIgnoreCase);
        }

        return false;
    }

    /// <summary>
    /// Crea ClienteInfo cuando el facturador es la misma persona que el contratante
    /// </summary>
    private static Resultado<ClienteInfo> CrearClienteInfoFacturacionMismoContratante(ClienteInfo contratanteInfo)
    {
        return Resultado<ClienteInfo>.Exito(new ClienteInfo
        {
            IdCliente = contratanteInfo.IdCliente,
            IdInterviniente = contratanteInfo.IdInterviniente,
            ClienteCreado = false,
            EsActualizacion = false,
            IntervinienteExistente = contratanteInfo.IntervinienteExistente,
            Tipo = TipoCliente.Facturacion
        });
    }

    /// <summary>
    /// Procesa el facturador cuando es una persona diferente al contratante
    /// </summary>
    private async Task<Resultado<ClienteInfo>> ProcesarFacturacionDiferenteAsync(
        IntervinienteFacturacionRequest facturacionRequest,
        ClienteInfo? contratanteInfo,
        Guid idCompania,
        string usuarioAuditoria,
        CancellationToken cancellationToken)
    {
        // Procesar interviniente del facturador
        var resultado = await _procesadorCliente.ProcesarIntervinienteFacturacionAsync(
            facturacionRequest, idCompania, cancellationToken);

        if (resultado.EsFallido)
            return Resultado<ClienteInfo>.Fallo(resultado.Errores);

        var facturacionInfo = resultado.Valor!;

        // Verificar nuevamente si después de procesar resultó ser el mismo interviniente (solo si hay contratante)
        if (contratanteInfo != null && EsMismoIntervinienteDespuesDeProcesar(facturacionInfo, contratanteInfo))
        {
            return CrearClienteInfoFacturacionMismoContratante(contratanteInfo);
        }

        // Procesar cliente para el facturador (si aplica)
        return await ProcesarClienteFacturacionAsync(
            facturacionRequest, facturacionInfo, contratanteInfo, idCompania, usuarioAuditoria, cancellationToken);
    }

    /// <summary>
    /// Procesa el cliente del facturador cuando es persona diferente
    /// </summary>
    private async Task<Resultado<ClienteInfo>> ProcesarClienteFacturacionAsync(
        IntervinienteFacturacionRequest facturacionRequest,
        ClienteInfo facturacionInfo,
        ClienteInfo? contratanteInfo,
        Guid idCompania,
        string usuarioAuditoria,
        CancellationToken cancellationToken)
    {
        // Si viene IntervinienteCompleto, crear cliente para el facturador
        if (facturacionRequest.IntervinienteCompleto != null)
        {
            var resultadoGuardar = await GuardarClienteAsync(
                facturacionRequest.IntervinienteCompleto,
                facturacionInfo,
                idCompania,
                usuarioAuditoria,
                cancellationToken);

            if (resultadoGuardar.EsFallido)
                return Resultado<ClienteInfo>.Fallo(resultadoGuardar.Errores);

            facturacionInfo = resultadoGuardar.Valor!;

            // Verificar una última vez si el interviniente creado es el mismo que el contratante (solo si hay contratante)
            if (contratanteInfo != null &&
                facturacionInfo.IdInterviniente == contratanteInfo.IdInterviniente &&
                contratanteInfo.IdInterviniente != Guid.Empty)
            {
                return CrearClienteInfoFacturacionMismoContratante(contratanteInfo);
            }

            return Resultado<ClienteInfo>.Exito(facturacionInfo);
        }

        // Si solo viene IdIntervinientes, verificar si tiene cliente asociado
        if (facturacionInfo.IdCliente == Guid.Empty && facturacionInfo.IntervinienteExistente != null)
        {
            return await ObtenerOCrearClienteParaFacturacionAsync(
                facturacionRequest, facturacionInfo, idCompania, usuarioAuditoria, cancellationToken);
        }

        return Resultado<ClienteInfo>.Exito(facturacionInfo);
    }

    /// <summary>
    /// Obtiene o crea cliente para el facturador cuando solo viene IdIntervinientes
    /// </summary>
    private async Task<Resultado<ClienteInfo>> ObtenerOCrearClienteParaFacturacionAsync(
        IntervinienteFacturacionRequest facturacionRequest,
        ClienteInfo facturacionInfo,
        Guid idCompania,
        string usuarioAuditoria,
        CancellationToken cancellationToken)
    {
        // Buscar si ya existe un cliente para este interviniente
        var clienteExistente = await _repositoriosCliente.ClienteRepositorio.ObtenerPorIdIntervinienteAsync(
            facturacionInfo.IntervinienteExistente!.IdIntervinientes, cancellationToken);

        if (clienteExistente != null)
        {
            return Resultado<ClienteInfo>.Exito(new ClienteInfo
            {
                IdCliente = clienteExistente.IdClientes,
                IdInterviniente = facturacionInfo.IdInterviniente,
                ClienteCreado = false,
                EsActualizacion = false,
                IntervinienteExistente = facturacionInfo.IntervinienteExistente,
                Tipo = TipoCliente.Facturacion
            });
        }

        // Si no existe y viene IntervinienteCompleto, crear cliente
        if (facturacionRequest.IntervinienteCompleto != null)
        {
            var resultadoGuardar = await GuardarClienteAsync(
                facturacionRequest.IntervinienteCompleto,
                facturacionInfo,
                idCompania,
                usuarioAuditoria,
                cancellationToken);

            if (resultadoGuardar.EsFallido)
                return Resultado<ClienteInfo>.Fallo(resultadoGuardar.Errores);

            return Resultado<ClienteInfo>.Exito(resultadoGuardar.Valor!);
        }

        return Resultado<ClienteInfo>.Exito(facturacionInfo);
    }

    private async Task<Resultado<CrearVentaConClienteResponse>> ProcesarVentaSiExisteAsync(
        CrearVentaConClienteRequest request,
        (ClienteInfo? Contratante, ClienteInfo Titular, ClienteInfo Facturacion, Guid? IdIntervinienteEmpresa) clientesInfo,
        Guid idCompania,
        string usuarioAuditoria,
        CancellationToken cancellationToken)
    {
        if (request.Venta == null)
        {
            return CrearRespuestaSoloClientes(
                clientesInfo.Contratante, clientesInfo.Titular, clientesInfo.Facturacion);
        }

        // Validaciones de venta eliminadas - no se requieren validaciones para crear la venta
        var ventaRequest = CrearVentaRequestConIds(
            request.Venta, clientesInfo.Contratante, clientesInfo.Titular,
            clientesInfo.Facturacion, clientesInfo.IdIntervinienteEmpresa, idCompania);

        var (idAffinity, encontradoAffinity, _) = await _servicioUsuarios.ObtenerIdAffinityPorCompaniaAsync(
            idCompania, cancellationToken).ConfigureAwait(false);
        var idSponsorPlanes = encontradoAffinity && idAffinity.HasValue
            ? (long)idAffinity.Value
            : IdSponsorAffinityPorDefecto;
        var planesCompletos = await _servicioCatalogos.ObtenerPlanesCompletosAsync(
            idSponsorPlanes, cancellationToken).ConfigureAwait(false);
        var esGrupoFamiliaProtegidaNominaSegunPlanes = EsFamiliaProtegidaNominaSegunPlanesCompletos(
            request.Venta.IdGrupoProducto, request.Venta.IdPlan, planesCompletos);

        var esGrupoFamiliaProtegidaNomina = esGrupoFamiliaProtegidaNominaSegunPlanes;
        if (!esGrupoFamiliaProtegidaNomina)
        {
            var idGrupoDesdeCatalogo = await _servicioCatalogos.ObtenerIdGrupoProductoCatalogoPorCodigoVariableAsync(
                GrupoProductoCatalogoConstantes.CodigoCatalogoGrupoProductoVentaEspecial,
                GrupoProductoCatalogoConstantes.CodigoVariableFamiliaProtegidaNomina,
                cancellationToken).ConfigureAwait(false);
            esGrupoFamiliaProtegidaNomina = idGrupoDesdeCatalogo.HasValue
                && idGrupoDesdeCatalogo.Value == request.Venta.IdGrupoProducto;
        }

        // Familia Protegida Nómina: guardar la venta como "venta de oficina" (IdCatTipoVenta desde catálogo CLASIFICACION_TIPO_VENTA).
        if (esGrupoFamiliaProtegidaNomina)
        {
            var idCatTipoVentaOficina = await _servicioCatalogos.ObtenerIdCatalogoDetallePorCodigoVariableAsync(
                TipoVentaCatalogoConstantes.CodigoCatalogoTipoVenta,
                TipoVentaCatalogoConstantes.CodigoVariableVentaOficina,
                cancellationToken).ConfigureAwait(false);
            if (!string.IsNullOrWhiteSpace(idCatTipoVentaOficina))
                ventaRequest = ventaRequest with { IdCatTipoVenta = idCatTipoVentaOficina.Trim() };
        }

        // Si viene Contratante, usar su ClienteInfo para crear la venta
        // Si viene Empresa, usar null (no hay cliente contratante)
        var contratanteParaVenta = clientesInfo.Contratante;

        var resultadoVenta = await _creadorVentaCompleta.CrearVentaCompletaAsync(
            ventaRequest, contratanteParaVenta, idCompania, usuarioAuditoria, cancellationToken);

        if (resultadoVenta.EsFallido)
        {
            return Resultado<CrearVentaConClienteResponse>.Fallo(
                $"Clientes procesados exitosamente, pero error al crear venta: {string.Join(", ", resultadoVenta.Errores)}");
        }

        if (esGrupoFamiliaProtegidaNomina)
        {
            await EjecutarLogicaAdicionalFamiliaProtegidaNominaAsync(resultadoVenta.Valor!, cancellationToken)
                .ConfigureAwait(false);
        }

        return CrearRespuestaExito(
            clientesInfo.Contratante, clientesInfo.Titular, clientesInfo.Facturacion, resultadoVenta.Valor!);
    }

    /// <summary>
    /// Indica si el grupo de la venta es Familia Protegida Nómina según el catálogo de planes del sponsor (Affinity).
    /// </summary>
    private static bool EsFamiliaProtegidaNominaSegunPlanesCompletos(
        int idGrupoProducto,
        int idPlan,
        IReadOnlyDictionary<int, PlanCompletoInfo> planesCompletos)
    {
        if (planesCompletos.Count == 0)
            return false;

        if (planesCompletos.TryGetValue(idPlan, out var planVenta)
            && CoincidePlanConGrupoFamiliaProtegidaNomina(idGrupoProducto, planVenta))
            return true;

        return planesCompletos.Values.Any(p => CoincidePlanConGrupoFamiliaProtegidaNomina(idGrupoProducto, p));
    }

    private static bool CoincidePlanConGrupoFamiliaProtegidaNomina(int idGrupoProducto, PlanCompletoInfo plan)
    {
        if (!plan.GrupoProductoId.HasValue || plan.GrupoProductoId.Value != idGrupoProducto)
            return false;
        return CoincideNombreGrupoFamiliaProtegidaNomina(plan.GrupoProductoNombre);
    }

    private static bool CoincideNombreGrupoFamiliaProtegidaNomina(string? nombreGrupo)
    {
        if (string.IsNullOrWhiteSpace(nombreGrupo))
            return false;
        var nombre = nombreGrupo.Trim();
        if (!nombre.Contains(GrupoProductoCatalogoConstantes.TextoParcialNombreGrupoFamiliaProtegida, StringComparison.OrdinalIgnoreCase))
            return false;
        return nombre.Contains(GrupoProductoCatalogoConstantes.TextoParcialNombreGrupoNominaConTilde, StringComparison.OrdinalIgnoreCase)
            || nombre.Contains(GrupoProductoCatalogoConstantes.TextoParcialNombreGrupoNominaSinTilde, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Mismo registro en Affinity (sales/person vía catálogos) que generar certificado; persiste contrato y EstadoAffinity en la venta.
    /// </summary>
    private async Task EjecutarLogicaAdicionalFamiliaProtegidaNominaAsync(
        VentaDto ventaCreada,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(ventaCreada);
        cancellationToken.ThrowIfCancellationRequested();
        const bool aceptacionDigitalAffinity = false;
        await _registroPersonaAffinityPostVenta.RegistrarPersonaAffinityYPersistirEnVentaAsync(
            ventaCreada.IdVentas,
            aceptacionDigitalAffinity,
            usarCuentaPorDefectoSiSinMetodoPagoNomina: true,
            cancellationToken).ConfigureAwait(false);
    }

    private static GuardarVentaCompletaRequest CrearVentaRequestConIds(
        GuardarVentaCompletaRequest ventaRequest,
        ClienteInfo? contratanteInfo,
        ClienteInfo titularInfo,
        ClienteInfo facturacionInfo,
        Guid? idIntervinienteEmpresa,
        Guid idCompania)
    {
        var idClienteContratante = ObtenerIdClienteContratante(contratanteInfo);
        var idClienteTitular = ObtenerIdClienteTitular(contratanteInfo, titularInfo);
        var idIntervinienteFacturacion = ObtenerIdIntervinienteFacturacion(
            contratanteInfo, facturacionInfo, idIntervinienteEmpresa);

        ValidarIdsVenta(contratanteInfo, idClienteContratante, idClienteTitular, 
            titularInfo, idIntervinienteFacturacion);

        // Si viene Empresa, usar su IdInterviniente en lugar del que viene en ventaRequest
        var idIntervinienteEmpresaFinal = idIntervinienteEmpresa ?? ventaRequest.IdIntervinienteEmpresa;

        return new GuardarVentaCompletaRequest(
            IdVentas: ventaRequest.IdVentas,
            IdCompania: idCompania,
            IdVentasPadre: ventaRequest.IdVentasPadre,
            IdClienteTipoContratante: idClienteContratante,
            IdClienteTipoTitular: idClienteTitular,
            IdIntervinienteTipoFacturacion: idIntervinienteFacturacion,
            IdIntervinienteEmpresa: idIntervinienteEmpresaFinal,
            IdGrupoProducto: ventaRequest.IdGrupoProducto,
            IdProducto: ventaRequest.IdProducto,
            IdPlan: ventaRequest.IdPlan,
            IdCatPeriodicidadPago: ventaRequest.IdCatPeriodicidadPago,
            Monto: ventaRequest.Monto,
            //IdMetodosPago: ventaRequest.IdMetodosPago,
            IdCatEtapa: ventaRequest.IdCatEtapa,
            IdCatEstado: ventaRequest.IdCatEstado,
            IdCatTipoVenta: ventaRequest.IdCatTipoVenta,
            IdVendedor: ventaRequest.IdVendedor,
            IdJerarquiaZona: ventaRequest.IdJerarquiaZona,
            IdLugar: ventaRequest.IdLugar,
            FechaVenta: ventaRequest.FechaVenta,
            MetodosPago: ventaRequest.MetodosPago,
            Documentos: ventaRequest.Documentos,
            Inmuebles: ventaRequest.Inmuebles);
    }

    /// <summary>
    /// Obtiene el ID del cliente contratante
    /// </summary>
    private static Guid ObtenerIdClienteContratante(ClienteInfo? contratanteInfo)
    {
        if (contratanteInfo != null && contratanteInfo.IdCliente != Guid.Empty)
        {
            return contratanteInfo.IdCliente;
        }
        return Guid.Empty;
    }

    /// <summary>
    /// Obtiene el ID del cliente titular basado en la relación con el contratante
    /// </summary>
    private static Guid ObtenerIdClienteTitular(ClienteInfo? contratanteInfo, ClienteInfo titularInfo)
    {
        // Si titular es la misma persona que contratante (mismo IdInterviniente), usar el mismo IdCliente
        if (contratanteInfo != null &&
            titularInfo.IdInterviniente == contratanteInfo.IdInterviniente &&
            contratanteInfo.IdInterviniente != Guid.Empty)
        {
            return contratanteInfo.IdCliente;
        }

        // Si titular tiene su propio cliente, usarlo
        if (titularInfo.IdCliente != Guid.Empty)
        {
            return titularInfo.IdCliente;
        }

        // Fallback: usar el del contratante si titular no tiene cliente
        if (contratanteInfo != null)
        {
            return contratanteInfo.IdCliente;
        }

        // Si no hay contratante, el titular debe tener cliente
        throw new InvalidOperationException(
            "No se puede crear la venta porque el titular no tiene cliente y no hay contratante");
    }

    /// <summary>
    /// Obtiene el ID del interviniente de facturación basado en la relación con contratante/empresa
    /// </summary>
    private static Guid ObtenerIdIntervinienteFacturacion(
        ClienteInfo? contratanteInfo,
        ClienteInfo facturacionInfo,
        Guid? idIntervinienteEmpresa)
    {
        var idIntervinienteReferencia = contratanteInfo?.IdInterviniente ?? idIntervinienteEmpresa;

        // Si facturación es la misma que contratante/empresa (mismo IdInterviniente), usar el mismo
        if (idIntervinienteReferencia.HasValue &&
            facturacionInfo.IdInterviniente == idIntervinienteReferencia.Value &&
            idIntervinienteReferencia.Value != Guid.Empty)
        {
            return idIntervinienteReferencia.Value;
        }

        // Si facturación tiene su propio interviniente, usarlo
        if (facturacionInfo.IdInterviniente != Guid.Empty)
        {
            return facturacionInfo.IdInterviniente;
        }

        // Fallback: usar el del contratante/empresa si facturación no tiene interviniente
        if (idIntervinienteReferencia.HasValue)
        {
            return idIntervinienteReferencia.Value;
        }

        throw new InvalidOperationException(
            "No se puede crear la venta porque el interviniente de facturación es Guid.Empty");
    }

    /// <summary>
    /// Valida que los IDs requeridos no sean Guid.Empty
    /// </summary>
    private static void ValidarIdsVenta(
        ClienteInfo? contratanteInfo,
        Guid idClienteContratante,
        Guid idClienteTitular,
        ClienteInfo titularInfo,
        Guid idIntervinienteFacturacion)
    {
        // Si viene Empresa, IdClienteTipoContratante puede ser Guid.Empty
        if (contratanteInfo != null && idClienteContratante == Guid.Empty)
        {
            throw new InvalidOperationException(
                $"No se puede crear la venta porque el ID del cliente contratante es Guid.Empty. " +
                $"IdInterviniente: {contratanteInfo.IdInterviniente}");
        }

        if (idClienteTitular == Guid.Empty)
        {
            throw new InvalidOperationException(
                $"No se puede crear la venta porque el ID del cliente titular es Guid.Empty. " +
                $"IdInterviniente: {titularInfo.IdInterviniente}");
        }

        if (idIntervinienteFacturacion == Guid.Empty)
        {
            throw new InvalidOperationException(
                "No se puede crear la venta porque el ID del interviniente de facturación es Guid.Empty");
        }
    }

    #region Métodos Auxiliares para GuardarClienteAsync

    // Validaciones de campos obligatorios eliminadas - solo se validan existencias

    private async Task<Interviniente> ObtenerOCrearIntervinienteAsync(
        GuardarIntervinienteCompletaRequest request,
        Interviniente? intervinienteExistente,
        Guid idCompania,
        string usuarioAuditoria,
        CancellationToken cancellationToken)
    {
        if (intervinienteExistente != null)
        {
            // Si existe, actualizar con los datos del request
            return await ActualizarIntervinienteExistenteAsync(
                request, intervinienteExistente, usuarioAuditoria, cancellationToken);
        }

        var requestConValoresPorDefecto = AplicarValoresPorDefectoInterviniente(request);
        var intervinienteExistentePorDatos = await BuscarIntervinienteExistenteAsync(
            requestConValoresPorDefecto, idCompania, cancellationToken);

        if (intervinienteExistentePorDatos != null)
        {
            // Si existe, actualizar con los datos del request ORIGINAL (no el con valores por defecto)
            // para preservar los valores que vienen del frontend
            return await ActualizarIntervinienteExistenteAsync(
                request, intervinienteExistentePorDatos, usuarioAuditoria, cancellationToken);
        }

        // Si hay número de identificación, comprobar si existe un interviniente inactivo (soft-deleted)
        // con el mismo IdCompania + NumeroIdentificacion para reactivarlo y evitar violar el índice único
        if (!string.IsNullOrWhiteSpace(requestConValoresPorDefecto.NumeroIdentificacion))
        {
            var intervinienteInactivo = await _repositoriosCliente.IntervinienteRepositorio
                .ObtenerPorNumeroIdentificacionYCompaniaIncluyendoInactivosAsync(
                    requestConValoresPorDefecto.NumeroIdentificacion.Trim(),
                    idCompania,
                    cancellationToken);

            if (intervinienteInactivo != null && !intervinienteInactivo.Activo)
            {
                var intervinienteConTracking = await _repositoriosCliente.IntervinienteRepositorio.ObtenerPorIdConTrackingAsync(
                    intervinienteInactivo.IdIntervinientes, cancellationToken);

                if (intervinienteConTracking != null)
                {
                    intervinienteConTracking.MarcarReactivacion(usuarioAuditoria);
                    return await ActualizarIntervinienteExistenteAsync(
                        request, intervinienteConTracking, usuarioAuditoria, cancellationToken);
                }
            }
        }

        return await CrearNuevoIntervinienteAsync(
            requestConValoresPorDefecto, idCompania, usuarioAuditoria, cancellationToken);
    }

    /// <summary>
    /// Actualiza un interviniente existente con los datos del request
    /// Solo actualiza los campos que vengan con valor (no null/vacío)
    /// </summary>
    private async Task<Interviniente> ActualizarIntervinienteExistenteAsync(
        GuardarIntervinienteCompletaRequest request,
        Interviniente intervinienteExistente,
        string usuarioAuditoria,
        CancellationToken cancellationToken)
    {
        // Obtener el interviniente con tracking para que Entity Framework pueda detectar los cambios
        var intervinienteConTracking = await _repositoriosCliente.IntervinienteRepositorio.ObtenerPorIdConTrackingAsync(
            intervinienteExistente.IdIntervinientes, cancellationToken);
        
        if (intervinienteConTracking == null)
        {
            throw new InvalidOperationException(
                $"No se encontró el interviniente con ID {intervinienteExistente.IdIntervinientes} para actualizar");
        }
        
        // Combinar datos del request con los existentes
        var datosIntervinienteActualizados = CombinacionDatosHelper.CombinarDatosInterviniente(
            request, intervinienteConTracking);
        
        // Actualizar el interviniente (ahora con tracking)
        intervinienteConTracking.Actualizar(datosIntervinienteActualizados, usuarioAuditoria);
        
        // Guardar cambios
        await _repositoriosCliente.IntervinienteRepositorio.ActualizarAsync(intervinienteConTracking, cancellationToken);
        
        return intervinienteConTracking;
    }


    /// <summary>
    /// Aplica valores por defecto a los campos requeridos del interviniente
    /// </summary>
    private static GuardarIntervinienteCompletaRequest AplicarValoresPorDefectoInterviniente(
        GuardarIntervinienteCompletaRequest request)
    {
        var requestConValoresPorDefecto = AplicarTipoIdentificacionPorDefecto(request);
        requestConValoresPorDefecto = AplicarRazonSocialPorDefecto(requestConValoresPorDefecto);
        requestConValoresPorDefecto = AplicarNombresApellidosPorDefecto(requestConValoresPorDefecto);
        requestConValoresPorDefecto = AplicarProvinciaCiudadPorDefecto(requestConValoresPorDefecto);
        return requestConValoresPorDefecto;
    }

    /// <summary>
    /// Aplica tipo de identificación por defecto si falta
    /// </summary>
    private static GuardarIntervinienteCompletaRequest AplicarTipoIdentificacionPorDefecto(
        GuardarIntervinienteCompletaRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.IdCatTipoIdentificacion))
        {
            return request with { IdCatTipoIdentificacion = "CEDULA" };
        }
        return request;
    }

    /// <summary>
    /// Aplica razón social por defecto si no hay número de identificación ni razón social
    /// </summary>
    private static GuardarIntervinienteCompletaRequest AplicarRazonSocialPorDefecto(
        GuardarIntervinienteCompletaRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.NumeroIdentificacion) && 
            string.IsNullOrWhiteSpace(request.RazonSocial))
        {
            return request with 
            { 
                NumeroIdentificacion = null,
                RazonSocial = "SIN RAZON SOCIAL"
            };
        }
        return request;
    }

    /// <summary>
    /// Aplica nombres y apellidos por defecto si es persona natural
    /// </summary>
    private static GuardarIntervinienteCompletaRequest AplicarNombresApellidosPorDefecto(
        GuardarIntervinienteCompletaRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.RazonSocial))
        {
            var requestActualizado = request;
            
            if (string.IsNullOrWhiteSpace(request.Nombres))
            {
                requestActualizado = requestActualizado with { Nombres = "SIN NOMBRE" };
            }
            
            if (string.IsNullOrWhiteSpace(requestActualizado.Apellidos))
            {
                requestActualizado = requestActualizado with { Apellidos = "SIN APELLIDO" };
            }
            
            return requestActualizado;
        }
        return request;
    }

    /// <summary>
    /// Aplica provincia y ciudad por defecto si faltan
    /// </summary>
    private static GuardarIntervinienteCompletaRequest AplicarProvinciaCiudadPorDefecto(
        GuardarIntervinienteCompletaRequest request)
    {
        var requestActualizado = request;
        
        if (string.IsNullOrWhiteSpace(request.IdCatProvincia))
        {
            requestActualizado = requestActualizado with { IdCatProvincia = ValorPorDefectoNoAplica };
        }
        
        if (string.IsNullOrWhiteSpace(requestActualizado.IdCatCiudad))
        {
            requestActualizado = requestActualizado with { IdCatCiudad = ValorPorDefectoNoAplica };
        }
        
        return requestActualizado;
    }

    /// <summary>
    /// Busca un interviniente existente por número de identificación o razón social
    /// </summary>
    private async Task<Interviniente?> BuscarIntervinienteExistenteAsync(
        GuardarIntervinienteCompletaRequest request,
        Guid idCompania,
        CancellationToken cancellationToken)
    {
        if (!string.IsNullOrWhiteSpace(request.NumeroIdentificacion))
        {
            return await BuscarPorNumeroIdentificacionAsync(
                request.NumeroIdentificacion, idCompania, cancellationToken);
        }

        if (!string.IsNullOrWhiteSpace(request.RazonSocial))
        {
            return await BuscarPorRazonSocialAsync(
                request.RazonSocial, idCompania, cancellationToken);
        }

        return null;
    }

    /// <summary>
    /// Busca interviniente por número de identificación en la compañía indicada.
    /// Debe filtrar por IdCompania para evitar duplicados: el mismo número puede existir en otra compañía;
    /// en ese caso se debe crear un interviniente nuevo para esta compañía, no reutilizar el de la otra.
    /// </summary>
    private async Task<Interviniente?> BuscarPorNumeroIdentificacionAsync(
        string numeroIdentificacion,
        Guid idCompania,
        CancellationToken cancellationToken)
    {
        var filtros = new ConsultarIntervinientesFiltros(
            IdCompania: idCompania,
            NumeroIdentificacion: numeroIdentificacion.Trim());
        var intervinientes = await _repositoriosCliente.IntervinienteRepositorio.ConsultarTodosAsync(filtros, cancellationToken);
        var interviniente = intervinientes.FirstOrDefault();

        if (interviniente != null && interviniente.Activo)
        {
            return interviniente;
        }

        return null;
    }

    /// <summary>
    /// Busca interviniente por razón social cuando no hay número de identificación
    /// </summary>
    private async Task<Interviniente?> BuscarPorRazonSocialAsync(
        string razonSocial,
        Guid idCompania,
        CancellationToken cancellationToken)
    {
        var filtros = new ConsultarIntervinientesFiltros(IdCompania: idCompania);
        var intervinientes = await _repositoriosCliente.IntervinienteRepositorio.ConsultarTodosAsync(filtros, cancellationToken);
        
        var intervinienteEncontrado = intervinientes.FirstOrDefault(i => 
            i.NumeroIdentificacion == null &&
            !string.IsNullOrWhiteSpace(i.RazonSocial) &&
            i.RazonSocial.Trim().Equals(razonSocial.Trim(), StringComparison.OrdinalIgnoreCase));

        if (intervinienteEncontrado != null && intervinienteEncontrado.Activo)
        {
            return intervinienteEncontrado;
        }

        return null;
    }

    /// <summary>
    /// Crea un nuevo interviniente
    /// </summary>
    private async Task<Interviniente> CrearNuevoIntervinienteAsync(
        GuardarIntervinienteCompletaRequest request,
        Guid idCompania,
        string usuarioAuditoria,
        CancellationToken cancellationToken)
    {
        var nuevoInterviniente = ConstructorEntidadesHelper.ConstruirInterviniente(
            request, idCompania, null, usuarioAuditoria);
        return await _repositoriosCliente.IntervinienteRepositorio.CrearAsync(nuevoInterviniente, cancellationToken);
    }

    private async Task<ClienteEntity?> ObtenerOCrearClienteAsync(
        GuardarIntervinienteCompletaRequest request,
        Guid idInterviniente,
        ClienteEntity? clienteExistente,
        string usuarioAuditoria,
        CancellationToken cancellationToken)
    {
        // Si ya existe un cliente, actualizarlo con los datos del request
        if (clienteExistente != null && request.Cliente != null)
        {
            return await ActualizarClienteExistenteAsync(
                request.Cliente, clienteExistente, usuarioAuditoria, cancellationToken);
        }
        
        // Si existe pero no viene información del cliente en el request, retornarlo sin cambios
        if (clienteExistente != null)
        {
            return clienteExistente;
        }

        // Crear nuevo cliente incluso si request.Cliente es null (campos opcionales)
        // Usar datos del interviniente para campos requeridos
        try
        {
            // Si request.Cliente es null o faltan campos requeridos, usar datos del interviniente
            GuardarIntervinienteCompletaRequest requestConCliente = request;
        if (request.Cliente == null)
        {
                requestConCliente = request with
                {
                    Cliente = new ClienteCompletoRequest(
                        IdClientes: null,
                        IdCatGenero: string.Empty,
                        IdCatEstadoCivil: string.Empty,
                        IdCatNacionalidad: string.Empty,
                        IdCatProvinciaNacimiento: request.IdCatProvincia ?? ValorPorDefectoNoAplica,
                        FechaNacimiento: null,
                        IdCatOcupacion: string.Empty,
                        IdCatProvinciaResidencia: request.IdCatProvincia ?? ValorPorDefectoNoAplica,
                        IdCatCiudadResidencia: request.IdCatCiudad ?? ValorPorDefectoNoAplica,
                        NombreEmpresaTrabajo: null,
                        IdCatProvinciaTrabajo: null,
                        IdCatCiudadTrabajo: null,
                        TelefonoTrabajo: null,
                        Contactos: null)
                };
            }
            else if (string.IsNullOrWhiteSpace(request.Cliente.IdCatProvinciaResidencia) || 
                     string.IsNullOrWhiteSpace(request.Cliente.IdCatCiudadResidencia))
            {
                // Si faltan campos requeridos, usar datos del interviniente
                requestConCliente = request with
                    {
                        Cliente = request.Cliente with
                        {
                            IdCatProvinciaResidencia = request.Cliente.IdCatProvinciaResidencia ?? request.IdCatProvincia ?? ValorPorDefectoNoAplica,
                            IdCatCiudadResidencia = request.Cliente.IdCatCiudadResidencia ?? request.IdCatCiudad ?? ValorPorDefectoNoAplica
                        }
                    };
            }

            var nuevoCliente = ConstructorEntidadesHelper.ConstruirCliente(
                requestConCliente, idInterviniente, null, usuarioAuditoria);
            var clienteCreado = await _repositoriosCliente.ClienteRepositorio.CrearAsync(nuevoCliente, cancellationToken);
            
            return clienteCreado;
        }
        catch
        {
            // Si falla la creación, retornar null y dejar que se maneje en el método llamador
            // El método GuardarClienteAsync intentará crear uno básico si es necesario
            return null;
        }
    }

    /// <summary>
    /// Actualiza un cliente existente con los datos del request
    /// Solo actualiza los campos que vengan con valor (no null/vacío)
    /// </summary>
    private async Task<ClienteEntity> ActualizarClienteExistenteAsync(
        ClienteCompletoRequest request,
        ClienteEntity clienteExistente,
        string usuarioAuditoria,
        CancellationToken cancellationToken)
    {
        // Obtener el cliente con tracking para que Entity Framework pueda detectar los cambios
        var clienteConTracking = await _repositoriosCliente.ClienteRepositorio.ObtenerPorIdConTrackingAsync(
            clienteExistente.IdClientes, cancellationToken);
        
        if (clienteConTracking == null)
        {
            throw new InvalidOperationException(
                $"No se encontró el cliente con ID {clienteExistente.IdClientes} para actualizar");
        }
        
        // Combinar datos del request con los existentes
        var configuracionActualizada = CombinacionDatosHelper.CombinarConfiguracionCliente(
            request, clienteConTracking);
        
        // Actualizar el cliente (ahora con tracking)
        clienteConTracking.Actualizar(configuracionActualizada, usuarioAuditoria);
        
        // Guardar cambios
        await _repositoriosCliente.ClienteRepositorio.ActualizarAsync(clienteConTracking, cancellationToken);
        
        return clienteConTracking;
    }


    private async Task<Resultado<ClienteInfo>?> ProcesarContactosAsync(
        List<ContactoCompletoRequest> contactos,
        ClienteEntity cliente,
        string usuarioAuditoria,
        CancellationToken cancellationToken)
    {
        foreach (var contactoRequest in contactos)
        {
            var validacionContacto = ValidarContacto();
            if (validacionContacto != null)
            {
                return Resultado<ClienteInfo>.Fallo(validacionContacto);
            }

            if (contactoRequest.IdContactos == null || contactoRequest.IdContactos == Guid.Empty)
            {
                await CrearContactoAsync(contactoRequest, cliente, usuarioAuditoria, cancellationToken);
            }
            else
            {
                var resultadoActualizacion = await ActualizarContactoAsync(
                    contactoRequest, cliente, usuarioAuditoria, cancellationToken);
                if (resultadoActualizacion != null)
                {
                    return resultadoActualizacion;
                }
            }
        }

        return null;
    }

    private async Task CrearContactoAsync(
        ContactoCompletoRequest contactoRequest,
        ClienteEntity cliente,
        string usuarioAuditoria,
        CancellationToken cancellationToken)
    {
        var identificacion = contactoRequest.Identificacion?.Trim() ?? string.Empty;

        // Evitar duplicado por índice único (IdClientes + Identificacion): si ya existe, actualizar
        var existentes = await _repositoriosCliente.ContactoRepositorio.ConsultarTodosAsync(
            cliente.IdClientes,
            new ConsultarContactosFiltros(Identificacion: identificacion),
            cancellationToken);
        var contactoExistente = existentes.FirstOrDefault(c => c.Identificacion == identificacion);

        if (contactoExistente != null)
        {
            var conTracking = await _repositoriosCliente.ContactoRepositorio.ObtenerPorIdConTrackingAsync(contactoExistente.IdContactos, cancellationToken);
            if (conTracking != null)
            {
                var configuracion = new Contacto.ContactoConfiguracion
                {
                    IdCatTipoContacto = contactoRequest.IdCatTipoContacto ?? string.Empty,
                    Identificacion = identificacion,
                    Nombres = contactoRequest.Nombres ?? string.Empty,
                    Apellidos = contactoRequest.Apellidos ?? string.Empty,
                    Correo = contactoRequest.Correo ?? string.Empty,
                    Telefonos = contactoRequest.Telefonos ?? string.Empty
                };
                conTracking.Actualizar(configuracion, usuarioAuditoria);
                await _repositoriosCliente.ContactoRepositorio.ActualizarAsync(conTracking, cancellationToken);
            }
            return;
        }

        var configuracionNuevo = new Contacto.ContactoConfiguracion
        {
            IdCatTipoContacto = contactoRequest.IdCatTipoContacto ?? string.Empty,
            Identificacion = identificacion,
            Nombres = contactoRequest.Nombres ?? string.Empty,
            Apellidos = contactoRequest.Apellidos ?? string.Empty,
            Correo = contactoRequest.Correo ?? string.Empty,
            Telefonos = contactoRequest.Telefonos ?? string.Empty
        };

        var contacto = new Contacto(cliente.IdClientes, configuracionNuevo, usuarioAuditoria);

        await _repositoriosCliente.ContactoRepositorio.CrearAsync(contacto, cancellationToken);
    }

    private async Task<Resultado<ClienteInfo>?> ActualizarContactoAsync(
        ContactoCompletoRequest contactoRequest,
        ClienteEntity cliente,
        string usuarioAuditoria,
        CancellationToken cancellationToken)
    {
        var contacto = await _repositoriosCliente.ContactoRepositorio.ObtenerPorIdConTrackingAsync(
            contactoRequest.IdContactos!.Value, cancellationToken);

        if (contacto == null)
        {
            return Resultado<ClienteInfo>.Fallo(
                $"No se encontró el contacto con ID {contactoRequest.IdContactos}");
        }

        if (contacto.IdClientes != cliente.IdClientes)
        {
            return Resultado<ClienteInfo>.Fallo("El contacto no pertenece a este cliente");
        }

        var configuracion = new Contacto.ContactoConfiguracion
        {
            IdCatTipoContacto = contactoRequest.IdCatTipoContacto,
            Identificacion = contactoRequest.Identificacion,
            Nombres = contactoRequest.Nombres,
            Apellidos = contactoRequest.Apellidos,
            Correo = contactoRequest.Correo,
            Telefonos = contactoRequest.Telefonos
        };

        contacto.Actualizar(configuracion, usuarioAuditoria);

        await _repositoriosCliente.ContactoRepositorio.ActualizarAsync(contacto, cancellationToken);
        return null;
    }

    private static ClienteInfo CrearClienteInfo(ClienteEntity? cliente, Interviniente interviniente, ClienteInfo clienteInfoOriginal)
    {
        return new ClienteInfo
        {
            IdCliente = cliente?.IdClientes ?? Guid.Empty,
            IdInterviniente = interviniente.IdIntervinientes,
            ClienteCreado = clienteInfoOriginal.ClienteCreado,
            EsActualizacion = false,
            IntervinienteExistente = interviniente,
            Tipo = clienteInfoOriginal.Tipo
        };
    }

    #endregion

    private async Task<Resultado<ClienteInfo>> GuardarClienteAsync(
        GuardarIntervinienteCompletaRequest request,
        ClienteInfo clienteInfo,
        Guid idCompania,
        string usuarioAuditoria,
        CancellationToken cancellationToken)
    {
        // Solo validar existencia, no campos obligatorios
        var interviniente = await ObtenerOCrearIntervinienteAsync(
            request, clienteInfo.IntervinienteExistente, idCompania, usuarioAuditoria, cancellationToken);

        var clienteExistente = await _repositoriosCliente.ClienteRepositorio.ObtenerPorIdIntervinienteAsync(
            interviniente.IdIntervinientes, cancellationToken);

        var cliente = await ObtenerOCrearClienteAsync(
            request, interviniente.IdIntervinientes, clienteExistente, usuarioAuditoria, cancellationToken);

        // Si no hay cliente, usar el existente o crear uno básico con datos del interviniente
        if (cliente == null)
        {
            if (clienteExistente != null)
            {
                cliente = clienteExistente;
            }
            else
            {
                // Crear cliente básico usando datos del interviniente para campos requeridos
                var requestConClienteBasico = request;
                if (request.Cliente == null)
                {
                    requestConClienteBasico = request with
                    {
                        Cliente = new ClienteCompletoRequest(
                            IdClientes: null,
                            IdCatGenero: string.Empty,
                            IdCatEstadoCivil: string.Empty,
                            IdCatNacionalidad: string.Empty,
                            IdCatProvinciaNacimiento: request.IdCatProvincia ?? string.Empty,
                            FechaNacimiento: new DateTime(1900, 1, 1, 0, 0, 0, DateTimeKind.Unspecified), // Valor por defecto para BD que requiere fecha
                            IdCatOcupacion: string.Empty,
                            IdCatProvinciaResidencia: request.IdCatProvincia ?? string.Empty,
                            IdCatCiudadResidencia: request.IdCatCiudad ?? string.Empty,
                            NombreEmpresaTrabajo: null,
                            IdCatProvinciaTrabajo: null,
                            IdCatCiudadTrabajo: null,
                            TelefonoTrabajo: null,
                            Contactos: null)
                    };
                }
                else if (string.IsNullOrWhiteSpace(request.Cliente.IdCatProvinciaResidencia))
                {
                    // Si falta provincia de residencia, usar la del interviniente
                    requestConClienteBasico = request with
                    {
                        Cliente = request.Cliente with
                        {
                            IdCatProvinciaResidencia = request.IdCatProvincia ?? string.Empty,
                            IdCatCiudadResidencia = request.Cliente.IdCatCiudadResidencia ?? request.IdCatCiudad ?? string.Empty
                        }
                    };
                }
                
                try
                {
                    var nuevoCliente = ConstructorEntidadesHelper.ConstruirCliente(
                        requestConClienteBasico, interviniente.IdIntervinientes, null, usuarioAuditoria);
                    cliente = await _repositoriosCliente.ClienteRepositorio.CrearAsync(nuevoCliente, cancellationToken);
                }
                catch
                {
                    // Si falla, intentar con valores mínimos absolutos
                    var requestMinimo = request with
                    {
                        Cliente = new ClienteCompletoRequest(
                            IdClientes: null,
                            IdCatGenero: string.Empty,
                            IdCatEstadoCivil: string.Empty,
                            IdCatNacionalidad: string.Empty,
                            IdCatProvinciaNacimiento: ValorPorDefectoNoAplica,
                            FechaNacimiento: new DateTime(1900, 1, 1, 0, 0, 0, DateTimeKind.Unspecified), // Valor por defecto para BD que requiere fecha
                            IdCatOcupacion: string.Empty,
                            IdCatProvinciaResidencia: ValorPorDefectoNoAplica,
                            IdCatCiudadResidencia: ValorPorDefectoNoAplica,
                            NombreEmpresaTrabajo: null,
                            IdCatProvinciaTrabajo: null,
                            IdCatCiudadTrabajo: null,
                            TelefonoTrabajo: null,
                            Contactos: null)
                    };
                    cliente = await _repositoriosCliente.ClienteRepositorio.CrearAsync(
                        ConstructorEntidadesHelper.ConstruirCliente(requestMinimo, interviniente.IdIntervinientes, null, usuarioAuditoria),
                        cancellationToken);
                }
            }
        }

        // Procesar contactos si vienen (sin validar campos obligatorios)
        if (request.Cliente?.Contactos != null && request.Cliente.Contactos.Count > 0 && cliente != null)
        {
            var resultadoContactos = await ProcesarContactosAsync(
                request.Cliente.Contactos, cliente, usuarioAuditoria, cancellationToken);
            if (resultadoContactos != null)
            {
                return resultadoContactos;
            }
        }

        var clienteInfoFinal = CrearClienteInfo(cliente, interviniente, clienteInfo);
        return Resultado<ClienteInfo>.Exito(clienteInfoFinal);
    }

    // Validación de campos obligatorios de contacto eliminada - solo se validan existencias
    private static string? ValidarContacto()
    {
        // No se validan campos obligatorios - solo se verifica existencia si viene ID
        return null;
    }

    /// <summary>
    /// Guarda solo el interviniente para titular (sin crear cliente)
    /// El cliente solo se crea para el contratante
    /// </summary>
    private async Task<Resultado<ClienteInfo>> GuardarSoloIntervinienteAsync(
        GuardarIntervinienteCompletaRequest request,
        ClienteInfo clienteInfo,
        Guid idCompania,
        string usuarioAuditoria,
        CancellationToken cancellationToken)
    {
        // Solo crear/obtener interviniente, NO crear cliente
        var interviniente = await ObtenerOCrearIntervinienteAsync(
            request, clienteInfo.IntervinienteExistente, idCompania, usuarioAuditoria, cancellationToken);

        return Resultado<ClienteInfo>.Exito(new ClienteInfo
        {
            IdCliente = Guid.Empty, // Titular no tiene cliente propio, usa el del contratante
            IdInterviniente = interviniente.IdIntervinientes,
            ClienteCreado = false, // No se crea cliente para titular
            EsActualizacion = false,
            IntervinienteExistente = interviniente,
            Tipo = TipoCliente.Titular
        });
    }


    private static Resultado<CrearVentaConClienteResponse> CrearRespuestaSoloClientes(
        ClienteInfo? contratanteInfo,
        ClienteInfo titularInfo,
        ClienteInfo facturacionInfo)
    {
        return Resultado<CrearVentaConClienteResponse>.Exito(
            new CrearVentaConClienteResponse(
                Venta: null,
                ClienteCreado: (contratanteInfo?.ClienteCreado ?? false) || titularInfo.ClienteCreado || facturacionInfo.ClienteCreado,
                ClienteActualizado: false, // Nunca se actualiza
                IdClienteContratante: contratanteInfo?.IdCliente ?? Guid.Empty,
                IdClienteTitular: titularInfo.IdCliente,
                IdIntervinienteFacturacion: facturacionInfo.IdInterviniente,
                CamposFaltantesParaVenta: null,
                Mensaje: "Clientes procesados exitosamente. No se creó venta porque no se proporcionaron los datos necesarios."));
    }

    private static Resultado<CrearVentaConClienteResponse> CrearRespuestaExito(
        ClienteInfo? contratanteInfo,
        ClienteInfo titularInfo,
        ClienteInfo facturacionInfo,
        VentaDto venta)
    {
        return Resultado<CrearVentaConClienteResponse>.Exito(
            new CrearVentaConClienteResponse(
                Venta: venta,
                ClienteCreado: (contratanteInfo?.ClienteCreado ?? false) || titularInfo.ClienteCreado || facturacionInfo.ClienteCreado,
                ClienteActualizado: false, // Nunca se actualiza
                IdClienteContratante: contratanteInfo?.IdCliente ?? Guid.Empty,
                IdClienteTitular: titularInfo.IdCliente,
                IdIntervinienteFacturacion: facturacionInfo.IdInterviniente,
                CamposFaltantesParaVenta: null,
                Mensaje: "Clientes y venta creados exitosamente"));
    }
}