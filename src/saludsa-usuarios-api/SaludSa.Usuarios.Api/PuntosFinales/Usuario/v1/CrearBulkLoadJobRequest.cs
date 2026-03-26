using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http;

namespace SaludSa.Usuarios.Api.PuntosFinales.Usuario.v1;

/// <summary>
/// Request para crear un job de carga masiva con archivo Excel
/// </summary>
public class CrearBulkLoadJobRequest
{
    /// <summary>
    /// Archivo Excel con los datos de usuarios a cargar (hoja 3)
    /// </summary>
    public IFormFile Archivo { get; set; } = null!;
    
    /// <summary>
    /// ID de la compañía para la cual se cargarán los usuarios
    /// </summary>
    [Required]
    public Guid? IdCompania { get; set; }
}