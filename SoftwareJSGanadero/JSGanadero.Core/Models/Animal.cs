using System;

namespace JSGanadero.Core.Models
{
    public class Animal
    {
        public string Id { get; set; } = "";
        public string FarmId { get; set; } = "";
        public string GroupId { get; set; } = "";
        public string? Name { get; set; }  // Nombre visible para tarjeta
        public string Tag { get; set; } = "";  // Identidad: Arete, caravana, etc. - Required, indexed
        public string? Rfid { get; set; }  // Radio frequency ID - Optional
        public string? Species { get; set; }  // bovino, caprino, etc. - Default: "bovino"
        public string? Sex { get; set; }  // M/F
        public string? Breed { get; set; }  // Raza
        public string? Color { get; set; }  // Color del animal
        public string? Origin { get; set; }  // Origen o procedencia
        public DateTime? BirthDate { get; set; }
        public DateTime? EntryDate { get; set; }  // Fecha de ingreso/compra
        public int? AgeMonths { get; set; }
        public int? AgeDays { get; set; }
        public decimal? Weight { get; set; }  // Peso en kg
        public decimal? PurchasePrice { get; set; }  // Precio de compra
        public bool IsSick { get; set; }  // Si está enfermo
        public string? Warning { get; set; }  // Advertencia o nota
        public string? SpecialCare { get; set; }  // Cuidado especial requerido
        public string? Suggestion { get; set; }  // Sugerencia o recomendación
        public string? Observations { get; set; }  // Observaciones generales
        public string? Status { get; set; }  // activo, vendido, sacrificado, etc.
        
        /// <summary>
        /// Tipo de producción: lechera, carne, levante, doble, etc.
        /// </summary>
        public string? ProductionType { get; set; } = "mixto";  // lechera, carne, levante, doble, mixto
        
        public DateTime CreatedAt { get; set; }
        public DateTime UpdatedAt { get; set; }
        public DateTime? DeletedAt { get; set; }

        /// <summary>
        /// Computed property for display: "Tag (Species)"
        /// </summary>
        public string DisplayName => $"{Tag} ({Species})";

        /// <summary>
        /// Titulo para tarjeta de animal: usa Nombre y hace fallback a Tag
        /// </summary>
        public string CardTitle => string.IsNullOrWhiteSpace(Name) ? Tag : Name;

        /// <summary>
        /// Imagen de tarjeta por sexo. Acepta variantes como M, macho, toro.
        /// </summary>
        public string CardImageSource
        {
            get
            {
                var sex = (Sex ?? string.Empty).Trim();
                var isMale = sex.Equals("M", StringComparison.OrdinalIgnoreCase)
                    || sex.Equals("MACHO", StringComparison.OrdinalIgnoreCase)
                    || sex.Equals("TORO", StringComparison.OrdinalIgnoreCase)
                    || sex.Equals("MALE", StringComparison.OrdinalIgnoreCase);

                return isMale ? "/Assets/Images/fototoros.png" : "/Assets/Images/fotovacas.png";
            }
        }

        /// <summary>
        /// Check if animal is active (not soft-deleted)
        /// </summary>
        public bool IsActive => DeletedAt == null;
    }
}
