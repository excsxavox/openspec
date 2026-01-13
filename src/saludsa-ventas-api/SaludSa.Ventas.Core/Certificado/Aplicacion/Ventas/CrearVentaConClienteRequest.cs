using SaludSa.Ventas.Core.Cliente.Aplicacion.Personas;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas;

namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas;

/// <summary>
/// Request para crear venta con contratante, titular y facturación
/// Si solo se envía idPersonas, el cliente ya existe y se usa ese ID
/// </summary>
public record CrearVentaConClienteRequest(
    // Contratante (OBLIGATORIO - puede ser nuevo o existente por idPersonas)
    ClientePersonaRequest Contratante,
    
    // Titular (OBLIGATORIO - puede ser nuevo o existente por idPersonas)
    ClientePersonaRequest Titular,
    
    // Facturación (OBLIGATORIO - puede ser nuevo o existente por idPersonas)
    PersonaFacturacionRequest Facturacion,
    
    // Datos de la Venta (OPCIONAL - reutiliza DTO existente)
    GuardarVentaCompletaRequest? Venta = null);

/// <summary>
/// Request para cliente con persona completa (contratante o titular)
/// Si solo tiene idPersonas, el cliente ya existe
/// </summary>
public record ClientePersonaRequest(
    Guid? IdPersonas = null, // Si se envía, el cliente ya existe
    GuardarPersonaCompletaRequest? PersonaCompleta = null); // Si se envía, crear nuevo

/// <summary>
/// Request para persona de facturación (solo persona, sin cliente)
/// Si solo tiene idPersonas, la persona ya existe
/// </summary>
public record PersonaFacturacionRequest(
    Guid? IdPersonas = null, // Si se envía, la persona ya existe
    GuardarPersonaCompletaRequest? PersonaCompleta = null); // Si se envía, crear nuevo (sin Cliente)