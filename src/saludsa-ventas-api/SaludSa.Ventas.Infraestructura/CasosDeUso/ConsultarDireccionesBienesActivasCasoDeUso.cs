using System.Linq;
using Microsoft.EntityFrameworkCore;
using SaludSa.Compartido.Dominio.Resultados;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas;
using SaludSa.Ventas.Core.Certificado.Entidades;
using SaludSa.Ventas.Infraestructura.DbContext;

namespace SaludSa.Ventas.Infraestructura.CasosDeUso;

/// <summary>
/// Caso de uso para consultar direcciones de bienes con seguro activo para un cliente natural
/// </summary>
public class ConsultarDireccionesBienesActivasCasoDeUso
{
    private readonly VentasDbContext _context;
    private const int ID_GRUPO_PRODUCTO_BIENES = 2;

    public ConsultarDireccionesBienesActivasCasoDeUso(VentasDbContext context)
    {
        _context = context ?? throw new ArgumentNullException(nameof(context));
    }

    public async Task<Resultado<ConsultarDireccionesBienesActivasResponse>> EjecutarAsync(
        ConsultarDireccionesBienesActivasRequest request,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(request.NumeroIdentificacion))
        {
            return Resultado<ConsultarDireccionesBienesActivasResponse>.Fallo(
                "El número de identificación es requerido");
        }

        if (request.IdCompania == Guid.Empty)
        {
            return Resultado<ConsultarDireccionesBienesActivasResponse>.Fallo(
                "El ID de compañía es requerido");
        }

        try
        {
            // Buscar el interviniente por número de identificación
            var interviniente = await _context.Intervinientes
                .AsNoTracking()
                .FirstOrDefaultAsync(
                    i => i.NumeroIdentificacion == request.NumeroIdentificacion.Trim() &&
                         i.IdCompania == request.IdCompania &&
                         i.Activo,
                    cancellationToken);

            if (interviniente == null)
            {
                // Si no existe el interviniente, no hay direcciones activas
                return Resultado<ConsultarDireccionesBienesActivasResponse>.Exito(
                    new ConsultarDireccionesBienesActivasResponse
                    {
                        Direcciones = new List<string>(),
                        EsClienteNatural = false
                    });
            }

            // Verificar si es cliente natural (sin razón social)
            var esClienteNatural = string.IsNullOrWhiteSpace(interviniente.RazonSocial);
            
            if (!esClienteNatural)
            {
                // Solo validar para clientes naturales
                return Resultado<ConsultarDireccionesBienesActivasResponse>.Exito(
                    new ConsultarDireccionesBienesActivasResponse
                    {
                        Direcciones = new List<string>(),
                        EsClienteNatural = false
                    });
            }

            // Buscar el cliente asociado al interviniente
            var cliente = await _context.Clientes
                .AsNoTracking()
                .FirstOrDefaultAsync(
                    c => c.IdIntervinientes == interviniente.IdIntervinientes &&
                         c.Activo,
                    cancellationToken);

            if (cliente == null)
            {
                // Si no existe el cliente, no hay direcciones activas
                return Resultado<ConsultarDireccionesBienesActivasResponse>.Exito(
                    new ConsultarDireccionesBienesActivasResponse
                    {
                        Direcciones = new List<string>(),
                        EsClienteNatural = true
                    });
            }

            // Consultar ventas activas del cliente que sean de tipo bienes
            var ventasActivasBienes = await _context.Ventas
                .AsNoTracking()
                .Where(v => v.Activo &&
                           v.IdCompania == request.IdCompania &&
                           v.IdGrupoProducto == ID_GRUPO_PRODUCTO_BIENES &&
                           (v.IdClienteTipoContratante == cliente.IdClientes ||
                            v.IdClienteTipoTitular == cliente.IdClientes) &&
                           (v.IdCatEstado == "ACTIVA" || v.IdCatEstado == "COMPLETADA" || v.IdCatEstado == "APROBADA"))
                .ToListAsync(cancellationToken);

            if (ventasActivasBienes.Count == 0)
            {
                return Resultado<ConsultarDireccionesBienesActivasResponse>.Exito(
                    new ConsultarDireccionesBienesActivasResponse
                    {
                        Direcciones = new List<string>(),
                        EsClienteNatural = true
                    });
            }

            // Obtener los IDs de las ventas activas
            var idsVentasActivas = ventasActivasBienes.Select(v => v.IdVentas).ToList();

            // Obtener todos los inmuebles de las ventas activas
            var inmueblesActivos = await _context.Inmuebles
                .AsNoTracking()
                .Where(i => i.Activo && idsVentasActivas.Contains(i.IdVentas))
                .ToListAsync(cancellationToken);

            // Construir la lista de direcciones únicas
            var direcciones = inmueblesActivos
                .Select(i => ConstruirDireccionCompleta(i))
                .Distinct()
                .OrderBy(d => d)
                .ToList();

            return Resultado<ConsultarDireccionesBienesActivasResponse>.Exito(
                new ConsultarDireccionesBienesActivasResponse
                {
                    Direcciones = direcciones,
                    EsClienteNatural = true
                });
        }
        catch (Exception ex)
        {
            return Resultado<ConsultarDireccionesBienesActivasResponse>.Fallo(
                $"Error al consultar direcciones de bienes activas: {ex.Message}");
        }
    }

    /// <summary>
    /// Construye la dirección completa del inmueble para mostrar
    /// </summary>
    private static string ConstruirDireccionCompleta(Inmueble inmueble)
    {
        var partes = new List<string>();

        if (!string.IsNullOrWhiteSpace(inmueble.CallePrincipal))
            partes.Add(inmueble.CallePrincipal.ToUpperInvariant());

        if (!string.IsNullOrWhiteSpace(inmueble.NumeroCasa))
            partes.Add(inmueble.NumeroCasa.ToUpperInvariant());

        if (!string.IsNullOrWhiteSpace(inmueble.Sector))
            partes.Add(inmueble.Sector.ToUpperInvariant());

        if (!string.IsNullOrWhiteSpace(inmueble.CalleSecundaria))
            partes.Add(inmueble.CalleSecundaria.ToUpperInvariant());

        var direccion = string.Join(" Y ", partes);
        
        if (string.IsNullOrWhiteSpace(direccion))
        {
            direccion = "DIRECCIÓN NO ESPECIFICADA";
        }

        return direccion;
    }
}
