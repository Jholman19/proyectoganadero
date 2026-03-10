using System;
using System.IO;
using JSGanadero.Core.Licensing;
using LicenseGen = JSGanadero.Core.Licensing.LicenseGenerator;

class Program
{
    static void Main(string[] args)
    {
        Console.WriteLine("===================================================");
        Console.WriteLine("  Generador de Licencias - Hacienda Sinai");
        Console.WriteLine("===================================================\n");

        string licensee = args.Length > 0 ? args[0] : "Hacienda Sinai - PRUEBA";
        string email = args.Length > 1 ? args[1] : "prueba@haciendasinai.local";
        int days = args.Length > 2 && int.TryParse(args[2], out int d) ? d : 365;

        try
        {
            Console.WriteLine("Generando licencia:");
            Console.WriteLine($"  Licenciatario: {licensee}");
            Console.WriteLine($"  Email: {email}");
            Console.WriteLine($"  Valida por: {days} dias");
            Console.WriteLine();

            var license = LicenseGen.GenerateLicense(
                licensee: licensee,
                email: email,
                issuedAt: DateTime.UtcNow,
                expiresAt: DateTime.UtcNow.AddDays(days)
            );

            var outputPath = args.Length > 3 
                ? args[3]
                : Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.Desktop),
                    $"license_{DateTime.Now:yyyyMMdd_HHmmss}.json"
                );

            LicenseGen.SaveLicenseToFile(license, outputPath);

            Console.WriteLine("EXITO: Licencia generada!\n");
            Console.WriteLine($"Archivo guardado en:");
            Console.WriteLine($"   {outputPath}\n");
            Console.WriteLine("Proximos pasos:");
            Console.WriteLine($"   1. Copiar archivo a: %AppData%\\Local\\JSGanadero\\license.json");
            Console.WriteLine($"   2. Iniciar la aplicacion Hacienda Sinai");
            Console.WriteLine();

            Console.WriteLine("Detalles de la licencia:");
            Console.WriteLine($"  Licenciatario: {license.Licensee}");
            Console.WriteLine($"  Email: {license.Email}");
            Console.WriteLine($"  Emitida: {license.IssuedAt:yyyy-MM-dd HH:mm}");
            Console.WriteLine($"  Vence: {license.ExpiresAt:yyyy-MM-dd HH:mm}");
            Console.WriteLine($"  Edicion: {license.Edition}");
            Console.WriteLine($"  Max Fincas: {license.MaxFarms}");
            Console.WriteLine($"  Max Animales: {license.MaxAnimals}");
            Console.WriteLine($"  Firma: {(string.IsNullOrEmpty(license.Signature) ? "NO FIRMADA" : "VALIDA")}");
            Console.WriteLine();
        }
        catch (Exception ex)
        {
            Console.WriteLine($"ERROR al generar licencia:");
            Console.WriteLine($"   {ex.Message}\n");
            Environment.Exit(1);
        }
    }
}
