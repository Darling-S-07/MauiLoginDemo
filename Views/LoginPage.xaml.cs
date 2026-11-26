using MauiLoginDemo.Services;

namespace MauiLoginDemo.Views
{
    public partial class LoginPage : ContentPage
    {
        private readonly AuthService _authService;

        public LoginPage(AuthService authService)
        {
            InitializeComponent();
            _authService = authService;
        }

        private async void OnLoginClicked(object sender, EventArgs e)
        {
            // Limpiar mensajes previos
            UsernameErrorLabel.IsVisible = false;
            PasswordErrorLabel.IsVisible = false;
            GeneralErrorLabel.IsVisible = false;

            var username = UsernameEntry.Text?.Trim() ?? string.Empty;
            var password = PasswordEntry.Text ?? string.Empty;

            // Validación de campos vacíos
            var hasError = false;

            if (string.IsNullOrWhiteSpace(username))
            {
                UsernameErrorLabel.Text = "El usuario es obligatorio.";
                UsernameErrorLabel.IsVisible = true;
                hasError = true;
            }

            if (string.IsNullOrWhiteSpace(password))
            {
                PasswordErrorLabel.Text = "La contraseña es obligatoria.";
                PasswordErrorLabel.IsVisible = true;
                hasError = true;
            }

            if (hasError)
                return;

            await SetLoadingAsync(true);

            var result = await _authService.LoginAsync(username, password);

            await SetLoadingAsync(false);

            if (!result.Success)
            {
                GeneralErrorLabel.Text = result.ErrorMessage;
                GeneralErrorLabel.IsVisible = true;
                return;
            }

            // Login correcto: navegar al perfil y limpiar el stack para que
            // "Atrás" no regrese al login.
            Application.Current!.MainPage = new NavigationPage(
                IPlatformApplication.Current!.Services.GetService<ProfilePage>());
        }

        private Task SetLoadingAsync(bool isLoading)
        {
            LoginButton.IsEnabled = !isLoading;
            LoadingIndicator.IsVisible = isLoading;
            LoadingIndicator.IsRunning = isLoading;
            return Task.CompletedTask;
        }
    }
}
