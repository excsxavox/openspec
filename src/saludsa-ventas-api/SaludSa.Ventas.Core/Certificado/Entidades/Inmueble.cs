using System;
using SaludSa.Compartido.Dominio.Entidades;

namespace SaludSa.Ventas.Core.Certificado.Entidades
{
    /// <summary>
    /// Entidad que representa un inmueble según el esquema Ventas_Inmuebles
    /// Reemplaza a DatosInmueble, TipoEstructura y ValidacionesInmueble
    /// </summary>
    public class Inmueble : EntidadAuditable
    {
        public Guid IdInmuebles { get; set; }
        public Guid IdVentas { get; set; } // FK a Ventas_Ventas
        public string IdCatTipoBien { get; set; } = string.Empty; // Catálogo: TipoBien (Inmueble, Estructura, Edificacion)
        public string IdCatProvincia { get; set; } = string.Empty; // Catálogo: Provincia
        public string IdCatCiudad { get; set; } = string.Empty; // Catálogo: Ciudad
        public string CallePrincipal { get; set; } = string.Empty;
        public string? CalleSecundaria { get; set; }
        public string Sector { get; set; } = string.Empty;
        public string? NombreConjunto { get; set; }
        public string? NumeroManzana { get; set; }
        /// <summary>Número de casa del inmueble.</summary>
        public string NumeroCasa { get; set; } = string.Empty;
        /// <summary>Numeración del inmueble (campo independiente de Número de casa).</summary>
        public string? Numeracion { get; set; }
        public int? AnioConstruccion { get; set; }
        public int? NumeroPisos { get; set; }
        public decimal? DistanciaMarMetros { get; set; }
        public bool? EsRegionInsular { get; set; }
        public bool? EsZonaUrbana { get; set; }
        public bool CumpleValidaciones { get; set; }
        public string? Observaciones { get; set; }
        public string? DetalleEstructura { get; set; }

        // Navegación
        public Venta Venta { get; set; } = null!;
    }
}
