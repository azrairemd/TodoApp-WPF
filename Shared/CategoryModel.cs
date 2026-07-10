using System;
using System.ComponentModel.DataAnnotations.Schema;

namespace Shared
{
    public class CategoryModel
    {
        public Guid Id { get; set; } = Guid.NewGuid();

        [Column("categoryName")]
        public string Name { get; set; } = "";

        public Guid UserId { get; set; }
    }
}