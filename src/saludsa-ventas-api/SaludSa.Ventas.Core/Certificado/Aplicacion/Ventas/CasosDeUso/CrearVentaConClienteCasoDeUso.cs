using System;
using System.Linq;
using SaludSa.Compartido.Dominio.Resultados;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas.Helpers;
using SaludSa.Ventas.Core.Cliente.Aplicacion.Contactos;
using SaludSa.Ventas.Core.Cliente.Aplicacion.Intervinientes;
using SaludSa.Ventas.Core.Cliente.Dominio.Entidades;
using SaludSa.Ventas.Core.Cliente.Dominio.Repositorios;
using ClienteEntity = SaludSa.Ventas.Core.Cliente.Dominio.Entidades.Cliente;

namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas.CasosDeUso;

/// <summary>
/// Caso de uso para crear venta con contratante, titular y facturación
/// Si ya existe una persona con el mismo número de identificación, usa la existente
/// </summary>
public class CrearVentaConClienteCasoDeUso
{
    private const string ValorPorDefectoNoAplica = "NO_APLICA";
    
    private readonly ProcesadorClienteHelper _procesadorCliente;
    private readonly CreadorVentaCompletaHelper _creadorVentaCompleta;
    private readonly IIntervinienteRepositorio _intervinienteRepositorio;
    private readonly IClienteRepositorio _clienteRepositorio;
    private readonly IContactoRepositorio _contactoRepositorio;

    public CrearVentaConClienteCasoDeUso(
        ProcesadorClienteHelper procesadorCliente,
        CreadorVentaCompletaHelper creadorVentaCompleta,
        IIntervinienteRepositorio intervinienteRepositorio,
        IClienteRepositorio clienteRepositorio,
        IContactoRepositorio contactoRepositorio)
    {
        _procesadorCliente = procesadorCliente ?? throw new ArgumentNullException(nameof(procesadorCliente));
        _creadorVentaCompleta = creadorVentaCompleta ?? throw new ArgumentNullException(nameof(creadorVentaCompleta));
        _intervinienteRepositorio = intervinienteRepositorio ?? throw new ArgumentNullException(nameof(intervinienteRepositorio));
        _clienteRepositorio = clienteRepositorio ?? throw new ArgumentNullException(nameof(clienteRepositorio));
        _contactoRepositorio = contactoRepositorio ?? throw new ArgumentNullException(nameof(contactoRepositorio));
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

    private async Task<Resultado<(ClienteInfo Contratante, ClienteInfo Titular, ClienteInfo Facturacion)>> ProcesarClientesAsync(
        CrearVentaConClienteRequest request,
        Guid idCompania,
        string usuarioAuditoria,
        CancellationToken cancellationToken)
    {
        // 1. Procesar CONTRATANTE (crea interviniente + cliente)
        var contratante = await ProcesarYGuardarClienteAsync(
            request.Contratante, TipoCliente.Contratante, idCompania, usuarioAuditoria, cancellationToken);
        if (contratante.EsFallido)
            return Resultado<(ClienteInfo, ClienteInfo, ClienteInfo)>.Fallo(contratante.Errores);

        var contratanteInfo = contratante.Valor!;

        // 2. Procesar TITULAR (solo crea interviniente, NO cliente)
        // Si titular es la misma persona que contratante, reutilizar el interviniente del contratante
        var titular = await ProcesarTitularAsync(
            request.Titular, contratanteInfo, idCompania, usuarioAuditoria, cancellationToken);
        if (titular.EsFallido)
            return Resultado<(ClienteInfo, ClienteInfo, ClienteInfo)>.Fallo(titular.Errores);

        // 3. Procesar FACTURACIÓN (solo crea interviniente, NO cliente)
        // Si facturación es la misma persona que contratante, reutilizar el interviniente del contratante
        var facturacion = await ProcesarFacturacionAsync(
            request.Facturacion, contratanteInfo, idCompania, usuarioAuditoria, cancellationToken);
        if (facturacion.EsFallido)
            return Resultado<(ClienteInfo, ClienteInfo, ClienteInfo)>.Fallo(facturacion.Errores);

        return Resultado<(ClienteInfo, ClienteInfo, ClienteInfo)>.Exito(
            (contratanteInfo, titular.Valor!, facturacion.Valor!));
    }

    /// <summary>
    /// Procesa el titular: solo crea interviniente (sin cliente)
    /// Si es la misma persona que el contratante, reutiliza el interviniente del contratante
    /// </summary>
    private async Task<Resultado<ClienteInfo>> ProcesarTitularAsync(
        ClienteIntervinienteRequest titularRequest,
        ClienteInfo contratanteInfo,
        Guid idCompania,
        string usuarioAuditoria,
        CancellationToken cancellationToken)
    {
        // Si se envía IdIntervinientes y es el mismo que el contratante, reutilizar
        if (titularRequest.IdIntervinientes.HasValue && 
            titularRequest.IdIntervinientes.Value == contratanteInfo.IdInterviniente &&
            contratanteInfo.IdInterviniente != Guid.Empty)
        {
            // Es la misma persona, usar el interviniente y cliente del contratante
            return Resultado<ClienteInfo>.Exito(new ClienteInfo
            {
                IdCliente = contratanteInfo.IdCliente, // Usar el cliente del contratante
                IdInterviniente = contratanteInfo.IdInterviniente,
                ClienteCreado = false,
                EsActualizacion = false,
                IntervinienteExistente = contratanteInfo.IntervinienteExistente,
                Tipo = TipoCliente.Titular
            });
        }

        // Si se envía IntervinienteCompleto, verificar si es la misma persona que el contratante
        if (titularRequest.IntervinienteCompleto != null)
        {
            var numeroIdentificacionTitular = titularRequest.IntervinienteCompleto.NumeroIdentificacion?.Trim();
            
            // Verificar si es la misma persona que el contratante (por número de identificación)
            if (!string.IsNullOrWhiteSpace(numeroIdentificacionTitular) &&
                contratanteInfo.IntervinienteExistente != null &&
                !string.IsNullOrWhiteSpace(contratanteInfo.IntervinienteExistente.NumeroIdentificacion))
            {
                if (numeroIdentificacionTitular == contratanteInfo.IntervinienteExistente.NumeroIdentificacion.Trim())
                {
                    // Es la misma persona, usar el interviniente y cliente del contratante
                    return Resultado<ClienteInfo>.Exito(new ClienteInfo
                    {
                        IdCliente = contratanteInfo.IdCliente, // Usar el cliente del contratante
                        IdInterviniente = contratanteInfo.IdInterviniente,
                        ClienteCreado = false,
                        EsActualizacion = false,
                        IntervinienteExistente = contratanteInfo.IntervinienteExistente,
                        Tipo = TipoCliente.Titular
                    });
                }
            }

            // Es persona diferente, procesar normalmente (solo interviniente, sin cliente)
            var resultado = await _procesadorCliente.ProcesarClienteAsync(
                titularRequest, TipoCliente.Titular, idCompania, cancellationToken);

            if (resultado.EsFallido)
                return Resultado<ClienteInfo>.Fallo(resultado.Errores);

            var titularInfo = resultado.Valor!;

            // Verificar nuevamente después de procesar, por si el interviniente creado es el mismo que el contratante
            if (titularInfo.IntervinienteExistente != null && 
                contratanteInfo.IntervinienteExistente != null &&
                titularInfo.IntervinienteExistente.IdIntervinientes == contratanteInfo.IntervinienteExistente.IdIntervinientes)
            {
                // Es el mismo interviniente, usar el cliente del contratante
                return Resultado<ClienteInfo>.Exito(new ClienteInfo
                {
                    IdCliente = contratanteInfo.IdCliente, // Usar el cliente del contratante
                    IdInterviniente = contratanteInfo.IdInterviniente,
                    ClienteCreado = false,
                    EsActualizacion = false,
                    IntervinienteExistente = contratanteInfo.IntervinienteExistente,
                    Tipo = TipoCliente.Titular
                });
            }

            // Si el titular es diferente del contratante, crear también su cliente
            // Si es el mismo interviniente, solo usar el del contratante
            if (titularInfo.IdInterviniente == contratanteInfo.IdInterviniente &&
                contratanteInfo.IdInterviniente != Guid.Empty)
            {
                // Es el mismo interviniente, usar el cliente del contratante
                return Resultado<ClienteInfo>.Exito(new ClienteInfo
                {
                    IdCliente = contratanteInfo.IdCliente, // Usar el cliente del contratante
                    IdInterviniente = contratanteInfo.IdInterviniente,
                    ClienteCreado = false,
                    EsActualizacion = false,
                    IntervinienteExistente = contratanteInfo.IntervinienteExistente,
                    Tipo = TipoCliente.Titular
                });
            }

            // Es persona diferente, crear interviniente Y cliente para el titular
            var resultadoGuardarTitular = await GuardarClienteAsync(
                titularRequest.IntervinienteCompleto,
                titularInfo,
                idCompania,
                usuarioAuditoria,
                cancellationToken);

            if (resultadoGuardarTitular.EsFallido)
                return Resultado<ClienteInfo>.Fallo(resultadoGuardarTitular.Errores);

            titularInfo = resultadoGuardarTitular.Valor!;

            return Resultado<ClienteInfo>.Exito(titularInfo);
        }

        // Si solo viene IdIntervinientes, procesar normalmente
        var resultadoPorId = await _procesadorCliente.ProcesarClienteAsync(
            titularRequest, TipoCliente.Titular, idCompania, cancellationToken);

        if (resultadoPorId.EsFallido)
            return Resultado<ClienteInfo>.Fallo(resultadoPorId.Errores);

        var titularInfoPorId = resultadoPorId.Valor!;

        // Verificar si es el mismo interviniente que el contratante
        if (titularInfoPorId.IdInterviniente == contratanteInfo.IdInterviniente &&
            contratanteInfo.IdInterviniente != Guid.Empty)
        {
            // Es el mismo interviniente, usar el cliente del contratante
            return Resultado<ClienteInfo>.Exito(new ClienteInfo
            {
                IdCliente = contratanteInfo.IdCliente, // Usar el cliente del contratante
                IdInterviniente = contratanteInfo.IdInterviniente,
                ClienteCreado = false,
                EsActualizacion = false,
                IntervinienteExistente = contratanteInfo.IntervinienteExistente,
                Tipo = TipoCliente.Titular
            });
        }

        // Es interviniente diferente, verificar si tiene cliente asociado
        // Si no tiene cliente, crear uno para el titular
        if (titularInfoPorId.IdCliente == Guid.Empty && titularInfoPorId.IntervinienteExistente != null)
        {
            // Buscar si ya existe un cliente para este interviniente
            var clienteExistente = await _clienteRepositorio.ObtenerPorIdIntervinienteAsync(
                titularInfoPorId.IntervinienteExistente.IdIntervinientes, cancellationToken);

            if (clienteExistente != null)
            {
                titularInfoPorId = new ClienteInfo
                {
                    IdCliente = clienteExistente.IdClientes,
                    IdInterviniente = titularInfoPorId.IdInterviniente,
                    ClienteCreado = false,
                    EsActualizacion = false,
                    IntervinienteExistente = titularInfoPorId.IntervinienteExistente,
                    Tipo = TipoCliente.Titular
                };
            }
            else if (titularRequest.IntervinienteCompleto != null)
            {
                // Crear cliente para el titular
                var resultadoGuardarClienteTitular = await GuardarClienteAsync(
                    titularRequest.IntervinienteCompleto,
                    titularInfoPorId,
                    idCompania,
                    usuarioAuditoria,
                    cancellationToken);

                if (resultadoGuardarClienteTitular.EsFallido)
                    return Resultado<ClienteInfo>.Fallo(resultadoGuardarClienteTitular.Errores);

                titularInfoPorId = resultadoGuardarClienteTitular.Valor!;
            }
        }

        return Resultado<ClienteInfo>.Exito(titularInfoPorId);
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

        // Solo el CONTRATANTE crea cliente en la tabla Clientes
        // Titular solo crea interviniente (sin cliente)
        if (tipoCliente == TipoCliente.Contratante && clienteRequest.IntervinienteCompleto != null && clienteInfo.ClienteCreado)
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
        ClienteInfo contratanteInfo,
        Guid idCompania,
        string usuarioAuditoria,
        CancellationToken cancellationToken)
    {
        // Si se envía IdIntervinientes y es el mismo que el contratante, reutilizar
        if (facturacionRequest.IdIntervinientes.HasValue && 
            facturacionRequest.IdIntervinientes.Value == contratanteInfo.IdInterviniente &&
            contratanteInfo.IdInterviniente != Guid.Empty)
        {
            // Es la misma persona, usar el interviniente y cliente del contratante
            return Resultado<ClienteInfo>.Exito(new ClienteInfo
            {
                IdCliente = contratanteInfo.IdCliente, // Usar el cliente del contratante
                IdInterviniente = contratanteInfo.IdInterviniente,
                ClienteCreado = false,
                EsActualizacion = false,
                IntervinienteExistente = contratanteInfo.IntervinienteExistente,
                Tipo = TipoCliente.Facturacion
            });
        }

        // Si se envía IntervinienteCompleto, verificar si es la misma persona que el contratante
        if (facturacionRequest.IntervinienteCompleto != null)
        {
            var numeroIdentificacionFacturacion = facturacionRequest.IntervinienteCompleto.NumeroIdentificacion?.Trim();
            var razonSocialFacturacion = facturacionRequest.IntervinienteCompleto.RazonSocial?.Trim();
            var nombresFacturacion = facturacionRequest.IntervinienteCompleto.Nombres?.Trim();
            var apellidosFacturacion = facturacionRequest.IntervinienteCompleto.Apellidos?.Trim();
            
            // Verificar si es la misma persona que el contratante
            bool esMismaPersona = false;
            
            if (contratanteInfo.IntervinienteExistente != null)
            {
                // Verificar por número de identificación si ambos lo tienen
                if (!string.IsNullOrWhiteSpace(numeroIdentificacionFacturacion) &&
                    !string.IsNullOrWhiteSpace(contratanteInfo.IntervinienteExistente.NumeroIdentificacion))
                {
                    if (numeroIdentificacionFacturacion == contratanteInfo.IntervinienteExistente.NumeroIdentificacion.Trim())
                    {
                        esMismaPersona = true;
                    }
                }
                // Si no hay número de identificación, verificar por nombre/razón social
                else if (string.IsNullOrWhiteSpace(numeroIdentificacionFacturacion) &&
                         string.IsNullOrWhiteSpace(contratanteInfo.IntervinienteExistente.NumeroIdentificacion))
                {
                    // Verificar por razón social (empresa)
                    if (!string.IsNullOrWhiteSpace(razonSocialFacturacion) &&
                        !string.IsNullOrWhiteSpace(contratanteInfo.IntervinienteExistente.RazonSocial))
                    {
                        if (razonSocialFacturacion.Equals(contratanteInfo.IntervinienteExistente.RazonSocial.Trim(), StringComparison.OrdinalIgnoreCase))
                        {
                            esMismaPersona = true;
                        }
                    }
                    // Verificar por nombres y apellidos (persona natural)
                    else if (!string.IsNullOrWhiteSpace(nombresFacturacion) &&
                             !string.IsNullOrWhiteSpace(apellidosFacturacion) &&
                             !string.IsNullOrWhiteSpace(contratanteInfo.IntervinienteExistente.Nombres) &&
                             !string.IsNullOrWhiteSpace(contratanteInfo.IntervinienteExistente.Apellidos))
                    {
                        if (nombresFacturacion.Equals(contratanteInfo.IntervinienteExistente.Nombres.Trim(), StringComparison.OrdinalIgnoreCase) &&
                            apellidosFacturacion.Equals(contratanteInfo.IntervinienteExistente.Apellidos.Trim(), StringComparison.OrdinalIgnoreCase))
                        {
                            esMismaPersona = true;
                        }
                    }
                }
            }
            
            if (esMismaPersona)
            {
                // Es la misma persona, usar el interviniente y cliente del contratante
                return Resultado<ClienteInfo>.Exito(new ClienteInfo
                {
                    IdCliente = contratanteInfo.IdCliente, // Usar el cliente del contratante
                    IdInterviniente = contratanteInfo.IdInterviniente,
                    ClienteCreado = false,
                    EsActualizacion = false,
                    IntervinienteExistente = contratanteInfo.IntervinienteExistente,
                    Tipo = TipoCliente.Facturacion
                });
            }

            // Es persona diferente, procesar normalmente (crear interviniente y cliente)
            var resultado = await _procesadorCliente.ProcesarIntervinienteFacturacionAsync(
                facturacionRequest, idCompania, cancellationToken);

            if (resultado.EsFallido)
                return Resultado<ClienteInfo>.Fallo(resultado.Errores);

            var facturacionInfo = resultado.Valor!;

            // Verificar nuevamente después de procesar, por si el interviniente creado es el mismo que el contratante
            if (facturacionInfo.IntervinienteExistente != null && 
                contratanteInfo.IntervinienteExistente != null &&
                facturacionInfo.IntervinienteExistente.IdIntervinientes == contratanteInfo.IntervinienteExistente.IdIntervinientes)
            {
                // Es el mismo interviniente, usar el cliente del contratante
                return Resultado<ClienteInfo>.Exito(new ClienteInfo
                {
                    IdCliente = contratanteInfo.IdCliente, // Usar el cliente del contratante
                    IdInterviniente = contratanteInfo.IdInterviniente,
                    ClienteCreado = false,
                    EsActualizacion = false,
                    IntervinienteExistente = contratanteInfo.IntervinienteExistente,
                    Tipo = TipoCliente.Facturacion
                });
            }

            // Crear interviniente y cliente para el facturador (es persona diferente)
            if (facturacionRequest.IntervinienteCompleto != null)
            {
                // Convertir IntervinienteFacturacionRequest a ClienteIntervinienteRequest para crear cliente
                var clienteRequest = new ClienteIntervinienteRequest(
                    IdIntervinientes: null,
                    IntervinienteCompleto: facturacionRequest.IntervinienteCompleto);

                // Crear cliente para el facturador
                var resultadoGuardarCliente = await GuardarClienteAsync(
                    facturacionRequest.IntervinienteCompleto,
                    facturacionInfo,
                    idCompania,
                    usuarioAuditoria,
                    cancellationToken);

                if (resultadoGuardarCliente.EsFallido)
                    return Resultado<ClienteInfo>.Fallo(resultadoGuardarCliente.Errores);

                facturacionInfo = resultadoGuardarCliente.Valor!;

                // Verificar una última vez si el interviniente creado es el mismo que el contratante
                if (facturacionInfo.IdInterviniente == contratanteInfo.IdInterviniente &&
                    contratanteInfo.IdInterviniente != Guid.Empty)
                {
                    // Es el mismo interviniente, usar el cliente del contratante
                    return Resultado<ClienteInfo>.Exito(new ClienteInfo
                    {
                        IdCliente = contratanteInfo.IdCliente, // Usar el cliente del contratante
                        IdInterviniente = contratanteInfo.IdInterviniente,
                        ClienteCreado = false,
                        EsActualizacion = false,
                        IntervinienteExistente = contratanteInfo.IntervinienteExistente,
                        Tipo = TipoCliente.Facturacion
                    });
                }
            }

            return Resultado<ClienteInfo>.Exito(facturacionInfo);
        }

        // Si solo viene IdIntervinientes, procesar normalmente
        var resultadoPorId = await _procesadorCliente.ProcesarIntervinienteFacturacionAsync(
            facturacionRequest, idCompania, cancellationToken);

        if (resultadoPorId.EsFallido)
            return Resultado<ClienteInfo>.Fallo(resultadoPorId.Errores);

        var facturacionInfoPorId = resultadoPorId.Valor!;

        // Verificar si es el mismo interviniente que el contratante
        if (facturacionInfoPorId.IdInterviniente == contratanteInfo.IdInterviniente &&
            contratanteInfo.IdInterviniente != Guid.Empty)
        {
            // Es el mismo interviniente, usar el cliente del contratante
            return Resultado<ClienteInfo>.Exito(new ClienteInfo
            {
                IdCliente = contratanteInfo.IdCliente, // Usar el cliente del contratante
                IdInterviniente = contratanteInfo.IdInterviniente,
                ClienteCreado = false,
                EsActualizacion = false,
                IntervinienteExistente = contratanteInfo.IntervinienteExistente,
                Tipo = TipoCliente.Facturacion
            });
        }

        // Es interviniente diferente, verificar si tiene cliente asociado
        // Si no tiene cliente, crear uno para el facturador
        if (facturacionInfoPorId.IdCliente == Guid.Empty && facturacionInfoPorId.IntervinienteExistente != null)
        {
            // Buscar si ya existe un cliente para este interviniente
            var clienteExistente = await _clienteRepositorio.ObtenerPorIdIntervinienteAsync(
                facturacionInfoPorId.IntervinienteExistente.IdIntervinientes, cancellationToken);

            if (clienteExistente != null)
            {
                facturacionInfoPorId = new ClienteInfo
                {
                    IdCliente = clienteExistente.IdClientes,
                    IdInterviniente = facturacionInfoPorId.IdInterviniente,
                    ClienteCreado = false,
                    EsActualizacion = false,
                    IntervinienteExistente = facturacionInfoPorId.IntervinienteExistente,
                    Tipo = TipoCliente.Facturacion
                };
            }
            else if (facturacionRequest.IntervinienteCompleto != null)
            {
                // Crear cliente para el facturador
                var resultadoGuardarClienteFacturacion = await GuardarClienteAsync(
                    facturacionRequest.IntervinienteCompleto,
                    facturacionInfoPorId,
                    idCompania,
                    usuarioAuditoria,
                    cancellationToken);

                if (resultadoGuardarClienteFacturacion.EsFallido)
                    return Resultado<ClienteInfo>.Fallo(resultadoGuardarClienteFacturacion.Errores);

                facturacionInfoPorId = resultadoGuardarClienteFacturacion.Valor!;
            }
        }

        return Resultado<ClienteInfo>.Exito(facturacionInfoPorId);
    }

    private async Task<Resultado<CrearVentaConClienteResponse>> ProcesarVentaSiExisteAsync(
        CrearVentaConClienteRequest request,
        (ClienteInfo Contratante, ClienteInfo Titular, ClienteInfo Facturacion) clientesInfo,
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
        var ventaRequest = CrearVentaRequestConIds(request.Venta, clientesInfo, idCompania);
        var resultadoVenta = await _creadorVentaCompleta.CrearVentaCompletaAsync(
            ventaRequest, clientesInfo.Contratante, idCompania, usuarioAuditoria, cancellationToken);

        if (resultadoVenta.EsFallido)
        {
            return Resultado<CrearVentaConClienteResponse>.Fallo(
                $"Clientes procesados exitosamente, pero error al crear venta: {string.Join(", ", resultadoVenta.Errores)}");
        }

        return CrearRespuestaExito(
            clientesInfo.Contratante, clientesInfo.Titular, clientesInfo.Facturacion, resultadoVenta.Valor!);
    }

    private static GuardarVentaCompletaRequest CrearVentaRequestConIds(
        GuardarVentaCompletaRequest ventaRequest,
        (ClienteInfo Contratante, ClienteInfo Titular, ClienteInfo Facturacion) clientesInfo,
        Guid idCompania)
    {
        // Determinar el IdCliente del titular:
        // - Si titular es la misma persona que contratante (mismo IdInterviniente), usar el mismo IdCliente
        // - Si titular es diferente (tiene su propio IdInterviniente), usar su propio IdCliente
        Guid idClienteTitular;
        if (clientesInfo.Titular.IdInterviniente == clientesInfo.Contratante.IdInterviniente &&
            clientesInfo.Contratante.IdInterviniente != Guid.Empty)
        {
            // Es la misma persona, usar el cliente del contratante
            idClienteTitular = clientesInfo.Contratante.IdCliente;
        }
        else if (clientesInfo.Titular.IdCliente != Guid.Empty)
        {
            // Es persona diferente y tiene su propio cliente
            idClienteTitular = clientesInfo.Titular.IdCliente;
        }
        else
        {
            // Fallback: usar el del contratante si titular no tiene cliente
            idClienteTitular = clientesInfo.Contratante.IdCliente;
        }

        // Si la facturación es la misma que el contratante (mismo IdInterviniente), usar el mismo IdInterviniente
        Guid idIntervinienteFacturacion;
        if (clientesInfo.Facturacion.IdInterviniente == clientesInfo.Contratante.IdInterviniente &&
            clientesInfo.Contratante.IdInterviniente != Guid.Empty)
        {
            // Facturación es la misma que contratante, usar el mismo IdInterviniente
            idIntervinienteFacturacion = clientesInfo.Contratante.IdInterviniente;
        }
        else if (clientesInfo.Facturacion.IdInterviniente != Guid.Empty)
        {
            // Facturación tiene su propio interviniente
            idIntervinienteFacturacion = clientesInfo.Facturacion.IdInterviniente;
        }
        else
        {
            // Fallback: usar el del contratante si facturación no tiene interviniente
            idIntervinienteFacturacion = clientesInfo.Contratante.IdInterviniente;
        }

        // Validar que los IDs requeridos no sean Guid.Empty
        if (clientesInfo.Contratante.IdCliente == Guid.Empty)
        {
            throw new InvalidOperationException(
                $"No se puede crear la venta porque el ID del cliente contratante es Guid.Empty. " +
                $"IdInterviniente: {clientesInfo.Contratante.IdInterviniente}");
        }

        if (idClienteTitular == Guid.Empty)
        {
            throw new InvalidOperationException(
                $"No se puede crear la venta porque el ID del cliente titular es Guid.Empty. " +
                $"IdInterviniente: {clientesInfo.Titular.IdInterviniente}, " +
                $"IdIntervinienteContratante: {clientesInfo.Contratante.IdInterviniente}");
        }

        if (idIntervinienteFacturacion == Guid.Empty)
        {
            throw new InvalidOperationException(
                $"No se puede crear la venta porque el ID del interviniente de facturación es Guid.Empty. " +
                $"IdIntervinienteContratante: {clientesInfo.Contratante.IdInterviniente}");
        }

        return new GuardarVentaCompletaRequest(
            IdVentas: ventaRequest.IdVentas,
            IdCompania: idCompania,
            IdVentasPadre: ventaRequest.IdVentasPadre,
            IdClienteTipoContratante: clientesInfo.Contratante.IdCliente,
            IdClienteTipoTitular: idClienteTitular,
            IdIntervinienteTipoFacturacion: idIntervinienteFacturacion,
            IdGrupoProducto: ventaRequest.IdGrupoProducto,
            IdProducto: ventaRequest.IdProducto,
            IdPlan: ventaRequest.IdPlan,
            IdCatPeriodicidadPago: ventaRequest.IdCatPeriodicidadPago,
            Monto: ventaRequest.Monto,
            IdCatFormaPago: ventaRequest.IdCatFormaPago,
            IdCatEtapa: ventaRequest.IdCatEtapa,
            IdCatEstado: ventaRequest.IdCatEstado,
            IdCatTipoVenta: ventaRequest.IdCatTipoVenta,
            IdVendedor: ventaRequest.IdVendedor,
            IdJerarquiaZona: ventaRequest.IdJerarquiaZona,
            IdLugar: ventaRequest.IdLugar,
            MetodosPago: ventaRequest.MetodosPago,
            Documentos: ventaRequest.Documentos,
            Inmuebles: ventaRequest.Inmuebles);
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
            return intervinienteExistente;
        }

        // Proporcionar valores por defecto para campos requeridos por la entidad de dominio
        var requestConValoresPorDefecto = request;
        
        // Si faltan campos requeridos, usar valores por defecto
        if (string.IsNullOrWhiteSpace(request.IdCatTipoIdentificacion))
        {
            requestConValoresPorDefecto = request with { IdCatTipoIdentificacion = "CEDULA" };
        }
        
        // Si no hay número de identificación ni razón social, usar razón social por defecto
        // Esto evita problemas con la validación de dominio que requiere al menos uno de los dos
        if (string.IsNullOrWhiteSpace(request.NumeroIdentificacion) && string.IsNullOrWhiteSpace(request.RazonSocial))
        {
            requestConValoresPorDefecto = requestConValoresPorDefecto with 
            { 
                NumeroIdentificacion = null,
                RazonSocial = "SIN RAZON SOCIAL"
            };
        }
        
        // Si es persona natural y faltan nombres/apellidos, usar valores por defecto
        if (string.IsNullOrWhiteSpace(requestConValoresPorDefecto.RazonSocial))
        {
            if (string.IsNullOrWhiteSpace(requestConValoresPorDefecto.Nombres))
            {
                requestConValoresPorDefecto = requestConValoresPorDefecto with { Nombres = "SIN NOMBRE" };
            }
            if (string.IsNullOrWhiteSpace(requestConValoresPorDefecto.Apellidos))
            {
                requestConValoresPorDefecto = requestConValoresPorDefecto with { Apellidos = "SIN APELLIDO" };
            }
        }
        
        // Si faltan provincia o ciudad, usar valores por defecto
        if (string.IsNullOrWhiteSpace(requestConValoresPorDefecto.IdCatProvincia))
        {
            requestConValoresPorDefecto = requestConValoresPorDefecto with { IdCatProvincia = ValorPorDefectoNoAplica };
        }
        if (string.IsNullOrWhiteSpace(requestConValoresPorDefecto.IdCatCiudad))
        {
            requestConValoresPorDefecto = requestConValoresPorDefecto with { IdCatCiudad = ValorPorDefectoNoAplica };
        }

        // Validar existencia por número de identificación DESPUÉS de asignar valores por defecto
        // Solo buscar si hay un número de identificación válido (no vacío ni null)
        if (!string.IsNullOrWhiteSpace(requestConValoresPorDefecto.NumeroIdentificacion))
        {
            var intervinientePorIdentificacion = await _intervinienteRepositorio.ObtenerPorNumeroIdentificacionAsync(
                requestConValoresPorDefecto.NumeroIdentificacion, cancellationToken);

            if (intervinientePorIdentificacion != null && intervinientePorIdentificacion.Activo &&
                intervinientePorIdentificacion.IdCompania == idCompania)
            {
                return intervinientePorIdentificacion;
            }
        }
        else
        {
            // Si no hay número de identificación, buscar por razón social e IdCompania
            // para evitar violar el índice único (IdCompania, NumeroIdentificacion) cuando NumeroIdentificacion es NULL
            if (!string.IsNullOrWhiteSpace(requestConValoresPorDefecto.RazonSocial))
            {
                var filtros = new ConsultarIntervinientesFiltros(
                    IdCompania: idCompania);
                
                var intervinientes = await _intervinienteRepositorio.ConsultarTodosAsync(filtros, cancellationToken);
                
                // Buscar por razón social (comparación case-insensitive)
                var intervinientePorRazonSocial = intervinientes
                    .FirstOrDefault(i => 
                        i.NumeroIdentificacion == null &&
                        !string.IsNullOrWhiteSpace(i.RazonSocial) &&
                        i.RazonSocial.Trim().Equals(requestConValoresPorDefecto.RazonSocial.Trim(), StringComparison.OrdinalIgnoreCase));

                if (intervinientePorRazonSocial != null && intervinientePorRazonSocial.Activo)
                {
                    return intervinientePorRazonSocial;
                }
            }
        }

        var nuevoInterviniente = ConstructorEntidadesHelper.ConstruirInterviniente(
            requestConValoresPorDefecto, idCompania, null, usuarioAuditoria);
        return await _intervinienteRepositorio.CrearAsync(nuevoInterviniente, cancellationToken);
    }

    private async Task<ClienteEntity?> ObtenerOCrearClienteAsync(
        GuardarIntervinienteCompletaRequest request,
        Guid idInterviniente,
        ClienteEntity? clienteExistente,
        string usuarioAuditoria,
        CancellationToken cancellationToken)
    {
        // Si ya existe un cliente, retornarlo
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
            var clienteCreado = await _clienteRepositorio.CrearAsync(nuevoCliente, cancellationToken);
            
            return clienteCreado;
        }
        catch
        {
            // Si falla la creación, retornar null y dejar que se maneje en el método llamador
            // El método GuardarClienteAsync intentará crear uno básico si es necesario
            return null;
        }
    }

    private async Task<Resultado<ClienteInfo>?> ProcesarContactosAsync(
        List<ContactoCompletoRequest> contactos,
        ClienteEntity cliente,
        string usuarioAuditoria,
        CancellationToken cancellationToken)
    {
        foreach (var contactoRequest in contactos)
        {
            var validacionContacto = ValidarContacto(contactoRequest);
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
        var configuracion = new Contacto.ContactoConfiguracion
        {
            IdCatTipoContacto = contactoRequest.IdCatTipoContacto,
            Identificacion = contactoRequest.Identificacion,
            Nombres = contactoRequest.Nombres,
            Apellidos = contactoRequest.Apellidos,
            Correo = contactoRequest.Correo,
            Telefonos = contactoRequest.Telefonos,
            Telefono2 = contactoRequest.Telefono2,
            Telefono3 = contactoRequest.Telefono3
        };
        
        var contacto = new Contacto(cliente.IdClientes, configuracion, usuarioAuditoria);

        await _contactoRepositorio.CrearAsync(contacto, cancellationToken);
    }

    private async Task<Resultado<ClienteInfo>?> ActualizarContactoAsync(
        ContactoCompletoRequest contactoRequest,
        ClienteEntity cliente,
        string usuarioAuditoria,
        CancellationToken cancellationToken)
    {
        var contacto = await _contactoRepositorio.ObtenerPorIdConTrackingAsync(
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
            Telefonos = contactoRequest.Telefonos,
            Telefono2 = contactoRequest.Telefono2,
            Telefono3 = contactoRequest.Telefono3
        };

        contacto.Actualizar(configuracion, usuarioAuditoria);

        await _contactoRepositorio.ActualizarAsync(contacto, cancellationToken);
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

        var clienteExistente = await _clienteRepositorio.ObtenerPorIdIntervinienteAsync(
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
                            FechaNacimiento: null,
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
                    cliente = await _clienteRepositorio.CrearAsync(nuevoCliente, cancellationToken);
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
                            FechaNacimiento: null,
                            IdCatOcupacion: string.Empty,
                            IdCatProvinciaResidencia: ValorPorDefectoNoAplica,
                            IdCatCiudadResidencia: ValorPorDefectoNoAplica,
                            NombreEmpresaTrabajo: null,
                            IdCatProvinciaTrabajo: null,
                            IdCatCiudadTrabajo: null,
                            TelefonoTrabajo: null,
                            Contactos: null)
                    };
                    cliente = await _clienteRepositorio.CrearAsync(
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
    private static string? ValidarContacto(ContactoCompletoRequest request)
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

    private async Task<Resultado<ClienteInfo>> GuardarIntervinienteAsync(
        GuardarIntervinienteCompletaRequest request,
        ClienteInfo intervinienteInfo,
        Guid idCompania,
        string usuarioAuditoria,
        CancellationToken cancellationToken)
    {
        // Validaciones de campos obligatorios eliminadas - solo se validan existencias
        // Si viene Cliente en facturación, simplemente se ignora (facturación solo usa interviniente)

        // Obtener o crear interviniente (solo crear, no actualizar)
        var interviniente = intervinienteInfo.IntervinienteExistente;
        if (interviniente == null)
        {
            // Verificación adicional: buscar por número de identificación y compañía antes de crear
            if (!string.IsNullOrWhiteSpace(request.NumeroIdentificacion))
            {
                var intervinienteExistente = await _intervinienteRepositorio.ObtenerPorNumeroIdentificacionAsync(
                    request.NumeroIdentificacion, cancellationToken);

                if (intervinienteExistente != null && intervinienteExistente.Activo && intervinienteExistente.IdCompania == idCompania)
                {
                    // El interviniente ya existe, usar el existente
                    interviniente = intervinienteExistente;
                }
            }

            // Solo crear si realmente no existe
            if (interviniente == null)
            {
                interviniente = ConstructorEntidadesHelper.ConstruirInterviniente(
                    request, idCompania, null, usuarioAuditoria);
                interviniente = await _intervinienteRepositorio.CrearAsync(interviniente, cancellationToken);
            }
        }
        // Si interviniente existe, no actualizar, solo usar el existente

        return Resultado<ClienteInfo>.Exito(new ClienteInfo
        {
            IdCliente = Guid.Empty, // Facturación no tiene cliente
            IdInterviniente = interviniente.IdIntervinientes,
            ClienteCreado = intervinienteInfo.ClienteCreado,
            EsActualizacion = false, // Nunca se actualiza, solo se crea o usa existente
            IntervinienteExistente = interviniente,
            Tipo = TipoCliente.Facturacion
        });
    }

    private static Resultado<CrearVentaConClienteResponse> CrearRespuestaSoloClientes(
        ClienteInfo contratanteInfo,
        ClienteInfo titularInfo,
        ClienteInfo facturacionInfo)
    {
        return Resultado<CrearVentaConClienteResponse>.Exito(
            new CrearVentaConClienteResponse(
                Venta: null,
                ClienteCreado: contratanteInfo.ClienteCreado || titularInfo.ClienteCreado || facturacionInfo.ClienteCreado,
                ClienteActualizado: false, // Nunca se actualiza
                IdClienteContratante: contratanteInfo.IdCliente,
                IdClienteTitular: titularInfo.IdCliente,
                IdIntervinienteFacturacion: facturacionInfo.IdInterviniente,
                CamposFaltantesParaVenta: null,
                Mensaje: "Clientes procesados exitosamente. No se creó venta porque no se proporcionaron los datos necesarios."));
    }

    private static Resultado<CrearVentaConClienteResponse> CrearRespuestaConCamposFaltantes(
        ClienteInfo contratanteInfo,
        ClienteInfo titularInfo,
        ClienteInfo facturacionInfo,
        List<string> camposFaltantes)
    {
        var mensaje = $"Clientes procesados exitosamente. Para crear la venta, faltan los siguientes campos obligatorios: {string.Join(", ", camposFaltantes)}";

        return Resultado<CrearVentaConClienteResponse>.Exito(
            new CrearVentaConClienteResponse(
                Venta: null,
                ClienteCreado: contratanteInfo.ClienteCreado || titularInfo.ClienteCreado || facturacionInfo.ClienteCreado,
                ClienteActualizado: false, // Nunca se actualiza
                IdClienteContratante: contratanteInfo.IdCliente,
                IdClienteTitular: titularInfo.IdCliente,
                IdIntervinienteFacturacion: facturacionInfo.IdInterviniente,
                CamposFaltantesParaVenta: camposFaltantes,
                Mensaje: mensaje));
    }

    private static Resultado<CrearVentaConClienteResponse> CrearRespuestaExito(
        ClienteInfo contratanteInfo,
        ClienteInfo titularInfo,
        ClienteInfo facturacionInfo,
        VentaDto venta)
    {
        return Resultado<CrearVentaConClienteResponse>.Exito(
            new CrearVentaConClienteResponse(
                Venta: venta,
                ClienteCreado: contratanteInfo.ClienteCreado || titularInfo.ClienteCreado || facturacionInfo.ClienteCreado,
                ClienteActualizado: false, // Nunca se actualiza
                IdClienteContratante: contratanteInfo.IdCliente,
                IdClienteTitular: titularInfo.IdCliente,
                IdIntervinienteFacturacion: facturacionInfo.IdInterviniente,
                CamposFaltantesParaVenta: null,
                Mensaje: "Clientes y venta creados exitosamente"));
    }
}