using System.Windows;
using SyndicSaaS.Desktop.Models;
using SyndicSaaS.Desktop.Services;

namespace SyndicSaaS.Desktop.Views;

public partial class LoginWindow : Window
{
    public LoginWindow()
    {
        InitializeComponent();
        LoginPasswordBox.Password = "Syndic123!";
    }

    private async void LoginBtn_Click(object sender, RoutedEventArgs e)
    {
        StatusText.Text = string.Empty;
        LoginBtn.IsEnabled = false;

        try
        {
            var payload = new LoginRequest
            {
                Email = LoginEmailBox.Text.Trim(),
                Password = LoginPasswordBox.Password
            };

            var auth = await ApiClientService.Instance
                .PostAsync<LoginRequest, AuthResponse>("api/auth/login", payload);

            if (auth is not null)
            {
                ApiClientService.Instance.SetSession(auth);
                var mainWindow = new MainWindow();
                mainWindow.Show();
                Close();
            }
        }
        catch (Exception ex)
        {
            StatusText.Text = ex.Message;
        }
        finally
        {
            LoginBtn.IsEnabled = true;
        }
    }

    private async void RegisterBtn_Click(object sender, RoutedEventArgs e)
    {
        StatusText.Text = string.Empty;
        RegisterBtn.IsEnabled = false;

        try
        {
            if (!decimal.TryParse(RegFeeBox.Text, out var fee))
                throw new Exception("Montant de cotisation invalide.");

            var payload = new RegisterSyndicRequest
            {
                FullName = RegNameBox.Text.Trim(),
                Email = RegEmailBox.Text.Trim(),
                Password = RegPasswordBox.Password,
                ResidenceName = RegResidenceBox.Text.Trim(),
                Address = RegAddressBox.Text.Trim(),
                DefaultMonthlyFee = fee
            };

            var auth = await ApiClientService.Instance
                .PostAsync<RegisterSyndicRequest, AuthResponse>("api/auth/register-syndic", payload);

            if (auth is not null)
            {
                ApiClientService.Instance.SetSession(auth);
                var mainWindow = new MainWindow();
                mainWindow.Show();
                Close();
            }
        }
        catch (Exception ex)
        {
            StatusText.Text = ex.Message;
        }
        finally
        {
            RegisterBtn.IsEnabled = true;
        }
    }
}