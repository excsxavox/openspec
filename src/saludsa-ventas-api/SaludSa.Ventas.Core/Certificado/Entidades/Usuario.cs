using System;
using System.Collections.Generic;
using System.Text;

namespace SaludSa.Ventas.Core.Certificado.Entidades
{
    public class Usuario
    {
        public int Id { get; set; }
        public string Username { get; set; }
        public string Rol { get; set; }

        public ICollection<Venta> Ventas { get; set; }
    }

}
