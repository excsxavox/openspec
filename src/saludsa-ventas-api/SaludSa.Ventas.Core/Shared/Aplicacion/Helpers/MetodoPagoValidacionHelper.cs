using System;
using SaludSa.Ventas.Core.Cliente.Aplicacion.MetodosPago;

namespace SaludSa.Ventas.Core.Shared.Aplicacion.Helpers;

/// <summary>
/// Helper compartido para validar requests de métodos de pago
/// Utilizado por AgregarMetodoPagoClienteCasoDeUso y ActualizarMetodoPagoClienteCasoDeUso
/// </summary>
public static class MetodoPagoValidacionHelper
{
    /// <summary>
    /// Valida los campos requeridos del request para agregar método de pago
    /// </summary>
    public static string? ValidarRequestAgregar(AgregarMetodoPagoClienteRequest request)
    {
        if (request.IdClientes == Guid.Empty)
        {
            return "El ID de cliente es requerido";
        }

        if (string.IsNullOrWhiteSpace(request.IdCatTipoMetodoPago))
        {
            return "El tipo de método de pago es requerido";
        }

        return null;
    }

    /// <summary>
    /// Valida los campos requeridos del request para actualizar método de pago
    /// </summary>
    public static string? ValidarRequestActualizar(ActualizarMetodoPagoClienteRequest request)
    {
        if (request.IdClientes == Guid.Empty)
        {
            return "El ID de cliente es requerido";
        }

        if (string.IsNullOrWhiteSpace(request.IdCatTipoMetodoPago))
        {
            return "El tipo de método de pago es requerido";
        }

        return null;
    }
}
