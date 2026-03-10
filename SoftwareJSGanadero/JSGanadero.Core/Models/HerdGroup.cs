using System;

namespace JSGanadero.Core.Models
{
    public class HerdGroup
    {
        public string Id { get; set; } = string.Empty;
        public string FarmId { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string? Kind { get; set; }
        public bool IsActive { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime UpdatedAt { get; set; }
        public DateTime? DeletedAt { get; set; }

        public string DisplayName => string.IsNullOrWhiteSpace(Kind)
            ? Name
            : $"{Name} ({Kind})";
    }
}
