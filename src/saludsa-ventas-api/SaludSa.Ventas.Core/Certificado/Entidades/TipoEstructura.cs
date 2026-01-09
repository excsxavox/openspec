using System;

namespace SaludSa.Ventas.Core.Certificado.Entidades
{
    public class TipoEstructura
    {
        public int Id { get; set; }
        public int IdDatosInmuebles { get; set; } // FK a DatosInmueble
        public string ParteEstructura { get; set; } = string.Empty;
        public string MaterialCatalogoId { get; set; } = string.Empty;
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