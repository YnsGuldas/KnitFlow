using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;

namespace KnitFlow_UI.Services
{
    public class ApiClientService
    {
        private readonly IHttpClientFactory _httpClientFactory;
        private readonly IHttpContextAccessor _httpContextAccessor;
        private readonly IConfiguration _configuration;

        
        private static readonly JsonSerializerOptions JsonOptions = new()
        {
            PropertyNameCaseInsensitive = true
        };

        public ApiClientService(
            IHttpClientFactory httpClientFactory,
            IHttpContextAccessor httpContextAccessor,
            IConfiguration configuration)
        {
            _httpClientFactory = httpClientFactory;
            _httpContextAccessor = httpContextAccessor;
            _configuration = configuration;
        }

        
        private HttpClient CreateClient()
        {
            var client = _httpClientFactory.CreateClient();
            var baseUrl = _configuration["ApiSettings:BaseUrl"] ?? "https://localhost:7106";
            client.BaseAddress = new Uri(baseUrl);

            var token = _httpContextAccessor.HttpContext?.User.FindFirst("JwtToken")?.Value;
            if (!string.IsNullOrEmpty(token))
            {
                client.DefaultRequestHeaders.Authorization =
                    new AuthenticationHeaderValue("Bearer", token);
            }

            return client;
        }

        public async Task<T?> GetAsync<T>(string endpoint)
        {
            var client = CreateClient();
            var response = await client.GetAsync(endpoint);

            if (!response.IsSuccessStatusCode)
                return default;

            return await response.Content.ReadFromJsonAsync<T>(JsonOptions);
        }

        public async Task<HttpResponseMessage> PostAsync(string endpoint, object? body = null)
        {
            var client = CreateClient();
            if (body == null)
                return await client.PostAsync(endpoint, null);

            return await client.PostAsJsonAsync(endpoint, body);
        }

        public async Task<HttpResponseMessage> PutAsync(string endpoint, object body)
        {
            var client = CreateClient();
            return await client.PutAsJsonAsync(endpoint, body);
        }

        public async Task<HttpResponseMessage> DeleteAsync(string endpoint)
        {
            var client = CreateClient();
            return await client.DeleteAsync(endpoint);
        }

        public async Task<HttpResponseMessage> PatchAsync(string endpoint)
        {
            var client = CreateClient();
            return await client.PatchAsync(endpoint, null);
        }
    }
}