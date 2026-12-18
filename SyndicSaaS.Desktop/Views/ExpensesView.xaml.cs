using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Win32;
using SyndicSaaS.Desktop.Models;
using SyndicSaaS.Desktop.Services;

namespace SyndicSaaS.Desktop.Views;

public partial class ExpensesView : UserControl
{
    private string? _selectedFilePath;

    public ExpensesView()
    {
        InitializeComponent();
        ExpenseDatePicker.SelectedDate = DateTime.Today;
        Loaded += async (_, _) => await LoadExpensesAsync();
    }

    private async void RefreshBtn_Click(object sender, RoutedEventArgs e) =>
        await LoadExpensesAsync();

    private async Task LoadExpensesAsync()
    {
        try
        {
            var list = await ApiClientService.Instance.GetAsync<List<ExpenseDto>>("api/expenses");
            ExpensesGrid.ItemsSource = list;
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Erreur chargement dépenses : {ex.Message}", "Erreur", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void PickFileBtn_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFileDialog
        {
            Filter = "Justificatifs (*.jpg;*.jpeg;*.png;*.pdf)|*.jpg;*.jpeg;*.png;*.pdf|Tous les fichiers (*.*)|*.*"
        };
        if (dialog.ShowDialog() == true)
        {
            _selectedFilePath = dialog.FileName;
            FileNameText.Text = Path.GetFileName(_selectedFilePath);
        }
    }

    private async void SaveExpenseBtn_Click(object sender, RoutedEventArgs e)
    {
        if (string.IsNullOrWhiteSpace(TitleBox.Text) || !decimal.TryParse(AmountBox.Text, out var amount) || amount <= 0)
        {
            MessageBox.Show("Veuillez saisir un libellé et un montant valide.");
            return;
        }

        SaveExpenseBtn.IsEnabled = false;
        try
        {
            using var form = new MultipartFormDataContent();
            form.Add(new StringContent(TitleBox.Text.Trim()), "Title");
            form.Add(new StringContent((CategoryCombo.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? "Entretien"), "Category");
            form.Add(new StringContent(amount.ToString(CultureInfo.InvariantCulture)), "Amount");
            form.Add(new StringContent((ExpenseDatePicker.SelectedDate ?? DateTime.Today).ToString("yyyy-MM-dd")), "ExpenseDate");

            if (!string.IsNullOrEmpty(_selectedFilePath) && File.Exists(_selectedFilePath))
            {
                var fileBytes = await File.ReadAllBytesAsync(_selectedFilePath);
                var fileContent = new ByteArrayContent(fileBytes);
                fileContent.Headers.ContentType = new MediaTypeHeaderValue("application/octet-stream");
                form.Add(fileContent, "ReceiptFile", Path.GetFileName(_selectedFilePath));
            }

            var response = await ApiClientService.Instance.Http.PostAsync("api/expenses", form);
            if (!response.IsSuccessStatusCode)
                throw new Exception(await response.Content.ReadAsStringAsync());

            TitleBox.Clear();
            AmountBox.Clear();
            _selectedFilePath = null;
            FileNameText.Text = "Aucun fichier sélectionné";
            await LoadExpensesAsync();
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Erreur enregistrement dépense : {ex.Message}", "Erreur", MessageBoxButton.OK, MessageBoxImage.Error);
        }
        finally
        {
            SaveExpenseBtn.IsEnabled = true;
        }
    }

    private void OpenReceipt_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button { DataContext: ExpenseDto expense }) return;
        if (string.IsNullOrWhiteSpace(expense.ReceiptImageUrl))
        {
            MessageBox.Show("Aucun justificatif joint à cette dépense.", "Information", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        var url = expense.ReceiptImageUrl.StartsWith("http", StringComparison.OrdinalIgnoreCase)
            ? expense.ReceiptImageUrl
            : $"http://localhost:5231/{expense.ReceiptImageUrl.TrimStart('/')}";

        Process.Start(new ProcessStartInfo(url) { UseShellExecute = true });
    }
}