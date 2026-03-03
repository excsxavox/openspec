using SaludSa.Ventas.Core.Certificado.Dominio.Entidades;
using SaludSa.Ventas.Core.Cliente.Dominio.Entidades;
using SaludSa.Ventas.Core.Shared.Aplicacion.Helpers;
using ClienteEntidad = SaludSa.Ventas.Core.Cliente.Dominio.Entidades.Cliente;

namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Helpers;

/// <summary>
/// Helper para construir la entidad de dominio InfoClienteDominio y componentes relacionados (direcciones, contactos).
/// </summary>
public static class InfoClienteDominioHelper
{
    /// <summary>
    /// Construye el objeto InfoClienteDominio desde las entidades obtenidas.
    /// </summary>
    public static InfoClienteDominio ConstruirInfoClienteDominio(
        Interviniente interviniente,
        ClienteEntidad cliente,
        List<Contacto> contactos,
        List<ClienteDireccion> direcciones)
    {
        var direccionDomicilio = ObtenerDireccionPorTipo(direcciones, "RESIDENCIA", "DOMICILIO");
        var direccionLaboral = ObtenerDireccionPorTipo(direcciones, "TRABAJO", "LABORAL");

        return new InfoClienteDominio
        {
            IdInterviniente = interviniente.IdIntervinientes,
            Nombres = interviniente.Nombres,
            Apellidos = interviniente.Apellidos,
            NumeroIdentificacion = interviniente.NumeroIdentificacion ?? string.Empty,
            IdCatProvincia = interviniente.IdCatProvincia ?? string.Empty,
            IdCatCiudad = interviniente.IdCatCiudad ?? string.Empty,
            CorreoElectronico = interviniente.CorreoElectronico,
            IdCliente = cliente.IdClientes,
            IdCatGenero = cliente.IdCatGenero ?? string.Empty,
            IdCatEstadoCivil = cliente.IdCatEstadoCivil ?? string.Empty,
            IdCatNacionalidad = cliente.IdCatNacionalidad ?? string.Empty,
            IdCatProvinciaNacimiento = cliente.IdCatProvinciaNacimiento ?? string.Empty,
            FechaNacimiento = cliente.FechaNacimiento,
            IdCatProvinciaResidencia = cliente.IdCatProvinciaResidencia ?? string.Empty,
            IdCatCiudadResidencia = cliente.IdCatCiudadResidencia ?? string.Empty,
            IdCatProvinciaTrabajo = cliente.IdCatProvinciaTrabajo,
            IdCatCiudadTrabajo = cliente.IdCatCiudadTrabajo,
            Contactos = ConstruirContactosInfo(contactos),
            DireccionDomicilio = ConstruirDireccionDominio(direccionDomicilio),
            DireccionLaboral = ConstruirDireccionDominio(direccionLaboral)
        };
    }

    /// <summary>
    /// Obtiene una dirección por tipo (busca por palabras clave).
    /// </summary>
    public static ClienteDireccion? ObtenerDireccionPorTipo(
        List<ClienteDireccion> direcciones,
        params string[] tipos)
    {
        return direcciones.FirstOrDefault(d =>
            tipos.Any(tipo => d.IdCatTipoDireccion.Contains(tipo, StringComparison.OrdinalIgnoreCase)));
    }

    /// <summary>
    /// Construye la lista de ContactoInfoDominio desde los contactos.
    /// </summary>
    public static List<ContactoInfoDominio> ConstruirContactosInfo(List<Contacto> contactos)
    {
        return contactos.Select(c =>
        {
            var (telefono1, telefono2, telefono3) = TelefonosJsonHelper.ParsearTelefonos(c.Telefonos);
            return new ContactoInfoDominio
            {
                IdContacto = c.IdContactos,
                IdCatTipoContacto = c.IdCatTipoContacto,
                Telefono = telefono1 ?? string.Empty,
                Telefono2 = telefono2,
                Telefono3 = telefono3
            };
        }).ToList();
    }

    /// <summary>
    /// Construye un DireccionDominio desde ClienteDireccion.
    /// </summary>
    public static DireccionDominio? ConstruirDireccionDominio(ClienteDireccion? direccion)
    {
        if (direccion == null)
        {
            return null;
        }

        return new DireccionDominio
        {
            CallePrincipal = direccion.CallePrincipal,
            CalleSecundaria = direccion.CalleSecundaria,
            NumeroCasa = direccion.NumeroCasa,
            Sector = direccion.Sector,
            Referencia = direccion.Referencia
        };
    }
}
