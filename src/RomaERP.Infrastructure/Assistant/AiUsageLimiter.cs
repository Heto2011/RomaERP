using Microsoft.EntityFrameworkCore;
using RomaERP.Application.Assistant.Services;
using RomaERP.Application.Common.Exceptions;
using RomaERP.Application.Common.Interfaces;
using RomaERP.Domain.Assistant;
using RomaERP.Domain.Tenancy;
using RomaERP.Infrastructure.Persistence;
using RomaERP.Infrastructure.Persistence.Central;

namespace RomaERP.Infrastructure.Assistant;

public class AiUsageLimiter : IAiUsageLimiter
{
    private readonly ApplicationDbContext _db;
    private readonly CentralDbContext _central;
    private readonly ITenantContext _tenantContext;
    private readonly IUserLanguage _language;

    public AiUsageLimiter(ApplicationDbContext db, CentralDbContext central, ITenantContext tenantContext, IUserLanguage language)
    {
        _db = db;
        _central = central;
        _tenantContext = tenantContext;
        _language = language;
    }

    public async Task EnsureWithinDailyLimitAsync(string featureKey, CancellationToken ct = default)
    {
        // Free Roma Accounting: AI is an optional paid add-on. Each call spends one prepaid credit (we charge cost + margin for them).
        if (_tenantContext.IsResolved && _tenantContext.ProductScope is RomaERP.Domain.Tenancy.ProductScope.BooksOnly or RomaERP.Domain.Tenancy.ProductScope.PosOnly)
        {
            if (!await TryConsumeCreditAsync(ct))
                throw new ValidationAppException(_language.PrefersArabic
                    ? "المساعد الذكي خدمة إضافية مدفوعة في النسخة المجانية (Roma Accounting) — رصيدك صفر. اطلب رصيد من «اشتراكي» أو رقّي الباقة."
                    : "The AI assistant is a paid add-on on the free Roma Accounting plan and your credit balance is zero. Buy credits from \"My subscription\" or upgrade.");
            return;
        }

        var sub = await _central.Subscriptions
            .Where(s => s.TenantId == _tenantContext.TenantId)
            .Join(_central.SubscriptionPlans, s => s.PlanId, p => p.Id, (s, p) => new { Subscription = s, p.Code })
            .FirstOrDefaultAsync(ct);
        var planCode = sub?.Code;

        // Paid customers still on the launch offer get half of the plan's monthly AI allowance (trials keep the full one).
        var onLaunchOffer = false;
        if (sub is not null && sub.Subscription.Status == RomaERP.Domain.Tenancy.SubscriptionStatus.Active
            && SubscriptionPriceList.Find(sub.Code, SubscriptionPriceList.CurrencyFor(_tenantContext.Country)) is { FoundingBase: > 0 } listed
            && listed.FoundingBase < listed.Base && sub.Subscription.BillingPeriod == RomaERP.Domain.Tenancy.BillingPeriod.Monthly)
        {
            var tenant = await _central.Tenants.AsNoTracking().FirstOrDefaultAsync(t => t.Id == _tenantContext.TenantId, ct);
            onLaunchOffer = tenant is not null && await RomaERP.Infrastructure.Billing.FoundingOffer.AppliesAsync(_central, sub.Subscription, tenant, sub.Code, ct);
        }

        var dailyLimit = AiUsagePlanLimits.Get(planCode, featureKey);

        var today = DateTime.UtcNow.Date;

        // Monthly cap across both AI features: this is what keeps a heavy user from costing more than their plan earns.
        var monthlyLimit = AiUsagePlanLimits.GetMonthly(planCode, onLaunchOffer);
        if (monthlyLimit is int cap)
        {
            var monthStart = new DateTime(today.Year, today.Month, 1);
            var usedThisMonth = await _db.AiUsageCounters
                .Where(c => c.UsageDate >= monthStart)
                .SumAsync(c => (int?)c.Count, ct) ?? 0;
            if (usedThisMonth >= cap)
            {
                if (await TryConsumeCreditAsync(ct)) return; // over the plan's allowance: extra uses cost a prepaid credit
                throw new ValidationAppException(_language.PrefersArabic
                    ? $"وصلتوا للحد الشهري لاستخدام الذكاء الاصطناعي في باقتكم ({cap} مرة) — يتجدد أول الشهر الجاي."
                    : $"You've reached this month's AI usage limit for your plan ({cap} uses) — it resets at the start of next month.");
            }
        }

        var counter = await _db.AiUsageCounters
            .FirstOrDefaultAsync(c => c.FeatureKey == featureKey && c.UsageDate == today, ct);

        if (counter is null)
        {
            counter = new AiUsageCounter { FeatureKey = featureKey, UsageDate = today, Count = 0 };
            _db.AiUsageCounters.Add(counter);
        }

        if (counter.Count >= dailyLimit)
        {
            if (await TryConsumeCreditAsync(ct)) return;
            throw new ValidationAppException(_language.PrefersArabic
                ? $"وصلتوا للحد الأقصى من استخدام هذه الميزة اليوم ({dailyLimit} مرة) — جربوا تاني بكرة."
                : $"You've reached today's limit for this feature ({dailyLimit} uses) — please try again tomorrow.");
        }

        counter.Count++;
        await _db.SaveChangesAsync(ct);
    }

    /// <summary>Spends one prepaid credit if the company has any. Credits live in the central database so a company cannot edit its balance.</summary>
    private async Task<bool> TryConsumeCreditAsync(CancellationToken ct)
    {
        if (!_tenantContext.IsResolved) return false;
        var tenantId = _tenantContext.TenantId;
        var balance = await _central.TenantCreditEntries.Where(e => e.TenantId == tenantId).SumAsync(e => (int?)e.Delta, ct) ?? 0;
        if (balance <= 0) return false;
        _central.TenantCreditEntries.Add(new RomaERP.Domain.Tenancy.TenantCreditEntry { TenantId = tenantId, Delta = -1, Reason = "AI call" });
        await _central.SaveChangesAsync(ct);
        return true;
    }
}
