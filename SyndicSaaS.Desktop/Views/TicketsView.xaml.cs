using System.Net;
using System.Net.Http.Json;
using System.Windows;
using System.Windows.Controls;
using SyndicSaaS.Desktop.Models;
using SyndicSaaS.Desktop.Services;

namespace SyndicSaaS.Desktop.Views;

public partial class TicketsView : UserControl
{
    public TicketsView()
    {
        InitializeComponent();
        Loaded += async (_, _) =>
        {
            await LoadApartmentsComboAsync();
            await LoadTicketsAsync();
        };
    }

    private async void RefreshBtn_Click(object sender, RoutedEventArgs e) =>
        await LoadTicketsAsync();

    private async Task LoadApartmentsComboAsync()
    {
        try
        {
            var apts = await ApiClientService.Instance.GetAsync<List<ApartmentDto>>("api/apartments");
            ApartmentCombo.ItemsSource = apts;
            if (apts is { Count: > 0 })
                ApartmentCombo.SelectedIndex = 0;
        }
        catch { }
    }

    private async Task LoadTicketsAsync()
    {
        try
        {
            var tickets = await ApiClientService.Instance.GetAsync<List<TicketDto>>("api/tickets");
            TicketsGrid.ItemsSource = tickets;
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Erreur chargement réclamations : {ex.Message}", "Erreur", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private async void CreateTicketBtn_Click(object sender, RoutedEventArgs e)
    {
        if (ApartmentCombo.SelectedValue is not int apartmentId
            || string.IsNullOrWhiteSpace(TicketTitleBox.Text)
            || string.IsNullOrWhiteSpace(TicketDescBox.Text))
        {
            MessageBox.Show("Sélectionnez un appartement et saisissez un titre ainsi qu'une description.");
            return;
        }

        try
        {
            var payload = new
            {
                apartmentId,
                title = TicketTitleBox.Text.Trim(),
                description = TicketDescBox.Text.Trim()
            };
            var res = await ApiClientService.Instance.Http.PostAsJsonAsync("api/tickets", payload);
            res.EnsureSuccessStatusCode();

            TicketTitleBox.Clear();
            TicketDescBox.Clear();
            await LoadTicketsAsync();
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Erreur création ticket : {ex.Message}", "Erreur", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private async void SetStatusOpen_Click(object sender, RoutedEventArgs e) => await UpdateSelectedStatusAsync("Open");
    private async void SetStatusProgress_Click(object sender, RoutedEventArgs e) => await UpdateSelectedStatusAsync("InProgress");
    private async void SetStatusResolved_Click(object sender, RoutedEventArgs e) => await UpdateSelectedStatusAsync("Resolved");

    private async Task UpdateSelectedStatusAsync(string status)
    {
        if (TicketsGrid.SelectedItem is not TicketDto ticket)
        {
            MessageBox.Show("Sélectionnez d'abord un ticket dans la liste.");
            return;
        }

        try
        {
            var payload = new { status };
            var res = await ApiClientService.Instance.Http.PatchAsJsonAsync($"api/tickets/{ticket.Id}/status", payload);
            if (res.StatusCode == HttpStatusCode.MethodNotAllowed)
                res = await ApiClientService.Instance.Http.PutAsJsonAsync($"api/tickets/{ticket.Id}/status", payload);

            res.EnsureSuccessStatusCode();
            await LoadTicketsAsync();
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Erreur mise à jour statut : {ex.Message}", "Erreur", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }
}