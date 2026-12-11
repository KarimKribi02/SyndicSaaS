using System.Windows;
using System.Windows.Controls;
using SyndicSaaS.Desktop.Models;
using SyndicSaaS.Desktop.Services;

namespace SyndicSaaS.Desktop.Views;

public partial class DashboardView : UserControl
{
    public DashboardView()
    {
        InitializeComponent();
        Loaded += async (_, _) => await LoadSummaryAsync(2026);
    }

    private async void YearCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (!IsLoaded) return;
        if (YearCombo.SelectedItem is ComboBoxItem item && int.TryParse(item.Content.ToString(), out var year))
        {
            await LoadSummaryAsync(year);
        }
    }

    private async Task LoadSummaryAsync(int year)
    {
        try
        {
            var summary = await ApiClientService.Instance
                .GetAsync<DashboardSummaryDto>($"api/dashboard/summary?year={year}");

            if (summary is null) return;

            CollectedText.Text = $"{summary.TotalCollected:N2} DH";
            ExpensesText.Text = $"{summary.TotalExpenses:N2} DH";
            BalanceText.Text = $"{summary.CurrentBalance:N2} DH";
            RateText.Text = $"{summary.CollectionRate:N1} %";
            TicketsBadgeText.Text = $"Tickets ouverts : {summary.OpenTicketsCount}";
            MonthlyGrid.ItemsSource = summary.MonthlyStats;
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Erreur lors du chargement du Dashboard : {ex.Message}", "Erreur", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }
}