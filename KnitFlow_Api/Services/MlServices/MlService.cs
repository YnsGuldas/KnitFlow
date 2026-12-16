using DotNetEnv;
using KnitFlow_Api.Services.LogServices;

namespace KnitFlow_Api.Services.MlServices
{
    public class MlService : IMlService
    {
        private readonly IHttpClientFactory _httpClientFactory;
        private readonly ILogsServices _logsServices;

        public MlService(IHttpClientFactory httpClientFactory, ILogsServices logsServices)
        {
            _httpClientFactory = httpClientFactory;
            _logsServices = logsServices;
        }

        private static string GetBaseUrl()
        {
            var baseUrl = Env.GetString("ML_SERVICE_URL");
            if (string.IsNullOrWhiteSpace(baseUrl))
            {
                baseUrl = "http://127.0.0.1:8000";
            }

            return baseUrl.TrimEnd('/');
        }

        public async Task TriggerPredictSafeAsync()
        {
            try
            {
                var client = _httpClientFactory.CreateClient();
                client.Timeout = TimeSpan.FromSeconds(10);
                await client.PostAsync($"{GetBaseUrl()}/predict", null);
            }
            catch
            {

            }
        }


        public async Task<(bool Success, int StatusCode, string JsonBody)> RetrainModelsAsync(long adminUserId)
        {
            var client = _httpClientFactory.CreateClient();
            client.Timeout=TimeSpan.FromMinutes(2);

            try
            {
                var response = await client.PostAsync($"{GetBaseUrl()}/train-and-predict", null);
                var json = await response.Content.ReadAsStringAsync();

                if (!response.IsSuccessStatusCode)
                {
                    return (false, (int)response.StatusCode, json);
                }

                await _logsServices.AddLogAsync(
                    "Info",
                    "ML modelleri (.pkl) güncel verilerle yeniden eğitildi ve aktif tahminler güncellendi.", UserId: adminUserId);

                return (true, 200, json);
            }
            catch (Exception ex) when (ex is HttpRequestException || ex is TaskCanceledException)
            {
                return (false, 503, "{\"message\":\"Python ML servisine ulaşılamıyor. PyCharm'da uvicorn servisinin açık olduğundan emin olun.\"}");
            }

        }

    }
}
