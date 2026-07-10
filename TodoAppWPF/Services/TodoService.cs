using Shared;
using System;
using System.Collections.Generic;

namespace TodoAppWPF.Services
{
    public class TodoService
    {
        public void Add(TodoModel todoItem, TodoSync todoSync)
        {
            todoItem.UserId = AuthService.CurrentUser!.Id;

            using (var db = new AppDbContext())
            {
                db.TodoItems.Add(todoItem);
                db.SaveChanges();
            }

            todoSync.LoadFromDatabase();
        }

        public void Remove(Guid id, TodoSync todoSync)
        {
            using (var db = new AppDbContext())
            {
                var task = db.TodoItems.Find(id);
                if (task != null)
                {
                    db.TodoItems.Remove(task);
                    db.SaveChanges();
                }
            }

            todoSync.LoadFromDatabase();
        }

        public void Update(TodoModel selectedItem, TodoSync todoSync)
        {
            using (var db = new AppDbContext())
            {
                db.TodoItems.Update(selectedItem);
                db.SaveChanges();
            }

            todoSync.LoadFromDatabase();
        }

        public void UpdateMany(IEnumerable<TodoModel> items, TodoSync todoSync)
        {
            using (var db = new AppDbContext())
            {
                foreach (var item in items)
                {
                    db.TodoItems.Update(item);
                }
                db.SaveChanges();
            }

            todoSync.LoadFromDatabase();
        }
    }
}