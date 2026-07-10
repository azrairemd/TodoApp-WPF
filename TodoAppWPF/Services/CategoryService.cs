using Shared;
using System;

namespace TodoAppWPF.Services
{
    public class CategoryService
    {
        public void AddCategory(CategoryModel category, TodoSync todoSync)
        {
            category.UserId = AuthService.CurrentUser!.Id;

            using (var db = new AppDbContext())
            {
                db.Categories.Add(category);
                db.SaveChanges();
            }

            todoSync.LoadCategories();
        }

        public void RemoveCategory(Guid id, TodoSync todoSync)
        {
            using (var db = new AppDbContext())
            {
                var cat = db.Categories.Find(id);
                if (cat != null)
                {
                    db.Categories.Remove(cat);
                    db.SaveChanges();
                }
            }

            todoSync.LoadCategories();
        }
    }
}