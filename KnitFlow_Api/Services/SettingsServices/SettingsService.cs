using KnitFlow_Api.Context;
using KnitFlow_Api.Dtos.SettingsDto;
using KnitFlow_Api.Entities;
using KnitFlow_Api.Services.LogServices;
using KnitFlow_Api.Services.MlServices;
using Microsoft.EntityFrameworkCore;

namespace KnitFlow_Api.Services.SettingsServices
{
    public class SettingsService : ISettingsService
    {
        private readonly IMlService _mlService;
        private readonly KnitFlowContext _context;
        private readonly ILogsServices _logsServices;

        public SettingsService(KnitFlowContext context, ILogsServices logsServices,IMlService mlService)
        {
            _context = context;
            _logsServices = logsServices;
            _mlService = mlService;
        }

        public async Task<WorkshopSettingsDto> GetSettingsAsync()
        {
            var setting = await _context.WorkshopSettings.OrderBy(s => s.SettingId).FirstOrDefaultAsync();

            if (setting == null)
            {
                return new WorkshopSettingsDto
                {
                    MachineCount = 8,
                    DailyWorkHours = 23.0m,
                    UpdatedAt = DateTime.UtcNow
                };
            }

            return new WorkshopSettingsDto
            {
                MachineCount = setting.MachineCount,
                DailyWorkHours = setting.DailyWorkHours,
                UpdatedAt = setting.UpdatedAt
            };
        }

        public async Task<(bool Success, string Message)> UpdateSettingsAsync(UpdateWorkshopSettingsDto dto, long adminUserId)
        {
            if (dto.MachineCount < 1)
                return (false, "Makine sayısı en az 1 olmalıdır.");

            if (dto.DailyWorkHours <= 0 || dto.DailyWorkHours > 24)
                return (false, "Günlük çalışma saati 0 ile 24 arasında olmalıdır.");

            var setting = await _context.WorkshopSettings.OrderBy(s => s.SettingId).FirstOrDefaultAsync();

            if (setting == null)
            {
                setting = new WorkshopSetting
                {
                    MachineCount = dto.MachineCount,
                    DailyWorkHours = dto.DailyWorkHours,
                    UpdatedAt = DateTime.UtcNow
                };
                _context.WorkshopSettings.Add(setting);
            }
            else
            {
                setting.MachineCount = dto.MachineCount;
                setting.DailyWorkHours = dto.DailyWorkHours;
                setting.UpdatedAt = DateTime.UtcNow;
            }

            await _context.SaveChangesAsync();

            await _logsServices.AddLogAsync(
                "Info",
                $"Atölye ayarları güncellendi: {dto.MachineCount} makine, {dto.DailyWorkHours} saat/gün.",
                UserId: adminUserId
            );

            await _mlService.TriggerPredictSafeAsync();

            return (true, "Atölye ayarları başarıyla güncellendi.");
        }
    }
}