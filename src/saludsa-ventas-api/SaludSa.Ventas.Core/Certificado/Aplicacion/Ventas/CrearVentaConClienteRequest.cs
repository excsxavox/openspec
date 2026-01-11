using SaludSa.Ventas.Core.Cliente.Aplicacion.Personas;

namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas;

/// <summary>
/// Request para crear/actualizar cliente y opcionalmente una venta
/// Si el cliente existe por cédula, se actualiza con los datos enviados
/// Reutiliza GuardarPersonaCompletaRequest y GuardarVentaCompletaRequest para mantener consistencia
/// </summary>
public record CrearVentaConClienteRequest(
    // Datos del Cliente/Persona (reutiliza DTO existente)
    GuardarPersonaCompletaRequest? ClienteNuevo = null,
    
    // IDs de cliente existente (opcional si se crea nuevo cliente)
    Guid? IdClienteTipoContratanteExistente = null,
    Guid? IdClienteTipoTitularExistente = null,
    Guid? IdPersonaTipoFacturacionExistente = null,
    
    // Datos de la Venta (reutiliza DTO existente, opcional)
    GuardarVentaCompletaRequest? Venta = null);