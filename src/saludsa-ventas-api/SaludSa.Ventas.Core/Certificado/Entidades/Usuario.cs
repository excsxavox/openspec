using System;
using System.Collections.Generic;
using System.Text;

namespace SaludSa.Ventas.Core.Certificado.Entidades
{
    public class Usuario
    {
        public int Id { get; set; }
        public required string Username { get; set; }
        public required string Rol { get; set; }

        public ICollection<Venta> Ventas { get; set; } = new List<Venta>();
    }

}
