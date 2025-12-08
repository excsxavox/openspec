using SaludSa.Autenticacion.Nucleo.Autenticacion.Dominio.Entidades;

namespace SaludSa.Autenticacion.Nucleo.Autenticacion.Dominio.Servicios;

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
