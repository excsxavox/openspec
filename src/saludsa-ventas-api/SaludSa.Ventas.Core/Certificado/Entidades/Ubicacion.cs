using System;
using System.Collections.Generic;
using System.Text;

namespace SaludSa.Ventas.Core.Certificado.Entidades
{
    public class Ubicacion
    {
        public int Id { get; set; }
        public required string Nombre { get; set; }

        public int? PadreId { get; set; }
        public Ubicacion? Padre { get; set; }

        public ICollection<Ubicacion> Hijos { get; set; } = new List<Ubicacion>();
    }

}
