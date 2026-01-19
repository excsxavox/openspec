using System;
using System.Collections.Generic;
using System.Text;

namespace SaludSa.Ventas.Core.Certificado.Entidades
{
    public class Catalogo
    {
        public int Id { get; set; }
        public required string Tipo { get; set; }
        public required string Codigo { get; set; }
        public required string Descripcion { get; set; }
    }

}
