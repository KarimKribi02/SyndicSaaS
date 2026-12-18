using System.Diagnostics;
using System.IO;
using System.Net.Http.Json;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using SyndicSaaS.Desktop.Services;

namespace SyndicSaaS.Desktop.Views;

public partial class PaymentsView : UserControl
{
    private int _currentYear = 2026;
    private MonthCellItem? _selectedUnpaidCell;

    public PaymentsView()
    {
        InitializeComponent();
        Loaded += async (_, _) => await LoadMatrixAsync(_currentYear);
    }

    private async void YearCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (!IsLoaded) return;
        if (YearCombo.SelectedItem is ComboBoxItem item && int.TryParse(item.Content.ToString(), out var year))
        {
            _currentYear = year;
            PaymentPanel.Visibility = Visibility.Collapsed;
            await LoadMatrixAsync(_currentYear);
        }
    }

    private async void RefreshBtn_Click(object sender, RoutedEventArgs e) =>
        await LoadMatrixAsync(_currentYear);

    private async Task LoadMatrixAsync(int year)
    {
        try
        {
            var response = await ApiClientService.Instance.Http.GetAsync($"api/payments/matrix?year={year}");
            response.EnsureSuccessStatusCode();
            var json = await response.Content.ReadAsStringAsync();

            using var doc = JsonDocument.Parse(json);
            var root = doc.RootElement;

            decimal defaultFee = 250m;
            JsonElement rowsArray = default;

            if (root.ValueKind == JsonValueKind.Array)
            {
                rowsArray = root;
            }
            else if (root.ValueKind == JsonValueKind.Object)
            {
                if (TryGetPropertyIgnoreCase(root, "defaultMonthlyFee", out var feeProp) && feeProp.TryGetDecimal(out var f))
                    defaultFee = f;

                foreach (var prop in root.EnumerateObject())
                {
                    if (prop.Value.ValueKind == JsonValueKind.Array)
                    {
                        rowsArray = prop.Value;
                        break;
                    }
                }
            }

            var rows = new List<ApartmentMatrixRow>();
            if (rowsArray.ValueKind == JsonValueKind.Array)
            {
                foreach (var item in rowsArray.EnumerateArray())
                {
                    int aptId = GetInt(item, "apartmentId", "id");
                    string aptNum = GetString(item, "apartmentNumber", "number") ?? $"#{aptId}";
                    string resident = GetString(item, "residentName") ?? "Vacant";
                    decimal fee = GetDecimal(item, "monthlyFee", "defaultMonthlyFee") ?? defaultFee;

                    var row = new ApartmentMatrixRow
                    {
                        ApartmentId = aptId,
                        ApartmentNumber = aptNum,
                        ResidentName = resident
                    };

                    // Initialiser les 12 mois à Impayé
                    for (int m = 1; m <= 12; m++)
                        row.SetMonth(m, MonthCellItem.Unpaid(aptId, aptNum, m, fee));

                    // Lire les mois payés depuis le JSON
                    foreach (var prop in item.EnumerateObject())
                    {
                        if (prop.Value.ValueKind == JsonValueKind.Array)
                        {
                            foreach (var cell in prop.Value.EnumerateArray())
                            {
                                int m = GetInt(cell, "month");
                                bool isPaid = GetBool(cell, "isPaid") ?? (GetInt(cell, "paymentId", "id") > 0);
                                int payId = GetInt(cell, "paymentId", "id");
                                decimal amount = GetDecimal(cell, "amount") ?? fee;

                                if (m is >= 1 and <= 12 && isPaid)
                                    row.SetMonth(m, MonthCellItem.Paid(aptId, aptNum, m, payId, amount));
                            }
                        }
                    }

                    rows.Add(row);
                }
            }

            MatrixGrid.ItemsSource = rows;
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Erreur chargement matrice : {ex.Message}", "Erreur", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private async void MonthCell_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button { DataContext: MonthCellItem cell }) return;

        if (cell.IsPaid)
        {
            await OpenPdfReceiptAsync(cell.PaymentId);
        }
        else
        {
            _selectedUnpaidCell = cell;
            SelectedTargetText.Text = $"Encaisser Appt {cell.ApartmentNumber} — Mois {cell.Month:00}/{_currentYear}";
            AmountBox.Text = cell.Amount.ToString("0.##");
            PaymentPanel.Visibility = Visibility.Visible;
        }
    }

    private async void ConfirmPayBtn_Click(object sender, RoutedEventArgs e)
    {
        if (_selectedUnpaidCell is null) return;
        if (!decimal.TryParse(AmountBox.Text, out var amount) || amount <= 0)
        {
            MessageBox.Show("Veuillez saisir un montant valide.", "Validation", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        ConfirmPayBtn.IsEnabled = false;
        try
        {
            var method = (MethodCombo.SelectedItem as ComboBoxItem)?.Tag?.ToString() ?? "Especes";
            var payload = new
            {
                apartmentId = _selectedUnpaidCell.ApartmentId,
                month = _selectedUnpaidCell.Month,
                year = _currentYear,
                amount,
                method
            };

            var response = await ApiClientService.Instance.Http.PostAsJsonAsync("api/payments", payload);
            if (!response.IsSuccessStatusCode)
            {
                var err = await response.Content.ReadAsStringAsync();
                throw new Exception(err);
            }

            PaymentPanel.Visibility = Visibility.Collapsed;
            _selectedUnpaidCell = null;
            await LoadMatrixAsync(_currentYear);
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Erreur lors du paiement : {ex.Message}", "Erreur", MessageBoxButton.OK, MessageBoxImage.Error);
        }
        finally
        {
            ConfirmPayBtn.IsEnabled = true;
        }
    }

    private void CancelPayBtn_Click(object sender, RoutedEventArgs e)
    {
        PaymentPanel.Visibility = Visibility.Collapsed;
        _selectedUnpaidCell = null;
    }

    private static async Task OpenPdfReceiptAsync(int paymentId)
    {
        try
        {
            var pdfBytes = await ApiClientService.Instance.GetBytesAsync($"api/payments/{paymentId}/receipt");
            var tempFile = Path.Combine(Path.GetTempPath(), $"Recu_SyndicSaaS_{paymentId}_{DateTime.Now:yyyyMMddHHmmss}.pdf");
            await File.WriteAllBytesAsync(tempFile, pdfBytes);

            Process.Start(new ProcessStartInfo(tempFile) { UseShellExecute = true });
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Impossible d'ouvrir le reçu PDF : {ex.Message}", "Erreur PDF", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    // Helpers de lecture JSON tolérants
    private static bool TryGetPropertyIgnoreCase(JsonElement el, string name, out JsonElement value)
    {
        foreach (var p in el.EnumerateObject())
        {
            if (string.Equals(p.Name, name, StringComparison.OrdinalIgnoreCase))
            {
                value = p.Value;
                return true;
            }
        }
        value = default;
        return false;
    }

    private static int GetInt(JsonElement el, params string[] names)
    {
        foreach (var n in names)
            if (TryGetPropertyIgnoreCase(el, n, out var v) && v.ValueKind == JsonValueKind.Number && v.TryGetInt32(out var i))
                return i;
        return 0;
    }

    private static decimal? GetDecimal(JsonElement el, params string[] names)
    {
        foreach (var n in names)
            if (TryGetPropertyIgnoreCase(el, n, out var v) && v.ValueKind == JsonValueKind.Number && v.TryGetDecimal(out var d))
                return d;
        return null;
    }

    private static string? GetString(JsonElement el, params string[] names)
    {
        foreach (var n in names)
            if (TryGetPropertyIgnoreCase(el, n, out var v) && v.ValueKind == JsonValueKind.String)
                return v.GetString();
        return null;
    }

    private static bool? GetBool(JsonElement el, params string[] names)
    {
        foreach (var n in names)
            if (TryGetPropertyIgnoreCase(el, n, out var v) && (v.ValueKind == JsonValueKind.True || v.ValueKind == JsonValueKind.False))
                return v.GetBoolean();
        return null;
    }
}

public class ApartmentMatrixRow
{
    public int ApartmentId { get; set; }
    public string ApartmentNumber { get; set; } = string.Empty;
    public string ResidentName { get; set; } = string.Empty;

    public MonthCellItem M1 { get; set; } = null!;
    public MonthCellItem M2 { get; set; } = null!;
    public MonthCellItem M3 { get; set; } = null!;
    public MonthCellItem M4 { get; set; } = null!;
    public MonthCellItem M5 { get; set; } = null!;
    public MonthCellItem M6 { get; set; } = null!;
    public MonthCellItem M7 { get; set; } = null!;
    public MonthCellItem M8 { get; set; } = null!;
    public MonthCellItem M9 { get; set; } = null!;
    public MonthCellItem M10 { get; set; } = null!;
    public MonthCellItem M11 { get; set; } = null!;
    public MonthCellItem M12 { get; set; } = null!;

    public void SetMonth(int month, MonthCellItem cell)
    {
        switch (month)
        {
            case 1: M1 = cell; break;
            case 2: M2 = cell; break;
            case 3: M3 = cell; break;
            case 4: M4 = cell; break;
            case 5: M5 = cell; break;
            case 6: M6 = cell; break;
            case 7: M7 = cell; break;
            case 8: M8 = cell; break;
            case 9: M9 = cell; break;
            case 10: M10 = cell; break;
            case 11: M11 = cell; break;
            case 12: M12 = cell; break;
        }
    }
}

public class MonthCellItem
{
    public int ApartmentId { get; set; }
    public string ApartmentNumber { get; set; } = string.Empty;
    public int Month { get; set; }
    public bool IsPaid { get; set; }
    public int PaymentId { get; set; }
    public decimal Amount { get; set; }
    public string Label { get; set; } = string.Empty;
    public Brush BgColor { get; set; } = Brushes.Transparent;
    public Brush FgColor { get; set; } = Brushes.Black;

    public static MonthCellItem Paid(int aptId, string aptNum, int month, int paymentId, decimal amount) => new()
    {
        ApartmentId = aptId,
        ApartmentNumber = aptNum,
        Month = month,
        IsPaid = true,
        PaymentId = paymentId,
        Amount = amount,
        Label = "Payé ✓",
        BgColor = new SolidColorBrush(Color.FromRgb(220, 252, 231)),
        FgColor = new SolidColorBrush(Color.FromRgb(22, 101, 52))
    };

    public static MonthCellItem Unpaid(int aptId, string aptNum, int month, decimal fee) => new()
    {
        ApartmentId = aptId,
        ApartmentNumber = aptNum,
        Month = month,
        IsPaid = false,
        Amount = fee,
        Label = "Impayé",
        BgColor = new SolidColorBrush(Color.FromRgb(254, 226, 226)),
        FgColor = new SolidColorBrush(Color.FromRgb(153, 27, 27))
    };
}