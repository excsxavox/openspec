using System;
using System.Collections.Generic;
using System.Text;

namespace SaludSa.Ventas.Core.Certificado.Entidades
{
    public class Contratante
    {
        public int Id { get; set; }
        public string Identificacion { get; set; }
        public string Nombre { get; set; }

        public ICollection<ContactoContratante> Contactos { get; set; }
        public ICollection<Venta> Ventas { get; set; }
    }

}
