using System;

namespace JSGanadero.Core.Models
{
    public class Animal
    {
        public string Id { get; set; }
        public string FarmId { get; set; }
        public string GroupId { get; set; }
        public string Tag { get; set; }  // Identidad: Arete, caravana, etc. - Required, indexed
        public string Rfid { get; set; }  // Radio frequency ID - Optional
        public string Species { get; set; }  // bovino, caprino, etc. - Default: "bovino"
        public string Sex { get; set; }  // M/F
        public DateTime? BirthDate { get; set; }
        public int? AgeMonths { get; set; }
        public int? AgeDays { get; set; }
        public string Status { get; set; }  // activo, vendido, sacrificado, etc.
        public DateTime CreatedAt { get; set; }
        public DateTime UpdatedAt { get; set; }
        public DateTime? DeletedAt { get; set; }

        /// <summary>
        /// Computed property for display: "Tag (Species)"
        /// </summary>
        public string DisplayName => $"{Tag} ({Species})";

        /// <summary>
        /// Check if animal is active (not soft-deleted)
        /// </summary>
        public bool IsActive => DeletedAt == null;
    }
}
