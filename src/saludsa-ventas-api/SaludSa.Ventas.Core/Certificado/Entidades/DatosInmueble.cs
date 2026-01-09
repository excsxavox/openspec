using System;
using System.Collections.Generic;

namespace SaludSa.Ventas.Core.Certificado.Entidades
{
    public class DatosInmueble
    {
        public int Id { get; set; }
        public Guid IdCompania { get; set; }
        public Guid IdClientes { get; set; } // FK a Clientes (relación lógica)
        public string ProvinciaCatalogoId { get; set; } = string.Empty;
        public int IdCiudad { get; set; }
        public int IdTipoEstructura { get; set; }
        public string CallePrincipal { get; set; } = string.Empty;
        public string Numeracion { get; set; } = string.Empty;
        public string CalleSecundaria { get; set; } = string.Empty;
        public string Sector { get; set; } = string.Empty;
        public string NombreConjunto { get; set; } = string.Empty;
        public string NumeroManzana { get; set; } = string.Empty;
        public string NumeroCasa { get; set; } = string.Empty;
        public bool Activo { get; set; }
        public DateTime FechaCreacion { get; set; }
        public DateTime? FechaModificacion { get; set; }
        public DateTime? FechaEliminacion { get; set; }
        public string UsuarioCreacion { get; set; } = string.Empty;
        public string? UsuarioModificacion { get; set; }
        public string? UsuarioEliminacion { get; set; }

        // Navegación
        public ICollection<TipoEstructura> TipoEstructuras { get; set; } = new List<TipoEstructura>();
        public ValidacionesInmueble? ValidacionesInmueble { get; set; }
    }
}