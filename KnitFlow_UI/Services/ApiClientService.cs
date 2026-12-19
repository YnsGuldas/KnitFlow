using System.Net;
using System.Net.Http.Headers;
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
            var remoteIp = _httpContextAccessor.HttpContext?.Connection.RemoteIpAddress;
            if (remoteIp != null)
            {
                if(remoteIp.IsIPv4MappedToIPv6)
                {
                    remoteIp = remoteIp.MapToIPv4();
                }

                var clientIp = remoteIp.ToString();
                if(clientIp == "::1")
                {
                    clientIp = "127.0.0.1";
                }
                client.DefaultRequestHeaders.TryAddWithoutValidation("X-Client-IP", clientIp);

            }

            var internalKey = _configuration["ApiSettings:InternalProxyKey"];
            if (string.IsNullOrWhiteSpace(internalKey))
            {
                internalKey = Environment.GetEnvironmentVariable("INTERNAL_PROXY_KEY");
            }
            if (!string.IsNullOrWhiteSpace(internalKey))
            {
                client.DefaultRequestHeaders.TryAddWithoutValidation("X-Internal-Key", internalKey);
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