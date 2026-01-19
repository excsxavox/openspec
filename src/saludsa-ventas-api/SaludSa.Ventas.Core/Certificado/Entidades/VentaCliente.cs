using System;
using System.Collections.Generic;

namespace SaludSa.Ventas.Core.Certificado.Entidades
{
    public class VentaCliente
    {
        public int Id { get; set; }
        public Guid IdClienteTipo { get; set; } // Relacionamiento lógico: Clientes.ClienteTipos
        public string IdCatRol { get; set; } = string.Empty; // Catálogo: Rol
        public bool Activo { get; set; }
        public DateTime FechaCreacion { get; set; }
        public DateTime? FechaModificacion { get; set; }
        public DateTime? FechaEliminacion { get; set; }
        public string UsuarioCreacion { get; set; } = string.Empty;
        public string? UsuarioModificacion { get; set; }
        public string? UsuarioEliminacion { get; set; }

        // Navegación
        public ICollection<Venta> Ventas { get; set; } = new List<Venta>();
    }
}