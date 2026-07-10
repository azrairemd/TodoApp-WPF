using System;

namespace Shared
{
    public class TodoModel
    {
        public Guid Id { get; set; } = Guid.NewGuid();
        public string Title { get; set; } = "";
        public string Note { get; set; } = "";
        public DateOnly CreatedAt { get; set; } = DateOnly.FromDateTime(DateTime.UtcNow);
        public bool IsDone { get; set; }
        public int Urgency { get; set; } = 1;
        public DateOnly? StartTime { get; set; }
        public DateOnly? EndTime { get; set; }
        public TimeOnly? TaskTime { get; set; }
        public bool IsPrimary { get; set; }
        public bool Reminder { get; set; }
        public Guid? CategoryId { get; set; }
        public DateTime? LastNotifiedAt { get; set; }
        public Guid UserId { get; set; }
    }
}