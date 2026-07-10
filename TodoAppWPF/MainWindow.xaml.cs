using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Media;
using System.Windows.Threading;
using Microsoft.Extensions.DependencyInjection;
using Shared;
using TodoAppWPF.Services;

namespace TodoAppWPF
{
    public partial class MainWindow : Window
    {
        private TodoSync myData;
        private TodoService todoService;
        private CategoryService categoryService;

        private int _currentMonth = DateTime.Now.Month;
        private int _currentYear = DateTime.Now.Year;

        private int _currentPage = 1;
        private int _pageSize = 5;

        private Guid? _selectedCategoryId = null;

        private string _currentFilter = "all";

        private DispatcherTimer _clockTimer;

        public MainWindow()
        {
            InitializeComponent();

            popupHour.ItemsSource = Enumerable.Range(0, 24).Select(h => h.ToString("D2"));
            popupMinute.ItemsSource = Enumerable.Range(0, 12).Select(m => (m * 5).ToString("D2"));

            System.Threading.Thread.CurrentThread.CurrentCulture = new System.Globalization.CultureInfo("en-US");
            System.Threading.Thread.CurrentThread.CurrentUICulture = new System.Globalization.CultureInfo("en-US");

            myData = new TodoSync();
            todoService = new TodoService();
            categoryService = new CategoryService();

            myData.LoadCategories();
            myData.LoadFromDatabase();

            ((CategoryNameConverter)Resources["CategoryNameConverter"]).Categories = myData.Categories;

            CategoryListBox.ItemsSource = myData.Categories;

            this.DataContext = myData;

            BuildCalendar(_currentMonth, _currentYear);
            UpdatePagination();
            UpdateFilterButtonStyles();

            LoadSupportInfo();
            CheckReminders();
            StartClock();
            SetCurrentUserDisplay();

            LanguageService.LanguageChanged += OnLanguageChanged;
        }

        private void NavTodos_Click(object sender, RoutedEventArgs e) => ShowPanel("todos");
        private void NavCalendar_Click(object sender, RoutedEventArgs e) => ShowPanel("calendar");
        private void NavSupport_Click(object sender, RoutedEventArgs e) => ShowPanel("support");

        private void ShowPanel(string panel)
        {
            TodosPanel.Visibility = panel == "todos" ? Visibility.Visible : Visibility.Collapsed;
            CalendarPanel.Visibility = panel == "calendar" ? Visibility.Visible : Visibility.Collapsed;
            SupportPanel.Visibility = panel == "support" ? Visibility.Visible : Visibility.Collapsed;

            var green = (Brush)FindResource("GreenBrush");
            var dark = (Brush)FindResource("DarkBrush");
            var muted = (Brush)FindResource("MutedBrush");

            NavTodos.Background = panel == "todos" ? green : Brushes.Transparent;
            NavTodos.Foreground = panel == "todos" ? Brushes.White : muted;

            NavCalendar.Background = panel == "calendar" ? green : Brushes.Transparent;
            NavCalendar.Foreground = panel == "calendar" ? Brushes.White : muted;

            NavSupport.Background = panel == "support" ? green : Brushes.Transparent;
            NavSupport.Foreground = panel == "support" ? Brushes.White : muted;

            NewTaskRow.Visibility = panel == "support" ? Visibility.Collapsed : Visibility.Visible;
        }

        private void OpenNewTaskPopup_Click(object sender, RoutedEventArgs e)
        {
            popupTitle.Clear();
            popupNote.Clear();
            popupHour.SelectedIndex = -1;
            popupMinute.SelectedIndex = -1;
            popupIsPrimary.IsChecked = false;

            popupCategory.ItemsSource = myData.Categories;
            if (myData.Categories.Any()) popupCategory.SelectedIndex = 0;

            TaskPopupOverlay.Visibility = Visibility.Visible;
        }

        private void CancelNewTaskPopup_Click(object sender, RoutedEventArgs e)
        {
            TaskPopupOverlay.Visibility = Visibility.Collapsed;
        }

        private void SaveNewTask_Click(object sender, RoutedEventArgs e)
        {
            string title = popupTitle.Text;
            string note = popupNote.Text;
            DateTime? start = popupStartDate.SelectedDate;
            DateTime? end = popupEndDate.SelectedDate;

            if (string.IsNullOrWhiteSpace(title))
            {
                MessageBox.Show("Title cannot be empty.");
                return;
            }

            if (start.HasValue && start.Value.Date < DateTime.Today)
            {
                MessageBox.Show("Start date cannot be in the past.");
                return;
            }

            if (end.HasValue && start.HasValue && end.Value.Date < start.Value.Date)
            {
                MessageBox.Show("End date cannot be before start date.");
                return;
            }

            TimeOnly? taskTime = null;
            if (popupHour.SelectedItem != null && popupMinute.SelectedItem != null)
            {
                int hour = int.Parse((string)popupHour.SelectedItem);
                int minute = int.Parse((string)popupMinute.SelectedItem);
                taskTime = new TimeOnly(hour, minute);
            }

            var selectedCategory = popupCategory.SelectedItem as CategoryModel;

            var newTodo = new TodoModel
            {
                Title = title,
                Note = note,
                CreatedAt = DateOnly.FromDateTime(DateTime.Now),
                Urgency = 1,
                StartTime = start.HasValue ? DateOnly.FromDateTime(start.Value) : null,
                EndTime = end.HasValue ? DateOnly.FromDateTime(end.Value) : null,
                TaskTime = taskTime,
                IsPrimary = popupIsPrimary.IsChecked == true,
                Reminder = popupReminder.IsChecked == true,
                CategoryId = selectedCategory?.Id
            };

            todoService.Add(newTodo, myData);
            BuildCalendar(_currentMonth, _currentYear);
            UpdatePagination();

            TaskPopupOverlay.Visibility = Visibility.Collapsed;
        }

        private void AddCategoryButton_Click(object sender, RoutedEventArgs e)
        {
            AddCategoryPanel.Visibility = AddCategoryPanel.Visibility == Visibility.Visible
                ? Visibility.Collapsed : Visibility.Visible;
            txtNewCategory.Clear();
        }

        private void ConfirmAddCategory_Click(object sender, RoutedEventArgs e)
        {
            string name = txtNewCategory.Text.Trim();
            if (string.IsNullOrWhiteSpace(name))
            {
                MessageBox.Show("Categories name cannot be empty.");
                return;
            }

            categoryService.AddCategory(new CategoryModel { Name = name }, myData);
            AddCategoryPanel.Visibility = Visibility.Collapsed;
        }

        private void DeleteCategory_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button btn && btn.Tag is CategoryModel cat)
            {
                categoryService.RemoveCategory(cat.Id, myData);

                if (_selectedCategoryId == cat.Id)
                    _selectedCategoryId = null;

                _currentPage = 1;
                UpdatePagination();
                BuildCalendar(_currentMonth, _currentYear);
            }
        }

        private void ShowAllCategories_Click(object sender, RoutedEventArgs e)
        {
            CategoryListBox.SelectedItem = null;
            _selectedCategoryId = null;
            _currentPage = 1;
            UpdatePagination();
            BuildCalendar(_currentMonth, _currentYear);
        }

        private void CategoryListBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            _selectedCategoryId = (CategoryListBox.SelectedItem as CategoryModel)?.Id;
            _currentPage = 1;
            UpdatePagination();
            BuildCalendar(_currentMonth, _currentYear);
        }

        private void DeleteTask_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button btn && btn.Tag is TodoModel task)
            {
                todoService.Remove(task.Id, myData);
                BuildCalendar(_currentMonth, _currentYear);
                UpdatePagination();
            }
        }

        private void ToggleDone_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button btn && btn.Tag is TodoModel task)
            {
                task.IsDone = !task.IsDone;
                todoService.Update(task, myData);
                UpdatePagination();
            }
        }

        private void FilterAll_Click(object sender, RoutedEventArgs e) => ApplyFilter("all");
        private void FilterActive_Click(object sender, RoutedEventArgs e) => ApplyFilter("active");
        private void FilterCompleted_Click(object sender, RoutedEventArgs e) => ApplyFilter("completed");
        private void FilterPrimary_Click(object sender, RoutedEventArgs e) => ApplyFilter("primary");

        private void ApplyFilter(string filter)
        {
            _currentFilter = filter;
            _currentPage = 1;
            UpdatePagination();
            UpdateFilterButtonStyles();
        }

        private void UpdateFilterButtonStyles()
        {
            var green = (Brush)FindResource("GreenBrush");
            var muted = (Brush)FindResource("MutedBrush");

            FilterAll.Background = _currentFilter == "all" ? green : Brushes.Transparent;
            FilterAll.Foreground = _currentFilter == "all" ? Brushes.White : muted;

            FilterActive.Background = _currentFilter == "active" ? green : Brushes.Transparent;
            FilterActive.Foreground = _currentFilter == "active" ? Brushes.White : muted;

            FilterCompleted.Background = _currentFilter == "completed" ? green : Brushes.Transparent;
            FilterCompleted.Foreground = _currentFilter == "completed" ? Brushes.White : muted;

            FilterPrimary.Background = _currentFilter == "primary" ? green : Brushes.Transparent;
            FilterPrimary.Foreground = _currentFilter == "primary" ? Brushes.White : muted;
        }

        private void StartClock()
        {
            UpdateClock(); 

            _clockTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
            _clockTimer.Tick += (s, e) => UpdateClock();
            _clockTimer.Start();
        }

        private void UpdateClock()
        {
            var now = DateTime.Now;
            txtClock.Text = now.ToString("HH:mm:ss");
            txtDate.Text = now.ToString("dd MMMM yyyy, dddd", LanguageService.CurrentCulture);
        }

        private void BuildCalendar(int month, int year)
        {
            CalendarGrid.Children.Clear();

            DateTime firstDayOfMonth = new DateTime(year, month, 1);
            int startDayOfWeek = (int)firstDayOfMonth.DayOfWeek;
            if (startDayOfWeek == 0) startDayOfWeek = 7;

            int daysInMonth = DateTime.DaysInMonth(year, month);

            for (int day = 1; day < startDayOfWeek; day++)
            {
                CalendarGrid.Children.Add(new Border { BorderBrush = Brushes.LightGray, BorderThickness = new Thickness(0.5) });
            }

            var visibleTasks = myData.TodoList.Where(t =>
                _selectedCategoryId == null || t.CategoryId == _selectedCategoryId);

            for (int day = 1; day <= daysInMonth; day++)
            {
                var border = new Border { BorderBrush = Brushes.Gray, BorderThickness = new Thickness(0.5) };
                var grid = new Grid { Background = Brushes.Transparent };

                if (day == DateTime.Now.Day && month == DateTime.Now.Month && year == DateTime.Now.Year)
                {
                    border.BorderThickness = new Thickness(3);
                    border.BorderBrush = (Brush)FindResource("DarkBrush");
                }

                int currentDay = day;
                grid.MouseLeftButtonDown += (o, e) =>
                {
                    if (e.ClickCount == 2)
                    {
                        var tasks = visibleTasks.Where(t =>
                            t.StartTime.HasValue &&
                            t.StartTime.Value.Day == currentDay &&
                            t.StartTime.Value.Month == month &&
                            t.StartTime.Value.Year == year);

                        string message = tasks.Any()
                            ? string.Join("\n", tasks.Select(t => $"• {t.Title}: {t.Note}"))
                            : "No tasks for this day.";

                        MessageBox.Show(message, $"Details for {currentDay}/{month}/{year}");
                    }
                };

                grid.Children.Add(new TextBlock
                {
                    Text = day.ToString(),
                    HorizontalAlignment = HorizontalAlignment.Right,
                    VerticalAlignment = VerticalAlignment.Top,
                    Margin = new Thickness(5),
                    FontWeight = FontWeights.Bold
                });

                var stack = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(5, 20, 5, 5) };
                var tasksForDay = visibleTasks.Where(t =>
                    t.StartTime.HasValue &&
                    t.StartTime.Value.Day == day &&
                    t.StartTime.Value.Month == month &&
                    t.StartTime.Value.Year == year);

                foreach (var task in tasksForDay)
                {
                    var taskText = new TextBlock
                    {
                        Text = (task.IsPrimary ? "★ " : "• ") + task.Title,
                        FontSize = 12,
                        Margin = new Thickness(0, 1, 0, 1),
                        FontWeight = task.IsPrimary ? FontWeights.Bold : FontWeights.Normal
                    };
                    stack.Children.Add(taskText);
                }

                grid.Children.Add(stack);
                border.Child = grid;
                CalendarGrid.Children.Add(border);
            }

            txtCurrentMonth.Text = new DateTime(year, month, 1).ToString("MMMM yyyy", LanguageService.CurrentCulture);
        }

        private void PrevMonth_Click(object sender, RoutedEventArgs e)
        {
            _currentMonth--;
            if (_currentMonth < 1) { _currentMonth = 12; _currentYear--; }
            BuildCalendar(_currentMonth, _currentYear);
        }

        private void NextMonth_Click(object sender, RoutedEventArgs e)
        {
            _currentMonth++;
            if (_currentMonth > 12) { _currentMonth = 1; _currentYear++; }
            BuildCalendar(_currentMonth, _currentYear);
        }

        private void TxtSearch_TextChanged(object sender, TextChangedEventArgs e)
        {
            _currentPage = 1;
            UpdatePagination();
        }

        private void UpdatePagination()
        {
            string filterText = txtSearch.Text.ToLower();

            var filteredData = myData.TodoList.Where(t =>
                (string.IsNullOrEmpty(filterText) || t.Title.ToLower().Contains(filterText)) &&
                (_selectedCategoryId == null || t.CategoryId == _selectedCategoryId) &&
                (_currentFilter == "all" ||
                 (_currentFilter == "active" && !t.IsDone) ||
                 (_currentFilter == "completed" && t.IsDone) ||
                 (_currentFilter == "primary" && t.IsPrimary))
            ).ToList();

            var pagedData = filteredData
                .Skip((_currentPage - 1) * _pageSize)
                .Take(_pageSize)
                .ToList();

            TaskListBox.ItemsSource = pagedData;

            string pageLabel = (string)FindResource("Str_Page");
            txtPageInfo.Text = $"{pageLabel} {_currentPage}";
        }

        private void PrevPage_Click(object sender, RoutedEventArgs e)
        {
            if (_currentPage > 1) { _currentPage--; UpdatePagination(); }
        }

        private void NextPage_Click(object sender, RoutedEventArgs e)
        {
            if (_currentPage * _pageSize < myData.TodoList.Count) { _currentPage++; UpdatePagination(); }
        }

        private const string SupportPhone = "+90 216 988 16 35";
        private const string SupportPhoneDial = "+902169881635";
        private const string SupportEmail = "info@wifispot.com.tr";
        private const string SupportAddress = "Fetih Mah. Tahralı Sk. Kavakyeli Sitesi E Blok Kat: 3, Daire: 10, 34704 Ataşehir/İstanbul";

        private string _mapsFullUrl;

        private async void LoadSupportInfo()
        {
            txtAddress.Text = SupportAddress;
            txtPhone.Text = SupportPhone;
            txtEmail.Text = SupportEmail;

            string encodedAddress = Uri.EscapeDataString(SupportAddress);
            string mapsUrl = $"https://www.google.com/maps/search/?api=1&query={encodedAddress}";

            await MapBrowser.EnsureCoreWebView2Async(null);
            MapBrowser.CoreWebView2.Navigate(mapsUrl);

            _mapsFullUrl = mapsUrl;
        }


        private void MapArea_Click(object sender, System.Windows.Input.MouseButtonEventArgs e)
        {
            if (!string.IsNullOrEmpty(_mapsFullUrl))
                TryOpenUri(_mapsFullUrl);
        }

        private void PhoneLink_Click(object sender, RoutedEventArgs e)
        {
            TryOpenUri($"tel:{SupportPhoneDial}");
        }

        private void EmailLink_Click(object sender, RoutedEventArgs e)
        {
            TryOpenUri($"mailto:{SupportEmail}");
        }

        private void TryOpenUri(string uri)
        {
            System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo
            {
                FileName = uri,
                UseShellExecute = true
            });
        }

        private void CheckReminders()
        {
            var tomorrow = DateOnly.FromDateTime(DateTime.Today.AddDays(1));

            var toRemind = myData.TodoList
                .Where(t => t.Reminder && !t.IsDone && t.EndTime.HasValue && t.EndTime.Value == tomorrow)
                .ToList();

            if (toRemind.Any())
            {
                string msg = "Son teslim tarihi yarın olan görevler:\n\n" +
                             string.Join("\n", toRemind.Select(t => $"🔔 {t.Title}"));
                MessageBox.Show(msg, "Hatırlatma");
            }
        }

        private void SetCurrentUserDisplay()
        {
            txtCurrentUser.Text = !string.IsNullOrWhiteSpace(AuthService.CurrentUser?.DisplayName)
                ? AuthService.CurrentUser!.DisplayName
                : (AuthService.CurrentUser?.Email ?? "Misafir");
        }

        private void BtnLogout_Click(object sender, RoutedEventArgs e)
        {
            string confirmMsg = (string)FindResource("Str_LogoutConfirmMessage");
            string confirmTitle = (string)FindResource("Str_LogoutConfirmTitle");
            var result = MessageBox.Show(confirmMsg, confirmTitle,
                                          MessageBoxButton.YesNo, MessageBoxImage.Question);
            if (result != MessageBoxResult.Yes) return;

            var authService = App.AppHost.Services.GetRequiredService<AuthService>();
            authService.Logout();

            this.Hide();

            var loginWindow = new LoginWindow();
            loginWindow.LoginSucceeded += (s, args) =>
            {
                RefreshAfterLogin();
                this.Show();
                loginWindow.Close();
            };
            loginWindow.Closed += (s, args) =>
            {
                if (AuthService.CurrentUser == null)
                    Application.Current.Shutdown();
            };
            loginWindow.Show();
        }

        private void RefreshAfterLogin()
        {
            myData.LoadCategories();
            myData.LoadFromDatabase();
            _selectedCategoryId = null;
            _currentPage = 1;
            UpdatePagination();
            BuildCalendar(_currentMonth, _currentYear);
            SetCurrentUserDisplay();
        }

        private void BtnLanguage_Click(object sender, RoutedEventArgs e)
        {
            LanguagePopup.IsOpen = !LanguagePopup.IsOpen;
        }

        private void SelectEnglish_Click(object sender, RoutedEventArgs e)
        {
            LanguageService.SetLanguage(LanguageService.English);
            LanguagePopup.IsOpen = false;
        }

        private void SelectTurkish_Click(object sender, RoutedEventArgs e)
        {
            LanguageService.SetLanguage(LanguageService.Turkish);
            LanguagePopup.IsOpen = false;
        }

        private void OnLanguageChanged()
        {
            UpdatePagination();
            UpdateClock();
            BuildCalendar(_currentMonth, _currentYear);
        }
    }

    public class CategoryNameConverter : System.Windows.Data.IValueConverter
    {
        public IEnumerable<CategoryModel> Categories { get; set; } = Enumerable.Empty<CategoryModel>();

        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is Guid id)
            {
                var cat = Categories?.FirstOrDefault(c => c.Id == id);
                return cat?.Name ?? "Uncategorized";
            }
            return "Uncategorized";
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }
}