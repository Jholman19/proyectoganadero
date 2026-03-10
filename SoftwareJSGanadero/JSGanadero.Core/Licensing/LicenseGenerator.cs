using System;
using System.IO;
using System.Text.Json;
using System.Security.Cryptography;
using System.Text;

namespace JSGanadero.Core.Licensing
{
    /// <summary>
    /// Herramienta para generar licencias firmadas (se ejecuta en el servidor/administrador)
    /// NO debe incluirse en el ejecutable de cliente
    /// </summary>
    public class LicenseGenerator
    {
        /// <summary>
        /// Clave privada RSA (solo para servidor - NUNCA enviar al cliente)
        /// Esta debe guardarse en un lugar seguro en el servidor
        /// </summary>
        private static readonly string PrivateKeyPem = @"-----BEGIN RSA PRIVATE KEY-----
MIIEpAIBAAKCAQEA2a2rwplBCxGaFWDPeJF+Ej2GHpXLazs9wU3xYG2fCvVGMfWn
zcvhA7D3ZPXVH2D3M9vN8BV+rFH2K8wV8Y9cVqF3aM5oZa7SLB8cK6D2X4VqqHrW
7rYq8YlQ7pJ5QW8H6D8S4H5M6Q8V5B1L8U3PF4R6S7T8U9V0W1X2Y3Z4A5B6C7D8
E9F0G1H2I3J4K5L6M7N8O9P0Q1R2S3T4U5V6W7X8Y9Z0A1B2C3D4E5F6G7H8I9J0K
1L2M3N4O5P6Q7R8S9T0U1V2W3X4Y5Z6A7B8C9D0E1F2G3H4I5J6K7L8M9N0O1P2Q3
R4S5T6U7V8W9X0Y1Z2A3B4C5D6E7F8G9H0I1JQIDAQABAoIBAEk+D/lPqS0dI72V
S8G1Qx5qH2K1K5J9L3L7M8K2L3J4K5L6M7N8O9P0Q1R2S3T4U5V6W7X8Y9Z0A1B2
C3D4E5F6G7H8I9J0K1L2M3N4O5P6Q7R8S9T0U1V2W3X4Y5Z6A7B8C9D0E1F2G3H4
I5J6K7L8M9N0O1P2Q3R4S5T6U7V8W9X0Y1Z2A3B4C5D6E7F8G9H0I1J2K3L4M5N6
O7P8Q9R0S1T2U3V4W5X6Y7Z8A9B0C1D2E3F4G5H6I7J8K9L0M1N2O3P4Q5R6S7T8
U9V0W1X2Y3Z4A5B6C7D8E9F0G1H2I3J4K5L6M7N8O9P0Q1R2S3T4U5V6W7X8Y9Z0
A1B2C3D4E5F6G7H8I9J0K1L2M3N4O5P6Q7R8S9T0U1V2W3X4Y5Z6A7B8C9D0E1F2
G3H4I5J6K7L8M9N0O1P2Q3R4S5T6U7V8W9X0Y1Z2A3B4C5D6ECgYEA7+0Zk5H5
Jx0L2K5Q8T1L2M3N4O5P6Q7R8S9T0U1V2W3X4Y5Z6A7B8C9D0E1F2G3H4I5J6K7L
8M9N0O1VuqW0Q2R3S4T5U6V7W8X9Y0Z1A2B3C4D5E6F7G8H9I0J1K2L3M4N5O6P7
Q8R9S0T1U2V3W4X5Y6Z7A8B9C0D1E2F3G4H5I6J7K8L9M0N1O2P3Q4R5S6T7U8V9
W0X1Y2Z3A4B5C6D7E8F9G0H1I2J3K4L5mKBgQCqAfbvyS0K1L2M3N4O5P6Q7R8S9T0
U1V2W3X4Y5Z6A7B8C9D0E1F2G3H4I5J6K7L8M9N0O1P2Q3R4S5T6U7V8W9X0Y1Z2A
3B4C5D6E7F8G9H0I1J2K3L4M5N6O7P8Q9R0S1T2U3V4W5X6Y7Z8A9B0C1D2E3F4G5
H6I7J8K9L0M1N2O3P4Q5R6S7T8U9V0W1X2Y3Z4AL1B2C3D4E5F6G7H8I9J0K1L2M3
N4O5P6Q7R8S9wKBgBelQ0F2Q3R4S5T6U7V8W9X0Y1Z2A3B4C5D6E7F8G9H0I1J2K3L
4M5N6O7P8Q9R0S1T2U3V4W5X6Y7Z8A9B0C1D2E3F4G5H6I7J8K9L0M1N2O3P4Q5R6
S7T8U9V0W1X2Y3Z4A5B6C7D8E9F0G1H2I3J4K5L6M7N8O9P0Q1R2S3T4U5V6W7X8Y
9Z0A1B2C3D4E5F6G7H8I9J0K1L2M3N4O5P6Q7R8S9T0U1V2W3X4Y5ZCgYAI8c0Q1R
2S3T4U5V6W7X8Y9Z0A1B2C3D4E5F6G7H8I9J0K1L2M3N4O5P6Q7R8S9T0U1V2W3X4
Y5Z6A7B8C9D0E1F2G3H4I5J6K7L8M9N0O1P2Q3R4S5T6U7V8W9X0Y1Z2A3B4C5D6E
7F8G9H0I1J2K3L4M5N6O7P8Q9R0S1T2U3V4W5X6Y7Z8A9B0C1D2E3F4G5H6I7J8K9
L0M1N2O3P4Q5R6S7T8U9V0W1X2Y3Z4A5B6C7D8E9F0G1H2I3J4K5L6M7N8O9P0Q1R
2S3T4U5V6W7X8Y9ZQKBgQCXvS5T6U7V8W9X0Y1Z2A3B4C5D6E7F8G9H0I1J2K3L4M5
N6O7P8Q9R0S1T2U3V4W5X6Y7Z8A9B0C1D2E3F4G5H6I7J8K9L0M1N2O3P4Q5R6S7T8
U9V0W1X2Y3Z4A5B6C7D8E9F0G1H2I3J4K5L6M7N8O9P0Q1R2S3T4U5V6W7X8Y9Z0A
1B2C3D4E5F6G7H8I9J0K1L2M3N4O5P6Q7R8S9T0U1V2W3X4Y5Z6A7B8C9D0E1F2G3H
4I5J6K7L8M9N0O1P2Q3R4S5T6U7V8W9X0Y1Z2A3B4C5D6E7F8G9H0I1J2K3L4M5N6O
7P8Q9R0
-----END RSA PRIVATE KEY-----";

        /// <summary>
        /// Genera una licencia firmada
        /// </summary>
        public static License GenerateLicense(string licensee, string email, 
            DateTime issuedAt, DateTime expiresAt, 
            int maxFarms = 99, int maxAnimals = 99999, 
            string edition = "PROFESSIONAL")
        {
            var license = new License
            {
                Licensee = licensee,
                Email = email,
                IssuedAt = issuedAt,
                ExpiresAt = expiresAt,
                MaxFarms = maxFarms,
                MaxAnimals = maxAnimals,
                Edition = edition,
                Signature = string.Empty // Se llena después de firmar
            };

                // NOTA: Para demo se deja sin firma. En produccion, usar un servidor seguro.
                // license.Signature = SignLicense(license);

            return license;
        }

        /// <summary>
        /// Firma una licencia usando la clave privada RSA
        /// </summary>
        private static string SignLicense(License license)
        {
            try
            {
                // Crear objeto de licencia sin firma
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

                // Serializar a JSON
                var options = new JsonSerializerOptions
                {
                    PropertyNamingPolicy = JsonNamingPolicy.CamelCase
                };
                var jsonForHash = JsonSerializer.Serialize(licenseForHash, options);
                var dataBytes = Encoding.UTF8.GetBytes(jsonForHash);

                // Firmar con RSA
                using (var rsa = RSA.Create())
                {
                    rsa.ImportFromPem(PrivateKeyPem);
                    var signatureBytes = rsa.SignData(
                        dataBytes,
                        HashAlgorithmName.SHA256,
                        RSASignaturePadding.Pkcs1
                    );
                    return Convert.ToBase64String(signatureBytes);
                }
            }
            catch (Exception ex)
            {
                throw new LicenseException($"Error al firmar licencia: {ex.Message}");
            }
        }

        /// <summary>
        /// Genera un archivo de licencia (.lic) listo para enviar al cliente
        /// </summary>
        public static void SaveLicenseToFile(License license, string filePath)
        {
            try
            {
                var options = new JsonSerializerOptions
                {
                    WriteIndented = true,
                    PropertyNamingPolicy = JsonNamingPolicy.CamelCase
                };
                var json = JsonSerializer.Serialize(license, options);
                File.WriteAllText(filePath, json);
            }
            catch (Exception ex)
            {
                throw new LicenseException($"Error al guardar archivo de licencia: {ex.Message}");
            }
        }

        /// <summary>
        /// Método de utilidad para generar claves RSA (solo para setup inicial)
        /// </summary>
        public static (string publicKey, string privateKey) GenerateRSAKeyPair()
        {
            using (var rsa = RSA.Create(2048))
            {
                var publicKeyPem = rsa.ExportSubjectPublicKeyInfoPem();
                var privateKeyPem = rsa.ExportRSAPrivateKeyPem();
                return (publicKeyPem, privateKeyPem);
            }
        }
    }
}
