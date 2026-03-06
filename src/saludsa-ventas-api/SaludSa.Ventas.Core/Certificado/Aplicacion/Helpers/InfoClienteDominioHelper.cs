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
        var contactosInfo = contactos.Count > 0
            ? ConstruirContactosInfo(contactos)
            : ConstruirContactosInfoDesdeIntervinienteYCliente(interviniente, cliente);
        return ConstruirInfoClienteDominio(interviniente, cliente, contactosInfo, direcciones);
    }

    /// <summary>
    /// Construye InfoClienteDominio con lista de contactos ya resuelta (tabla Contactos o fallback Interviniente/Cliente).
    /// </summary>
    public static InfoClienteDominio ConstruirInfoClienteDominio(
        Interviniente interviniente,
        ClienteEntidad cliente,
        List<ContactoInfoDominio> contactosInfo,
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
            Contactos = contactosInfo,
            DireccionDomicilio = ConstruirDireccionDominio(direccionDomicilio),
            DireccionLaboral = ConstruirDireccionDominio(direccionLaboral)
        };
    }

    /// <summary>
    /// Construye contactos de fallback desde Interviniente (Telefono, Celular) y Cliente (TelefonoTrabajo).
    /// Se usa cuando la tabla Contactos no tiene registros para el cliente; los valores son solo número (no JSON).
    /// </summary>
    public static List<ContactoInfoDominio> ConstruirContactosInfoDesdeIntervinienteYCliente(
        Interviniente interviniente,
        ClienteEntidad cliente)
    {
        var lista = new List<ContactoInfoDominio>();
        const string tipoTitular = "titular";
        var idFallbackTelefono = new Guid("00000000-0000-0000-0000-000000000001");
        var idFallbackCelular = new Guid("00000000-0000-0000-0000-000000000002");
        var idFallbackTrabajo = new Guid("00000000-0000-0000-0000-000000000003");

        if (!string.IsNullOrWhiteSpace(interviniente.Telefono))
        {
            lista.Add(new ContactoInfoDominio
            {
                IdContacto = idFallbackTelefono,
                IdCatTipoContacto = tipoTitular,
                Telefono = interviniente.Telefono.Trim(),
                Telefono2 = null,
                Telefono3 = null
            });
        }

        if (!string.IsNullOrWhiteSpace(interviniente.Celular))
        {
            lista.Add(new ContactoInfoDominio
            {
                IdContacto = idFallbackCelular,
                IdCatTipoContacto = tipoTitular,
                Telefono = interviniente.Celular.Trim(),
                Telefono2 = null,
                Telefono3 = null
            });
        }

        if (!string.IsNullOrWhiteSpace(cliente.TelefonoTrabajo))
        {
            lista.Add(new ContactoInfoDominio
            {
                IdContacto = idFallbackTrabajo,
                IdCatTipoContacto = tipoTitular,
                Telefono = cliente.TelefonoTrabajo.Trim(),
                Telefono2 = null,
                Telefono3 = null
            });
        }

        return lista;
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
