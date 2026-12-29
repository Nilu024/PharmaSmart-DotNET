using Microsoft.EntityFrameworkCore;
using PharmaSmart.Api.Data;
using PharmaSmart.Api.Models;

namespace PharmaSmart.Api.Services;

public sealed class ExpiryMonitorService(IServiceScopeFactory scopeFactory, ILogger<ExpiryMonitorService> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            await CheckInventory(stoppingToken);
            await Task.Delay(TimeSpan.FromHours(24), stoppingToken);
        }
    }

    private async Task CheckInventory(CancellationToken cancellationToken)
    {
        await using var scope = scopeFactory.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var cutoff = today.AddDays(30);
        var batches = await db.MedicineBatches
            .Include(batch => batch.Medicine)
            .Where(batch => batch.Status == "Active" && batch.AvailableQuantity > batch.ReservedQuantity
                && batch.ExpiryDate <= cutoff)
            .ToListAsync(cancellationToken);

        var since = DateTime.UtcNow.AddHours(-24);
        var notifications = new List<Notification>();
        foreach (var batch in batches)
        {
            var type = batch.ExpiryDate < today ? "Expired" : "Expiry";
            if (await db.Notifications.AnyAsync(note =>
                    note.NotificationType == type && note.ReferenceType == "MedicineBatch"
                    && note.ReferenceId == batch.Id && note.CreatedAt >= since, cancellationToken))
                continue;

            notifications.Add(new Notification
            {
                Title = batch.ExpiryDate < today ? "Expired stock" : "Expiry approaching",
                Message = $"{batch.Medicine.Name}, batch {batch.BatchNumber}: "
                    + $"{batch.AvailableQuantity - batch.ReservedQuantity:0.###} units; expiry {batch.ExpiryDate:yyyy-MM-dd}.",
                NotificationType = type,
                ReferenceType = "MedicineBatch",
                ReferenceId = batch.Id
            });
        }

        var stockByMedicine = await db.MedicineBatches
            .Where(batch => batch.Status == "Active" && batch.ExpiryDate >= today)
            .GroupBy(batch => batch.MedicineId)
            .Select(group => new { MedicineId = group.Key, Quantity = group.Sum(batch => batch.AvailableQuantity - batch.ReservedQuantity) })
            .ToDictionaryAsync(item => item.MedicineId, item => item.Quantity, cancellationToken);
        var medicines = await db.Medicines.Where(medicine => medicine.Status == "Active" && medicine.ReorderLevel > 0)
            .ToListAsync(cancellationToken);
        var medicineIds = medicines.Select(medicine => medicine.Id).ToArray();
        var salesSince = DateTime.UtcNow.AddDays(-30);
        var salesByMedicine = await db.SaleItems
            .Where(item => medicineIds.Contains(item.MedicineId) && item.Sale.SaleDate >= salesSince && item.Sale.SaleStatus == "Completed")
            .GroupBy(item => item.MedicineId)
            .Select(group => new { MedicineId = group.Key, Quantity = group.Sum(item => item.BaseQuantity) })
            .ToDictionaryAsync(item => item.MedicineId, item => item.Quantity, cancellationToken);

        foreach (var medicine in medicines)
        {
            var current = stockByMedicine.GetValueOrDefault(medicine.Id);
            if (current > medicine.ReorderLevel)
                continue;

            if (!await db.Notifications.AnyAsync(note =>
                    note.NotificationType == "LowStock" && note.ReferenceType == "Medicine"
                    && note.ReferenceId == medicine.Id && note.CreatedAt >= since, cancellationToken))
            {
                notifications.Add(new Notification
                {
                    Title = "Low stock",
                    Message = $"{medicine.Name}: {current:0.###} units on hand (reorder level {medicine.ReorderLevel:0.###}).",
                    NotificationType = "LowStock",
                    ReferenceType = "Medicine",
                    ReferenceId = medicine.Id
                });
            }

            if (await db.ReorderSuggestions.AnyAsync(suggestion =>
                    suggestion.MedicineId == medicine.Id && suggestion.GeneratedAt >= since, cancellationToken))
                continue;

            var dailyAverage = salesByMedicine.GetValueOrDefault(medicine.Id) / 30m;
            db.ReorderSuggestions.Add(new ReorderSuggestion
            {
                MedicineId = medicine.Id,
                CurrentStock = current,
                AverageDailySales = dailyAverage,
                LeadTimeDays = 7,
                SuggestedQuantity = Math.Max(medicine.ReorderLevel * 2 - current, dailyAverage * 14),
                Status = "New"
            });
        }

        db.Notifications.AddRange(notifications);
        await db.SaveChangesAsync(cancellationToken);
        logger.LogInformation("Expiry and reorder scan completed: {ExpiryAlerts} notifications, {Suggestions} medicines checked.",
            notifications.Count, medicines.Count);
    }
}
