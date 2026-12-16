namespace KnitFlow_Api.Services.MlServices
{
    public interface IMlService
    {
        Task TriggerPredictSafeAsync();

        Task<(bool Success, int StatusCode, string JsonBody)> RetrainModelsAsync(long adminUserId);

    }
}
