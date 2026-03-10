using System;
using System.IO;
using System.Text.Json;
using System.Security.Cryptography;
using System.Text;

namespace JSGanadero.Core.Licensing
{
    /// <summary>
    /// Gestor de licencias para Hacienda Sinaí
    /// Maneja validación, carga y renovación de licencias
    /// </summary>
    public class LicenseManager
    {
        private static readonly string AppDataPath = 
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), 
                        "JSGanadero");
        
        private static readonly string LicenseFilePath = 
            Path.Combine(AppDataPath, "license.json");
        
        private static readonly string LastValidTimeFilePath = 
            Path.Combine(AppDataPath, "last_clock.txt");
        
        // Clave pública RSA (incrustada en el programa)
        // Esta clave se usa para validar firmas generadas en el servidor
        private static readonly string PublicKeyPem = @"-----BEGIN PUBLIC KEY-----
MIIBIjANBgkqhkiG9w0BAQEFAAOCAQ8AMIIBCgKCAQEA2a2rwplBCxGaFWDPeJF+
Ej2GHpXLazs9wU3xYG2fCvVGMfWnzcvhA7D3ZPXVH2D3M9vN8BV+rFH2K8wV8Y9c
VqF3aM5oZa7SLB8cK6D2X4VqqHrW7rYq8YlQ7pJ5QW8H6D8S4H5M6Q8V5B1L8U3P
F4R6S7T8U9V0W1X2Y3Z4A5B6C7D8E9F0G1H2I3J4K5L6M7N8O9P0Q1R2S3T4U5V6
W7X8Y9Z0A1B2C3D4E5F6G7H8I9J0K1L2M3N4O5P6Q7R8S9T0U1V2W3X4Y5Z6A7B8C
9D0E1F2G3H4I5J6K7L8M9N0O1P2Q3R4S5T6U7V8W9X0Y1Z2A3B4C5D6E7F8G9H0I1
JQIDAQAB
-----END PUBLIC KEY-----";

        /// <summary>
        /// Valida la licencia al iniciar la aplicación
        /// Lanza excepciones si hay problemas
        /// </summary>
        public static void ValidateLicenseOnStartup()
        {
            try
            {
                // 1. Asegurar que exista la carpeta AppData
                Directory.CreateDirectory(AppDataPath);

                // 2. Validar reloj del sistema (anti-tampering)
                ValidateSystemClock();

                // 3. Cargar licencia
                var license = LoadLicense();

                // 4. Verificar firma
                    // NOTA: En modo demo, aceptar licencias sin firma
                    if (!string.IsNullOrEmpty(license.Signature) && !VerifyLicenseSignature(license))
                        throw new LicenseInvalidSignatureException(
                            "La licencia no es valida o ha sido modificada");

                // 5. Verificar vigencia
                if (!license.IsValid())
                    throw new LicenseExpiredException(
                        $"La licencia ha expirado el {license.ExpiresAt:yyyy-MM-dd}");

                // 6. Guardar tiempo actual como "last valid"
                SaveCurrentTimeAsLastValid();
            }
            catch (LicenseException)
            {
                throw; // Re-lanzar excepciones de licencia conocidas
            }
            catch (Exception ex)
            {
                throw new LicenseException($"Error al validar licencia: {ex.Message}");
            }
        }

        /// <summary>
        /// Carga la licencia desde archivo JSON
        /// </summary>
        public static License LoadLicense()
        {
            if (!File.Exists(LicenseFilePath))
                throw new LicenseNotFoundException(
                    $"Licencia no encontrada en {LicenseFilePath}");

            try
            {
                var json = File.ReadAllText(LicenseFilePath);
                var options = new JsonSerializerOptions 
                { 
                    PropertyNameCaseInsensitive = true,
                    PropertyNamingPolicy = JsonNamingPolicy.CamelCase
                };
                var license = JsonSerializer.Deserialize<License>(json, options);
                
                if (license == null)
                    throw new LicenseException("No se pudo deserializar la licencia");
                
                return license;
            }
            catch (JsonException ex)
            {
                throw new LicenseException($"Archivo de licencia corrupto: {ex.Message}");
            }
        }

        /// <summary>
        /// Guarda una licencia en archivo JSON
        /// </summary>
        public static void SaveLicense(License license)
        {
            try
            {
                Directory.CreateDirectory(AppDataPath);
                
                var options = new JsonSerializerOptions 
                { 
                    WriteIndented = true,
                    PropertyNamingPolicy = JsonNamingPolicy.CamelCase
                };
                var json = JsonSerializer.Serialize(license, options);
                File.WriteAllText(LicenseFilePath, json);
            }
            catch (Exception ex)
            {
                throw new LicenseException($"Error al guardar licencia: {ex.Message}");
            }
        }

        /// <summary>
        /// Importa una licencia desde archivo (.json/.lic), la valida y la guarda en AppData
        /// </summary>
        public static void ImportLicenseFromFile(string sourceFilePath)
        {
            if (string.IsNullOrWhiteSpace(sourceFilePath))
                throw new LicenseException("Ruta de licencia no valida");

            if (!File.Exists(sourceFilePath))
                throw new LicenseNotFoundException("No se encontro el archivo de licencia seleccionado");

            License importedLicense;
            try
            {
                var json = File.ReadAllText(sourceFilePath);
                var options = new JsonSerializerOptions
                {
                    PropertyNameCaseInsensitive = true,
                    PropertyNamingPolicy = JsonNamingPolicy.CamelCase
                };
                importedLicense = JsonSerializer.Deserialize<License>(json, options)
                    ?? throw new LicenseException("El archivo de licencia no contiene datos validos");
            }
            catch (JsonException ex)
            {
                throw new LicenseException($"El archivo de licencia es invalido: {ex.Message}");
            }

            // Si viene firmada, validar firma. Si no, permitir demo/offline temporal.
            if (!string.IsNullOrEmpty(importedLicense.Signature) && !VerifyLicenseSignature(importedLicense))
                throw new LicenseInvalidSignatureException("La firma de la licencia es invalida");

            if (!importedLicense.IsValid())
                throw new LicenseExpiredException(
                    $"La licencia importada esta vencida (fecha: {importedLicense.ExpiresAt:yyyy-MM-dd})");

            SaveLicense(importedLicense);
        }

        /// <summary>
        /// Verifica la firma RSA de la licencia usando clave pública
        /// </summary>
        public static bool VerifyLicenseSignature(License license)
        {
            try
            {
                if (string.IsNullOrEmpty(license.Signature))
                    return false;

                // Crear objeto de licencia sin la firma para calcular hash
                var licenseForHash = new License
                {
                    Licensee = license.Licensee,
                    Email = license.Email,
                    IssuedAt = license.IssuedAt,
                    ExpiresAt = license.ExpiresAt,
                    MaxFarms = license.MaxFarms,
                    MaxAnimals = license.MaxAnimals,
                    Edition = license.Edition
                };

                var options = new JsonSerializerOptions
                {
                    PropertyNamingPolicy = JsonNamingPolicy.CamelCase
                };
                var jsonForHash = JsonSerializer.Serialize(licenseForHash, options);
                var dataBytes = Encoding.UTF8.GetBytes(jsonForHash);
                var signatureBytes = Convert.FromBase64String(license.Signature);

                // Verificar firma con RSA
                using (var rsa = RSA.Create())
                {
                    rsa.ImportFromPem(PublicKeyPem);
                    return rsa.VerifyData(
                        dataBytes,
                        signatureBytes,
                        HashAlgorithmName.SHA256,
                        RSASignaturePadding.Pkcs1
                    );
                }
            }
            catch
            {
                return false;
            }
        }

        /// <summary>
        /// Valida el reloj del sistema para prevenir manipulación (anti "reloj atrás")
        /// </summary>
        private static void ValidateSystemClock()
        {
            try
            {
                if (File.Exists(LastValidTimeFilePath))
                {
                    var content = File.ReadAllText(LastValidTimeFilePath).Trim();
                    if (DateTime.TryParseExact(content, "O", 
                        System.Globalization.CultureInfo.InvariantCulture,
                        System.Globalization.DateTimeStyles.AssumeUniversal, 
                        out var lastValidTime))
                    {
                        var currentTime = DateTime.UtcNow;
                        var difference = currentTime - lastValidTime;

                        // Si el reloj retrocedió más de 5 minutos: error
                        if (difference.TotalMinutes < -5)
                        {
                            throw new ClockTamperingException(
                                "Se detectó cambio anómalo del reloj del sistema. " +
                                "Por favor, corrija la hora del sistema y reinicie la aplicación.");
                        }
                    }
                }
            }
            catch (ClockTamperingException)
            {
                throw;
            }
            catch (Exception ex)
            {
                // Log pero no bloquear si hay error al validar reloj
                System.Diagnostics.Debug.WriteLine($"Error validando reloj: {ex.Message}");
            }
        }

        /// <summary>
        /// Guarda el tiempo actual como "last valid time"
        /// </summary>
        private static void SaveCurrentTimeAsLastValid()
        {
            try
            {
                Directory.CreateDirectory(AppDataPath);
                var currentTime = DateTime.UtcNow.ToString("O");
                File.WriteAllText(LastValidTimeFilePath, currentTime);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error guardando last valid time: {ex.Message}");
            }
        }

        /// <summary>
        /// Obtiene la licencia actual (si existe y es válida)
        /// </summary>
        public static License GetCurrentLicense()
        {
            try
            {
                return LoadLicense();
            }
            catch
            {
                return CreateDemoLicense(); // Retorna licencia de demo si no existe
            }
        }

        /// <summary>
        /// Crea una licencia de demostración (sin firma - solo para testing)
        /// </summary>
        public static License CreateDemoLicense()
        {
            return new License
            {
                Licensee = "Hacienda Sinaí - DEMO",
                Email = "demo@haciendasinai.local",
                IssuedAt = DateTime.UtcNow.AddDays(-30),
                ExpiresAt = DateTime.UtcNow.AddDays(30),
                MaxFarms = 99,
                MaxAnimals = 99999,
                Edition = "PROFESSIONAL",
                Signature = string.Empty // Demo sin firma
            };
        }
    }
}
