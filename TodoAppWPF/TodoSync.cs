using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using Shared;
using TodoAppWPF.Services;

namespace TodoAppWPF
{
    public class TodoSync : INotifyPropertyChanged
    {
        public event PropertyChangedEventHandler? PropertyChanged;

        private ObservableCollection<TodoModel> _todoList = new ObservableCollection<TodoModel>();
        public ObservableCollection<TodoModel> TodoList
        {
            get => _todoList;
            set { _todoList = value; OnPropertyChanged("TodoList"); }
        }

        private ObservableCollection<CategoryModel> _categories = new ObservableCollection<CategoryModel>();
        public ObservableCollection<CategoryModel> Categories
        {
            get => _categories;
            set { _categories = value; OnPropertyChanged("Categories"); }
        }

        public void OnPropertyChanged(string propertyName)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }

        public void LoadFromDatabase()
        {
            using var db = new AppDbContext();
            var userId = AuthService.CurrentUser?.Id;
            var data = db.TodoItems.Where(t => t.UserId == userId).ToList();
            TodoList.Clear();
            foreach (var item in data) TodoList.Add(item);
        }

        public void LoadCategories()
        {
            using var db = new AppDbContext();
            var userId = AuthService.CurrentUser?.Id;
            var data = db.Categories.Where(c => c.UserId == userId).ToList();
            Categories.Clear();
            foreach (var c in data) Categories.Add(c);
        }
    }
}