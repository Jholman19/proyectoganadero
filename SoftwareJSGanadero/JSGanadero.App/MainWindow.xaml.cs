using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Win32;
using JSGanadero.Core.Licensing;
using JSGanadero.Core.Models;
using JSGanadero.Data.Repositories;
using JSGanadero.Data.Db;

namespace JSGanadero.App
{
    public partial class MainWindow
    {
        private readonly FarmRepository _farmRepository = new();
        private readonly HerdGroupRepository _herdGroupRepository = new();
        private readonly AnimalRepository _animalRepository = new();
        private readonly EventRepository _eventRepository = new();
        private readonly MilkProductionRepository _milkProductionRepository = new();
        private IReadOnlyList<Farm> _farms = Array.Empty<Farm>();
        private IReadOnlyList<HerdGroup> _herdGroups = Array.Empty<HerdGroup>();
        private IReadOnlyList<Animal> _animals = Array.Empty<Animal>();
        private IReadOnlyList<Event> _events = Array.Empty<Event>();
        private IReadOnlyList<Event> _timelineEvents = Array.Empty<Event>();
        private IReadOnlyList<MilkProduction> _milkProductions = Array.Empty<MilkProduction>();
        private Farm? _selectedFarm;
        private HerdGroup? _selectedHerdGroup;
        private Animal? _selectedAnimal;
        private Event? _selectedEvent;
        private MilkProduction? _selectedMilkProduction;
        private string _lastGeneratedReportText = string.Empty;
        private string _lastGeneratedChartText = string.Empty;
        private AnimalHistoryWindow? _animalHistoryWindow;

        public MainWindow()
        {
            InitializeComponent();
            RefreshLicenseInfo();
            RefreshFarms();
            RefreshHerdGroups();
            RefreshAnimalFarms();
            RefreshEventFarms();
            RefreshReportFarms();
            RefreshTimelineFarms();
            InitializeUiDefaults();
            RefreshDashboardSummary();
        }

        private void InitializeUiDefaults()
        {
            AnimalFilterSpeciesComboBox.SelectedIndex = 0;
            AnimalFilterStatusComboBox.SelectedIndex = 0;
            EventScopeComboBox.SelectedIndex = 0;
            ReportStatusComboBox.SelectedIndex = 0;
            DashboardLicenseTextBlock.Text = "sin datos";
            TimelineDetailTextBox.Text = "Sin evento seleccionado.";
            MainTabControl.SelectedIndex = 0;
        }

        private void OnGoDashboardClick(object sender, RoutedEventArgs e)
        {
            MainTabControl.SelectedIndex = 9; // Reportes (vista dashboard real)
            RefreshDashboardSummary();
        }

        private void OnGoGanadoClick(object sender, RoutedEventArgs e)
        {
            MainTabControl.SelectedIndex = 3;
            RefreshAnimalFarms(); // Refrescar las fincas al entrar a la pestaña
        }

        private void OnGoFincasClick(object sender, RoutedEventArgs e)
        {
            MainTabControl.SelectedIndex = 1;
            RefreshFarms(); // Refrescar fincas
        }

        private void OnGoLotesClick(object sender, RoutedEventArgs e)
        {
            MainTabControl.SelectedIndex = 2;
            RefreshHerdGroups(); // Refrescar lotes
        }

        private void OnGoEventosClick(object sender, RoutedEventArgs e)
        {
            MainTabControl.SelectedIndex = 4;
        }

        private void OnGoConfiguracionClick(object sender, RoutedEventArgs e)
        {
            MainTabControl.SelectedIndex = 0;
        }

        private void OnGoLecheraClick(object sender, RoutedEventArgs e)
        {
            MainTabControl.SelectedIndex = 6; // Producción Lechera
            RefreshMilkProductionAnimals();
            RefreshMilkProductionRecords();
        }

        private void OnGoCarneClick(object sender, RoutedEventArgs e)
        {
            MainTabControl.SelectedIndex = 7; // Producción Carne
            RefreshCarneAnimalsCount();
        }

        private void OnGoLevanteClick(object sender, RoutedEventArgs e)
        {
            MainTabControl.SelectedIndex = 8; // Levante/Desarrollo
            RefreshLevanteAnimalsCount();
        }

        private void RefreshCarneAnimalsCount()
        {
            try
            {
                var allAnimals = _animalRepository.GetActive();
                var carneAnimals = allAnimals
                    .Where(a => a.ProductionType != null && 
                               a.ProductionType.Equals("carne", StringComparison.OrdinalIgnoreCase))
                    .ToList();
                
                CarneAnimalsCountTextBlock.Text = $"Total animales CARNE: {carneAnimals.Count}\n\n" +
                    $"💡 Tip: Ve a 'Ganado' y marca tus animales como tipo 'Carne' para verlos aquí.";
            }
            catch
            {
                CarneAnimalsCountTextBlock.Text = "Error al cargar datos. Intenta refrescar.";
            }
        }

        private void RefreshLevanteAnimalsCount()
        {
            try
            {
                var allAnimals = _animalRepository.GetActive();
                var levanteAnimals = allAnimals
                    .Where(a => a.ProductionType != null && 
                               a.ProductionType.Equals("levante", StringComparison.OrdinalIgnoreCase))
                    .ToList();
                
                LevanteAnimalsCountTextBlock.Text = $"Total animales LEVANTE: {levanteAnimals.Count}\n\n" +
                    $"💡 Tip: Ve a 'Ganado' y marca tus animales jóvenes como tipo 'Levante' para trackear su desarrollo.";
            }
            catch
            {
                LevanteAnimalsCountTextBlock.Text = "Error al cargar datos. Intenta refrescar.";
            }
        }

        private void OnLoadLicenseClick(object sender, RoutedEventArgs e)
        {
            var dialog = new OpenFileDialog
            {
                Title = "Seleccionar archivo de licencia",
                Filter = "Archivos de licencia (*.json;*.lic)|*.json;*.lic|Todos los archivos (*.*)|*.*",
                CheckFileExists = true,
                Multiselect = false
            };

            if (dialog.ShowDialog(this) != true)
            {
                return;
            }

            try
            {
                LicenseManager.ImportLicenseFromFile(dialog.FileName);
                RefreshLicenseInfo();

                MessageBox.Show(
                    "✅ Tu licencia fue cargada correctamente.",
                    "Hacienda Sinai",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "No se pudo cargar la licencia:\n\n" + ex.Message,
                    "Hacienda Sinai - Licencia",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }

        private void OnRefreshLicenseClick(object sender, RoutedEventArgs e)
        {
            RefreshLicenseInfo();
        }

        private void RefreshLicenseInfo()
        {
            try
            {
                var license = LicenseManager.LoadLicense();
                var status = license.GetStatus();

                LicenseSummaryTextBlock.Text = "Estado: " + status;
                LicenseDetailTextBlock.Text =
                    $"Titular: {license.Licensee} | Edicion: {license.Edition} | " +
                    $"Vence: {license.ExpiresAt:yyyy-MM-dd}";
                SidebarLicenseStatusTextBlock.Text = "Licencia: " + status;
                DashboardLicenseTextBlock.Text = status;
            }
            catch (LicenseNotFoundException)
            {
                LicenseSummaryTextBlock.Text = "Estado: no encontrada";
                LicenseDetailTextBlock.Text =
                    "No existe licencia en AppData. Cargue un archivo .json o .lic para continuar.";
                SidebarLicenseStatusTextBlock.Text = "Licencia: no encontrada";
                DashboardLicenseTextBlock.Text = "no encontrada";
            }
            catch (Exception ex)
            {
                LicenseSummaryTextBlock.Text = "Estado: error";
                LicenseDetailTextBlock.Text = "Error leyendo licencia: " + ex.Message;
                SidebarLicenseStatusTextBlock.Text = "Licencia: error";
                DashboardLicenseTextBlock.Text = "error";
            }
        }

        private void OnCreateFarmClick(object sender, RoutedEventArgs e)
        {
            try
            {
                var created = _farmRepository.Create(FarmNameTextBox.Text, FarmLocationTextBox.Text);
                RefreshFarms();
                SelectFarmById(created.Id);

                MessageBox.Show(
                    "✅ Tu finca ha sido creada correctamente.",
                    "Hacienda Sinai",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "No se pudo crear la finca:\n\n" + ex.Message,
                    "Hacienda Sinai",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }

        private void OnUpdateFarmClick(object sender, RoutedEventArgs e)
        {
            if (_selectedFarm == null)
            {
                MessageBox.Show(
                    "Selecciona una finca para actualizar.",
                    "Hacienda Sinai",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
                return;
            }

            try
            {
                _farmRepository.Update(_selectedFarm.Id, FarmNameTextBox.Text, FarmLocationTextBox.Text);
                RefreshFarms();
                SelectFarmById(_selectedFarm.Id);

                MessageBox.Show(
                    "✅ Tu finca fue actualizada correctamente.",
                    "Hacienda Sinai",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "No se pudo actualizar la finca:\n\n" + ex.Message,
                    "Hacienda Sinai",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }

        private void OnDeleteFarmClick(object sender, RoutedEventArgs e)
        {
            if (_selectedFarm == null)
            {
                MessageBox.Show(
                    "Selecciona una finca para eliminar.",
                    "Hacienda Sinai",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
                return;
            }

            var confirm = MessageBox.Show(
                $"Se aplicara borrado logico a la finca '{_selectedFarm.Name}'.\n\nDeseas continuar?",
                "Hacienda Sinai",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question);

            if (confirm != MessageBoxResult.Yes)
            {
                return;
            }

            try
            {
                _farmRepository.SoftDelete(_selectedFarm.Id);
                RefreshFarms();
                ClearFarmForm();

                MessageBox.Show(
                    "✅ Tu finca fue eliminada (borrado lógico).",
                    "Hacienda Sinai",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "No se pudo eliminar la finca:\n\n" + ex.Message,
                    "Hacienda Sinai",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }

        private void OnClearFarmFormClick(object sender, RoutedEventArgs e)
        {
            ClearFarmForm();
            FarmsListBox.SelectedItem = null;
        }

        private void OnFarmSelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            _selectedFarm = FarmsListBox.SelectedItem as Farm;
            if (_selectedFarm == null)
            {
                return;
            }

            FarmNameTextBox.Text = _selectedFarm.Name;
            FarmLocationTextBox.Text = _selectedFarm.Location ?? string.Empty;
        }

        private void RefreshFarms()
        {
            var currentHerdFarmId = (HerdFarmComboBox.SelectedItem as Farm)?.Id;

            _farms = _farmRepository.GetActive();
            FarmsListBox.ItemsSource = _farms;
            HerdFarmComboBox.ItemsSource = _farms;

            if (!string.IsNullOrWhiteSpace(currentHerdFarmId))
            {
                foreach (var farm in _farms)
                {
                    if (farm.Id == currentHerdFarmId)
                    {
                        HerdFarmComboBox.SelectedItem = farm;
                        break;
                    }
                }
            }

            if (HerdFarmComboBox.SelectedItem == null && _farms.Count > 0)
            {
                HerdFarmComboBox.SelectedIndex = 0;
            }

            RefreshReportFarms();
            RefreshTimelineFarms();
            RefreshDashboardSummary();
        }

        private void SelectFarmById(string id)
        {
            foreach (var farm in _farms)
            {
                if (farm.Id == id)
                {
                    FarmsListBox.SelectedItem = farm;
                    break;
                }
            }
        }

        private void ClearFarmForm()
        {
            _selectedFarm = null;
            FarmNameTextBox.Text = string.Empty;
            FarmLocationTextBox.Text = string.Empty;
        }

        private void OnHerdFarmSelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            RefreshHerdGroups();
            ClearHerdForm();
        }

        private void OnHerdGroupSelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            _selectedHerdGroup = HerdGroupsListBox.SelectedItem as HerdGroup;
            if (_selectedHerdGroup == null)
            {
                return;
            }

            HerdNameTextBox.Text = _selectedHerdGroup.Name;
            HerdKindTextBox.Text = _selectedHerdGroup.Kind ?? string.Empty;
            HerdIsActiveCheckBox.IsChecked = _selectedHerdGroup.IsActive;
        }

        private void OnCreateHerdGroupClick(object sender, RoutedEventArgs e)
        {
            var farm = HerdFarmComboBox.SelectedItem as Farm;
            if (farm == null)
            {
                MessageBox.Show(
                    "Selecciona una finca para crear el lote/potrero.",
                    "Hacienda Sinai",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
                return;
            }

            try
            {
                var created = _herdGroupRepository.Create(
                    farm.Id,
                    HerdNameTextBox.Text,
                    HerdKindTextBox.Text,
                    HerdIsActiveCheckBox.IsChecked == true);

                RefreshHerdGroups();
                SelectHerdGroupById(created.Id);

                MessageBox.Show(
                    "✅ Tu lote/potrero fue creado correctamente.",
                    "Hacienda Sinai",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "No se pudo crear el lote/potrero:\n\n" + ex.Message,
                    "Hacienda Sinai",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }

        private void OnUpdateHerdGroupClick(object sender, RoutedEventArgs e)
        {
            var farm = HerdFarmComboBox.SelectedItem as Farm;
            if (farm == null)
            {
                MessageBox.Show(
                    "Selecciona una finca para actualizar el lote/potrero.",
                    "Hacienda Sinai",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
                return;
            }

            if (_selectedHerdGroup == null)
            {
                MessageBox.Show(
                    "Selecciona un lote/potrero para actualizar.",
                    "Hacienda Sinai",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
                return;
            }

            try
            {
                _herdGroupRepository.Update(
                    _selectedHerdGroup.Id,
                    farm.Id,
                    HerdNameTextBox.Text,
                    HerdKindTextBox.Text,
                    HerdIsActiveCheckBox.IsChecked == true);

                RefreshHerdGroups();
                SelectHerdGroupById(_selectedHerdGroup.Id);

                MessageBox.Show(
                    "✅ Tu lote/potrero fue actualizado correctamente.",
                    "Hacienda Sinai",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "No se pudo actualizar el lote/potrero:\n\n" + ex.Message,
                    "Hacienda Sinai",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }

        private void OnDeleteHerdGroupClick(object sender, RoutedEventArgs e)
        {
            if (_selectedHerdGroup == null)
            {
                MessageBox.Show(
                    "Selecciona un lote/potrero para eliminar.",
                    "Hacienda Sinai",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
                return;
            }

            var confirm = MessageBox.Show(
                $"Se aplicara borrado logico al lote/potrero '{_selectedHerdGroup.Name}'.\n\nDeseas continuar?",
                "Hacienda Sinai",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question);

            if (confirm != MessageBoxResult.Yes)
            {
                return;
            }

            try
            {
                _herdGroupRepository.SoftDelete(_selectedHerdGroup.Id);
                RefreshHerdGroups();
                ClearHerdForm();

                MessageBox.Show(
                    "✅ Tu lote/potrero fue eliminado (borrado lógico).",
                    "Hacienda Sinai",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "No se pudo eliminar el lote/potrero:\n\n" + ex.Message,
                    "Hacienda Sinai",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }

        private void OnClearHerdFormClick(object sender, RoutedEventArgs e)
        {
            ClearHerdForm();
            HerdGroupsListBox.SelectedItem = null;
        }

        private void RefreshHerdGroups()
        {
            var farm = HerdFarmComboBox.SelectedItem as Farm;
            _herdGroups = farm == null
                ? Array.Empty<HerdGroup>()
                : _herdGroupRepository.GetActiveByFarm(farm.Id);

            HerdGroupsListBox.ItemsSource = _herdGroups;
        }

        private void SelectHerdGroupById(string id)
        {
            foreach (var group in _herdGroups)
            {
                if (group.Id == id)
                {
                    HerdGroupsListBox.SelectedItem = group;
                    break;
                }
            }
        }

        private void ClearHerdForm()
        {
            _selectedHerdGroup = null;
            HerdNameTextBox.Text = string.Empty;
            HerdKindTextBox.Text = string.Empty;
            HerdIsActiveCheckBox.IsChecked = true;
        }

        // ===== ANIMAL CRUD HANDLERS =====

        private void OnAnimalFarmSelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            RefreshAnimalHerdGroups();
            ClearAnimalForm();
        }

        private void OnAnimalHerdGroupSelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            RefreshAnimals();
            ClearAnimalForm();
        }

        private void OnApplyAnimalFiltersClick(object sender, RoutedEventArgs e)
        {
            RefreshAnimals();
        }

        private void OnAnimalSearchTextChanged(object sender, TextChangedEventArgs e)
        {
            RefreshAnimals();
        }

        private void OnClearAnimalFiltersClick(object sender, RoutedEventArgs e)
        {
            AnimalSearchTextBox.Text = string.Empty;
            AnimalFilterSpeciesComboBox.SelectedIndex = 0;
            AnimalFilterStatusComboBox.SelectedIndex = 0;
            RefreshAnimals();
        }

        private void OnAnimalSelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (AnimalsListBox.SelectedItem is Animal animal)
            {
                _selectedAnimal = animal;
                AnimalNameTextBox.Text = animal.Name ?? string.Empty;
                AnimalTagTextBox.Text = animal.Tag;
                SelectComboItemByContent(AnimalSpeciesComboBox, animal.Species, 0);
                SelectComboItemByContent(AnimalSexComboBox, animal.Sex, 0);
                AnimalBreedTextBox.Text = animal.Breed ?? "";
                AnimalColorTextBox.Text = animal.Color ?? "";
                AnimalOriginTextBox.Text = animal.Origin ?? "";
                AnimalBirthDatePicker.SelectedDate = animal.BirthDate;
                AnimalEntryDatePicker.SelectedDate = animal.EntryDate;
                AnimalPurchasePriceTextBox.Text = animal.PurchasePrice?.ToString() ?? "";
                AnimalRfidTextBox.Text = animal.Rfid ?? "";
                SelectComboItemByContent(AnimalStatusComboBox, animal.Status, 0);
                LoadProductionTypeRadioButtons(animal.ProductionType);

                AnimalWeightTextBox.Text = animal.Weight?.ToString() ?? "";
                AnimalIsSickCheckBox.IsChecked = animal.IsSick;
                AnimalWarningTextBox.Text = animal.Warning ?? "";
                AnimalSpecialCareTextBox.Text = animal.SpecialCare ?? "";
                AnimalSuggestionTextBox.Text = animal.Suggestion ?? "";
                AnimalObservationsTextBox.Text = animal.Observations ?? "";

                // Cargar historial de eventos de la vaca
                RefreshAnimalHistory(animal);
                
                // Abrir automáticamente la ventana de historial
                try
                {
                    OpenAnimalHistoryWindow();
                }
                catch (Exception ex)
                {
                    MessageBox.Show(
                        "Error al abrir el historial del animal:\n\n" + ex.Message,
                        "Hacienda Sinaí",
                        MessageBoxButton.OK,
                        MessageBoxImage.Error);
                }
            }
        }

        private void RefreshAnimalHistory(Animal animal)
        {
            // Historial se muestra automáticamente al hacer clic en la tarjeta
        }

        private void OnAnimalFormKeyDown(object sender, System.Windows.Input.KeyEventArgs e)
        {
            if (e.Key == System.Windows.Input.Key.Enter)
            {
                CreateAnimalButton.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent));
                e.Handled = true;
            }
        }

        private void OnCreateAnimalClick(object sender, RoutedEventArgs e)
        {
            try
            {
                var farm = AnimalFarmComboBox.SelectedItem as Farm;
                var herdGroup = AnimalHerdGroupComboBox.SelectedItem as HerdGroup;

                if (farm == null)
                {
                    MessageBox.Show("Seleccione una finca.", "Hacienda Sinai");
                    return;
                }

                if (herdGroup == null)
                {
                    MessageBox.Show("Seleccione un lote/potrero.", "Hacienda Sinai");
                    return;
                }

                if (string.IsNullOrWhiteSpace(AnimalTagTextBox.Text))
                {
                    MessageBox.Show("Ingrese un identificador (tag/arete).", "Hacienda Sinai");
                    return;
                }

                var species = (AnimalSpeciesComboBox.SelectedItem as ComboBoxItem)?.Content.ToString() ?? "bovino";
                var sex = (AnimalSexComboBox.SelectedItem as ComboBoxItem)?.Content.ToString() ?? "M";
                var status = (AnimalStatusComboBox.SelectedItem as ComboBoxItem)?.Content.ToString() ?? "activo";
                var productionType = GetSelectedProductionType();

                DateTime? birthDate = AnimalBirthDatePicker.SelectedDate;
                DateTime? entryDate = AnimalEntryDatePicker.SelectedDate;

                decimal? weight = null;
                if (!string.IsNullOrWhiteSpace(AnimalWeightTextBox.Text) && 
                    decimal.TryParse(AnimalWeightTextBox.Text, out var w))
                {
                    weight = w;
                }

                decimal? purchasePrice = null;
                if (!string.IsNullOrWhiteSpace(AnimalPurchasePriceTextBox.Text) && 
                    decimal.TryParse(AnimalPurchasePriceTextBox.Text, out var pp))
                {
                    purchasePrice = pp;
                }

                bool isSick = AnimalIsSickCheckBox.IsChecked == true;
                string? warning = string.IsNullOrWhiteSpace(AnimalWarningTextBox.Text) ? null : AnimalWarningTextBox.Text;
                string? specialCare = string.IsNullOrWhiteSpace(AnimalSpecialCareTextBox.Text) ? null : AnimalSpecialCareTextBox.Text;
                string? suggestion = string.IsNullOrWhiteSpace(AnimalSuggestionTextBox.Text) ? null : AnimalSuggestionTextBox.Text;
                string? observations = string.IsNullOrWhiteSpace(AnimalObservationsTextBox.Text) ? null : AnimalObservationsTextBox.Text;


                var created = _animalRepository.Create(
                    farm.Id,
                    herdGroup.Id,
                    AnimalNameTextBox.Text,
                    AnimalTagTextBox.Text,
                    AnimalRfidTextBox.Text,
                    species,
                    sex,
                    AnimalBreedTextBox.Text,
                    AnimalColorTextBox.Text,
                    AnimalOriginTextBox.Text,
                    birthDate,
                    entryDate,
                    null,  // ageMonths - calculated from birthDate later
                    null,  // ageDays
                    weight,
                    purchasePrice,
                    isSick,
                    warning,
                    specialCare,
                    suggestion,
                    observations,
                    status,
                    productionType
                );

                RefreshAnimals();
                SelectAnimalById(created.Id);

                MessageBox.Show(
                    "✅ Tu ganado fue creado correctamente.",
                    "Hacienda Sinai",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "No se pudo crear el ganado:\n\n" + ex.Message,
                    "Hacienda Sinai",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }

        private void OnUpdateAnimalClick(object sender, RoutedEventArgs e)
        {
            try
            {
                if (_selectedAnimal == null)
                {
                    MessageBox.Show("Seleccione un ganado para actualizar.", "Hacienda Sinai");
                    return;
                }

                if (string.IsNullOrWhiteSpace(AnimalTagTextBox.Text))
                {
                    MessageBox.Show("Ingrese un identificador (tag/arete).", "Hacienda Sinai");
                    return;
                }

                var species = (AnimalSpeciesComboBox.SelectedItem as ComboBoxItem)?.Content.ToString() ?? "bovino";
                var sex = (AnimalSexComboBox.SelectedItem as ComboBoxItem)?.Content.ToString() ?? "M";
                var status = (AnimalStatusComboBox.SelectedItem as ComboBoxItem)?.Content.ToString() ?? "activo";
                var productionType = GetSelectedProductionType();

                DateTime? birthDate = AnimalBirthDatePicker.SelectedDate;
                DateTime? entryDate = AnimalEntryDatePicker.SelectedDate;

                decimal? weight = null;
                if (!string.IsNullOrWhiteSpace(AnimalWeightTextBox.Text) && 
                    decimal.TryParse(AnimalWeightTextBox.Text, out var w))
                {
                    weight = w;
                }

                decimal? purchasePrice = null;
                if (!string.IsNullOrWhiteSpace(AnimalPurchasePriceTextBox.Text) && 
                    decimal.TryParse(AnimalPurchasePriceTextBox.Text, out var pp))
                {
                    purchasePrice = pp;
                }

                bool isSick = AnimalIsSickCheckBox.IsChecked == true;
                string? warning = string.IsNullOrWhiteSpace(AnimalWarningTextBox.Text) ? null : AnimalWarningTextBox.Text;
                string? specialCare = string.IsNullOrWhiteSpace(AnimalSpecialCareTextBox.Text) ? null : AnimalSpecialCareTextBox.Text;
                string? suggestion = string.IsNullOrWhiteSpace(AnimalSuggestionTextBox.Text) ? null : AnimalSuggestionTextBox.Text;
                string? observations = string.IsNullOrWhiteSpace(AnimalObservationsTextBox.Text) ? null : AnimalObservationsTextBox.Text;

                var updated = _animalRepository.Update(
                    _selectedAnimal.Id,
                    AnimalNameTextBox.Text,
                    AnimalTagTextBox.Text,
                    AnimalRfidTextBox.Text,
                    species,
                    sex,
                    AnimalBreedTextBox.Text,
                    AnimalColorTextBox.Text,
                    AnimalOriginTextBox.Text,
                    birthDate,
                    entryDate,
                    null,
                    null,  // ageDays
                    weight,
                    purchasePrice,
                    isSick,
                    warning,
                    specialCare,
                    suggestion,
                    observations,
                    status,
                    productionType
                );

                RefreshAnimals();
                SelectAnimalById(updated.Id);

                MessageBox.Show(
                    "✅ Tu ganado fue actualizado correctamente.",
                    "Hacienda Sinai",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "No se pudo actualizar el ganado:\n\n" + ex.Message,
                    "Hacienda Sinai",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }

        private void OnDeleteAnimalClick(object sender, RoutedEventArgs e)
        {
            try
            {
                if (_selectedAnimal == null)
                {
                    MessageBox.Show("Seleccione un ganado para eliminar.", "Hacienda Sinai");
                    return;
                }

                var result = MessageBox.Show(
                    $"Eliminar (borrado logico): {_selectedAnimal.DisplayName}?",
                    "Hacienda Sinai - Confirmar",
                    MessageBoxButton.YesNo,
                    MessageBoxImage.Question);

                if (result != MessageBoxResult.Yes)
                {
                    return;
                }

                _animalRepository.SoftDelete(_selectedAnimal.Id);
                RefreshAnimals();
                ClearAnimalForm();

                MessageBox.Show(
                    "✅ Tu ganado fue eliminado (borrado lógico).",
                    "Hacienda Sinai",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "No se pudo eliminar el ganado:\n\n" + ex.Message,
                    "Hacienda Sinai",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }

        private void OnClearAnimalFormClick(object sender, RoutedEventArgs e)
        {
            ClearAnimalForm();
            AnimalsListBox.SelectedItem = null;
        }

        private void OnViewAnimalHistoryClick(object sender, RoutedEventArgs e)
        {
            if (_selectedAnimal == null)
            {
                MessageBox.Show("Seleccione un animal para ver su historial completo.", "Hacienda Sinaí");
                return;
            }

            try
            {
                OpenAnimalHistoryWindow();
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Error al abrir el historial del animal:\n\n" + ex.Message,
                    "Hacienda Sinaí",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }

        private void RefreshAnimalFarms()
        {
            var currentFarmId = (AnimalFarmComboBox.SelectedItem as Farm)?.Id;
            _farms = _farmRepository.GetActive();
            AnimalFarmComboBox.ItemsSource = _farms;

            if (!string.IsNullOrWhiteSpace(currentFarmId))
            {
                foreach (var farm in _farms)
                {
                    if (farm.Id == currentFarmId)
                    {
                        AnimalFarmComboBox.SelectedItem = farm;
                        break;
                    }
                }
            }

            if (AnimalFarmComboBox.SelectedItem == null && _farms.Count > 0)
            {
                AnimalFarmComboBox.SelectedIndex = 0;
            }

            RefreshAnimalHerdGroups();
        }

        private void RefreshAnimalHerdGroups()
        {
            var currentGroupId = (AnimalHerdGroupComboBox.SelectedItem as HerdGroup)?.Id;
            var farm = AnimalFarmComboBox.SelectedItem as Farm;
            _herdGroups = farm == null
                ? Array.Empty<HerdGroup>()
                : _herdGroupRepository.GetActiveByFarm(farm.Id);

            AnimalHerdGroupComboBox.ItemsSource = _herdGroups;

            if (!string.IsNullOrWhiteSpace(currentGroupId))
            {
                foreach (var group in _herdGroups)
                {
                    if (group.Id == currentGroupId)
                    {
                        AnimalHerdGroupComboBox.SelectedItem = group;
                        break;
                    }
                }
            }

            if (AnimalHerdGroupComboBox.SelectedItem == null && _herdGroups.Count > 0)
            {
                AnimalHerdGroupComboBox.SelectedIndex = 0;
            }
            else if (_herdGroups.Count == 0)
            {
                AnimalHerdGroupComboBox.SelectedIndex = -1;
            }
        }

        private void RefreshAnimals()
        {
            var herdGroup = AnimalHerdGroupComboBox.SelectedItem as HerdGroup;
            var source = herdGroup == null
                ? Array.Empty<Animal>()
                : _animalRepository.GetByHerdGroup(herdGroup.Id);

            var filtered = source.AsEnumerable();

            var tagSearch = AnimalSearchTextBox.Text?.Trim() ?? string.Empty;
            if (!string.IsNullOrWhiteSpace(tagSearch))
            {
                filtered = filtered.Where(a =>
                    (a.Tag?.Contains(tagSearch, StringComparison.OrdinalIgnoreCase) == true) ||
                    (a.Name?.Contains(tagSearch, StringComparison.OrdinalIgnoreCase) == true));
            }

            var speciesFilter = (AnimalFilterSpeciesComboBox.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? "todas";
            if (!speciesFilter.Equals("todas", StringComparison.OrdinalIgnoreCase))
            {
                filtered = filtered.Where(a => string.Equals(a.Species, speciesFilter, StringComparison.OrdinalIgnoreCase));
            }

            var statusFilter = (AnimalFilterStatusComboBox.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? "todos";
            if (!statusFilter.Equals("todos", StringComparison.OrdinalIgnoreCase))
            {
                filtered = filtered.Where(a => string.Equals(a.Status, statusFilter, StringComparison.OrdinalIgnoreCase));
            }

            _animals = filtered.ToList();

            AnimalsListBox.ItemsSource = _animals;
            RefreshTimelineAnimals();
            RefreshDashboardSummary();
        }

        private void SelectAnimalById(string id)
        {
            foreach (var animal in _animals)
            {
                if (animal.Id == id)
                {
                    AnimalsListBox.SelectedItem = animal;
                    break;
                }
            }
        }

        private void ClearAnimalForm()
        {
            _selectedAnimal = null;
            AnimalNameTextBox.Text = string.Empty;
            AnimalTagTextBox.Text = string.Empty;
            AnimalSpeciesComboBox.SelectedIndex = 0;
            AnimalSexComboBox.SelectedIndex = 0;
            AnimalBreedTextBox.Text = string.Empty;
            AnimalColorTextBox.Text = string.Empty;
            AnimalOriginTextBox.Text = string.Empty;
            AnimalBirthDatePicker.SelectedDate = null;
            AnimalEntryDatePicker.SelectedDate = null;
            AnimalPurchasePriceTextBox.Text = string.Empty;
            AnimalRfidTextBox.Text = string.Empty;
            AnimalStatusComboBox.SelectedIndex = 0;
            LoadProductionTypeRadioButtons(null);
            // History displayed auto on card click
            AnimalWeightTextBox.Text = string.Empty;
            AnimalIsSickCheckBox.IsChecked = false;
            AnimalWarningTextBox.Text = string.Empty;
            AnimalSpecialCareTextBox.Text = string.Empty;
            AnimalSuggestionTextBox.Text = string.Empty;
            AnimalObservationsTextBox.Text = string.Empty;
        }

        private static void SelectComboItemByContent(ComboBox comboBox, string? value, int defaultIndex)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                comboBox.SelectedIndex = defaultIndex;
                return;
            }

            foreach (var item in comboBox.Items)
            {
                if (item is ComboBoxItem comboItem)
                {
                    var content = comboItem.Content?.ToString();
                    if (string.Equals(content, value, StringComparison.OrdinalIgnoreCase))
                    {
                        comboBox.SelectedItem = comboItem;
                        return;
                    }
                }
            }

            comboBox.SelectedIndex = defaultIndex;
        }

        // ===== EVENT CRUD HANDLERS =====

        private void OnEventFarmSelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            RefreshEventHerdGroups();
            RefreshEventAnimals();
            RefreshEvents();
            ClearEventForm();
        }

        private void OnEventScopeSelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            var selectedIndex = EventScopeComboBox.SelectedIndex;

            // Finca completa (0)
            if (selectedIndex == 0)
            {
                EventHerdGroupLabel.Visibility = Visibility.Collapsed;
                EventHerdGroupComboBox.Visibility = Visibility.Collapsed;
                EventAnimalLabel.Visibility = Visibility.Collapsed;
                EventAnimalComboBox.Visibility = Visibility.Collapsed;
            }
            // Lote especifico (1)
            else if (selectedIndex == 1)
            {
                EventHerdGroupLabel.Visibility = Visibility.Visible;
                EventHerdGroupComboBox.Visibility = Visibility.Visible;
                EventAnimalLabel.Visibility = Visibility.Collapsed;
                EventAnimalComboBox.Visibility = Visibility.Collapsed;
            }
            // Animal especifico (2)
            else if (selectedIndex == 2)
            {
                EventHerdGroupLabel.Visibility = Visibility.Collapsed;
                EventHerdGroupComboBox.Visibility = Visibility.Collapsed;
                EventAnimalLabel.Visibility = Visibility.Visible;
                EventAnimalComboBox.Visibility = Visibility.Visible;
            }

            RefreshEvents();
            ClearEventForm();
        }

        private void OnEventHerdGroupSelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            RefreshEvents();
            ClearEventForm();
        }

        private void OnEventAnimalSelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            RefreshEvents();
            ClearEventForm();
        }

        private void OnEventSelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (EventsListBox.SelectedItem is Event evt)
            {
                _selectedEvent = evt;
                EventTypeComboBox.SelectedItem = evt.Type;
                EventSubtypeTextBox.Text = evt.Subtype ?? "";
                EventDatePicker.SelectedDate = evt.EventDate;
                EventNoteTextBox.Text = evt.Note ?? "";
            }
        }

        private void OnCreateEventClick(object sender, RoutedEventArgs e)
        {
            try
            {
                var farm = EventFarmComboBox.SelectedItem as Farm;
                if (farm == null)
                {
                    MessageBox.Show("Seleccione una finca.", "Hacienda Sinai");
                    return;
                }

                var type = (EventTypeComboBox.SelectedItem as ComboBoxItem)?.Content.ToString();
                if (string.IsNullOrWhiteSpace(type))
                {
                    MessageBox.Show("Seleccione un tipo de evento.", "Hacienda Sinai");
                    return;
                }

                if (!EventDatePicker.SelectedDate.HasValue)
                {
                    MessageBox.Show("Seleccione la fecha del evento.", "Hacienda Sinai");
                    return;
                }
                var eventDate = EventDatePicker.SelectedDate.Value;

                string? animalId = null;
                string? groupId = null;

                var scopeIndex = EventScopeComboBox.SelectedIndex;
                if (scopeIndex == 1) // Lote especifico
                {
                    var herdGroup = EventHerdGroupComboBox.SelectedItem as HerdGroup;
                    if (herdGroup == null)
                    {
                        MessageBox.Show("Seleccione un lote/potrero.", "Hacienda Sinai");
                        return;
                    }
                    groupId = herdGroup.Id;
                }
                else if (scopeIndex == 2) // Animal especifico
                {
                    var animal = EventAnimalComboBox.SelectedItem as Animal;
                    if (animal == null)
                    {
                        MessageBox.Show("Seleccione un animal.", "Hacienda Sinai");
                        return;
                    }
                    animalId = animal.Id;
                }

                var subtype = string.IsNullOrWhiteSpace(EventSubtypeTextBox.Text) 
                    ? null 
                    : EventSubtypeTextBox.Text;
                var note = string.IsNullOrWhiteSpace(EventNoteTextBox.Text) 
                    ? null 
                    : EventNoteTextBox.Text;

                var created = _eventRepository.Create(
                    farm.Id,
                    animalId,
                    groupId,
                    type,
                    subtype,
                    eventDate,
                    note
                );

                RefreshEvents();
                SelectEventById(created.Id);

                MessageBox.Show(
                    "✅ Tu evento fue creado correctamente.",
                    "Hacienda Sinai",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "No se pudo crear el evento:\n\n" + ex.Message,
                    "Hacienda Sinai",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }

        private void OnUpdateEventClick(object sender, RoutedEventArgs e)
        {
            try
            {
                if (_selectedEvent == null)
                {
                    MessageBox.Show("Seleccione un evento para actualizar.", "Hacienda Sinai");
                    return;
                }

                var type = (EventTypeComboBox.SelectedItem as ComboBoxItem)?.Content.ToString();
                if (string.IsNullOrWhiteSpace(type))
                {
                    MessageBox.Show("Seleccione un tipo de evento.", "Hacienda Sinai");
                    return;
                }

                if (!EventDatePicker.SelectedDate.HasValue)
                {
                    MessageBox.Show("Seleccione la fecha del evento.", "Hacienda Sinai");
                    return;
                }
                var eventDate = EventDatePicker.SelectedDate.Value;

                var subtype = string.IsNullOrWhiteSpace(EventSubtypeTextBox.Text) 
                    ? null 
                    : EventSubtypeTextBox.Text;
                var note = string.IsNullOrWhiteSpace(EventNoteTextBox.Text) 
                    ? null 
                    : EventNoteTextBox.Text;

                var updated = _eventRepository.Update(
                    _selectedEvent.Id,
                    type,
                    subtype,
                    eventDate,
                    note
                );

                RefreshEvents();
                SelectEventById(updated.Id);

                MessageBox.Show(
                    "✅ Tu evento fue actualizado correctamente.",
                    "Hacienda Sinai",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "No se pudo actualizar el evento:\n\n" + ex.Message,
                    "Hacienda Sinai",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }

        private void OnDeleteEventClick(object sender, RoutedEventArgs e)
        {
            try
            {
                if (_selectedEvent == null)
                {
                    MessageBox.Show("Seleccione un evento para eliminar.", "Hacienda Sinai");
                    return;
                }

                var result = MessageBox.Show(
                    $"Eliminar (borrado logico): {_selectedEvent.DisplayName}?",
                    "Hacienda Sinai - Confirmar",
                    MessageBoxButton.YesNo,
                    MessageBoxImage.Question);

                if (result != MessageBoxResult.Yes)
                {
                    return;
                }

                _eventRepository.SoftDelete(_selectedEvent.Id);
                RefreshEvents();
                ClearEventForm();

                MessageBox.Show(
                    "✅ Tu evento fue eliminado (borrado lógico).",
                    "Hacienda Sinai",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "No se pudo eliminar el evento:\n\n" + ex.Message,
                    "Hacienda Sinai",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }

        private void OnClearEventFormClick(object sender, RoutedEventArgs e)
        {
            ClearEventForm();
            EventsListBox.SelectedItem = null;
        }

        private void RefreshEventFarms()
        {
            _farms = _farmRepository.GetActive();
            EventFarmComboBox.ItemsSource = _farms;
        }

        private void RefreshEventHerdGroups()
        {
            var farm = EventFarmComboBox.SelectedItem as Farm;
            _herdGroups = farm == null
                ? Array.Empty<HerdGroup>()
                : _herdGroupRepository.GetActiveByFarm(farm.Id);

            EventHerdGroupComboBox.ItemsSource = _herdGroups;
            EventHerdGroupComboBox.SelectedIndex = -1;
        }

        private void RefreshEventAnimals()
        {
            var farm = EventFarmComboBox.SelectedItem as Farm;
            _animals = farm == null
                ? Array.Empty<Animal>()
                : _animalRepository.GetByFarm(farm.Id);

            EventAnimalComboBox.ItemsSource = _animals;
            EventAnimalComboBox.SelectedIndex = -1;
        }

        private void RefreshEvents()
        {
            var farm = EventFarmComboBox.SelectedItem as Farm;
            if (farm == null)
            {
                _events = Array.Empty<Event>();
                EventsListBox.ItemsSource = _events;
                return;
            }

            var scopeIndex = EventScopeComboBox.SelectedIndex;

            // Finca completa
            if (scopeIndex == 0)
            {
                _events = _eventRepository.GetByFarm(farm.Id);
            }
            // Lote especifico
            else if (scopeIndex == 1)
            {
                var herdGroup = EventHerdGroupComboBox.SelectedItem as HerdGroup;
                _events = herdGroup == null
                    ? Array.Empty<Event>()
                    : _eventRepository.GetByHerdGroup(herdGroup.Id);
            }
            // Animal especifico
            else if (scopeIndex == 2)
            {
                var animal = EventAnimalComboBox.SelectedItem as Animal;
                _events = animal == null
                    ? Array.Empty<Event>()
                    : _eventRepository.GetByAnimal(animal.Id);
            }
            else
            {
                _events = _eventRepository.GetByFarm(farm.Id);
            }

            EventsListBox.ItemsSource = _events;
            RefreshDashboardSummary();
        }

        private void SelectEventById(string id)
        {
            foreach (var evt in _events)
            {
                if (evt.Id == id)
                {
                    EventsListBox.SelectedItem = evt;
                    break;
                }
            }
        }

        private void ClearEventForm()
        {
            _selectedEvent = null;
            EventTypeComboBox.SelectedIndex = 0;
            EventSubtypeTextBox.Text = string.Empty;
            EventDatePicker.SelectedDate = DateTime.Now;
            EventNoteTextBox.Text = string.Empty;
        }

        // ===== REPORT HANDLERS =====

        private void RefreshReportFarms()
        {
            var farms = _farmRepository.GetActive();
            ReportStockFarmComboBox.ItemsSource = farms;
            ReportEventsFarmComboBox.ItemsSource = farms;
            ReportStatusFarmComboBox.ItemsSource = farms;
        }

        private void OnGenerateStockReportClick(object sender, RoutedEventArgs e)
        {
            try
            {
                var farm = ReportStockFarmComboBox.SelectedItem as Farm;
                if (farm == null)
                {
                    MessageBox.Show("Seleccione una finca.", "Hacienda Sinai");
                    return;
                }

                var animals = _animalRepository.GetByFarm(farm.Id);
                var groupedBySpecies = new Dictionary<string, int>();

                foreach (var animal in animals)
                {
                    var species = animal.Species ?? "sin especie";
                    if (!groupedBySpecies.ContainsKey(species))
                    {
                        groupedBySpecies[species] = 0;
                    }
                    groupedBySpecies[species]++;
                }

                var report = new System.Text.StringBuilder();
                report.AppendLine("========================================");
                report.AppendLine($"REPORTE DE STOCK - {farm.Name}");
                report.AppendLine($"Fecha: {DateTime.Now:yyyy-MM-dd HH:mm}");
                report.AppendLine("========================================\n");

                report.AppendLine($"Total de animales: {animals.Count}\n");

                if (groupedBySpecies.Count > 0)
                {
                    report.AppendLine("Distribucion por especie:");
                    report.AppendLine("----------------------------------------");
                    foreach (var kvp in groupedBySpecies)
                    {
                        report.AppendLine($"  {kvp.Key,-20} {kvp.Value,5} animales");
                    }
                }
                else
                {
                    report.AppendLine("No hay animales registrados en esta finca.");
                }

                report.AppendLine("\n========================================");

                SetReportOutput(report.ToString(), BuildSpeciesChart(groupedBySpecies));
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Error generando reporte:\n\n" + ex.Message,
                    "Hacienda Sinai",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }

        private void OnGenerateEventsReportClick(object sender, RoutedEventArgs e)
        {
            try
            {
                var farm = ReportEventsFarmComboBox.SelectedItem as Farm;
                if (farm == null)
                {
                    MessageBox.Show("Seleccione una finca.", "Hacienda Sinai");
                    return;
                }

                if (!int.TryParse(ReportEventsDaysTextBox.Text, out var days) || days <= 0)
                {
                    MessageBox.Show("Ingrese un numero de dias valido.", "Hacienda Sinai");
                    return;
                }

                var fromDate = DateTime.Now.AddDays(-days);
                var toDate = DateTime.Now;
                var events = _eventRepository.GetByDateRange(farm.Id, fromDate, toDate);

                var report = new System.Text.StringBuilder();
                report.AppendLine("========================================");
                report.AppendLine($"REPORTE DE EVENTOS RECIENTES - {farm.Name}");
                report.AppendLine($"Periodo: ultimos {days} dias");
                report.AppendLine($"Fecha: {DateTime.Now:yyyy-MM-dd HH:mm}");
                report.AppendLine("========================================\n");

                report.AppendLine($"Total de eventos: {events.Count}\n");

                if (events.Count > 0)
                {
                    // Group by type
                    var groupedByType = new Dictionary<string, int>();
                    foreach (var evt in events)
                    {
                        if (!groupedByType.ContainsKey(evt.Type))
                        {
                            groupedByType[evt.Type] = 0;
                        }
                        groupedByType[evt.Type]++;
                    }

                    report.AppendLine("Resumen por tipo:");
                    report.AppendLine("----------------------------------------");
                    foreach (var kvp in groupedByType)
                    {
                        report.AppendLine($"  {kvp.Key,-20} {kvp.Value,5} eventos");
                    }

                    report.AppendLine("\nDetalle (ultimos 20 eventos):");
                    report.AppendLine("----------------------------------------");
                    var top20 = events.Take(20);
                    foreach (var evt in top20)
                    {
                        var subtypeInfo = string.IsNullOrWhiteSpace(evt.Subtype) ? "" : $" - {evt.Subtype}";
                        report.AppendLine($"  [{evt.EventDate:yyyy-MM-dd}] {evt.Type}{subtypeInfo}");
                        report.AppendLine($"    Alcance: {evt.Scope}");
                        if (!string.IsNullOrWhiteSpace(evt.Note))
                        {
                            var notePreview = evt.Note.Length > 60 ? evt.Note.Substring(0, 60) + "..." : evt.Note;
                            report.AppendLine($"    Nota: {notePreview}");
                        }
                        report.AppendLine();
                    }

                    if (events.Count > 20)
                    {
                        report.AppendLine($"... y {events.Count - 20} eventos mas.");
                    }
                }
                else
                {
                    report.AppendLine("No hay eventos registrados en este periodo.");
                }

                report.AppendLine("\n========================================");

                SetReportOutput(report.ToString(), "Visualizacion: reporte de eventos (sin grafica).\nUse busqueda por texto para filtrar lineas.");
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Error generando reporte:\n\n" + ex.Message,
                    "Hacienda Sinai",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }

        private void OnGenerateStatusReportClick(object sender, RoutedEventArgs e)
        {
            try
            {
                var farm = ReportStatusFarmComboBox.SelectedItem as Farm;
                if (farm == null)
                {
                    MessageBox.Show("Seleccione una finca.", "Hacienda Sinai");
                    return;
                }

                var status = (ReportStatusComboBox.SelectedItem as ComboBoxItem)?.Content.ToString();
                if (string.IsNullOrWhiteSpace(status))
                {
                    MessageBox.Show("Seleccione un estado.", "Hacienda Sinai");
                    return;
                }

                var animals = _animalRepository.GetByStatus(farm.Id, status);

                var report = new System.Text.StringBuilder();
                report.AppendLine("========================================");
                report.AppendLine($"LISTA POR ESTADO - {farm.Name}");
                report.AppendLine($"Estado: {status}");
                report.AppendLine($"Fecha: {DateTime.Now:yyyy-MM-dd HH:mm}");
                report.AppendLine("========================================\n");

                report.AppendLine($"Total: {animals.Count} animales\n");

                if (animals.Count > 0)
                {
                    report.AppendLine("Detalle:");
                    report.AppendLine("----------------------------------------");
                    report.AppendLine($"  {"Tag",-15} {"Especie",-15} {"Sexo",-8} {"Edad (meses)",-15}");
                    report.AppendLine("----------------------------------------");

                    foreach (var animal in animals)
                    {
                        var species = animal.Species ?? "N/A";
                        var sex = animal.Sex ?? "N/A";
                        var ageMonths = animal.AgeMonths?.ToString() ?? "N/A";
                        report.AppendLine($"  {animal.Tag,-15} {species,-15} {sex,-8} {ageMonths,-15}");
                    }
                }
                else
                {
                    report.AppendLine($"No hay animales con estado '{status}' en esta finca.");
                }

                report.AppendLine("\n========================================");

                SetReportOutput(report.ToString(), "Visualizacion: lista por estado (sin grafica).\nPuede exportar el resultado a CSV.");
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Error generando reporte:\n\n" + ex.Message,
                    "Hacienda Sinai",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }

        private void SetReportOutput(string reportText, string chartText)
        {
            _lastGeneratedReportText = reportText;
            _lastGeneratedChartText = chartText;
            ReportResultsTextBlock.Text = reportText;
            ReportChartTextBlock.Text = chartText;
        }

        private static string BuildSpeciesChart(Dictionary<string, int> groupedBySpecies)
        {
            if (groupedBySpecies.Count == 0)
            {
                return "Visualizacion: sin datos para graficar.";
            }

            var max = groupedBySpecies.Values.Max();
            var sb = new StringBuilder();
            sb.AppendLine("Visualizacion simple (barras):");

            foreach (var kvp in groupedBySpecies.OrderByDescending(x => x.Value))
            {
                var barLength = max == 0 ? 0 : (int)Math.Round((kvp.Value / (double)max) * 20);
                var bar = new string('#', barLength);
                sb.AppendLine($"{kvp.Key,-12} | {bar,-20} ({kvp.Value})");
            }

            return sb.ToString();
        }

        private void OnSearchInReportClick(object sender, RoutedEventArgs e)
        {
            var keyword = ReportSearchTextBox.Text?.Trim() ?? string.Empty;
            if (string.IsNullOrWhiteSpace(keyword))
            {
                ReportResultsTextBlock.Text = string.IsNullOrWhiteSpace(_lastGeneratedReportText)
                    ? "Los resultados apareceran aqui..."
                    : _lastGeneratedReportText;
                ReportChartTextBlock.Text = string.IsNullOrWhiteSpace(_lastGeneratedChartText)
                    ? "Visualizacion simple aparecera aqui."
                    : _lastGeneratedChartText;
                return;
            }

            var lines = (_lastGeneratedReportText ?? string.Empty)
                .Split(new[] { "\r\n", "\n" }, StringSplitOptions.None)
                .Where(l => l.Contains(keyword, StringComparison.OrdinalIgnoreCase))
                .ToList();

            ReportResultsTextBlock.Text = lines.Count == 0
                ? $"No se encontraron coincidencias para: {keyword}"
                : string.Join(Environment.NewLine, lines);
        }

        private void OnExportReportCsvClick(object sender, RoutedEventArgs e)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(_lastGeneratedReportText))
                {
                    MessageBox.Show("Primero genera un reporte.", "Hacienda Sinai");
                    return;
                }

                var dialog = new SaveFileDialog
                {
                    Title = "Exportar reporte a CSV",
                    Filter = "CSV (*.csv)|*.csv",
                    DefaultExt = "csv",
                    FileName = $"Reporte_{DateTime.Now:yyyyMMdd_HHmmss}.csv"
                };

                if (dialog.ShowDialog(this) != true)
                {
                    return;
                }

                var lines = _lastGeneratedReportText.Split(new[] { "\r\n", "\n" }, StringSplitOptions.None);
                using var writer = new StreamWriter(dialog.FileName, false, Encoding.UTF8);
                writer.WriteLine("linea,contenido");
                for (var i = 0; i < lines.Length; i++)
                {
                    var content = lines[i].Replace("\"", "\"\"");
                    writer.WriteLine($"{i + 1},\"{content}\"");
                }

                MessageBox.Show("Reporte exportado correctamente.", "Hacienda Sinai");
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error exportando CSV:\n\n" + ex.Message, "Hacienda Sinai", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        // ===== TIMELINE =====

        private void RefreshTimelineFarms()
        {
            TimelineFarmComboBox.ItemsSource = _farmRepository.GetActive();
            if (TimelineFarmComboBox.SelectedIndex < 0 && TimelineFarmComboBox.Items.Count > 0)
            {
                TimelineFarmComboBox.SelectedIndex = 0;
            }
        }

        private void OnTimelineFarmSelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            RefreshTimelineAnimals();
            RefreshTimelineEvents();
        }

        private void RefreshTimelineAnimals()
        {
            var farm = TimelineFarmComboBox.SelectedItem as Farm;
            TimelineAnimalComboBox.ItemsSource = farm == null
                ? Array.Empty<Animal>()
                : _animalRepository.GetByFarm(farm.Id);
            if (TimelineAnimalComboBox.SelectedIndex < 0 && TimelineAnimalComboBox.Items.Count > 0)
            {
                TimelineAnimalComboBox.SelectedIndex = 0;
            }
        }

        private void OnTimelineAnimalSelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            RefreshTimelineEvents();
        }

        private void RefreshTimelineEvents()
        {
            var animal = TimelineAnimalComboBox.SelectedItem as Animal;
            _timelineEvents = animal == null
                ? Array.Empty<Event>()
                : _eventRepository.GetByAnimal(animal.Id);

            TimelineEventsListBox.ItemsSource = _timelineEvents;
            TimelineSummaryTextBlock.Text = animal == null
                ? "Seleccione un animal para ver su linea de tiempo."
                : $"Animal: {animal.DisplayName} | Eventos: {_timelineEvents.Count}";

            TimelineDetailTextBox.Text = _timelineEvents.Count == 0
                ? "Sin eventos registrados para este animal."
                : "Seleccione un evento para ver detalle.";
        }

        private void OnTimelineEventSelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (TimelineEventsListBox.SelectedItem is not Event evt)
            {
                return;
            }

            var sb = new StringBuilder();
            sb.AppendLine($"Tipo: {evt.Type}");
            sb.AppendLine($"Subtipo: {evt.Subtype ?? "N/A"}");
            sb.AppendLine($"Fecha: {evt.EventDate:yyyy-MM-dd}");
            sb.AppendLine($"Alcance: {evt.Scope}");
            sb.AppendLine($"Nota: {evt.Note ?? "Sin nota"}");
            sb.AppendLine($"Creado: {evt.CreatedAt:yyyy-MM-dd HH:mm}");
            sb.AppendLine($"Actualizado: {evt.UpdatedAt:yyyy-MM-dd HH:mm}");
            TimelineDetailTextBox.Text = sb.ToString();
        }

        private void OnExportTimelineCsvClick(object sender, RoutedEventArgs e)
        {
            try
            {
                var animal = TimelineAnimalComboBox.SelectedItem as Animal;
                if (animal == null)
                {
                    MessageBox.Show("Seleccione un animal.", "Hacienda Sinai");
                    return;
                }

                if (_timelineEvents.Count == 0)
                {
                    MessageBox.Show("El animal no tiene eventos para exportar.", "Hacienda Sinai");
                    return;
                }

                var dialog = new SaveFileDialog
                {
                    Title = "Exportar timeline a CSV",
                    Filter = "CSV (*.csv)|*.csv",
                    DefaultExt = "csv",
                    FileName = $"Timeline_{animal.Tag}_{DateTime.Now:yyyyMMdd_HHmmss}.csv"
                };

                if (dialog.ShowDialog(this) != true)
                {
                    return;
                }

                using var writer = new StreamWriter(dialog.FileName, false, Encoding.UTF8);
                writer.WriteLine("fecha,tipo,subtipo,alcance,nota");
                foreach (var evt in _timelineEvents)
                {
                    writer.WriteLine(
                        $"{evt.EventDate:yyyy-MM-dd},\"{(evt.Type ?? string.Empty).Replace("\"", "\"\"")}\",\"{(evt.Subtype ?? string.Empty).Replace("\"", "\"\"")}\",\"{(evt.Scope ?? string.Empty).Replace("\"", "\"\"")}\",\"{(evt.Note ?? string.Empty).Replace("\"", "\"\"")}\"");
                }

                MessageBox.Show("Timeline exportado correctamente.", "Hacienda Sinai");
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error exportando timeline:\n\n" + ex.Message, "Hacienda Sinai", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void RefreshDashboardSummary()
        {
            try
            {
                DashboardAnimalsTextBlock.Text = _animalRepository.GetActive().Count.ToString();
                DashboardFarmsTextBlock.Text = _farmRepository.GetActive().Count.ToString();
                var recent = _eventRepository.GetActive().Count(x => x.EventDate >= DateTime.Now.AddDays(-7));
                DashboardRecentEventsTextBlock.Text = recent.ToString();
            }
            catch
            {
                DashboardAnimalsTextBlock.Text = "-";
                DashboardFarmsTextBlock.Text = "-";
                DashboardRecentEventsTextBlock.Text = "-";
            }
        }

        // ===== BACKUP/RESTORE HANDLERS =====

        private void OnCreateBackupClick(object sender, RoutedEventArgs e)
        {
            try
            {
                var dialog = new SaveFileDialog
                {
                    Title = "Guardar respaldo",
                    Filter = "Archivo ZIP (*.zip)|*.zip",
                    DefaultExt = "zip",
                    FileName = $"JSGanadero_Backup_{DateTime.Now:yyyyMMdd_HHmmss}.zip"
                };

                if (dialog.ShowDialog(this) != true)
                {
                    return;
                }

                var appDataFolder = DbPaths.GetAppDataFolder();
                var dbFilePath = DbPaths.GetDbFilePath();
                var licenseFilePath = Path.Combine(appDataFolder, "license.json");

                // Check if DB exists
                if (!File.Exists(dbFilePath))
                {
                    MessageBox.Show(
                        "No se encontro la base de datos para respaldar.",
                        "Hacienda Sinai",
                        MessageBoxButton.OK,
                        MessageBoxImage.Warning);
                    return;
                }

                // Create ZIP
                if (File.Exists(dialog.FileName))
                {
                    File.Delete(dialog.FileName);
                }

                using (var archive = ZipFile.Open(dialog.FileName, ZipArchiveMode.Create))
                {
                    // Add database
                    archive.CreateEntryFromFile(dbFilePath, "jsganadero.db");

                    // Add license if exists
                    if (File.Exists(licenseFilePath))
                    {
                        archive.CreateEntryFromFile(licenseFilePath, "license.json");
                    }

                    // Add metadata file
                    var metadataEntry = archive.CreateEntry("backup_info.txt");
                    using (var writer = new StreamWriter(metadataEntry.Open()))
                    {
                        writer.WriteLine($"JSGanadero Backup");
                        writer.WriteLine($"Fecha: {DateTime.Now:yyyy-MM-dd HH:mm:ss}");
                        writer.WriteLine($"Version: 1.0");
                        writer.WriteLine($"Base de datos: jsganadero.db");
                        writer.WriteLine($"Licencia incluida: {File.Exists(licenseFilePath)}");
                    }
                }

                MessageBox.Show(
                    $"Respaldo creado exitosamente:\n\n{dialog.FileName}",
                    "Hacienda Sinai",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Error creando respaldo:\n\n" + ex.Message,
                    "Hacienda Sinai",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }

        private void OnRestoreBackupClick(object sender, RoutedEventArgs e)
        {
            try
            {
                var result = MessageBox.Show(
                    "ADVERTENCIA: Restaurar un respaldo reemplazara TODOS los datos actuales.\n\n" +
                    "Se recomienda crear un respaldo de los datos actuales antes de continuar.\n\n" +
                    "¿Desea continuar?",
                    "Hacienda Sinai - Confirmar Restauracion",
                    MessageBoxButton.YesNo,
                    MessageBoxImage.Warning);

                if (result != MessageBoxResult.Yes)
                {
                    return;
                }

                var dialog = new OpenFileDialog
                {
                    Title = "Seleccionar archivo de respaldo",
                    Filter = "Archivo ZIP (*.zip)|*.zip",
                    CheckFileExists = true,
                    Multiselect = false
                };

                if (dialog.ShowDialog(this) != true)
                {
                    return;
                }

                var appDataFolder = DbPaths.GetAppDataFolder();
                var dbFilePath = DbPaths.GetDbFilePath();
                var licenseFilePath = Path.Combine(appDataFolder, "license.json");

                // Extract ZIP to temp folder
                var tempFolder = Path.Combine(Path.GetTempPath(), $"JSGanadero_Restore_{Guid.NewGuid():N}");
                Directory.CreateDirectory(tempFolder);

                try
                {
                    ZipFile.ExtractToDirectory(dialog.FileName, tempFolder);

                    var tempDbFile = Path.Combine(tempFolder, "jsganadero.db");
                    var tempLicenseFile = Path.Combine(tempFolder, "license.json");

                    if (!File.Exists(tempDbFile))
                    {
                        MessageBox.Show(
                            "El archivo de respaldo no contiene una base de datos valida.",
                            "Hacienda Sinai",
                            MessageBoxButton.OK,
                            MessageBoxImage.Error);
                        return;
                    }

                    // Backup current files before restore
                    var currentBackupFolder = Path.Combine(appDataFolder, $"backup_before_restore_{DateTime.Now:yyyyMMdd_HHmmss}");
                    Directory.CreateDirectory(currentBackupFolder);

                    if (File.Exists(dbFilePath))
                    {
                        File.Copy(dbFilePath, Path.Combine(currentBackupFolder, "jsganadero.db"));
                    }
                    if (File.Exists(licenseFilePath))
                    {
                        File.Copy(licenseFilePath, Path.Combine(currentBackupFolder, "license.json"));
                    }

                    // Restore database
                    File.Copy(tempDbFile, dbFilePath, overwrite: true);

                    // Restore license if exists in backup
                    if (File.Exists(tempLicenseFile))
                    {
                        File.Copy(tempLicenseFile, licenseFilePath, overwrite: true);
                    }

                    MessageBox.Show(
                        "Respaldo restaurado exitosamente.\n\n" +
                        "La aplicacion se reiniciara para aplicar los cambios.",
                        "Hacienda Sinai",
                        MessageBoxButton.OK,
                        MessageBoxImage.Information);

                    // Restart application
                    var executablePath = Environment.ProcessPath 
                        ?? System.Diagnostics.Process.GetCurrentProcess().MainModule?.FileName 
                        ?? "JSGanadero.App.exe";
                    System.Diagnostics.Process.Start(executablePath);
                    Application.Current.Shutdown();
                }
                finally
                {
                    // Cleanup temp folder
                    if (Directory.Exists(tempFolder))
                    {
                        Directory.Delete(tempFolder, recursive: true);
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Error restaurando respaldo:\n\n" + ex.Message,
                    "Hacienda Sinai",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }

        // ===== MILK PRODUCTION =====

        private void RefreshMilkProductionAnimals()
        {
            try
            {
                // Obtener todos los animales activos
                var allAnimals = _animalRepository.GetActive();
                
                // Filtrar animales lecheros (incluyendo null/mixto para compatibilidad)
                var dairyAnimals = allAnimals
                    .Where(a => 
                        string.IsNullOrWhiteSpace(a.ProductionType) || // Sin tipo asignado = mostrar 
                        a.ProductionType.Equals("lechera", StringComparison.OrdinalIgnoreCase) ||
                        a.ProductionType.Equals("doble", StringComparison.OrdinalIgnoreCase) ||
                        a.ProductionType.Equals("mixto", StringComparison.OrdinalIgnoreCase))
                    .ToList();

                MilkProductionAnimalComboBox.ItemsSource = dairyAnimals;
                if (MilkProductionAnimalComboBox.SelectedIndex < 0 && dairyAnimals.Count > 0)
                {
                    MilkProductionAnimalComboBox.SelectedIndex = 0;
                }
            }
            catch (Exception ex)
            {
                // Si la tabla no existe aún, solo mostrar lista vacía
                MilkProductionAnimalComboBox.ItemsSource = Array.Empty<Animal>();
            }
        }

        private void OnMilkProductionAnimalSelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            RefreshMilkProductionRecords();
            ClearMilkProductionForm();
        }

        private void OnMilkProductionDatePickerChanged(object sender, SelectionChangedEventArgs e)
        {
            RefreshMilkProductionRecords();
        }

        private void RefreshMilkProductionRecords()
        {
            try
            {
                var animal = MilkProductionAnimalComboBox.SelectedItem as Animal;
                if (animal == null)
                {
                    MilkProductionRecordsListBox.ItemsSource = Array.Empty<MilkProduction>();
                    return;
                }

                _milkProductions = _milkProductionRepository.GetByAnimal(animal.Id);
                MilkProductionRecordsListBox.ItemsSource = _milkProductions;
            }
            catch (Exception ex)
            {
                // Si la tabla no existe aún, mostrar lista vacía en lugar de fallar
                MilkProductionRecordsListBox.ItemsSource = Array.Empty<MilkProduction>();
                _milkProductions = Array.Empty<MilkProduction>();
            }
        }

        private void OnMilkProductionRecordSelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (MilkProductionRecordsListBox.SelectedItem is not MilkProduction milk)
            {
                ClearMilkProductionForm();
                return;
            }

            _selectedMilkProduction = milk;
            MilkProductionDatePicker.SelectedDate = milk.MilkDate;
            MilkProductionTimeTextBox.Text = milk.MilkTime?.ToString(@"hh\:mm") ?? string.Empty;
            MilkProductionLitersTextBox.Text = milk.Liters.ToString("F2");
            MilkProductionQualityComboBox.SelectedItem = 
                MilkProductionQualityComboBox.Items.Cast<ComboBoxItem>()
                    .FirstOrDefault(x => x.Content.ToString() == milk.Quality);
            MilkProductionNotesTextBox.Text = milk.Notes ?? string.Empty;
            MilkProductionOrdeoCostTextBox.Text = milk.OrdeoCost?.ToString("F2") ?? string.Empty;
            MilkProductionPricePerLiterTextBox.Text = milk.PricePerLiter?.ToString("F2") ?? string.Empty;
        }

        private void OnCreateMilkProductionClick(object sender, RoutedEventArgs e)
        {
            try
            {
                var animal = MilkProductionAnimalComboBox.SelectedItem as Animal;
                if (animal == null)
                {
                    MessageBox.Show("Seleccione un animal.", "Hacienda Sinai");
                    return;
                }

                if (!MilkProductionDatePicker.SelectedDate.HasValue)
                {
                    MessageBox.Show("Seleccione la fecha del ordeño.", "Hacienda Sinai");
                    return;
                }

                if (!decimal.TryParse(MilkProductionLitersTextBox.Text, out var liters) || liters <= 0)
                {
                    MessageBox.Show("Ingrese un valor válido de litros (mayor que 0).", "Hacienda Sinai");
                    return;
                }

                var quality = (MilkProductionQualityComboBox.SelectedItem as ComboBoxItem)?.Content.ToString() ?? "Normal";
                var date = MilkProductionDatePicker.SelectedDate.Value;
                
                TimeSpan? milkTime = null;
                if (!string.IsNullOrWhiteSpace(MilkProductionTimeTextBox.Text))
                {
                    if (TimeSpan.TryParse(MilkProductionTimeTextBox.Text, out var time))
                    {
                        milkTime = time;
                    }
                }

                decimal? ordeoCost = null;
                if (decimal.TryParse(MilkProductionOrdeoCostTextBox.Text, out var cost))
                {
                    ordeoCost = cost;
                }

                decimal? pricePerLiter = null;
                if (decimal.TryParse(MilkProductionPricePerLiterTextBox.Text, out var price))
                {
                    pricePerLiter = price;
                }

                var notes = string.IsNullOrWhiteSpace(MilkProductionNotesTextBox.Text) 
                    ? null 
                    : MilkProductionNotesTextBox.Text;

                _milkProductionRepository.Create(
                    animal.Id,
                    date,
                    liters,
                    quality,
                    milkTime,
                    notes,
                    ordeoCost,
                    pricePerLiter
                );

                RefreshMilkProductionRecords();
                ClearMilkProductionForm();

                MessageBox.Show(
                    $"✅ Ordeño registrado: {liters} litros de {animal.DisplayName}.",
                    "Hacienda Sinai",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Error creando registro de ordeño:\n\n" + ex.Message,
                    "Hacienda Sinai",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }

        private void OnUpdateMilkProductionClick(object sender, RoutedEventArgs e)
        {
            try
            {
                if (_selectedMilkProduction == null)
                {
                    MessageBox.Show("Seleccione un registro para actualizar.", "Hacienda Sinai");
                    return;
                }

                if (!decimal.TryParse(MilkProductionLitersTextBox.Text, out var liters) || liters <= 0)
                {
                    MessageBox.Show("Ingrese un valor válido de litros (mayor que 0).", "Hacienda Sinai");
                    return;
                }

                if (!MilkProductionDatePicker.SelectedDate.HasValue)
                {
                    MessageBox.Show("Seleccione la fecha del ordeño.", "Hacienda Sinai");
                    return;
                }

                var quality = (MilkProductionQualityComboBox.SelectedItem as ComboBoxItem)?.Content.ToString() ?? "Normal";
                var date = MilkProductionDatePicker.SelectedDate.Value;
                
                TimeSpan? milkTime = null;
                if (!string.IsNullOrWhiteSpace(MilkProductionTimeTextBox.Text))
                {
                    if (TimeSpan.TryParse(MilkProductionTimeTextBox.Text, out var time))
                    {
                        milkTime = time;
                    }
                }

                decimal? ordeoCost = null;
                if (decimal.TryParse(MilkProductionOrdeoCostTextBox.Text, out var cost))
                {
                    ordeoCost = cost;
                }

                decimal? pricePerLiter = null;
                if (decimal.TryParse(MilkProductionPricePerLiterTextBox.Text, out var price))
                {
                    pricePerLiter = price;
                }

                var notes = string.IsNullOrWhiteSpace(MilkProductionNotesTextBox.Text) 
                    ? null 
                    : MilkProductionNotesTextBox.Text;

                _milkProductionRepository.Update(
                    _selectedMilkProduction.Id,
                    _selectedMilkProduction.AnimalId,
                    date,
                    liters,
                    quality,
                    milkTime,
                    notes,
                    ordeoCost,
                    pricePerLiter
                );

                RefreshMilkProductionRecords();
                ClearMilkProductionForm();

                MessageBox.Show(
                    "✅ Registro actualizado correctamente.",
                    "Hacienda Sinai",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Error actualizando registro:\n\n" + ex.Message,
                    "Hacienda Sinai",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }

        private void OnDeleteMilkProductionClick(object sender, RoutedEventArgs e)
        {
            try
            {
                if (_selectedMilkProduction == null)
                {
                    MessageBox.Show("Seleccione un registro para eliminar.", "Hacienda Sinai");
                    return;
                }

                var result = MessageBox.Show(
                    "¿Desea eliminar este registro de ordeño?",
                    "Hacienda Sinai - Confirmar eliminación",
                    MessageBoxButton.YesNo,
                    MessageBoxImage.Question);

                if (result != MessageBoxResult.Yes)
                {
                    return;
                }

                _milkProductionRepository.SoftDelete(_selectedMilkProduction.Id);
                RefreshMilkProductionRecords();
                ClearMilkProductionForm();

                MessageBox.Show(
                    "✅ Registro eliminado correctamente.",
                    "Hacienda Sinai",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Error eliminando registro:\n\n" + ex.Message,
                    "Hacienda Sinai",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }

        private void OnClearMilkProductionFormClick(object sender, RoutedEventArgs e)
        {
            ClearMilkProductionForm();
        }

        private void ClearMilkProductionForm()
        {
            _selectedMilkProduction = null;
            MilkProductionDatePicker.SelectedDate = DateTime.Now;
            MilkProductionTimeTextBox.Clear();
            MilkProductionLitersTextBox.Clear();
            MilkProductionQualityComboBox.SelectedIndex = 0;
            MilkProductionNotesTextBox.Clear();
            MilkProductionOrdeoCostTextBox.Clear();
            MilkProductionPricePerLiterTextBox.Clear();
            MilkProductionRecordsListBox.SelectedIndex = -1;
        }

        /// <summary>
        /// Abre la ventana de historial del animal, reutilizando la instancia anterior si está disponible
        /// </summary>
        private void OpenAnimalHistoryWindow()
        {
            if (_selectedAnimal == null)
            {
                return;
            }

            // Si la ventana existe y está abierta, solo activarla
            if (_animalHistoryWindow != null && _animalHistoryWindow.IsVisible)
            {
                _animalHistoryWindow.Activate();
                return;
            }

            // Si la ventana existe pero está cerrada, limpiar referencia
            if (_animalHistoryWindow != null)
            {
                _animalHistoryWindow = null;
            }

            // Crear nueva instancia
            _animalHistoryWindow = new AnimalHistoryWindow(
                _selectedAnimal,
                _animalRepository,
                _eventRepository,
                _farmRepository,
                _herdGroupRepository
            );

            // Cuando se cierra la ventana, limpiar la referencia
            _animalHistoryWindow.Closed += (s, args) => _animalHistoryWindow = null;

            // Mostrar como ventana no modal para permitir múltiples instancias
            _animalHistoryWindow.Show();
        }

        /// <summary>
        /// Obtiene el tipo de producción seleccionado de los RadioButtons
        /// </summary>
        private string GetSelectedProductionType()
        {
            if (ProductionTypeLechera.IsChecked == true)
                return "lechera";
            if (ProductionTypeCarne.IsChecked == true)
                return "carne";
            if (ProductionTypeLevante.IsChecked == true)
                return "levante";
            if (ProductionTypeDoble.IsChecked == true)
                return "doble";
            if (ProductionTypeOtro.IsChecked == true)
                return "otro";
            
            return "mixto"; // Default
        }

        /// <summary>
        /// Carga los RadioButtons con el tipo de producción del animal seleccionado
        /// </summary>
        private void LoadProductionTypeRadioButtons(string? productionType)
        {
            // Desseleccionar todos
            ProductionTypeLechera.IsChecked = false;
            ProductionTypeCarne.IsChecked = false;
            ProductionTypeLevante.IsChecked = false;
            ProductionTypeDoble.IsChecked = false;
            ProductionTypeOtro.IsChecked = false;

            // Seleccionar el correcto
            switch (productionType?.ToLower())
            {
                case "lechera":
                    ProductionTypeLechera.IsChecked = true;
                    break;
                case "carne":
                    ProductionTypeCarne.IsChecked = true;
                    break;
                case "levante":
                    ProductionTypeLevante.IsChecked = true;
                    break;
                case "doble":
                    ProductionTypeDoble.IsChecked = true;
                    break;
                case "otro":
                    ProductionTypeOtro.IsChecked = true;
                    break;
                default:
                    ProductionTypeOtro.IsChecked = true; // Default
                    break;
            }
        }

        private sealed class AnimalHistoryItem
        {
            public string DisplayName { get; set; } = string.Empty;
        }
    }
}