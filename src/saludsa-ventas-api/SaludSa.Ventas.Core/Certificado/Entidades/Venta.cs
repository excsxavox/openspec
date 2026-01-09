using System;
using System.Collections.Generic;

namespace SaludSa.Ventas.Core.Certificado.Entidades
{
    /// <summary>
    /// Entidad que representa una venta según el esquema Ventas_Ventas
    /// </summary>
    public class Venta
    {
        public int IdVentas { get; set; }
        public Guid IdCompania { get; set; }
        public Guid IdCatClienteTipoContratante { get; set; } // Catálogo: TipoCliente
        public Guid IdCatPersonaTipoTitular { get; set; } // Catálogo: TipoCliente
        public Guid IdCatPersonaTipoFacturacion { get; set; } // Catálogo: TipoCliente
        public int IdGrupoProducto { get; set; }
        public int IdProducto { get; set; }
        public int IdPlan { get; set; }
        public Guid IdCatPeriodicidadPago { get; set; } // Catálogo: PeriodicidadPago
        public decimal Monto { get; set; }
        public Guid IdCatFormaPago { get; set; } // Catálogo: FormaPago
        public Guid IdCatEtapa { get; set; } // Catálogo: Etapa (PREVENTA, CIERRE VENTA, POSTVENTA)
        public Guid IdCatEstado { get; set; } // Catálogo: Estado (dentro de la Etapa)
        public Guid IdCatTipoVenta { get; set; } // Catálogo: TipoVenta
        public bool Activo { get; set; }
        public Guid IdVendedor { get; set; }
        public Guid IdJerarquiaZona { get; set; }
        public Guid IdLugar { get; set; }
        public DateTime FechaCreacion { get; set; }
        public DateTime? FechaModificacion { get; set; }
        public DateTime? FechaEliminacion { get; set; }
        public string UsuarioCreacion { get; set; } = string.Empty;
        public string? UsuarioModificacion { get; set; }
        public string? UsuarioEliminacion { get; set; }

        // Navegación
        public ICollection<Documento> Documentos { get; set; } = new List<Documento>();
        public ICollection<MetodoPago> MetodosPago { get; set; } = new List<MetodoPago>();
        public Inmueble? Inmueble { get; set; }
    }
}
