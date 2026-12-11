using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using SyndicSaaS.Desktop.Services;
using SyndicSaaS.Desktop.Views;

namespace SyndicSaaS.Desktop;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
        ResidenceTitleText.Text = ApiClientService.Instance.ResidenceName ?? "Ma Résidence";
        UserNameText.Text = $"Syndic : {ApiClientService.Instance.FullName}";
        SetActiveNav(BtnDashboard);
        MainContent.Content = new DashboardView();
    }

    private void SetActiveNav(Button activeButton)
    {
        var inactiveBg = Brushes.Transparent;
        var inactiveFg = new SolidColorBrush(Color.FromRgb(203, 213, 225));
        var activeBg = new SolidColorBrush(Color.FromRgb(51, 65, 85));

        foreach (var btn in new[] { BtnDashboard, BtnPayments, BtnApartments, BtnExpenses, BtnTickets })
        {
            btn.Background = inactiveBg;
            btn.Foreground = inactiveFg;
        }

        activeButton.Background = activeBg;
        activeButton.Foreground = Brushes.White;
    }

    private void NavDashboard_Click(object sender, RoutedEventArgs e)
    {
        SetActiveNav(BtnDashboard);
        MainContent.Content = new DashboardView();
    }

    private void NavPayments_Click(object sender, RoutedEventArgs e)
    {
        SetActiveNav(BtnPayments);
        MainContent.Content = new PaymentsView();
    }

    private void NavApartments_Click(object sender, RoutedEventArgs e)
    {
        SetActiveNav(BtnApartments);
        MainContent.Content = new ApartmentsView();
    }

    private void NavExpenses_Click(object sender, RoutedEventArgs e)
    {
        SetActiveNav(BtnExpenses);
        MainContent.Content = new ExpensesView();
    }

    private void NavTickets_Click(object sender, RoutedEventArgs e)
    {
        SetActiveNav(BtnTickets);
        MainContent.Content = new TicketsView();
    }

    private void Logout_Click(object sender, RoutedEventArgs e)
    {
        ApiClientService.Instance.ClearSession();
        new LoginWindow().Show();
        Close();
    }
}