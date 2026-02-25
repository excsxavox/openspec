using SaludSa.Compartido.Aplicacion.Contratos;
using System.Text.Json.Serialization;

namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas;

/// <summary>
/// DTO de respuesta para consultar ventas completas con validaciones incluidas
/// </summary>
public class ConsultarVentasCompletasResponseDto
{
    /// <summary>
    /// Lista de ventas completas
    /// </summary>
    public List<VentaCompletaDto> Datos { get; set; } = new();

    /// <summary>
    /// Información de paginación
    /// </summary>
    public InformacionPaginacion Paginado { get; set; } = new();

    /// <summary>
    /// Validaciones calculadas para mostrar modales en el frontend
    /// </summary>
    public ValidacionesVentasCliente Validaciones { get; set; } = new();
}

/// <summary>
/// Validaciones del cliente para mostrar modales en el frontend
/// </summary>
public class ValidacionesVentasCliente
{
    /// <summary>
    /// Indica si el cliente tiene ventas activas en productos PERSONA/NATURAL
    /// </summary>
    public bool TieneVentasActivasPersonaNatural { get; set; }

    /// <summary>
    /// Nombre del grupo de producto de las ventas activas en PERSONA/NATURAL (si aplica)
    /// </summary>
    public string? NombreGrupoVentasActivasPersonaNatural { get; set; }

    /// <summary>
    /// Indica si el cliente tiene direcciones de bienes con seguro activo
    /// </summary>
    public bool TieneDireccionesBienesActivas { get; set; }

    /// <summary>
    /// Lista de direcciones de bienes con seguro activo
    /// </summary>
    public List<string> DireccionesBienesActivas { get; set; } = new();

    /// <summary>
    /// Indica si el cliente jurídico tiene ventas activas con inmuebles
    /// </summary>
    public bool TieneVentasActivasPersonaJuridica { get; set; }

    /// <summary>
    /// Indica si el interviniente (por número de identificación) ya existe pero pertenece a otra compañía.
    /// El frontend muestra el modal de advertencia al seleccionar grupo cuando es true.
    /// </summary>
    public bool IntervinienteExisteEnOtraCompania { get; set; }
}
