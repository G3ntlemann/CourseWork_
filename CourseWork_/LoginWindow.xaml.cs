using System;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using CourseWork_.Model;

namespace CourseWork_
{
    public partial class LoginWindow : Window
    {
        private PublicationsEntities _context;

        public LoginWindow()
        {
            InitializeComponent();
            _context = new PublicationsEntities();
        }

        private void Window_Loaded(object sender, RoutedEventArgs e)
        {
            UsernameTextBox.Text = "Введите логин";
            UsernameTextBox.Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#6C757D"));
            PasswordBox.Password = "";
        }

        private string HashPassword(string password)
        {
            using (SHA256 sha256 = SHA256.Create())
            {
                byte[] hashedBytes = sha256.ComputeHash(Encoding.UTF8.GetBytes(password));
                return Convert.ToBase64String(hashedBytes);
            }
        }

        private void LoginButton_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                string username = UsernameTextBox.Text.Trim();
                string password = PasswordBox.Password;

                if (username == "Введите логин") username = "";

                if (string.IsNullOrEmpty(username))
                {
                    MessageBox.Show("Введите логин", "Ошибка",
                        MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                if (string.IsNullOrEmpty(password))
                {
                    MessageBox.Show("Введите пароль", "Ошибка",
                        MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                string hashedPassword = HashPassword(password);

                var user = _context.Users
                    .FirstOrDefault(u => u.Username == username &&
                                        u.PasswordHash == hashedPassword);

                if (user != null)
                {
                    if (user.IsActive == false)
                    {
                        MessageBox.Show("Пользователь заблокирован. Обратитесь к администратору.",
                            "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                        return;
                    }

                    App.CurrentUserId = user.UserID;
                    App.CurrentUserRole = user.Role;
                    App.CurrentUserName = $"{user.FirstName} {user.LastName}";

                    if (user.Role == "Ожидание")
                    {
                        PendingWindow pendingWindow = new PendingWindow();
                        pendingWindow.Show();
                    }
                    else if (user.Role == "Администратор")
                    {
                        AdminWindow adminWindow = new AdminWindow();
                        adminWindow.Show();
                    }
                    else if (user.Role == "Преподаватель")
                    {
                        MainWindow mainWindow = new MainWindow();
                        mainWindow.Show();
                    }
                    else
                    {
                        MessageBox.Show("Неизвестная роль пользователя", "Ошибка",
                            MessageBoxButton.OK, MessageBoxImage.Error);
                        return;
                    }

                    this.Close();
                }
                else
                {
                    var userExists = _context.Users
                        .FirstOrDefault(u => u.Username == username);

                    if (userExists == null)
                    {
                        MessageBox.Show("Пользователь с таким логином не найден",
                            "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                    }
                    else
                    {
                        MessageBox.Show("Неверный пароль",
                            "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при входе: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void RegisterLink_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
        {
            RegisterWindow registerWindow = new RegisterWindow();
            registerWindow.Show();
            this.Close();
        }

        private void CloseButton_Click(object sender, RoutedEventArgs e)
        {
            Application.Current.Shutdown();
        }

        private void UsernameTextBox_GotFocus(object sender, RoutedEventArgs e)
        {
            TextBox textBox = sender as TextBox;
            if (textBox != null && textBox.Text == "Введите логин")
            {
                textBox.Text = "";
                textBox.Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#212529"));
            }
        }

        private void UsernameTextBox_LostFocus(object sender, RoutedEventArgs e)
        {
            TextBox textBox = sender as TextBox;
            if (textBox != null && string.IsNullOrWhiteSpace(textBox.Text))
            {
                textBox.Text = "Введите логин";
                textBox.Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#6C757D"));
            }
        }

        private void PasswordBox_GotFocus(object sender, RoutedEventArgs e)
        {
        }

        private void PasswordBox_LostFocus(object sender, RoutedEventArgs e)
        {
        }
    }
}