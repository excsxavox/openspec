using System;

namespace SaludSa.Ventas.Core.Certificado.Entidades
{
    /// <summary>
    /// Entidad que representa un inmueble según el esquema Ventas_Inmuebles
    /// Reemplaza a DatosInmueble, TipoEstructura y ValidacionesInmueble
    /// </summary>
    public class Inmueble
    {
        public Guid IdInmuebles { get; set; }
        public int IdVentas { get; set; } // FK a Ventas_Ventas
        public Guid IdCatTipoBien { get; set; } // Catálogo: TipoBien (Inmueble, Estructura, Edificacion)
        public Guid IdCatProvincia { get; set; } // Catálogo: Provincia
        public Guid IdCatCiudad { get; set; } // Catálogo: Ciudad
        public string CallePrincipal { get; set; } = string.Empty;
        public string? CalleSecundaria { get; set; }
        public string? Sector { get; set; }
        public string? NombreConjunto { get; set; }
        public string? NumeroManzana { get; set; }
        public string? NumeroCasa { get; set; }
        public int? AnioConstruccion { get; set; }
        public int? NumeroPisos { get; set; }
        public string? DetalleEstructura { get; set; } // JSON con detalles de estructuras/edificaciones
        public decimal? DistanciaMarMetros { get; set; }
        public bool EsRegionInsular { get; set; }
        public bool EsZonaUrbana { get; set; }
        public bool CumpleValidaciones { get; set; }
        public string? Observaciones { get; set; }
        public bool Activo { get; set; }
        public DateTime FechaCreacion { get; set; }
        public DateTime? FechaModificacion { get; set; }
        public DateTime? FechaEliminacion { get; set; }
        public string UsuarioCreacion { get; set; } = string.Empty;
        public string? UsuarioModificacion { get; set; }
        public string? UsuarioEliminacion { get; set; }

        // Navegación
        public Venta Venta { get; set; } = null!;
    }
}
