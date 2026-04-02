using System;
using System.Collections.Generic;
using SaludSa.Compartido.Dominio.Entidades;

namespace SaludSa.Ventas.Core.Certificado.Entidades
{
    /// <summary>
    /// Entidad que representa una venta según el esquema Ventas_Ventas
    /// </summary>
    public class Venta : EntidadAuditable
    {
        public Guid IdVentas { get; set; }

        /// <summary>
        /// Venta origen cuando esta fila es un upgrade/renovación; si tiene valor, en incentivos Internacional cuenta como upgrade (puntos distintos al de venta nueva).
        /// </summary>
        public Guid? IdVentasPadre { get; set; }
        public Guid IdCompania { get; set; }
        public Guid IdClienteTipoContratante { get; set; } // Cliente Contratante
        public Guid IdClienteTipoTitular { get; set; } // Cliente Titular
        public Guid IdIntervinienteTipoFacturacion { get; set; } // Interviniente Facturacion
        public Guid? IdIntervinienteEmpresa { get; set; } // Interviniente Empresa
        public int IdGrupoProducto { get; set; }
        public int IdProducto { get; set; }
        public int IdPlan { get; set; }
        public string IdCatPeriodicidadPago { get; set; } = string.Empty; // Catálogo: PeriodicidadPago
        public decimal Monto { get; set; }
        public string? IdMetodosPago { get; set; } // JSON array de IDs de métodos de pago guardados en MetodosPago
        public string IdCatEtapa { get; set; } = string.Empty; // Catálogo: Etapa (PREVENTA, CIERRE VENTA, POSTVENTA)
        public string IdCatEstado { get; set; } = string.Empty; // Catálogo: Estado (dentro de la Etapa)
        public string IdCatTipoVenta { get; set; } = string.Empty; // Catálogo: TipoVenta
        public Guid IdVendedor { get; set; }
        public Guid IdJerarquiaZona { get; set; }
        public Guid IdLugar { get; set; }
        public DateTime? FechaVenta { get; set; }
        public DateTime? CoberturaHasta { get; set; }
        public int? CoberturaMesGracia { get; set; }
        public string IdCatPeriodo { get; set; } = string.Empty; // Catálogo: Periodo
        public string? AceptacionManejoInformacion { get; set; } // Aceptación de manejo de información
        public long? IdContratoAffinity { get; set; }
        public string? EstadoAffinity { get; set; }

        /// <summary>
        /// Número de póliza asociado a la venta (opcional).
        /// </summary>
        public string? NumeroPoliza { get; set; }

        /// <summary>
        /// Fecha de cancelación de la venta (opcional).
        /// </summary>
        public DateTime? FechaCancelacion { get; set; }

        // Navegación
        public Venta? VentaPadre { get; set; }
        public ICollection<Venta> VentasHijas { get; set; } = new List<Venta>();
        public ICollection<Documento> Documentos { get; set; } = new List<Documento>();
        public ICollection<MetodoPago> MetodosPago { get; set; } = new List<MetodoPago>();
        public Inmueble? Inmueble { get; set; }
    }
}