using System.Threading;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using SaludSa.Ventas.Core.Certificado.Entidades;
using SaludSa.Ventas.Core.Cliente.Dominio.Entidades;

namespace SaludSa.Ventas.Core.Shared.Aplicacion.UnidadTrabajo;

/// <summary>
/// Interfaz que abstrae las operaciones de unidad de trabajo para el contexto de Ventas
/// Permite a los casos de uso trabajar con transacciones sin depender directamente de la implementación de DbContext
/// </summary>
public interface IVentasUnidadTrabajo
{
    // DbSets para acceso a entidades
    DbSet<Venta> Ventas { get; }
    DbSet<Documento> Documentos { get; }
    DbSet<Inmueble> Inmuebles { get; }
    DbSet<SaludSa.Ventas.Core.Cliente.Dominio.Entidades.Cliente> Clientes { get; }
    DbSet<Interviniente> Intervinientes { get; }
    DbSet<Contacto> Contactos { get; }
    DbSet<MetodoPagoCliente> MetodosPagoClientes { get; }

    // Operaciones de base de datos
    Microsoft.EntityFrameworkCore.Infrastructure.DatabaseFacade Database { get; }
    
    // Operaciones de cambio tracking
    Microsoft.EntityFrameworkCore.ChangeTracking.ChangeTracker ChangeTracker { get; }

    // Operaciones de transacción
    Task<IDbContextTransaction> BeginTransactionAsync(CancellationToken cancellationToken = default);
    
    // Operaciones de persistencia
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
