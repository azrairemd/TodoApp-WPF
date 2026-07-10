using Microsoft.Extensions.Hosting;
using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using TodoAppWPF.Services;

namespace TodoAppWPF.BackgroundServices
{
    public class NotificationBackgroundService : BackgroundService
    {
        private readonly TrayIconService _trayIconService;

        private static readonly TimeSpan PollInterval = TimeSpan.FromSeconds(5);         
        private static readonly TimeSpan NotifyInterval = TimeSpan.FromSeconds(1);  

        public NotificationBackgroundService(TrayIconService trayIconService)
        {
            _trayIconService = trayIconService;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            using var timer = new PeriodicTimer(PollInterval);

            CheckAndNotify();

            while (!stoppingToken.IsCancellationRequested &&
                   await timer.WaitForNextTickAsync(stoppingToken))
            {
                try
                {
                    CheckAndNotify();
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine($"[NotificationBackgroundService] Hata: {ex}");
                }
            }
        }

        private void CheckAndNotify()
        {
            var currentUserId = AuthService.CurrentUser?.Id;
            if (currentUserId == null)
                return;

            using var db = new AppDbContext();
            var now = DateTime.Now;

            var candidates = db.TodoItems
                .Where(t => t.UserId == currentUserId.Value
                            && t.Reminder && !t.IsDone && t.StartTime.HasValue)
                .ToList();

            bool changed = false;

            foreach (var task in candidates)
            {
                var startMoment = task.StartTime!.Value.ToDateTime(task.TaskTime ?? TimeOnly.MinValue);
                var windowStart = startMoment.AddDays(-1);
                var windowEnd = task.EndTime.HasValue
                    ? task.EndTime.Value.ToDateTime(task.TaskTime ?? TimeOnly.MaxValue)
                    : startMoment;

                if (now < windowStart || now > windowEnd)
                    continue;

                var shouldNotify = !task.LastNotifiedAt.HasValue
                                    || (now - task.LastNotifiedAt.Value) >= NotifyInterval;

                if (!shouldNotify)
                    continue;

                _trayIconService.ShowNotification("Task Reminder", task.Title);
                task.LastNotifiedAt = now;
                changed = true;
            }

            if (changed)
                db.SaveChanges();
        }
    }
}