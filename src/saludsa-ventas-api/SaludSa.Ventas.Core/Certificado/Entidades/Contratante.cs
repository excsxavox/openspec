using System;
using System.Collections.Generic;
using System.Text;

namespace SaludSa.Ventas.Core.Certificado.Entidades
{
    public class Contratante
    {
        public int Id { get; set; }
        public required string Identificacion { get; set; }
        public required string Nombre { get; set; }

        public ICollection<ContactoContratante> Contactos { get; set; } = new List<ContactoContratante>();
        public ICollection<Venta> Ventas { get; set; } = new List<Venta>();
    }

}
