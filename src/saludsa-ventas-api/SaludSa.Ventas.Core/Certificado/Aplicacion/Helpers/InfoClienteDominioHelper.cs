using SaludSa.Ventas.Core.Certificado.Dominio.Entidades;
using SaludSa.Ventas.Core.Certificado.Dominio.Servicios;
using SaludSa.Ventas.Core.Cliente.Dominio.Entidades;
using SaludSa.Ventas.Core.Shared.Aplicacion.Helpers;
using ClienteEntidad = SaludSa.Ventas.Core.Cliente.Dominio.Entidades.Cliente;

namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Helpers;

/// <summary>
/// Helper para construir la entidad de dominio InfoClienteDominio y componentes relacionados (direcciones, contactos).
/// </summary>
public static class InfoClienteDominioHelper
{
    /// <summary>Fragmentos para reconocer dirección de domicilio/residencia en <c>IdCatTipoDireccion</c>.</summary>
    private static readonly string[] FragmentosTipoDomicilio =
    [
        "RESIDENCIA", "DOMICILIO", "CASA", "HOGAR", "RESIDENCIAL", "PARTICULAR"
    ];

    /// <summary>Fragmentos para reconocer dirección laboral en <c>IdCatTipoDireccion</c>.</summary>
    private static readonly string[] FragmentosTipoLaboral =
    [
        "TRABAJO", "LABORAL", "OFICINA", "EMPRESA", "WORK", "OFFICE", "COMERCIAL", "NEGOCIO", "TRABAJ"
    ];

    /// <summary>
    /// Tipos que no deben usarse como dirección laboral en el fallback (p. ej. facturación).
    /// </summary>
    private static readonly string[] FragmentosExcluirFallbackLaboral =
    [
        "FACTURACION", "FACTURACIÓN", "CORRESPONDENCIA"
    ];

    /// <summary>
    /// Construye el objeto InfoClienteDominio desde las entidades obtenidas.
    /// </summary>
    public static InfoClienteDominio ConstruirInfoClienteDominio(
        Interviniente interviniente,
        ClienteEntidad cliente,
        List<Contacto> contactos,
        List<ClienteDireccion> direcciones,
        CatalogoCompleto? catalogoTipoDireccion = null)
    {
        var contactosInfo = contactos.Count > 0
            ? ConstruirContactosInfo(contactos)
            : ConstruirContactosInfoDesdeIntervinienteYCliente(interviniente, cliente);
        var correoResuelto = ResolverCorreoElectronicoDesdeContactosOInterviniente(
            contactos,
            interviniente.CorreoElectronico);
        return ConstruirInfoClienteDominio(interviniente, cliente, contactosInfo, direcciones, correoResuelto, catalogoTipoDireccion);
    }

    /// <summary>
    /// Construye InfoClienteDominio con lista de contactos ya resuelta (tabla Contactos o fallback Interviniente/Cliente).
    /// </summary>
    /// <param name="correoElectronico">
    /// Correo para datos generales; si es <see langword="null"/>, se usa <see cref="Interviniente.CorreoElectronico"/>.
    /// Cuando se invoca desde <see cref="ConstruirInfoClienteDominio(Interviniente, ClienteEntidad, List{Contacto}, List{ClienteDireccion})"/>,
    /// se pasa el correo priorizado desde la tabla <c>Clientes.Contactos</c>.
    /// </param>
    public static InfoClienteDominio ConstruirInfoClienteDominio(
        Interviniente interviniente,
        ClienteEntidad cliente,
        List<ContactoInfoDominio> contactosInfo,
        List<ClienteDireccion> direcciones,
        string? correoElectronico = null,
        CatalogoCompleto? catalogoTipoDireccion = null)
    {
        var direccionDomicilio = ResolverDireccionDomicilio(direcciones, catalogoTipoDireccion);
        var direccionLaboral = ResolverDireccionLaboral(direcciones, direccionDomicilio, catalogoTipoDireccion);

        return new InfoClienteDominio
        {
            IdInterviniente = interviniente.IdIntervinientes,
            Nombres = interviniente.Nombres,
            Apellidos = interviniente.Apellidos,
            RazonSocial = string.IsNullOrWhiteSpace(interviniente.RazonSocial)
                ? null
                : interviniente.RazonSocial.Trim(),
            NumeroIdentificacion = interviniente.NumeroIdentificacion ?? string.Empty,
            IdCatProvincia = interviniente.IdCatProvincia ?? string.Empty,
            IdCatCiudad = interviniente.IdCatCiudad ?? string.Empty,
            CorreoElectronico = correoElectronico ?? interviniente.CorreoElectronico ?? string.Empty,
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
            FechaFallecimiento = interviniente.FechaFallecimiento,
            Contactos = contactosInfo,
            DireccionDomicilio = ConstruirDireccionDominio(direccionDomicilio),
            DireccionLaboral = ConstruirDireccionDominio(direccionLaboral)
        };
    }

    /// <summary>
    /// Obtiene el correo desde la tabla <c>Clientes.Contactos</c> para el cliente; si no hay, usa el del interviniente.
    /// Prioriza contacto tipo titular con correo, luego cualquier contacto con correo.
    /// </summary>
    private static string ResolverCorreoElectronicoDesdeContactosOInterviniente(
        List<Contacto> contactos,
        string? correoInterviniente)
    {
        if (contactos.Count == 0)
        {
            return correoInterviniente ?? string.Empty;
        }

        static bool TieneCorreo(Contacto c) => !string.IsNullOrWhiteSpace(c.Correo);

        static bool EsTipoTitular(Contacto c) =>
            !string.IsNullOrWhiteSpace(c.IdCatTipoContacto) &&
            c.IdCatTipoContacto.Contains("TITULAR", StringComparison.OrdinalIgnoreCase);

        var titularConCorreo = contactos.FirstOrDefault(c => TieneCorreo(c) && EsTipoTitular(c));
        if (titularConCorreo != null)
        {
            return titularConCorreo.Correo.Trim();
        }

        var conCorreo = contactos.FirstOrDefault(TieneCorreo);
        return conCorreo != null ? conCorreo.Correo.Trim() : (correoInterviniente ?? string.Empty);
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
    /// Obtiene una dirección por tipo (busca por palabras clave en <c>IdCatTipoDireccion</c>).
    /// </summary>
    public static ClienteDireccion? ObtenerDireccionPorTipo(
        List<ClienteDireccion> direcciones,
        params string[] tipos)
    {
        return direcciones.FirstOrDefault(d =>
            tipos.Any(tipo => CoincideFragmentoTipo(d.IdCatTipoDireccion, tipo)));
    }

    /// <summary>
    /// Resuelve la dirección de domicilio: primero por catálogo TIPO_DIRECCION (GUID en BD); si no aplica, por texto en <c>IdCatTipoDireccion</c>;
    /// si hay una sola dirección activa y no se pudo clasificar, se asume domicilio (migraciones / catálogo no disponible).
    /// </summary>
    private static ClienteDireccion? ResolverDireccionDomicilio(
        List<ClienteDireccion> direcciones,
        CatalogoCompleto? catalogoTipoDireccion)
    {
        if (catalogoTipoDireccion != null)
        {
            var porCatalogo = direcciones.FirstOrDefault(d =>
                CoincideTipoDireccionCatalogoConFragmentos(
                    catalogoTipoDireccion,
                    d,
                    FragmentosTipoDomicilio));
            if (porCatalogo != null)
            {
                return porCatalogo;
            }
        }

        var porTexto = direcciones.FirstOrDefault(d =>
            ContieneAlgunFragmento(d.IdCatTipoDireccion, FragmentosTipoDomicilio));
        if (porTexto != null)
        {
            return porTexto;
        }

        if (direcciones.Count == 1)
        {
            return direcciones[0];
        }

        return null;
    }

    /// <summary>
    /// Comprueba si algún código o etiqueta del detalle del catálogo coincide con los fragmentos esperados.
    /// </summary>
    private static bool CoincideTipoDireccionCatalogoConFragmentos(
        CatalogoCompleto catalogo,
        ClienteDireccion direccion,
        string[] fragmentos)
    {
        return InfoClienteCatalogosHelper.ResolverCodigosTipoDireccionNormalizados(
                catalogo,
                direccion.IdCatTipoDireccion)
            .Any(codigo => ContieneAlgunFragmento(codigo, fragmentos));
    }

    /// <summary>
    /// Resuelve la dirección laboral: primero por catálogo TIPO_DIRECCION; luego por palabras clave en texto;
    /// si no hay coincidencia pero existe domicilio y otra fila distinta, usa esa como laboral salvo tipos excluidos.
    /// </summary>
    private static ClienteDireccion? ResolverDireccionLaboral(
        List<ClienteDireccion> direcciones,
        ClienteDireccion? direccionDomicilio,
        CatalogoCompleto? catalogoTipoDireccion)
    {
        if (catalogoTipoDireccion != null)
        {
            var porCatalogo = direcciones.FirstOrDefault(d =>
                CoincideTipoDireccionCatalogoConFragmentos(
                    catalogoTipoDireccion,
                    d,
                    FragmentosTipoLaboral));
            if (porCatalogo != null)
            {
                return porCatalogo;
            }
        }

        var porClave = direcciones.FirstOrDefault(d =>
            ContieneAlgunFragmento(d.IdCatTipoDireccion, FragmentosTipoLaboral));
        if (porClave != null)
        {
            return porClave;
        }

        if (direcciones.Count < 2 || direccionDomicilio == null)
        {
            return null;
        }

        return direcciones.FirstOrDefault(d =>
            d.IdClienteDireccion != direccionDomicilio.IdClienteDireccion
            && !ContieneAlgunFragmento(d.IdCatTipoDireccion, FragmentosExcluirFallbackLaboral));
    }

    private static bool ContieneAlgunFragmento(string? idCatTipo, string[] fragmentos)
    {
        return fragmentos.Any(f => CoincideFragmentoTipo(idCatTipo, f));
    }

    private static bool CoincideFragmentoTipo(string? idCatTipo, string fragmento)
    {
        if (string.IsNullOrWhiteSpace(idCatTipo) || string.IsNullOrWhiteSpace(fragmento))
        {
            return false;
        }

        return idCatTipo.Contains(fragmento, StringComparison.OrdinalIgnoreCase);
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
            CallePrincipal = direccion.CallePrincipal ?? string.Empty,
            CalleSecundaria = direccion.CalleSecundaria,
            NumeroCasa = direccion.NumeroCasa ?? string.Empty,
            Sector = direccion.Sector ?? string.Empty,
            Referencia = direccion.Referencia,
            Parroquia = string.IsNullOrWhiteSpace(direccion.Parroquia) ? null : direccion.Parroquia.Trim()
        };
    }
}
