using System;
using System.Windows;
using JSGanadero.Data.Db;
using JSGanadero.Core.Licensing;

namespace JSGanadero.App
{
    public partial class App : Application
    {
        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);

            // Paso 1: Validar licencia (lo primero)
            try
            {
                LicenseManager.ValidateLicenseOnStartup();
            }
            catch (LicenseExpiredException ex)
            {
                MessageBox.Show(
                    $"Licencia expirada\n\n{ex.Message}\n\nPor favor, renueve su licencia desde Configuración.",
                    "Hacienda Sinaí - Licencia Vencida",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning
                );
                Shutdown(-1);
                return;
            }
            catch (ClockTamperingException ex)
            {
                MessageBox.Show(
                    $"Error de validación del sistema\n\n{ex.Message}",
                    "Hacienda Sinaí - Error de Seguridad",
                    MessageBoxButton.OK,
                    MessageBoxImage.Stop
                );
                Shutdown(-1);
                return;
            }
            catch (LicenseException ex)
            {
                MessageBox.Show(
                    $"Error de licencia\n\n{ex.Message}",
                    "Hacienda Sinaí - Error",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error
                );
                Shutdown(-1);
                return;
            }

            // Paso 2: Inicializar base de datos
            try
            {
                DbInitializer.EnsureCreatedAndMigrated();
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Error inicializando la base de datos:\n\n" + ex.Message,
                    "Hacienda Sinaí",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error
                );
                Shutdown(-1);
            }
        }
    }
}