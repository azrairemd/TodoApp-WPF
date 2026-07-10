using Microsoft.EntityFrameworkCore;
using Shared;
using System;
using System.IO;

namespace TodoAppWPF
{
    public class AppDbContext : DbContext
    {
        public DbSet<TodoModel> TodoItems { get; set; }
        public DbSet<CategoryModel> Categories { get; set; }
        public DbSet<UserModel> Users { get; set; }

        protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
        {
            base.OnConfiguring(optionsBuilder);

            string dbPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "todo.db");
            optionsBuilder.UseSqlite($"Data Source={dbPath}");
        }


        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.Entity<UserModel>()
                .HasIndex(u => u.Email)
                .IsUnique();
        }
    }
}