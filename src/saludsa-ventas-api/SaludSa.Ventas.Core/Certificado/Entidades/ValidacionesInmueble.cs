using System;

namespace SaludSa.Ventas.Core.Certificado.Entidades
{
    public class ValidacionesInmueble
    {
        public int Id { get; set; }
        public int IdDatosInmuebles { get; set; } // FK a DatosInmueble
        public int AnioConstruccion { get; set; }
        public int NumeroPisos { get; set; }
        public decimal DistanciaMarMetros { get; set; }
        public bool EsRegionInsular { get; set; }
        public bool EsZonaUrbana { get; set; }
        public bool CumpleValidaciones { get; set; }
        public bool Activo { get; set; }
        public DateTime FechaCreacion { get; set; }
        public DateTime? FechaModificacion { get; set; }
        public DateTime? FechaEliminacion { get; set; }
        public string UsuarioCreacion { get; set; } = string.Empty;
        public string? UsuarioModificacion { get; set; }
        public string? UsuarioEliminacion { get; set; }

        // Navegación
        public DatosInmueble DatosInmueble { get; set; } = null!;
    }
}