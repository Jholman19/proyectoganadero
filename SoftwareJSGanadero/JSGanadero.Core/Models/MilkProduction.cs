using System;

namespace JSGanadero.Core.Models
{
    /// <summary>
    /// Representa un registro de producción de leche de una vaca
    /// </summary>
    public class MilkProduction
    {
        public string Id { get; set; } = Guid.NewGuid().ToString();
        
        /// <summary>
        /// ID del animal (vaca lechera)
        /// </summary>
        public string AnimalId { get; set; } = string.Empty;
        
        /// <summary>
        /// Fecha del ordeño
        /// </summary>
        public DateTime MilkDate { get; set; }
        
        /// <summary>
        /// Litros de leche producidos
        /// </summary>
        public decimal Liters { get; set; }
        
        /// <summary>
        /// Hora del ordeño (para control manual)
        /// </summary>
        public TimeSpan? MilkTime { get; set; }
        
        /// <summary>
        /// Calidad de leche: Normal, Baja (mastitis), Excelente
        /// </summary>
        public string Quality { get; set; } = "Normal"; // Normal, Baja, Excelente
        
        /// <summary>
        /// Observaciones del ordeño
        /// </summary>
        public string? Notes { get; set; }
        
        /// <summary>
        /// Costo estimado del ordeño (mano de obra, energía)
        /// </summary>
        public decimal? OrdeoCost { get; set; }
        
        /// <summary>
        /// Precio de venta por litro (para cálculos)
        /// </summary>
        public decimal? PricePerLiter { get; set; }
        
        /// <summary>
        /// Creado en
        /// </summary>
        public DateTime CreatedAt { get; set; } = DateTime.Now;
        
        /// <summary>
        /// Actualizado en
        /// </summary>
        public DateTime UpdatedAt { get; set; } = DateTime.Now;
        
        /// <summary>
        /// Activo o eliminado (soft delete)
        /// </summary>
        public bool IsActive { get; set; } = true;
    }
}
