using KnitFlow_Api.Dtos.SettingsDto;

namespace KnitFlow_Api.Services.SettingsServices
{
    public interface ISettingsService
    {
        Task<WorkshopSettingsDto> GetSettingsAsync();
        Task<(bool Success, string Message)> UpdateSettingsAsync(UpdateWorkshopSettingsDto dto, long adminUserId);
    }
}