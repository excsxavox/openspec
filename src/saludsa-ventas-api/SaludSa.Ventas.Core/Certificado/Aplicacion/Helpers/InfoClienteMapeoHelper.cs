using System.Globalization;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas;
using SaludSa.Ventas.Core.Certificado.Dominio.Entidades;

namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Helpers;

/// <summary>
/// Helper para mapear entidades de dominio a DTOs en el flujo de información del cliente.
/// </summary>
public static class InfoClienteMapeoHelper
{
    /// <summary>
    /// Mapea datos generales del dominio a DTO usando mapas de catálogos en memoria.
    /// </summary>
    public static DatosGeneralesDto MapearDatosGeneralesDesdeMapas(
        InfoClienteDominio info,
        InfoClienteCatalogosHelper.CatalogosParaInfo catalogos)
    {
        return new DatosGeneralesDto
        {
            Nombres = info.Nombres ?? string.Empty,
            Apellidos = info.Apellidos ?? string.Empty,
            RazonSocial = info.RazonSocial?.Trim() ?? string.Empty,
            IdProvincia = info.IdCatProvinciaResidencia ?? string.Empty,
            IdCiudad = info.IdCatCiudadResidencia ?? string.Empty,
            Parroquia = NormalizarTextoParroquiaDesdeDomicilio(info.DireccionDomicilio),
            IdGenero = info.IdCatGenero ?? string.Empty,
            FechaNacimiento = info.FechaNacimiento?.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture) ?? string.Empty,
            IdEstadoCivil = info.IdCatEstadoCivil ?? string.Empty,
            Identificacion = info.NumeroIdentificacion ?? string.Empty,
            FechaFallecimiento = info.FechaFallecimiento?.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture) ?? string.Empty,
            IdPaisOrigen = info.IdCatNacionalidad ?? string.Empty,
            NumeroHijos = "0",
            Correo = info.CorreoElectronico ?? string.Empty
        };
    }

    /// <summary>
    /// Construye las opciones de selects desde los catálogos ya cargados.
    /// </summary>
    public static OpcionesSelectsDto ConstruirOpcionesSelectsDesdeCatalogos(
        InfoClienteCatalogosHelper.CatalogosParaInfo catalogos)
    {
        var provincias = InfoClienteCatalogosHelper.FiltrarSoloOpcionesConId(
            InfoClienteCatalogosHelper.MapearMapaAOpciones(catalogos.MapaProvincias));
        var ciudades = InfoClienteCatalogosHelper.FiltrarSoloOpcionesConId(
            InfoClienteCatalogosHelper.MapearMapaAOpciones(catalogos.MapaCiudades));
        var generos = InfoClienteCatalogosHelper.FiltrarSoloOpcionesConId(
            InfoClienteCatalogosHelper.MapearMapaAOpciones(catalogos.MapaGeneros));
        var estadosCiviles = InfoClienteCatalogosHelper.FiltrarSoloOpcionesConId(
            InfoClienteCatalogosHelper.MapearMapaAOpciones(catalogos.MapaEstadosCiviles));
        var paises = InfoClienteCatalogosHelper.FiltrarSoloOpcionesConId(
            InfoClienteCatalogosHelper.MapearMapaAOpciones(catalogos.MapaPaises));
        var tiposContacto = InfoClienteCatalogosHelper.FiltrarSoloOpcionesConId(
            InfoClienteCatalogosHelper.MapearMapaAOpciones(catalogos.MapaTiposContacto));

        return new OpcionesSelectsDto
        {
            Provincias = provincias,
            Ciudades = ciudades,
            Parroquias = new List<OpcionSelectDto>(),
            Generos = generos,
            EstadosCiviles = estadosCiviles,
            Paises = paises,
            TiposContacto = tiposContacto.Count > 0 ? tiposContacto : InfoClienteCatalogosHelper.MapearMapaAOpciones(catalogos.MapaTiposContacto),
            TiposTelefono = InfoClienteCatalogosHelper.GenerarTiposTelefono()
        };
    }

    /// <summary>
    /// Mapea una dirección de dominio a DTO (o vacía si es null).
    /// </summary>
    public static DireccionDto MapearDireccionADto(DireccionDominio? direccion)
    {
        if (direccion == null)
        {
            return new DireccionDto();
        }

        return new DireccionDto
        {
            CallePrincipal = direccion.CallePrincipal ?? string.Empty,
            CalleSecundaria = direccion.CalleSecundaria ?? string.Empty,
            NumeroCasa = direccion.NumeroCasa ?? string.Empty,
            Sector = direccion.Sector ?? string.Empty,
            Referencia = direccion.Referencia ?? string.Empty,
            Parroquia = direccion.Parroquia ?? string.Empty
        };
    }

    /// <summary>
    /// Expone la parroquia de la dirección de domicilio en datos generales (texto libre desde <c>ClienteDireccion</c>).
    /// </summary>
    private static string? NormalizarTextoParroquiaDesdeDomicilio(DireccionDominio? domicilio)
    {
        var texto = domicilio?.Parroquia?.Trim();
        return string.IsNullOrEmpty(texto) ? null : texto;
    }
}
