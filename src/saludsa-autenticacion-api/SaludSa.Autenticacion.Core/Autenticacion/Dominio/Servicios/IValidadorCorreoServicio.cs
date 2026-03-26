using SaludSa.Autenticacion.Core.Autenticacion.Dominio.Entidades;

namespace SaludSa.Autenticacion.Core.Autenticacion.Dominio.Servicios;

/// <summary>
/// Servicio para validar formato de correo electrónico
/// </summary>
public interface IValidadorCorreoServicio
{
    /// <summary>
    /// Valida el formato de un correo electrónico
    /// </summary>
    bool ValidarFormato(string correo);
}
