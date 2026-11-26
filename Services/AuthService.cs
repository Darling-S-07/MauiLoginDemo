using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using MauiLoginDemo.Models;

namespace MauiLoginDemo.Services
{
    // Resultado del intento de login, para poder mostrar mensajes claros en la UI
    public class LoginResult
    {
        public bool Success { get; set; }
        public string? ErrorMessage { get; set; }

        public static LoginResult Ok() => new() { Success = true };
        public static LoginResult Fail(string message) => new() { Success = false, ErrorMessage = message };
    }

    public class AuthService
    {
        private const string TokenKey = "auth_token";
        private const string UserNameKey = "user_name";

        private readonly HttpClient _httpClient;

        // dummyjson.com no requiere configuración extra de base address,
        // pero lo dejamos centralizado por si luego cambia el backend.
        private const string BaseUrl = "https://dummyjson.com";

        public AuthService()
        {
            _httpClient = new HttpClient
            {
                Timeout = TimeSpan.FromSeconds(15)
            };
        }

        /// <summary>
        /// Autentica contra /auth/login. Si tiene éxito, guarda el token en SecureStorage
        /// y el nombre de usuario en Preferences. Nunca guarda la contraseña.
        /// </summary>
        public async Task<LoginResult> LoginAsync(string username, string password)
        {
            try
            {
                var request = new LoginRequest
                {
                    Username = username,
                    Password = password
                };

                using var response = await _httpClient.PostAsJsonAsync($"{BaseUrl}/auth/login", request);

                if (response.StatusCode == HttpStatusCode.BadRequest || response.StatusCode == HttpStatusCode.Unauthorized)
                {
                    // dummyjson responde 400 (o 401 según versión) cuando el usuario o contraseña son incorrectos
                    return LoginResult.Fail("Usuario o contraseña incorrectos.");
                }

                if (!response.IsSuccessStatusCode)
                {
                    return LoginResult.Fail($"No se pudo iniciar sesión (código {(int)response.StatusCode}).");
                }

                var content = await response.Content.ReadFromJsonAsync<LoginResponse>();

                // Según la versión de la API, el campo puede llamarse accessToken o token
                var token = !string.IsNullOrWhiteSpace(content?.AccessToken)
                    ? content!.AccessToken
                    : content?.Token;

                if (string.IsNullOrWhiteSpace(token))
                {
                    return LoginResult.Fail("La respuesta del servidor no incluyó un token válido.");
                }

                await SecureStorage.Default.SetAsync(TokenKey, token);
                Preferences.Default.Set(UserNameKey, content?.Username ?? username);

                return LoginResult.Ok();
            }
            catch (TaskCanceledException)
            {
                return LoginResult.Fail("La conexión tardó demasiado. Verifica tu internet e intenta de nuevo.");
            }
            catch (HttpRequestException)
            {
                return LoginResult.Fail("No se pudo conectar con el servidor. Verifica tu conexión a internet.");
            }
            catch (JsonException)
            {
                return LoginResult.Fail("La respuesta del servidor no se pudo interpretar.");
            }
            catch (Exception ex)
            {
                return LoginResult.Fail($"Ocurrió un error inesperado: {ex.Message}");
            }
        }

        /// <summary>
        /// Obtiene el perfil del usuario autenticado llamando a /auth/me con el token guardado.
        /// </summary>
        public async Task<(UserProfile? Profile, string? Error)> GetProfileAsync()
        {
            try
            {
                var token = await SecureStorage.Default.GetAsync(TokenKey);

                if (string.IsNullOrWhiteSpace(token))
                {
                    return (null, "No hay una sesión activa.");
                }

                using var request = new HttpRequestMessage(HttpMethod.Get, $"{BaseUrl}/auth/me");
                request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);

                using var response = await _httpClient.SendAsync(request);

                if (response.StatusCode == HttpStatusCode.Unauthorized)
                {
                    // Token inválido o expirado: limpiamos la sesión guardada
                    Logout();
                    return (null, "Tu sesión expiró. Inicia sesión de nuevo.");
                }

                if (!response.IsSuccessStatusCode)
                {
                    return (null, $"No se pudo obtener el perfil (código {(int)response.StatusCode}).");
                }

                var profile = await response.Content.ReadFromJsonAsync<UserProfile>();
                return (profile, null);
            }
            catch (HttpRequestException)
            {
                return (null, "No se pudo conectar con el servidor. Verifica tu conexión a internet.");
            }
            catch (Exception ex)
            {
                return (null, $"Ocurrió un error inesperado: {ex.Message}");
            }
        }

        /// <summary>
        /// Indica si existe un token guardado (para el inicio de sesión automático).
        /// </summary>
        public async Task<bool> IsLoggedInAsync()
        {
            var token = await SecureStorage.Default.GetAsync(TokenKey);
            return !string.IsNullOrWhiteSpace(token);
        }

        public string? GetSavedUserName() => Preferences.Default.Get<string?>(UserNameKey, null);

        /// <summary>
        /// Elimina el token y los datos de sesión guardados.
        /// </summary>
        public void Logout()
        {
            SecureStorage.Default.Remove(TokenKey);
            Preferences.Default.Remove(UserNameKey);
        }
    }
}
