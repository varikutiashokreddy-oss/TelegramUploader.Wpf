using System;
using System.Windows;
using CommunityToolkit.Mvvm.Input;
using TelegramUploader.Wpf.ViewModels;

namespace TelegramUploader.Wpf
{
    /// <summary>
    /// Interaction logic for MainWindow.xaml
    /// </summary>
    public partial class MainWindow : Window
    {
        public MainWindow()
        {
            InitializeComponent();
        }

        private async void SaveSettings_Click(object sender, RoutedEventArgs e)
        {
            if (DataContext is MainViewModel vm)
            {
                var cmd = vm.SaveSettingsCommand;
                try
                {
                    if (cmd is IAsyncRelayCommand asyncCmd && asyncCmd.CanExecute(null))
                    {
                        await asyncCmd.ExecuteAsync(null);
                        MessageBox.Show(this, "Settings saved successfully.", "Settings", MessageBoxButton.OK, MessageBoxImage.Information);
                    }
                    else if (cmd.CanExecute(null))
                    {
                        cmd.Execute(null);
                        MessageBox.Show(this, "Settings saved successfully.", "Settings", MessageBoxButton.OK, MessageBoxImage.Information);
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show(this, ex.Message, "Save Settings Error", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }
    }
}