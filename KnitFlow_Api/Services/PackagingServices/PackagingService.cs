using KnitFlow_Api.Context;
using KnitFlow_Api.Dtos.PackagingDto;
using KnitFlow_Api.Entities;
using KnitFlow_Api.Services.LogServices;
using KnitFlow_Api.Services.MlServices;
using Microsoft.EntityFrameworkCore;

namespace KnitFlow_Api.Services.PackagingServices
{
    public class PackagingService : IPackagingService
    {
        private readonly IMlService _mlService;
        private readonly KnitFlowContext _context;
        private readonly ILogsServices _logsServices;

        public PackagingService(KnitFlowContext context, ILogsServices logsServices,IMlService mlService)
        {
            _context = context;
            _logsServices = logsServices;
            _mlService = mlService;
        }

        public async Task<List<ResultBagDto>> GetBagsByDistributionAsync(long distributionId)
        {
            var Bags = await _context.Bags
                .Where(b => b.DistributionId == distributionId)
                .Include(b => b.BagComponents)
                  .ThenInclude(bc => bc.ProductComponent)
                .Include(b => b.BagComponents)
                  .ThenInclude(bc => bc.Operator)
                .OrderBy(b => b.BagNo)
                .ToListAsync();


            return Bags.Select(b => new ResultBagDto
            {
                BagId = b.BagId,
                BagNo = b.BagNo,
                PlannedQty = b.PlannedQty,
                ActualQty = b.ActualQty,
                Status = b.Status,
                DeviationNote = b.DeviationNote,
                StartedAt = b.StartedAt,
                CompletedAt = b.CompletedAt,
                Components = b.BagComponents.OrderBy(c => c.BagComponentId).Select(c => new ResultBagComponentDto
                {
                    BagComponentId = c.BagComponentId,
                    ComponentName = c.ProductComponent.ComponentName,
                    Multiplier = c.ProductComponent.Multiplier,
                    PlannedQty = c.PlannedQty,
                    ActualQty = c.ActualQty,
                    Status = c.Status,
                    OperatorName = c.Operator?.FullName,
                    StartedAt = c.StartedAt,
                    CompletedAt = c.CompletedAt
                }).ToList()
            }).ToList();
        }


        public async Task<(bool Success, string Message)> StartComponentAsync(long BagComponentId, long OperatorId)
        {

            var comp = await _context.BagComponents
                .Include(bc => bc.ProductComponent)
                .Include(bc => bc.Bag)
                    .ThenInclude(b => b.Distribution)
                        .ThenInclude(d => d.Order)
                .FirstOrDefaultAsync(bc => bc.BagComponentId == BagComponentId);

            if (comp == null)
            {
                return (false, "Parça bulunamadı");
            }

            if(comp.Status != "Bekliyor")
            {
                return (false, "Bu parça zaten başlatılmış veya tamamlanmış.");
            }
                
            var now = DateTime.UtcNow;

            comp.Status = "Üretimde";
            comp.OperatorId = OperatorId;
            comp.StartedAt = now;

            var bag = comp.Bag;
            if(bag.Status == "Bekliyor")
            {
                bag.Status = "Üretimde";
                bag.StartedAt = now;
            }

            var order = bag.Distribution.Order;
            if (order.Status == "Bekliyor")
            {
                order.Status = "Üretimde";
                order.StartedAt = now;
            }

            await _context.SaveChangesAsync();

            await _logsServices.AddLogAsync(
                "Info",
                $"ORD-{order.OrderNo} / Çuval #{bag.BagNo} ({comp.ProductComponent.ComponentName}) paketlemesini başlattı.",
                OperatorId,
                order.OrderNo,
                bag.BagId
            );
            return (true, $"{comp.ProductComponent.ComponentName} başlatıldı.");
        }


        public async Task<(bool Success, string Message)> CompleteComponentAsync(long BagComponentId, CompleteComponentDto completePackagingDto, long OperatorId)
        {

            if(completePackagingDto.ActualQty < 0)
            {
                return (false, "Fiili adet 0'dan küçük olamaz.");
            }

            var comp = await _context.BagComponents
                .Include(bc => bc.ProductComponent)
                .Include(bc => bc.Bag)
                   .ThenInclude(b => b.BagComponents)
                   .ThenInclude(bc => bc.ProductComponent)
                .Include(bc => bc.Bag)
                    .ThenInclude(b => b.Distribution)
                       .ThenInclude(d => d.Order)
                .FirstOrDefaultAsync(bc => bc.BagComponentId == BagComponentId);

            if(comp == null)
            {
                return (false, "Parça bulunamadı.");
            }

            if (comp.Status == "Bekliyor")
            {
                return (false, "Önce parçayı başlatmalısınız.");
            }

            if(comp.Status == "Tamamlandı")
            {
                return (false, "Bu parça zaten tamamlanmış.");
            }

            var now = DateTime.UtcNow;
            var bag = comp.Bag;
            var order = bag.Distribution.Order;

            comp.Status = "Tamamlandı";
            comp.ActualQty = completePackagingDto.ActualQty;
            comp.CompletedAt = now;
            comp.OperatorId = OperatorId;


            if (!string.IsNullOrWhiteSpace(completePackagingDto.DeviationNote))
            {
                bag.DeviationNote = completePackagingDto.DeviationNote;
            }

            var allComponentDone = bag.BagComponents.All(c => c.Status == "Tamamlandı");
            var orderCompletendNow = false;

            if (allComponentDone)
            {
                bag.Status = "Tamamlandı";
                bag.CompletedAt = now;
                bag.CompletedBy = OperatorId;
                bag.ActualQty = bag.BagComponents.Min(c => (c.ActualQty ?? c.PlannedQty) / c.ProductComponent.Multiplier);

                var hasOtherPendingBag = await _context.Bags.AnyAsync(b => b.Distribution.OrderId == order.OrderNo && b.BagId != bag.BagId && b.Status != "Tamamlandı");

                if (!hasOtherPendingBag)
                {
                    order.Status = "Tamamlandı";
                    order.CompletedAt = now;
                    orderCompletendNow = true;
                }
            }

            await _context.SaveChangesAsync();

            var diff = completePackagingDto.ActualQty - comp.PlannedQty;
            var diffText = diff == 0 ? "tam" : (diff > 0 ? $"+{diff} fazla" : $"{diff} eksik");

            await _logsServices.AddLogAsync("Info", $"ORD-{order.OrderNo} / Çuval #{bag.BagNo} ({comp.ProductComponent.ComponentName}) tamamlandı ({completePackagingDto.ActualQty}) adet, {diffText}.",OperatorId,order.OrderNo,bag.BagId);


            if (orderCompletendNow)
            {
                await _logsServices.AddLogAsync("Success", $"ORD-{order.OrderNo} ({order.OrderName}) siparişin tüm çuvalları tamamlandı!",OperatorId,order.OrderNo);
            }

            if (allComponentDone)
            {
                await _mlService.TriggerPredictSafeAsync();
            }

            return (true, allComponentDone
                ? $"Parça ve Çuval #{bag.BagNo} tamamen tamamlandı! (Komple: {bag.ActualQty})"
                : $"{comp.ProductComponent.ComponentName} tamamlandı.");
        }

        public async Task<(bool Success, string Message)> AdminUpdateBagAsync(long BagId, AdminUpdateBagDto dto, long OperatorId)
        {
            var bag = await _context.Bags
                .Include(b => b.Distribution)
                   .ThenInclude(d => d.Order)
                .FirstOrDefaultAsync(b => b.BagId == BagId);

            if (bag == null)
            {
                return (false, "Çuval bulunamadı.");
            }

            var now = DateTime.UtcNow;
            var order = bag.Distribution.Order;


            bag.Status = dto.NewStatus;
            bag.ActualQty = dto.ActualQty;
            bag.DeviationNote = dto.DeviationNote;

            if (dto.NewStatus == "Tamamlandı")
            {
                bag.CompletedAt ??= now;
                bag.CompletedBy = OperatorId;

                var hasOtherPendingBag = await _context.Bags
                    .AnyAsync(d => d.Distribution.OrderId ==  order.OrderNo
                    && d.BagId != bag.BagId
                    && d.Status != "Tamamlandı");


                if (!hasOtherPendingBag)
                {
                    order.Status = "Tamamlandı";
                    order.CompletedAt = now;
                }
            }
            await _context.SaveChangesAsync();

            await _logsServices.AddLogAsync(
                "Warning",
                $"Yönetici yetkisi ile ORD-{order.OrderNo} / Çuval #{bag.BagNo} durumunu '{dto.NewStatus}' (Adet:{dto.ActualQty}) olarak güncellendi.",OperatorId,order.OrderNo,bag.BagId);

            await _mlService.TriggerPredictSafeAsync();

            return (true,$"Çuval #{bag.BagNo} güncellendi.");
        }

    }
}
