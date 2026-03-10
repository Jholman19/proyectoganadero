using System;

namespace JSGanadero.Core.Models
{
    public class Event
    {
        public string Id { get; set; } = "";
        public string FarmId { get; set; } = "";
        public string? AnimalId { get; set; }  // NULL if event applies to group
        public string? GroupId { get; set; }   // NULL if event applies to animal
        public string Type { get; set; } = "";  // SANIDAD, REPRO, MOVIMIENTO, PESO
        public string? Subtype { get; set; }    // aftosa, preñez, parto, vacunacion, etc.
        public DateTime EventDate { get; set; }
        public string? Note { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime UpdatedAt { get; set; }
        public DateTime? DeletedAt { get; set; }

        /// <summary>
        /// Computed property for display: "Type - Subtype (Date)"
        /// </summary>
        public string DisplayName
        {
            get
            {
                var subtitle = string.IsNullOrWhiteSpace(Subtype) ? Type : $"{Type} - {Subtype}";
                return $"{subtitle} ({EventDate:yyyy-MM-dd})";
            }
        }

        /// <summary>
        /// Check if event is active (not soft-deleted)
        /// </summary>
        public bool IsActive => DeletedAt == null;

        /// <summary>
        /// Scope of event: "Animal", "Lote", or "Finca"
        /// </summary>
        public string Scope
        {
            get
            {
                if (!string.IsNullOrWhiteSpace(AnimalId)) return "Animal";
                if (!string.IsNullOrWhiteSpace(GroupId)) return "Lote";
                return "Finca";
            }
        }
    }
}
