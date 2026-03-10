using System;

namespace JSGanadero.Core.Licensing
{
    /// <summary>
    /// Excepción cuando la licencia ha expirado
    /// </summary>
    public class LicenseExpiredException : Exception
    {
        public LicenseExpiredException(string message) : base(message) { }
    }

    /// <summary>
    /// Excepción cuando la licencia no existe
    /// </summary>
    public class LicenseNotFoundException : Exception
    {
        public LicenseNotFoundException(string message) : base(message) { }
    }

    /// <summary>
    /// Excepción cuando la firma de licencia es inválida
    /// </summary>
    public class LicenseInvalidSignatureException : Exception
    {
        public LicenseInvalidSignatureException(string message) : base(message) { }
    }

    /// <summary>
    /// Excepción cuando se detecta manipulación del reloj del sistema
    /// </summary>
    public class ClockTamperingException : Exception
    {
        public ClockTamperingException(string message) : base(message) { }
    }

    /// <summary>
    /// Excepción para errores genéricos de licencia
    /// </summary>
    public class LicenseException : Exception
    {
        public LicenseException(string message) : base(message) { }
    }
}
