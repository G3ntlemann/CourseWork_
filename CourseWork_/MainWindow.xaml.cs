using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Data.Entity;
using System.Data.Entity.Validation;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using CourseWork_.Model;

namespace CourseWork_
{
    public partial class MainWindow : Window, INotifyPropertyChanged
    {
        private PublicationsEntities _context;
        private DispatcherTimer _dateTimer;
        private ObservableCollection<StudentAttendanceModel> _students;
        private List<GroupModel> _groups;
        private GroupModel _selectedGroup;
        private string _searchText;
        private int _currentUserId = 1;

        public class StudentAttendanceModel : INotifyPropertyChanged
        {
            private int _studentId;
            private string _lastName;
            private string _firstName;
            private string _groupName;
            private bool _isPresent;
            private int _rowNumber;

            public int StudentId
            {
                get => _studentId;
                set { _studentId = value; OnPropertyChanged(); }
            }

            public string LastName
            {
                get => _lastName;
                set { _lastName = value; OnPropertyChanged(); }
            }

            public string FirstName
            {
                get => _firstName;
                set { _firstName = value; OnPropertyChanged(); }
            }

            public string GroupName
            {
                get => _groupName;
                set { _groupName = value; OnPropertyChanged(); }
            }

            public bool IsPresent
            {
                get => _isPresent;
                set
                {
                    if (_isPresent != value)
                    {
                        _isPresent = value;
                        OnPropertyChanged();
                        OnPropertyChanged(nameof(StatusText));
                        OnPropertyChanged(nameof(StatusColor));
                    }
                }
            }

            public int RowNumber
            {
                get => _rowNumber;
                set { _rowNumber = value; OnPropertyChanged(); }
            }

            public string StatusText => IsPresent ? "Присутствует" : "Отсутствует";
            public string StatusColor => IsPresent ? "#28A745" : "#DC3545";

            public event PropertyChangedEventHandler PropertyChanged;
            protected void OnPropertyChanged([CallerMemberName] string name = null)
            {
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
            }
        }
        public class GroupModel
        {
            public int GroupId { get; set; }
            public string GroupName { get; set; }
            public int StudentCount { get; set; }
            public string DisplayName => $"{GroupName} ({StudentCount} студентов)";
        }

        public event PropertyChangedEventHandler PropertyChanged;
        protected void OnPropertyChanged([CallerMemberName] string name = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
        }

        public MainWindow()
        {
            InitializeComponent();
            DataContext = this;
            _students = new ObservableCollection<StudentAttendanceModel>();
            _context = new PublicationsEntities();
            _currentUserId = App.CurrentUserId > 0 ? App.CurrentUserId : 1;
        }

        public ObservableCollection<StudentAttendanceModel> Students
        {
            get => _students;
            set
            {
                _students = value;
                OnPropertyChanged();
            }
        }

        public string SearchText
        {
            get => _searchText;
            set
            {
                _searchText = value;
                OnPropertyChanged();
                FilterStudents();
            }
        }

        public GroupModel SelectedGroup
        {
            get => _selectedGroup;
            set
            {
                _selectedGroup = value;
                OnPropertyChanged();
                LoadStudents();
            }
        }

        private void Window_Loaded(object sender, RoutedEventArgs e)
        {
            try
            {
                _dateTimer = new DispatcherTimer();
                _dateTimer.Interval = TimeSpan.FromSeconds(1);
                _dateTimer.Tick += DateTimer_Tick;
                _dateTimer.Start();

                UpdateCurrentDate();

                LoadGroups();
                LoadStudents();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при загрузке: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void Window_Unloaded(object sender, RoutedEventArgs e)
        {
            _dateTimer?.Stop();
            _context?.Dispose();
        }

        private void DateTimer_Tick(object sender, EventArgs e)
        {
            UpdateCurrentDate();
        }

        private void UpdateCurrentDate()
        {
            var now = DateTime.Now;
            CurrentDateText.Text = now.ToString("dd MMMM yyyy, HH:mm:ss");

            string[] days = { "воскресенье", "понедельник", "вторник", "среда", "четверг", "пятница", "суббота" };
            CurrentDayText.Text = days[(int)now.DayOfWeek];
        }

        private void LoadGroups()
        {
            try
            {
                _groups = new List<GroupModel>();

                var dbGroups = _context.Groups
                    .Where(g => g.IsActive == true)
                    .OrderBy(g => g.GroupName)
                    .ToList();

                foreach (var group in dbGroups)
                {
                    int studentCount = _context.Students.Count(s => s.GroupID == group.GroupID && s.IsActive == true);
                    _groups.Add(new GroupModel
                    {
                        GroupId = group.GroupID,
                        GroupName = group.GroupName,
                        StudentCount = studentCount
                    });
                }

                GroupsComboBox.ItemsSource = _groups;
                GroupsComboBox.DisplayMemberPath = "DisplayName";

                if (_groups.Count > 0)
                {
                    GroupsComboBox.SelectedIndex = 0;
                    _selectedGroup = _groups[0];
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при загрузке групп: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void LoadStudents()
        {
            try
            {
                _students.Clear();
                var today = DateTime.Today;

                var studentsQuery = _context.Students
                    .Include(s => s.Groups)
                    .Where(s => s.IsActive == true);

                if (_selectedGroup != null && _selectedGroup.GroupId > 0)
                {
                    studentsQuery = studentsQuery.Where(s => s.GroupID == _selectedGroup.GroupId);
                }

                var studentsList = studentsQuery.ToList();

                var todayAttendances = _context.Attendance
                    .Where(a => a.MarkedAt.HasValue && DbFunctions.TruncateTime(a.MarkedAt.Value) == today)
                    .ToList();

                var filteredStudents = studentsList;

                if (!string.IsNullOrWhiteSpace(_searchText) && _searchText != "Поиск студентов...")
                {
                    filteredStudents = studentsList
                        .Where(s => s.LastName.IndexOf(_searchText, StringComparison.OrdinalIgnoreCase) >= 0 ||
                                   s.FirstName.IndexOf(_searchText, StringComparison.OrdinalIgnoreCase) >= 0)
                        .ToList();
                }

                int rowNumber = 1;
                foreach (var student in filteredStudents.OrderBy(s => s.LastName).ThenBy(s => s.FirstName))
                {
                    var attendance = todayAttendances.FirstOrDefault(a => a.StudentID == student.StudentID);

                    _students.Add(new StudentAttendanceModel
                    {
                        StudentId = student.StudentID,
                        LastName = student.LastName,
                        FirstName = student.FirstName,
                        GroupName = student.Groups?.GroupName ?? "",
                        IsPresent = attendance?.IsPresent ?? false,
                        RowNumber = rowNumber++
                    });
                }

                StudentsItemsControl.ItemsSource = _students;
                UpdateStatistics();
                UpdateGroupInfo();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при загрузке студентов: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void FilterStudents()
        {
            LoadStudents();
        }

        private void UpdateStatistics()
        {
            try
            {
                int totalStudents = _students.Count;
                int presentToday = _students.Count(s => s.IsPresent);
                int absentToday = totalStudents - presentToday;
                double attendancePercentage = totalStudents > 0 ?
                    Math.Round((double)presentToday / totalStudents * 100) : 0;

                TotalStudentsText.Text = totalStudents.ToString();
                PresentStudentsText.Text = presentToday.ToString();
                AbsentStudentsText.Text = absentToday.ToString();
                AttendancePercentageText.Text = $"{attendancePercentage}%";

                TotalStudentsInGroupText.Text = $"Всего студентов в группе: {totalStudents}";
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при обновлении статистики: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void UpdateGroupInfo()
        {
            if (_selectedGroup != null)
            {
                SelectedGroupText.Text = _selectedGroup.GroupName;
                TotalInGroupText.Text = _selectedGroup.StudentCount.ToString();
                PresentInGroupText.Text = _students.Count(s => s.IsPresent).ToString();
            }
        }

        private void StudentCheckBox_Checked(object sender, RoutedEventArgs e)
        {
            SaveAttendance(sender);
        }

        private void StudentCheckBox_Unchecked(object sender, RoutedEventArgs e)
        {
            SaveAttendance(sender);
        }

        private void SaveAttendance(object sender)
        {
            try
            {
                var checkBox = sender as CheckBox;
                if (checkBox != null)
                {
                    var student = checkBox.DataContext as StudentAttendanceModel;
                    if (student == null) return;

                    int studentId = student.StudentId;
                    bool isPresent = checkBox.IsChecked ?? false;
                    var today = DateTime.Today;

                    var existingAttendance = _context.Attendance
                        .FirstOrDefault(a => a.StudentID == studentId &&
                                            a.MarkedAt.HasValue &&
                                            DbFunctions.TruncateTime(a.MarkedAt.Value) == today);

                    using (var transaction = _context.Database.BeginTransaction())
                    {
                        try
                        {
                            if (existingAttendance != null)
                            {

                                existingAttendance.IsPresent = isPresent;
                                existingAttendance.MarkedBy = _currentUserId;
                                existingAttendance.MarkedAt = DateTime.Now;
                            }
                            else
                            {
                                var newAttendance = new Attendance
                                {
                                    StudentID = studentId,
                                    MarkedBy = _currentUserId,
                                    MarkedAt = DateTime.Now,
                                    IsPresent = isPresent
                                };
                                _context.Attendance.Add(newAttendance);
                            }

                            _context.SaveChanges();
                            transaction.Commit();

                            UpdateStatistics();
                            UpdateGroupInfo();
                        }
                        catch (Exception ex)
                        {
                            MessageBox.Show($"Возникла ошибка {ex}");
                            transaction.Rollback();
                            throw;
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при сохранении отметки: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void MarkAllAttendance_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                var result = MessageBox.Show("Отметить всех студентов как присутствующих?",
                    "Подтверждение", MessageBoxButton.YesNo, MessageBoxImage.Question);

                if (result != MessageBoxResult.Yes) return;

                var today = DateTime.Today;
                var studentsToMark = _students.Select(s => s.StudentId).ToList();

                using (var transaction = _context.Database.BeginTransaction())
                {
                    try
                    {
                        foreach (var studentId in studentsToMark)
                        {
                            var existingAttendance = _context.Attendance
                                .FirstOrDefault(a => a.StudentID == studentId &&
                                                    a.MarkedAt.HasValue &&
                                                    DbFunctions.TruncateTime(a.MarkedAt.Value) == today);

                            if (existingAttendance != null)
                            {
                                existingAttendance.IsPresent = true;
                                existingAttendance.MarkedBy = _currentUserId;
                                existingAttendance.MarkedAt = DateTime.Now;
                            }
                            else
                            {
                                var newAttendance = new Attendance
                                {
                                    StudentID = studentId,
                                    MarkedBy = _currentUserId,
                                    MarkedAt = DateTime.Now,
                                    IsPresent = true
                                };
                                _context.Attendance.Add(newAttendance);
                            }
                        }

                        _context.SaveChanges();
                        transaction.Commit();

                        LoadStudents();

                        MessageBox.Show("Все студенты отмечены как присутствующие", "Успешно",
                            MessageBoxButton.OK, MessageBoxImage.Information);
                    }
                    catch (Exception ex)
                    {
                        transaction.Rollback();
                        throw;
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при отметке всех студентов: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void SaveChanges_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                _context.SaveChanges();
                MessageBox.Show("Изменения успешно сохранены в базе данных", "Успешно",
                    MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при сохранении: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void ResetChanges_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                var result = MessageBox.Show("Сбросить все изменения?",
                    "Подтверждение", MessageBoxButton.YesNo, MessageBoxImage.Question);

                if (result != MessageBoxResult.Yes) return;

                _context = new PublicationsEntities();
                LoadGroups();
                LoadStudents();

                MessageBox.Show("Все изменения сброшены", "Успешно",
                    MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при сбросе: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void GroupsComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (GroupsComboBox.SelectedItem is GroupModel selectedGroup)
            {
                SelectedGroup = selectedGroup;
            }
        }

        private void SearchTextBox_GotFocus(object sender, RoutedEventArgs e)
        {
            var textBox = sender as TextBox;
            if (textBox != null && textBox.Text == "Поиск студентов...")
            {
                textBox.Text = "";
                textBox.Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#212529"));
            }
        }

        private void SearchTextBox_LostFocus(object sender, RoutedEventArgs e)
        {
            var textBox = sender as TextBox;
            if (textBox != null && string.IsNullOrWhiteSpace(textBox.Text))
            {
                textBox.Text = "Поиск студентов...";
                textBox.Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#6C757D"));
            }
        }

        private void SearchTextBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            var textBox = sender as TextBox;
            if (textBox != null && textBox.Text != "Поиск студентов...")
            {
                SearchText = textBox.Text;
            }
        }

        private void CloseButton_Click(object sender, RoutedEventArgs e)
        {
            Application.Current.Shutdown();
        }
    }
}