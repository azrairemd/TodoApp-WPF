using System;
using System.Windows;
using System.Windows.Media;
using TodoAppWPF.Services;

namespace TodoAppWPF
{
    public partial class LoginWindow : Window
    {
        private readonly AuthService _authService = new AuthService();
        private bool _isRegisterMode = false;

        public event EventHandler? LoginSucceeded;

        public LoginWindow()
        {
            InitializeComponent();
            SetMode(isRegister: false);
            LanguageService.LanguageChanged += OnLanguageChanged;
            Closed += (s, e) => LanguageService.LanguageChanged -= OnLanguageChanged;
        }

        private void TabLogin_Click(object sender, RoutedEventArgs e) => SetMode(isRegister: false);
        private void TabRegister_Click(object sender, RoutedEventArgs e) => SetMode(isRegister: true);

        private void SetMode(bool isRegister)
        {
            _isRegisterMode = isRegister;
            HideError();

            DisplayNamePanel.Visibility = isRegister ? Visibility.Visible : Visibility.Collapsed;
            ConfirmPasswordPanel.Visibility = isRegister ? Visibility.Visible : Visibility.Collapsed;

            BtnSubmit.Content = isRegister
                ? Loc("Str_CreateAccountButton", "Create an Account")
                : Loc("Str_LoginButton", "Login");

            var active = (Brush)FindResource("DarkBrush");
            var muted = (Brush)FindResource("MutedBrush");

            TabLogin.Foreground = isRegister ? muted : active;
            TabRegister.Foreground = isRegister ? active : muted;
        }

        private string Loc(string key, string fallback)
        {
            return Application.Current.TryFindResource(key) as string ?? fallback;
        }

        private void BtnSubmit_Click(object sender, RoutedEventArgs e)
        {
            HideError();

            string email = TxtEmail.Text.Trim();
            string password = TxtPassword.Password;

            if (_isRegisterMode)
            {
                string confirm = TxtPasswordConfirm.Password;
                if (password != confirm)
                {
                    ShowError(Loc("Str_PasswordsDontMatch", "The passwords don't match."));
                    return;
                }

                var result = _authService.Register(email, password, TxtDisplayName.Text.Trim());
                if (!result.Success)
                {
                    ShowError(result.ErrorMessage ?? Loc("Str_RegistrationFailed", "Registration failed."));
                    return;
                }

                LoginSucceeded?.Invoke(this, EventArgs.Empty);
            }
            else
            {
                var result = _authService.Login(email, password);
                if (!result.Success)
                {
                    ShowError(result.ErrorMessage ?? Loc("Str_LoginFailed", "Login failed."));
                    return;
                }

                LoginSucceeded?.Invoke(this, EventArgs.Empty);
            }
        }

        private void ShowError(string message)
        {
            TxtError.Text = message;
            TxtError.Visibility = Visibility.Visible;
        }

        private void HideError()
        {
            TxtError.Visibility = Visibility.Collapsed;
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
            SetMode(_isRegisterMode);
        }
    }
}