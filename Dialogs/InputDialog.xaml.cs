using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;

namespace TelegramUploader.Wpf.Dialogs
{
    /// <summary>
    /// Interaction logic for InputDialog.xaml
    /// </summary>
    public partial class InputDialog : Window
    {
        public string Prompt { get; }
        public string Description { get; }
        public bool IsPassword { get; }

        public string? ResponseText { get; private set; }

        public InputDialog(string prompt, string description, bool isPassword = false)
        {
            InitializeComponent();

            Prompt = prompt;
            Description = description;
            IsPassword = isPassword;
            DataContext = this;

            if (isPassword)
            {
                PlainTextBox.Visibility = Visibility.Collapsed;
                PasswordTextBox.Visibility = Visibility.Visible;
                Loaded += (_, _) => PasswordTextBox.Focus();
            }
            else
            {
                PlainTextBox.Visibility = Visibility.Visible;
                PasswordTextBox.Visibility = Visibility.Collapsed;
                Loaded += (_, _) => PlainTextBox.Focus();
            }
        }

        private void Ok_Click(object sender, RoutedEventArgs e)
        {
            ResponseText = IsPassword ? PasswordTextBox.Password : PlainTextBox.Text;
            DialogResult = true;
            Close();
        }

        private void Cancel_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }
    }
}
