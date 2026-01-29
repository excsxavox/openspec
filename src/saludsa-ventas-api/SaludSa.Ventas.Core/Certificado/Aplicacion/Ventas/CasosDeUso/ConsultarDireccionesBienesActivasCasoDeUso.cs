using System.Linq;
using Microsoft.EntityFrameworkCore;
using SaludSa.Compartido.Dominio.Resultados;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas;
using SaludSa.Ventas.Core.Certificado.Entidades;
using SaludSa.Ventas.Core.Shared.Aplicacion.UnidadTrabajo;

namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas.CasosDeUso;

/// <summary>
/// Caso de uso para consultar direcciones de bienes con seguro activo para un cliente.
/// Aplica tanto para clientes naturales como jurídicos.
/// La presencia de inmuebles determina si una venta es de tipo BIENES.
/// </summary>
public class ConsultarDireccionesBienesActivasCasoDeUso
{
    private readonly IVentasUnidadTrabajo _unidadTrabajo;

    public ConsultarDireccionesBienesActivasCasoDeUso(IVentasUnidadTrabajo unidadTrabajo)
    {
        _unidadTrabajo = unidadTrabajo ?? throw new ArgumentNullException(nameof(unidadTrabajo));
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
            var interviniente = await _unidadTrabajo.Intervinientes
                .AsNoTracking()
                .FirstOrDefaultAsync(
                    i => i.NumeroIdentificacion == request.NumeroIdentificacion.Trim() &&
                         i.IdCompania == request.IdCompania &&
                         i.Activo,
                    cancellationToken);

            if (interviniente == null)
            {
                return Resultado<ConsultarDireccionesBienesActivasResponse>.Exito(
                    new ConsultarDireccionesBienesActivasResponse
                    {
                        Direcciones = new List<string>(),
                        EsClienteNatural = false
                    });
            }

            // Verificar si es cliente natural (sin razón social) o jurídico (con razón social)
            var esClienteNatural = string.IsNullOrWhiteSpace(interviniente.RazonSocial);
            
            // Buscar el cliente asociado al interviniente
            var cliente = await _unidadTrabajo.Clientes
                .AsNoTracking()
                .FirstOrDefaultAsync(
                    c => c.IdIntervinientes == interviniente.IdIntervinientes &&
                         c.Activo,
                    cancellationToken);

            if (cliente == null)
            {
                return Resultado<ConsultarDireccionesBienesActivasResponse>.Exito(
                    new ConsultarDireccionesBienesActivasResponse
                    {
                        Direcciones = new List<string>(),
                        EsClienteNatural = esClienteNatural
                    });
            }

            // Consultar ventas activas del cliente
            // No filtramos por IdGrupoProducto - la presencia de inmuebles determina si es tipo BIENES
            var ventasActivasCliente = await _unidadTrabajo.Ventas
                .AsNoTracking()
                .Where(v => v.Activo &&
                           v.IdCompania == request.IdCompania &&
                           (v.IdClienteTipoContratante == cliente.IdClientes ||
                            v.IdClienteTipoTitular == cliente.IdClientes) &&
                           (v.IdCatEstado == "ACTIVA" || v.IdCatEstado == "COMPLETADO" || v.IdCatEstado == "APROBADO"))
                .Select(v => v.IdVentas)
                .ToListAsync(cancellationToken);

            if (ventasActivasCliente.Count == 0)
            {
                return Resultado<ConsultarDireccionesBienesActivasResponse>.Exito(
                    new ConsultarDireccionesBienesActivasResponse
                    {
                        Direcciones = new List<string>(),
                        EsClienteNatural = esClienteNatural
                    });
            }

            // Obtener todos los inmuebles activos de las ventas activas del cliente
            // La presencia de inmuebles indica que es una venta de tipo BIENES
            var inmueblesActivos = await _unidadTrabajo.Inmuebles
                .AsNoTracking()
                .Where(i => i.Activo && ventasActivasCliente.Contains(i.IdVentas))
                .ToListAsync(cancellationToken);

            // Construir la lista de direcciones únicas
            var direcciones = inmueblesActivos
                .Select(ConstruirDireccionCompleta)
                .Where(d => !string.IsNullOrWhiteSpace(d) && d != "DIRECCIÓN NO ESPECIFICADA")
                .Distinct()
                .OrderBy(d => d)
                .ToList();

            return Resultado<ConsultarDireccionesBienesActivasResponse>.Exito(
                new ConsultarDireccionesBienesActivasResponse
                {
                    Direcciones = direcciones,
                    EsClienteNatural = esClienteNatural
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
            return "DIRECCIÓN NO ESPECIFICADA";
        }

        return direccion;
    }
}
