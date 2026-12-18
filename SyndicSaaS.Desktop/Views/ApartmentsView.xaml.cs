using System.Net.Http.Json;
using System.Windows;
using System.Windows.Controls;
using SyndicSaaS.Desktop.Models;
using SyndicSaaS.Desktop.Services;

namespace SyndicSaaS.Desktop.Views;

public partial class ApartmentsView : UserControl
{
    private ApartmentDto? _selectedApartment;

    public ApartmentsView()
    {
        InitializeComponent();
        Loaded += async (_, _) => await LoadApartmentsAsync();
    }

    private async void RefreshBtn_Click(object sender, RoutedEventArgs e) =>
        await LoadApartmentsAsync();

    private async Task LoadApartmentsAsync()
    {
        try
        {
            var list = await ApiClientService.Instance.GetAsync<List<ApartmentDto>>("api/apartments");
            if (list is null) return;

            foreach (var apt in list)
                if (string.IsNullOrWhiteSpace(apt.ResidentName))
                    apt.ResidentName = "— Vacant —";

            ApartmentsGrid.ItemsSource = list;
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Erreur chargement appartements : {ex.Message}", "Erreur", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void ApartmentsGrid_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        _selectedApartment = ApartmentsGrid.SelectedItem as ApartmentDto;
        AssignTitleText.Text = _selectedApartment is not null
            ? $"Assigner un résident → Appt {_selectedApartment.Number}"
            : "Assigner un résident (sélectionner un appt)";
    }

    private async void AddAptBtn_Click(object sender, RoutedEventArgs e)
    {
        if (string.IsNullOrWhiteSpace(AptNumberBox.Text) || !int.TryParse(AptFloorBox.Text, out var floor))
        {
            MessageBox.Show("Veuillez saisir un numéro et un étage valide.");
            return;
        }

        try
        {
            var payload = new { number = AptNumberBox.Text.Trim(), floor };
            var res = await ApiClientService.Instance.Http.PostAsJsonAsync("api/apartments", payload);
            res.EnsureSuccessStatusCode();

            AptNumberBox.Clear();
            await LoadApartmentsAsync();
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Erreur création : {ex.Message}", "Erreur", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private async void BulkAddBtn_Click(object sender, RoutedEventArgs e)
    {
        if (!int.TryParse(BulkFloorsBox.Text, out var floors) || floors <= 0 ||
            !int.TryParse(BulkPerFloorBox.Text, out var perFloor) || perFloor <= 0)
        {
            MessageBox.Show("Veuillez saisir des valeurs numériques positives.");
            return;
        }

        try
        {
            var prefix = BulkPrefixBox.Text.Trim();
            var apartments = new List<object>();
            int index = 1;
            for (int f = 1; f <= floors; f++)
            {
                for (int u = 1; u <= perFloor; u++)
                {
                    apartments.Add(new { number = $"{prefix}{index}", floor = f });
                    index++;
                }
            }

            var payload = new { apartments };
            var res = await ApiClientService.Instance.Http.PostAsJsonAsync("api/apartments/bulk", payload);
            res.EnsureSuccessStatusCode();

            await LoadApartmentsAsync();
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Erreur génération en masse : {ex.Message}", "Erreur", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private async void AssignResidentBtn_Click(object sender, RoutedEventArgs e)
    {
        if (_selectedApartment is null)
        {
            MessageBox.Show("Sélectionnez d'abord un appartement dans le tableau à gauche.");
            return;
        }
        if (string.IsNullOrWhiteSpace(ResNameBox.Text) || string.IsNullOrWhiteSpace(ResEmailBox.Text))
        {
            MessageBox.Show("Veuillez renseigner le nom et l'email du résident.");
            return;
        }

        try
        {
            var payload = new
            {
                fullName = ResNameBox.Text.Trim(),
                email = ResEmailBox.Text.Trim(),
                password = ResPasswordBox.Text
            };
            var res = await ApiClientService.Instance.Http.PostAsJsonAsync(
                $"api/apartments/{_selectedApartment.Id}/assign-resident", payload);

            if (!res.IsSuccessStatusCode)
                throw new Exception(await res.Content.ReadAsStringAsync());

            ResNameBox.Clear();
            ResEmailBox.Clear();
            await LoadApartmentsAsync();
            MessageBox.Show("Résident assigné avec succès.", "Succès", MessageBoxButton.OK, MessageBoxImage.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Erreur assignation : {ex.Message}", "Erreur", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }
}