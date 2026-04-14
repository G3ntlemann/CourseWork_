using System;
using System.Linq;
using System.Windows;
using System.Windows.Threading;
using CourseWork_.Model;

namespace CourseWork_
{
    public partial class PendingWindow : Window
    {
        private DispatcherTimer _checkTimer;
        private int _currentUserId;

        public PendingWindow()
        {
            InitializeComponent();
            _currentUserId = App.CurrentUserId;
        }

        private void Window_Loaded(object sender, RoutedEventArgs e)
        {
            WelcomeText.Text = $"Добро пожаловать, {App.CurrentUserName}!";

            _checkTimer = new DispatcherTimer();
            _checkTimer.Interval = TimeSpan.FromSeconds(5);
            _checkTimer.Tick += CheckTimer_Tick;
            _checkTimer.Start();
        }

        private void Window_Closing(object sender, System.ComponentModel.CancelEventArgs e)
        {
            _checkTimer?.Stop();
        }

        private void CheckTimer_Tick(object sender, EventArgs e)
        {
            try
            {
                using (var context = new PublicationsEntities())
                {
                    var user = context.Users.FirstOrDefault(u => u.UserID == _currentUserId);

                    if (user != null)
                    {
                        if (user.Role != "Ожидание")
                        {
                            _checkTimer.Stop();

                            this.Dispatcher.Invoke(() =>
                            {
                                MessageBox.Show($"Ваша учетная запись подтверждена! Теперь вы имеете роль: {user.Role}",
                                    "Доступ получен", MessageBoxButton.OK, MessageBoxImage.Information);

                                App.CurrentUserRole = user.Role;

                                if (user.Role == "Администратор")
                                {
                                    AdminWindow adminWindow = new AdminWindow();
                                    adminWindow.Show();
                                }
                                else if (user.Role == "Преподаватель")
                                {
                                    MainWindow mainWindow = new MainWindow();
                                    mainWindow.Show();
                                }

                                this.Close();
                            });
                        }
                    }
                    else
                    {
                        _checkTimer.Stop();
                        this.Dispatcher.Invoke(() =>
                        {
                            MessageBox.Show("Пользователь не найден в системе.", "Ошибка",
                                MessageBoxButton.OK, MessageBoxImage.Error);
                            LogoutButton_Click(null, null);
                        });
                    }
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Ошибка при проверке статуса: {ex.Message}");
            }
        }

        private void LogoutButton_Click(object sender, RoutedEventArgs e)
        {
            _checkTimer?.Stop();

            App.CurrentUserId = 0;
            App.CurrentUserRole = "";
            App.CurrentUserName = "";

            LoginWindow loginWindow = new LoginWindow();
            loginWindow.Show();
            this.Close();
        }

        private void CloseButton_Click(object sender, RoutedEventArgs e)
        {
            _checkTimer?.Stop();
            Application.Current.Shutdown();
        }
    }
}