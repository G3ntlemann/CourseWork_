using System;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Data.Entity;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Controls;
using CourseWork_.Model;

namespace CourseWork_
{
    public partial class AdminWindow : Window, INotifyPropertyChanged
    {
        private PublicationsEntities _context;
        private ObservableCollection<UserViewModel> _users;
        private ObservableCollection<AttendanceViewModel> _attendances;
        private ObservableCollection<GroupViewModel> _groups;
        private ObservableCollection<StudentEditViewModel> _students;
        private ObservableCollection<Groups> _groupsList;
        private string _searchUserText = "";
        private string _searchStudentText = "";
        private string _searchAttendanceText = "";
        private string _selectedRoleFilter = "Все роли";
        private Groups _selectedGroupFilter;
        private Groups _selectedAttendanceGroup;

        public AdminWindow()
        {
            InitializeComponent();
            _context = new PublicationsEntities();
            _users = new ObservableCollection<UserViewModel>();
            _attendances = new ObservableCollection<AttendanceViewModel>();
            _groups = new ObservableCollection<GroupViewModel>();
            _students = new ObservableCollection<StudentEditViewModel>();
            _groupsList = new ObservableCollection<Groups>();
            DataContext = this;
        }

        public ObservableCollection<UserViewModel> Users => _users;
        public ObservableCollection<AttendanceViewModel> Attendances => _attendances;
        public ObservableCollection<GroupViewModel> Groups => _groups;
        public ObservableCollection<StudentEditViewModel> Students => _students;
        public ObservableCollection<Groups> GroupsList => _groupsList;

        public class UserViewModel : INotifyPropertyChanged
        {
            public int UserID { get; set; }
            public string Username { get; set; }
            public string FirstName { get; set; }
            public string LastName { get; set; }
            public string Role { get; set; }
            public int RowNumber { get; set; }

            public event PropertyChangedEventHandler PropertyChanged;
            protected void OnPropertyChanged([CallerMemberName] string name = null)
            {
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
            }
        }

        public class GroupViewModel : INotifyPropertyChanged
        {
            public int GroupID { get; set; }
            public string GroupName { get; set; }
            public int StudentCount { get; set; }
            public int RowNumber { get; set; }

            public event PropertyChangedEventHandler PropertyChanged;
            protected void OnPropertyChanged([CallerMemberName] string name = null)
            {
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
            }
        }

        public class StudentEditViewModel : INotifyPropertyChanged
        {
            public int StudentId { get; set; }
            public string LastName { get; set; }
            public string FirstName { get; set; }
            public Groups Group { get; set; }
            public int RowNumber { get; set; }

            public event PropertyChangedEventHandler PropertyChanged;
            protected void OnPropertyChanged([CallerMemberName] string name = null)
            {
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
            }
        }

        public class AttendanceViewModel : INotifyPropertyChanged
        {
            public int StudentId { get; set; }
            public string LastName { get; set; }
            public string FirstName { get; set; }
            public string GroupName { get; set; }
            public bool IsPresent { get; set; }
            public DateTime? MarkedTime { get; set; }
            public int RowNumber { get; set; }
            public string StatusText => IsPresent ? "Присутствует" : "Отсутствует";
            public string StatusColor => IsPresent ? "#28A745" : "#DC3545";

            public event PropertyChangedEventHandler PropertyChanged;
            protected void OnPropertyChanged([CallerMemberName] string name = null)
            {
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
            }
        }

        public event PropertyChangedEventHandler PropertyChanged;
        protected void OnPropertyChanged([CallerMemberName] string name = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
        }

        private void Window_Loaded(object sender, RoutedEventArgs e)
        {
            try
            {
                WelcomeText.Text = $"Добро пожаловать, {App.CurrentUserName}";

                var roles = new[] { "Все роли", "Ожидание", "Преподаватель", "Администратор" };
                RoleFilterComboBox.ItemsSource = roles;
                RoleFilterComboBox.SelectedIndex = 0;

                LoadGroupsList();
                LoadUsers();
                LoadGroups();
                LoadStudents();
                LoadAttendances();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки: {ex.Message}");
            }
        }

        private void LoadGroupsList()
        {
            try
            {
                _groupsList.Clear();
                var groups = _context.Groups.Where(g => g.IsActive == true).OrderBy(g => g.GroupName).ToList();
                foreach (var g in groups)
                {
                    _groupsList.Add(g);
                }

                NewStudentGroupComboBox.ItemsSource = _groupsList;
                NewStudentGroupComboBox.DisplayMemberPath = "GroupName";
                if (_groupsList.Count > 0) NewStudentGroupComboBox.SelectedIndex = 0;

                StudentGroupFilterComboBox.ItemsSource = _groupsList;
                StudentGroupFilterComboBox.DisplayMemberPath = "GroupName";
                if (_groupsList.Count > 0) StudentGroupFilterComboBox.SelectedIndex = 0;

                AttendanceGroupComboBox.ItemsSource = _groupsList;
                AttendanceGroupComboBox.DisplayMemberPath = "GroupName";
                if (_groupsList.Count > 0) AttendanceGroupComboBox.SelectedIndex = 0;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки списка групп: {ex.Message}");
            }
        }

        private void LoadUsers()
        {
            try
            {
                _users.Clear();

                var query = _context.Users.AsQueryable();

                if (_selectedRoleFilter != "Все роли")
                {
                    query = query.Where(u => u.Role == _selectedRoleFilter);
                }

                if (!string.IsNullOrWhiteSpace(_searchUserText) && _searchUserText != "Поиск пользователей...")
                {
                    query = query.Where(u => u.Username.Contains(_searchUserText) || u.FirstName.Contains(_searchUserText) || u.LastName.Contains(_searchUserText));
                }

                var users = query.OrderBy(u => u.LastName).ThenBy(u => u.FirstName).ToList();

                int row = 1;
                foreach (var u in users)
                {
                    _users.Add(new UserViewModel
                    {
                        UserID = u.UserID,
                        Username = u.Username,
                        FirstName = u.FirstName,
                        LastName = u.LastName,
                        Role = u.Role,
                        RowNumber = row++
                    });
                }

                UsersItemsControl.ItemsSource = _users;
                BottomInfoText.Text = $"Всего пользователей: {_users.Count}";
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки пользователей: {ex.Message}");
            }
        }

        private void LoadGroups()
        {
            try
            {
                _groups.Clear();

                var dbGroups = _context.Groups.OrderBy(g => g.GroupName).ToList();

                int row = 1;
                foreach (var g in dbGroups)
                {
                    int studentCount = _context.Students.Count(s => s.GroupID == g.GroupID && s.IsActive == true);
                    _groups.Add(new GroupViewModel
                    {
                        GroupID = g.GroupID,
                        GroupName = g.GroupName,
                        StudentCount = studentCount,
                        RowNumber = row++
                    });
                }

                GroupsItemsControl.ItemsSource = _groups;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки групп: {ex.Message}");
            }
        }

        private void LoadStudents()
        {
            try
            {
                _students.Clear();

                var query = _context.Students
                    .Include(s => s.Groups)
                    .Where(s => s.IsActive == true)
                    .AsQueryable();

                if (_selectedGroupFilter != null)
                {
                    query = query.Where(s => s.GroupID == _selectedGroupFilter.GroupID);
                }

                if (!string.IsNullOrWhiteSpace(_searchStudentText) && _searchStudentText != "Поиск студентов...")
                {
                    query = query.Where(s => s.LastName.Contains(_searchStudentText) || s.FirstName.Contains(_searchStudentText));
                }

                var students = query.OrderBy(s => s.LastName).ThenBy(s => s.FirstName).ToList();

                int row = 1;
                foreach (var s in students)
                {
                    _students.Add(new StudentEditViewModel
                    {
                        StudentId = s.StudentID,
                        LastName = s.LastName,
                        FirstName = s.FirstName,
                        Group = s.Groups,
                        RowNumber = row++
                    });
                }

                StudentsItemsControl.ItemsSource = _students;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки студентов: {ex.Message}");
            }
        }

        private void LoadAttendances()
        {
            try
            {
                _attendances.Clear();
                var todayStart = DateTime.Today;
                var todayEnd = todayStart.AddDays(1);

                var studentsQuery = _context.Students.Include(s => s.Groups).Where(s => s.IsActive == true).AsQueryable();

                if (_selectedAttendanceGroup != null)
                {
                    studentsQuery = studentsQuery.Where(s => s.GroupID == _selectedAttendanceGroup.GroupID);
                }

                if (!string.IsNullOrWhiteSpace(_searchAttendanceText) && _searchAttendanceText != "Поиск студентов...")
                {
                    studentsQuery = studentsQuery.Where(s => s.LastName.Contains(_searchAttendanceText) || s.FirstName.Contains(_searchAttendanceText));
                }

                var students = studentsQuery.OrderBy(s => s.LastName).ThenBy(s => s.FirstName).ToList();

                var todayAttendances = _context.Attendance
                    .Where(a => a.MarkedAt >= todayStart && a.MarkedAt < todayEnd)
                    .ToDictionary(a => a.StudentID, a => a);

                int row = 1;
                foreach (var s in students)
                {
                    todayAttendances.TryGetValue(s.StudentID, out var attendance);

                    _attendances.Add(new AttendanceViewModel
                    {
                        StudentId = s.StudentID,
                        LastName = s.LastName,
                        FirstName = s.FirstName,
                        GroupName = s.Groups?.GroupName ?? "",
                        IsPresent = attendance?.IsPresent ?? false,
                        MarkedTime = attendance?.MarkedAt,
                        RowNumber = row++
                    });
                }

                AttendanceItemsControl.ItemsSource = _attendances;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки посещаемости: {ex.Message}");
            }
        }


        private void UserRoleComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            try
            {
                var cb = sender as ComboBox;
                if (cb?.SelectedItem != null)
                {
                    var user = cb.DataContext as UserViewModel;
                    if (user != null)
                    {
                        var newRole = (cb.SelectedItem as ComboBoxItem)?.Content.ToString();
                        if (!string.IsNullOrEmpty(newRole) && newRole != user.Role)
                        {
                            var dbUser = _context.Users.Find(user.UserID);
                            if (dbUser != null)
                            {
                                dbUser.Role = newRole;
                                _context.SaveChanges();
                                user.Role = newRole;
                                MessageBox.Show($"Роль пользователя {user.Username} изменена на {newRole}", "Успешно", MessageBoxButton.OK, MessageBoxImage.Information);
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при изменении роли: {ex.Message}");
            }
        }

        private void DeleteUser_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                var btn = sender as Button;
                if (btn?.Tag != null)
                {
                    int userId = (int)btn.Tag;
                    if (userId == App.CurrentUserId)
                    {
                        MessageBox.Show("Вы не можете удалить свой аккаунт", "Предупреждение", MessageBoxButton.OK, MessageBoxImage.Warning);
                        return;
                    }

                    var user = _users.FirstOrDefault(u => u.UserID == userId);
                    if (user == null) return;

                    var result = MessageBox.Show($"Вы уверены, что хотите удалить пользователя {user.Username}?\n\nВсе записи посещаемости, отмеченные этим пользователем, будут также удалены.", "Подтверждение", MessageBoxButton.YesNo, MessageBoxImage.Question);

                    if (result == MessageBoxResult.Yes)
                    {
                        using (var transaction = _context.Database.BeginTransaction())
                        {
                            try
                            {
                                var dbUser = _context.Users.Include(u => u.Attendance).FirstOrDefault(u => u.UserID == userId);
                                if (dbUser != null)
                                {
                                    if (dbUser.Attendance != null && dbUser.Attendance.Any())
                                    {
                                        _context.Attendance.RemoveRange(dbUser.Attendance);
                                    }
                                    _context.Users.Remove(dbUser);
                                    _context.SaveChanges();
                                    transaction.Commit();
                                    _users.Remove(user);
                                    BottomInfoText.Text = $"Всего пользователей: {_users.Count}";
                                    MessageBox.Show("Пользователь успешно удален", "Успешно", MessageBoxButton.OK, MessageBoxImage.Information);
                                }
                            }
                            catch (Exception ex)
                            {
                                transaction.Rollback();
                                throw ex;
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при удалении пользователя: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void AddGroupButton_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                string groupName = NewGroupNameTextBox.Text.Trim();

                if (string.IsNullOrEmpty(groupName) || groupName == "Название новой группы")
                {
                    MessageBox.Show("Введите название группы", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                var newGroup = new Groups
                {
                    GroupName = groupName,
                    StudentCount = 0,
                    IsActive = true
                };
                _context.Groups.Add(newGroup);
                _context.SaveChanges();

                NewGroupNameTextBox.Text = "Название новой группы";

                LoadGroups();
                LoadGroupsList();
                MessageBox.Show("Группа успешно добавлена", "Успешно", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при добавлении группы: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void SaveGroupChanges_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                var btn = sender as Button;
                if (btn?.Tag != null)
                {
                    int groupId = (int)btn.Tag;
                    var group = _groups.FirstOrDefault(g => g.GroupID == groupId);
                    if (group != null)
                    {
                        var dbGroup = _context.Groups.Find(groupId);
                        if (dbGroup != null)
                        {
                            dbGroup.GroupName = group.GroupName;
                            _context.SaveChanges();
                            MessageBox.Show("Изменения сохранены", "Успешно", MessageBoxButton.OK, MessageBoxImage.Information);
                            LoadGroupsList();
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при сохранении группы: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void DeleteGroup_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                var btn = sender as Button;
                if (btn?.Tag != null)
                {
                    int groupId = (int)btn.Tag;
                    var group = _groups.FirstOrDefault(g => g.GroupID == groupId);
                    if (group == null) return;

                    var studentsInGroup = _context.Students.Count(s => s.GroupID == groupId);
                    if (studentsInGroup > 0)
                    {
                        MessageBox.Show($"Невозможно удалить группу, в которой есть студенты ({studentsInGroup} шт.)", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                        return;
                    }

                    var result = MessageBox.Show($"Вы уверены, что хотите удалить группу {group.GroupName}?", "Подтверждение", MessageBoxButton.YesNo, MessageBoxImage.Question);
                    if (result == MessageBoxResult.Yes)
                    {
                        var dbGroup = _context.Groups.Find(groupId);
                        if (dbGroup != null)
                        {
                            _context.Groups.Remove(dbGroup);
                            _context.SaveChanges();
                            _groups.Remove(group);
                            LoadGroupsList();
                            MessageBox.Show("Группа удалена", "Успешно", MessageBoxButton.OK, MessageBoxImage.Information);
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при удалении группы: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void AddStudentButton_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                string lastName = NewStudentLastNameTextBox.Text.Trim();
                string firstName = NewStudentFirstNameTextBox.Text.Trim();
                var selectedGroup = NewStudentGroupComboBox.SelectedItem as Groups;

                if (string.IsNullOrEmpty(lastName) || lastName == "Фамилия")
                {
                    MessageBox.Show("Введите фамилию студента", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }
                if (string.IsNullOrEmpty(firstName) || firstName == "Имя")
                {
                    MessageBox.Show("Введите имя студента", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }
                if (selectedGroup == null)
                {
                    MessageBox.Show("Выберите группу", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }
                int maxId = _context.Students.Any() ? _context.Students.Max(s => s.StudentID) : 0;

                var newStudent = new Students
                {
                    StudentID = maxId + 1,
                    LastName = lastName,
                    FirstName = firstName,
                    GroupID = selectedGroup.GroupID,
                    IsActive = true
                };

                _context.Students.Add(newStudent);
                _context.SaveChanges();

                NewStudentLastNameTextBox.Text = "Фамилия";
                NewStudentFirstNameTextBox.Text = "Имя";

                var group = _context.Groups.Find(selectedGroup.GroupID);
                if (group != null)
                {
                    group.StudentCount = _context.Students.Count(s => s.GroupID == selectedGroup.GroupID);
                    _context.SaveChanges();
                }

                LoadStudents();
                LoadGroups();
                LoadGroupsList();
                MessageBox.Show("Студент успешно добавлен", "Успешно", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при добавлении студента: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void SaveStudentChanges_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                var btn = sender as Button;
                if (btn?.Tag != null)
                {
                    int studentId = (int)btn.Tag;
                    var student = _students.FirstOrDefault(s => s.StudentId == studentId);
                    if (student != null)
                    {
                        var dbStudent = _context.Students.Find(studentId);
                        if (dbStudent != null)
                        {
                            int oldGroupId = dbStudent.GroupID;
                            int newGroupId = student.Group?.GroupID ?? 0;

                            dbStudent.LastName = student.LastName;
                            dbStudent.FirstName = student.FirstName;

                            if (oldGroupId != newGroupId && newGroupId > 0)
                            {
                                dbStudent.GroupID = newGroupId;
                            }

                            _context.SaveChanges();

                            if (oldGroupId > 0 && oldGroupId != newGroupId)
                            {
                                var oldGroup = _context.Groups.Find(oldGroupId);
                                if (oldGroup != null)
                                {
                                    oldGroup.StudentCount = _context.Students.Count(s => s.GroupID == oldGroupId && s.IsActive == true);
                                }
                            }

                            if (newGroupId > 0)
                            {
                                var newGroup = _context.Groups.Find(newGroupId);
                                if (newGroup != null)
                                {
                                    newGroup.StudentCount = _context.Students.Count(s => s.GroupID == newGroupId && s.IsActive == true);
                                }
                            }

                            _context.SaveChanges();

                            MessageBox.Show("Изменения сохранены", "Успешно", MessageBoxButton.OK, MessageBoxImage.Information);

                            LoadStudents();
                            LoadGroups();
                            LoadGroupsList();
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при сохранении студента: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void DeleteStudent_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                var btn = sender as Button;
                if (btn?.Tag != null)
                {
                    int studentId = (int)btn.Tag;
                    var student = _students.FirstOrDefault(s => s.StudentId == studentId);
                    if (student == null) return;

                    var attendances = _context.Attendance.Count(a => a.StudentID == studentId);
                    string message = attendances > 0 ? $"У студента есть {attendances} записей посещаемости. Они также будут удалены.\n\nВы уверены?" : $"Вы уверены, что хотите удалить студента {student.LastName} {student.FirstName}?";

                    var result = MessageBox.Show(message, "Подтверждение", MessageBoxButton.YesNo, MessageBoxImage.Question);
                    if (result == MessageBoxResult.Yes)
                    {
                        using (var transaction = _context.Database.BeginTransaction())
                        {
                            try
                            {
                                int groupId = student.Group?.GroupID ?? 0;

                                var studentAttendances = _context.Attendance.Where(a => a.StudentID == studentId).ToList();
                                if (studentAttendances.Any()) _context.Attendance.RemoveRange(studentAttendances);

                                var dbStudent = _context.Students.Find(studentId);
                                if (dbStudent != null) _context.Students.Remove(dbStudent);

                                _context.SaveChanges();

                                if (groupId > 0)
                                {
                                    var group = _context.Groups.Find(groupId);
                                    if (group != null)
                                    {
                                        group.StudentCount = _context.Students.Count(s => s.GroupID == groupId && s.IsActive == true);
                                        _context.SaveChanges();
                                    }
                                }

                                transaction.Commit();

                                _students.Remove(student);

                                LoadStudents();
                                LoadGroups();
                                LoadGroupsList();

                                MessageBox.Show("Студент удален", "Успешно", MessageBoxButton.OK, MessageBoxImage.Information);
                            }
                            catch (Exception ex)
                            {
                                transaction.Rollback();
                                throw ex;
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при удалении студента: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void StudentGroupComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            var cb = sender as ComboBox;
            if (cb?.SelectedItem is Groups selectedGroup && cb.DataContext is StudentEditViewModel student)
            {
                student.Group = selectedGroup;
            }
        }

        private void AttendanceGroupComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            _selectedAttendanceGroup = AttendanceGroupComboBox.SelectedItem as Groups;
            LoadAttendances();
        }

        private void AttendanceSearchTextBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (AttendanceSearchTextBox.Text == "Поиск студентов...") return;
            _searchAttendanceText = AttendanceSearchTextBox.Text;
            LoadAttendances();
        }

        private void ShowStatistics_Click(object sender, RoutedEventArgs e)
        {
            int total = _attendances.Count;
            int present = _attendances.Count(a => a.IsPresent);
            double percent = total > 0 ? (double)present / total * 100 : 0;

            string group = _selectedAttendanceGroup != null ? $"группе {_selectedAttendanceGroup.GroupName}" : "всех группах";

            MessageBox.Show($"Статистика по {group}:\n\n" +
                          $"Всего студентов: {total}\n" +
                          $"Присутствует сегодня: {present}\n" +
                          $"Отсутствует сегодня: {total - present}\n" +
                          $"Процент посещаемости: {percent:F1}%", "Статистика", MessageBoxButton.OK, MessageBoxImage.Information);
        }

        private void RoleFilterComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            _selectedRoleFilter = RoleFilterComboBox.SelectedItem?.ToString() ?? "Все роли";
            LoadUsers();
        }

        private void StudentGroupFilterComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            _selectedGroupFilter = StudentGroupFilterComboBox.SelectedItem as Groups;
            LoadStudents();
        }

        private void SearchUserTextBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (SearchUserTextBox.Text == "Поиск пользователей...") return;
            _searchUserText = SearchUserTextBox.Text;
            LoadUsers();
        }

        private void SearchStudentTextBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (SearchStudentTextBox.Text == "Поиск студентов...") return;
            _searchStudentText = SearchStudentTextBox.Text;
            LoadStudents();
        }

        private void LogoutButton_Click(object sender, RoutedEventArgs e)
        {
            new LoginWindow().Show();
            Close();
        }

        private void CloseButton_Click(object sender, RoutedEventArgs e)
        {
            Application.Current.Shutdown();
        }
    }
}