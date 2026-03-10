using System;

namespace JSGanadero.Core.Licensing
{
    /// <summary>
    /// Modelo de Licencia para Hacienda Sinaí
    /// </summary>
    public class License
    {
        public string Licensee { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public DateTime IssuedAt { get; set; }
        public DateTime ExpiresAt { get; set; }
        public int MaxFarms { get; set; } = 99;
        public int MaxAnimals { get; set; } = 99999;
        public string Edition { get; set; } = "PROFESSIONAL";
        public string Signature { get; set; } = string.Empty;

        /// <summary>
        /// Verifica si la licencia está vigente
        /// </summary>
        public bool IsValid()
        {
            return DateTime.UtcNow <= ExpiresAt;
        }

        /// <summary>
        /// Obtiene los días restantes hasta vencimiento
        /// </summary>
        public int DaysRemaining()
        {
            var remaining = ExpiresAt - DateTime.UtcNow;
            return Math.Max(0, (int)remaining.TotalDays);
        }

        /// <summary>
        /// Obtiene el estado de la licencia en texto
        /// </summary>
        public string GetStatus()
        {
            var days = DaysRemaining();
            if (days <= 0)
                return "VENCIDA";
            if (days <= 30)
                return $"POR VENCER ({days} días)";
            return $"VIGENTE (vence en {days} días)";
        }
    }
}
