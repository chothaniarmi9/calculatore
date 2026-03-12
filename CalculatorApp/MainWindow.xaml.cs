using System.Windows;
using System.Windows.Input;

using CalculatorApp.ViewModels;

namespace CalculatorApp;

public partial class MainWindow : Window
{
    /// <summary>
    /// Initializes a new instance of the <see cref="MainWindow"/> class.
    /// </summary>
    public MainWindow()
    {
        InitializeComponent();
    }

    private CalculatorViewModel ViewModel => (CalculatorViewModel)DataContext;

    private void Window_KeyDown(object sender, KeyEventArgs e)
    {
        ViewModel.HandleKey(e);
    }
}
 
