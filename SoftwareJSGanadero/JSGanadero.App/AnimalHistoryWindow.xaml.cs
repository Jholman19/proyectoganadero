using System;
using System.Linq;
using System.Windows;
using System.Windows.Media.Imaging;
using JSGanadero.Core.Models;
using JSGanadero.Data.Repositories;
using MahApps.Metro.Controls;

namespace JSGanadero.App
{
    public partial class AnimalHistoryWindow : MetroWindow
    {
        private readonly Animal _animal;
        private readonly AnimalRepository _animalRepository;
        private readonly EventRepository _eventRepository;
        private readonly FarmRepository _farmRepository;
        private readonly HerdGroupRepository _groupRepository;

        public AnimalHistoryWindow(Animal animal, 
                                   AnimalRepository animalRepository,
                                   EventRepository eventRepository,
                                   FarmRepository farmRepository,
                                   HerdGroupRepository groupRepository)
        {
            InitializeComponent();
            _animal = animal;
            _animalRepository = animalRepository;
            _eventRepository = eventRepository;
            _farmRepository = farmRepository;
            _groupRepository = groupRepository;

            LoadAnimalHistory();
        }

        private void LoadAnimalHistory()
        {
            if (_animal == null) return;

            // Header
            AnimalTitleTextBlock.Text = $"Historial de {_animal.CardTitle}";
            AnimalSubtitleTextBlock.Text = $"Tag: {_animal.Tag} | Especie: {_animal.Species ?? "bovino"}";

            // Imagen
            try
            {
                var imageUri = new Uri(_animal.CardImageSource, UriKind.RelativeOrAbsolute);
                AnimalImageControl.Source = new BitmapImage(imageUri);
            }
            catch
            {
                // Si falla, dejar sin imagen
            }

            // Información básica del animal
            AnimalNameLabel.Text = _animal.CardTitle;
            AnimalTagLabel.Text = $"Tag: {_animal.Tag}";
            
            var statusColor = _animal.Status?.ToLower() == "activo" ? "#4CAF50" : "#666";
            AnimalStatusLabel.Text = $"Estado: {_animal.Status ?? "activo"}";
            AnimalStatusLabel.Foreground = (System.Windows.Media.Brush)new System.Windows.Media.BrushConverter().ConvertFromString(statusColor);

            // Información General
            SpeciesValue.Text = _animal.Species ?? "-";
            SexValue.Text = _animal.Sex ?? "-";
            BreedValue.Text = _animal.Breed ?? "-";
            ColorValue.Text = _animal.Color ?? "-";
            RfidValue.Text = string.IsNullOrWhiteSpace(_animal.Rfid) ? "-" : _animal.Rfid;
            OriginValue.Text = _animal.Origin ?? "-";

            // Fechas y Edad
            BirthDateValue.Text = _animal.BirthDate.HasValue 
                ? _animal.BirthDate.Value.ToString("dd/MM/yyyy") 
                : "-";

            if (_animal.BirthDate.HasValue)
            {
                var ageMonths = (int)((DateTime.Now - _animal.BirthDate.Value).TotalDays / 30.44);
                AgeMonthsValue.Text = $"{ageMonths} meses";
            }
            else
            {
                AgeMonthsValue.Text = "-";
            }

            EntryDateValue.Text = _animal.EntryDate.HasValue 
                ? _animal.EntryDate.Value.ToString("dd/MM/yyyy") 
                : "-";

            if (_animal.EntryDate.HasValue)
            {
                var daysInSystem = (int)(DateTime.Now - _animal.EntryDate.Value).TotalDays;
                DaysInSystemValue.Text = $"{daysInSystem} días";
            }
            else if (_animal.CreatedAt != default)
            {
                var daysInSystem = (int)(DateTime.Now - _animal.CreatedAt).TotalDays;
                DaysInSystemValue.Text = $"{daysInSystem} días (desde creación)";
            }
            else
            {
                DaysInSystemValue.Text = "-";
            }

            // Información Económica
            PurchasePriceValue.Text = _animal.PurchasePrice.HasValue 
                ? $"${_animal.PurchasePrice.Value:N2}" 
                : "-";

            // Salud y Peso
            WeightValue.Text = _animal.Weight.HasValue 
                ? $"{_animal.Weight.Value} kg" 
                : "-";

            HealthStatusValue.Text = _animal.IsSick ? "⚠️ Enfermo/En tratamiento" : "✓ Saludable";
            HealthStatusValue.Foreground = _animal.IsSick 
                ? (System.Windows.Media.Brush)new System.Windows.Media.BrushConverter().ConvertFromString("#F44336")
                : (System.Windows.Media.Brush)new System.Windows.Media.BrushConverter().ConvertFromString("#4CAF50");

            WarningValue.Text = string.IsNullOrWhiteSpace(_animal.Warning) ? "-" : _animal.Warning;
            SpecialCareValue.Text = string.IsNullOrWhiteSpace(_animal.SpecialCare) ? "-" : _animal.SpecialCare;
            SuggestionValue.Text = string.IsNullOrWhiteSpace(_animal.Suggestion) ? "-" : _animal.Suggestion;

            // Ubicación Actual
            var currentFarm = _farmRepository.GetActive().FirstOrDefault(f => f.Id == _animal.FarmId);
            CurrentFarmValue.Text = currentFarm?.Name ?? "Finca no encontrada";

            var currentGroup = _groupRepository.GetActiveByFarm(_animal.FarmId).FirstOrDefault(g => g.Id == _animal.GroupId);
            CurrentGroupValue.Text = currentGroup?.Name ?? "Potrero/Lote no encontrado";

            // Historial de Movimientos
            var allEvents = _eventRepository.GetByAnimal(_animal.Id);
            var movementEvents = allEvents.Where(e => 
                e.Type?.ToLower().Contains("movimiento") == true ||
                e.Type?.ToLower().Contains("traslado") == true ||
                e.Type?.ToLower().Contains("cambio") == true
            ).OrderByDescending(e => e.EventDate).ToList();

            if (movementEvents.Any())
            {
                var lastMovement = movementEvents.First();
                var daysAgo = (int)(DateTime.Now - lastMovement.EventDate).TotalDays;
                MovementSummaryValue.Text = $"Total de movimientos registrados: {movementEvents.Count}\n" +
                    $"Último movimiento: {lastMovement.Type} - hace {daysAgo} días ({lastMovement.EventDate:dd/MM/yyyy})";
            }
            else
            {
                MovementSummaryValue.Text = "No se han registrado movimientos para este animal.";
            }

            // Historial de Eventos
            var eventsList = allEvents.OrderByDescending(e => e.EventDate).Select(e => new
            {
                Name = e.Type ?? "Sin tipo",
                DateInfo = $"{e.EventDate:dd/MM/yyyy} - hace {(int)(DateTime.Now - e.EventDate).TotalDays} días",
                Notes = string.IsNullOrWhiteSpace(e.Note) ? "Sin notas" : e.Note
            }).ToList();

            EventsListBox.ItemsSource = eventsList;

            // Observaciones Generales
            ObservationsValue.Text = string.IsNullOrWhiteSpace(_animal.Observations) 
                ? "No hay observaciones registradas para este animal." 
                : _animal.Observations;
        }

        private void OnCloseClick(object sender, RoutedEventArgs e)
        {
            Close();
        }
    }
}
