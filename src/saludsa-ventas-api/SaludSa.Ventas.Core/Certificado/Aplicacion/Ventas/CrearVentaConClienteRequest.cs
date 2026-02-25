using SaludSa.Ventas.Core.Cliente.Aplicacion.Intervinientes;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas;

namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas;

/// <summary>
/// Request para crear venta con contratante o empresa, titular y facturación
/// Si solo se envía idIntervinientes, el cliente ya existe y se usa ese ID
/// (Renombrado de Persona para mejor entendimiento de negocio)
/// TODOS LOS CAMPOS SON OPCIONALES
/// </summary>
public record CrearVentaConClienteRequest(
    // Titular (OPCIONAL - puede ser nuevo o existente por idIntervinientes)
    ClienteIntervinienteRequest? Titular = null,
    
    // Facturación (OPCIONAL - puede ser nuevo o existente por idIntervinientes)
    IntervinienteFacturacionRequest? Facturacion = null,
    
    // Contratante (OPCIONAL - puede ser nuevo o existente por idIntervinientes)
    // Si se envía, crea interviniente + cliente
    ClienteIntervinienteRequest? Contratante = null,
    
    // Empresa (OPCIONAL - puede ser nuevo o existente por idIntervinientes)
    // Si se envía, crea solo interviniente (sin cliente) y se guarda en IdIntervinienteEmpresa
    IntervinienteFacturacionRequest? Empresa = null,
    
    // Datos de la Venta (OPCIONAL - reutiliza DTO existente)
    GuardarVentaCompletaRequest? Venta = null);

/// <summary>
/// Request para cliente con interviniente completo (contratante o titular)
/// Si solo tiene idIntervinientes, el cliente ya existe
/// (Renombrado de Persona para mejor entendimiento de negocio)
/// </summary>
public record ClienteIntervinienteRequest(
    Guid? IdIntervinientes = null, // Si se envía, el cliente ya existe
    GuardarIntervinienteCompletaRequest? IntervinienteCompleto = null, // Si se envía, crear nuevo
    bool PermitirIntervinienteOtraCompania = false); // Si true, permite crear interviniente en esta compañía aunque exista en otra

/// <summary>
/// Request para interviniente de facturación (solo interviniente, sin cliente)
/// Si solo tiene idIntervinientes, el interviniente ya existe
/// (Renombrado de Persona para mejor entendimiento de negocio)
/// </summary>
public record IntervinienteFacturacionRequest(
    Guid? IdIntervinientes = null, // Si se envía, el interviniente ya existe
    GuardarIntervinienteCompletaRequest? IntervinienteCompleto = null); // Si se envía, crear nuevo (sin Cliente)