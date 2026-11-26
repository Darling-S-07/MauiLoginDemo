using MauiLoginDemo.Services;

namespace MauiLoginDemo.Views
{
    public partial class ProfilePage : ContentPage
    {
        private readonly AuthService _authService;

        public ProfilePage(AuthService authService)
        {
            InitializeComponent();
            _authService = authService;
        }

        protected override async void OnAppearing()
        {
            base.OnAppearing();
            await LoadProfileAsync();
        }

        private async Task LoadProfileAsync()
        {
            LoadingIndicator.IsVisible = true;
            LoadingIndicator.IsRunning = true;
            ContentLayout.IsVisible = false;
            ErrorLabel.IsVisible = false;

            var (profile, error) = await _authService.GetProfileAsync();

            LoadingIndicator.IsVisible = false;
            LoadingIndicator.IsRunning = false;

            if (profile is null)
            {
                // Si el token ya no es válido, el servicio ya limpió la sesión:
                // regresamos al login mostrando el motivo.
                ErrorLabel.Text = error ?? "No se pudo cargar el perfil.";
                ErrorLabel.IsVisible = true;

                await Task.Delay(1500);
                GoToLogin();
                return;
            }

            NameLabel.Text = string.IsNullOrWhiteSpace(profile.FullName) ? profile.Username : profile.FullName;
            EmailLabel.Text = profile.Email;

            if (!string.IsNullOrWhiteSpace(profile.Image))
            {
                ProfileImage.Source = ImageSource.FromUri(new Uri(profile.Image));
            }

            ContentLayout.IsVisible = true;
        }

        private void OnLogoutClicked(object sender, EventArgs e)
        {
            _authService.Logout();
            GoToLogin();
        }

        private void GoToLogin()
        {
            Application.Current!.MainPage = new NavigationPage(
                IPlatformApplication.Current!.Services.GetService<LoginPage>());
        }
    }
}
