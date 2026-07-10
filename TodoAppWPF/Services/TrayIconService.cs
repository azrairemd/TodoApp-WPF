using System;
using System.Drawing;
using System.Windows.Forms;

namespace TodoAppWPF.Services
{
    public class TrayIconService : IDisposable
    {
        private readonly NotifyIcon _notifyIcon;

        public TrayIconService()
        {
            _notifyIcon = new NotifyIcon
            {
                Icon = SystemIcons.Application,
                Visible = true,
                Text = "ToDo App"
            };
        }

        public void ShowNotification(string title, string message)
        {
            System.Windows.Application.Current?.Dispatcher.Invoke(() =>
            {
                _notifyIcon.BalloonTipTitle = title;
                _notifyIcon.BalloonTipText = message;
                _notifyIcon.ShowBalloonTip(5000);
            });
        }

        public void Dispose()
        {
            _notifyIcon.Visible = false;
            _notifyIcon.Dispose();
        }
    }
}