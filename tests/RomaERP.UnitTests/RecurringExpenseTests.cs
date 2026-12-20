using Microsoft.EntityFrameworkCore;
using RomaERP.Application.Assistant.Services;
using RomaERP.Application.Common.Exceptions;
using RomaERP.Domain.Assistant;
using Xunit;

namespace RomaERP.UnitTests;

public class RecurringExpenseTests
{
    private sealed class FixedClock : TimeProvider
    {
        private readonly DateTimeOffset _now;
        public FixedClock(DateTime utc) => _now = new DateTimeOffset(DateTime.SpecifyKind(utc, DateTimeKind.Utc));
        public override DateTimeOffset GetUtcNow() => _now;
    }

    /// <summary>A service whose clock says it is the first of October 2026, so a monthly day has not passed yet.</summary>
    private static RecurringExpenseService Svc(RomaERP.Infrastructure.Persistence.ApplicationDbContext ctx, int day = 1)
        => new(ctx, new FixedClock(new DateTime(2026, 10, day)));

    private static RecurringExpenseDto Rent(Guid accountId, decimal? amount = 12000, int day = 5, PaymentMethod pay = PaymentMethod.Cash)
        => new() { Description = "إيجار المحل", AccountId = accountId, Amount = amount, DayOfMonth = day, PaymentMethod = pay };

    [Fact]
    public async Task Item_IsPreparedOncePerMonth_OnceItsDayHasCome_AndNeverPostsAnything()
    {
        var (ctx, _, expense, _, _) = await ExpenseAssistantServiceTests.SeedAsync();
        var service = Svc(ctx);
        await service.SaveAsync(null, Rent(expense.Id, day: 5));

        Assert.Equal(0, await service.PrepareDueAsync(new DateTime(2026, 10, 4), "u"));
        Assert.Equal(1, await service.PrepareDueAsync(new DateTime(2026, 10, 5), "u"));
        Assert.Equal(0, await service.PrepareDueAsync(new DateTime(2026, 10, 20), "u"));      // same month: not again
        Assert.Equal(1, await service.PrepareDueAsync(new DateTime(2026, 11, 7), "u"));       // next month

        var captures = await ctx.ExpenseCaptures.OrderBy(c => c.EntryDate).ToListAsync();
        Assert.Equal(2, captures.Count);
        Assert.All(captures, c => { Assert.Equal(ExpenseCaptureStatus.PendingApproval, c.Status); Assert.Equal(12000, c.Amount); Assert.Null(c.JournalEntryId); });
        Assert.Equal(new DateTime(2026, 10, 5), captures[0].EntryDate);
        Assert.Equal(0, await ctx.JournalEntries.CountAsync());
    }

    [Fact]
    public async Task VariableAmount_IsPreparedWithoutAmount_AndCardWaitsForTheBank_AndInactiveIsSkipped()
    {
        var (ctx, _, expense, _, _) = await ExpenseAssistantServiceTests.SeedAsync();
        var service = Svc(ctx);
        await service.SaveAsync(null, new RecurringExpenseDto { Description = "كهرباء", AccountId = expense.Id, Amount = null, DayOfMonth = 1, PaymentMethod = PaymentMethod.Cash });
        await service.SaveAsync(null, new RecurringExpenseDto { Description = "اشتراك", AccountId = expense.Id, Amount = 500, DayOfMonth = 1, PaymentMethod = PaymentMethod.Card });
        var paused = await service.SaveAsync(null, new RecurringExpenseDto { Description = "موقوف", AccountId = expense.Id, Amount = 99, DayOfMonth = 1, PaymentMethod = PaymentMethod.Cash });
        await service.SetActiveAsync(paused.Id, false);

        Assert.Equal(2, await service.PrepareDueAsync(new DateTime(2026, 10, 2), "u"));

        var electricity = await ctx.ExpenseCaptures.SingleAsync(c => c.Description == "كهرباء");
        Assert.Null(electricity.Amount);
        Assert.Equal(ExpenseCaptureStatus.PendingApproval, electricity.Status);
        Assert.Equal(ExpenseCaptureStatus.AwaitingReconciliation, (await ctx.ExpenseCaptures.SingleAsync(c => c.Description == "اشتراك")).Status);
        Assert.False(await ctx.ExpenseCaptures.AnyAsync(c => c.Description == "موقوف"));
    }

    [Fact]
    public async Task PaymentMethodChosenAtPayment_AndDay31MeansTheLastDayOfAShortMonth()
    {
        var (ctx, cash, expense, _, seededPeriod) = await ExpenseAssistantServiceTests.SeedAsync();
        // The fixture's period moves with today's date; this test is about 30 November, so give it its own period.
        ctx.FiscalPeriods.Add(new RomaERP.Domain.Accounting.FiscalPeriod { FiscalYearId = seededPeriod.FiscalYearId, Name = "Nov 2026", PeriodNumber = 11, StartDate = new DateTime(2026, 11, 1), EndDate = new DateTime(2026, 11, 30) });
        await ctx.SaveChangesAsync();
        var service = Svc(ctx);
        await service.SaveAsync(null, new RecurringExpenseDto { Description = "مرتبات", AccountId = expense.Id, Amount = null, DayOfMonth = 31, PaymentMethod = PaymentMethod.Unknown });

        Assert.Equal(0, await service.PrepareDueAsync(new DateTime(2026, 11, 29), "u"));     // November has 30 days: due on the 30th
        Assert.Equal(1, await service.PrepareDueAsync(new DateTime(2026, 11, 30), "u"));

        var capture = await ctx.ExpenseCaptures.SingleAsync();
        Assert.Equal(PaymentMethod.Unknown, capture.PaymentMethod);
        Assert.Equal(ExpenseCaptureStatus.PendingApproval, capture.Status);
        Assert.Equal(new DateTime(2026, 11, 30), capture.EntryDate);

        var assistant = new ExpenseAssistantService(ctx, new FakeClaudeExpenseParser());
        await assistant.SetPendingAmountAsync(capture.Id, 50000);
        await Assert.ThrowsAsync<ValidationAppException>(() => assistant.ApproveAsync(capture.Id));    // no payment method yet

        var chosen = await assistant.SetPendingPaymentMethodAsync(capture.Id, PaymentMethod.Cash);
        Assert.Equal(ExpenseCaptureStatus.PendingApproval, chosen.Status);
        await assistant.ApproveAsync(capture.Id);
        Assert.Equal(1, await ctx.JournalEntries.CountAsync());
    }

    [Fact]
    public async Task MarkingACapturedExpense_CreatesTheItem_WithoutDoublingThisMonth()
    {
        var (ctx, _, expense, _, _) = await ExpenseAssistantServiceTests.SeedAsync();
        var service = Svc(ctx);
        var capture = new ExpenseCapture
        {
            RawText = "ايجار", Amount = 8000, Currency = "EGP", Description = "إيجار المخزن", EntryDate = new DateTime(2026, 10, 3),
            SuggestedAccountId = expense.Id, PaymentMethod = PaymentMethod.Cash, FundingSource = FundingSource.CompanyAccount,
            Status = ExpenseCaptureStatus.PendingApproval, SubmittedByUserId = "u"
        };
        ctx.ExpenseCaptures.Add(capture);
        await ctx.SaveChangesAsync();

        var item = await service.MarkFromCaptureAsync(capture.Id, new MarkRecurringDto { AmountIsFixed = true }, "u");
        Assert.Equal(8000, item.Amount);
        Assert.Equal(3, item.DayOfMonth);

        Assert.Equal(0, await service.PrepareDueAsync(new DateTime(2026, 10, 28), "u"));      // this month already has its expense
        Assert.Equal(1, await service.PrepareDueAsync(new DateTime(2026, 11, 3), "u"));
        await Assert.ThrowsAsync<ValidationAppException>(() => service.MarkFromCaptureAsync(capture.Id, new MarkRecurringDto(), "u"));
    }

    [Fact]
    public async Task MarkingWithChangingAmount_DropsTheAmount_AndFixedNeedsOne()
    {
        var (ctx, _, expense, _, _) = await ExpenseAssistantServiceTests.SeedAsync();
        var service = Svc(ctx);
        var capture = new ExpenseCapture { RawText = "x", Amount = 640, Description = "كهرباء", EntryDate = new DateTime(2026, 10, 9), SuggestedAccountId = expense.Id,
            PaymentMethod = PaymentMethod.Cash, Status = ExpenseCaptureStatus.PendingApproval, SubmittedByUserId = "u" };
        var noAmount = new ExpenseCapture { RawText = "y", Amount = null, Description = "مياه", EntryDate = new DateTime(2026, 10, 9), SuggestedAccountId = expense.Id,
            PaymentMethod = PaymentMethod.Cash, Status = ExpenseCaptureStatus.PendingApproval, SubmittedByUserId = "u" };
        ctx.ExpenseCaptures.AddRange(capture, noAmount);
        await ctx.SaveChangesAsync();

        Assert.Null((await service.MarkFromCaptureAsync(capture.Id, new MarkRecurringDto { AmountIsFixed = false }, "u")).Amount);
        await Assert.ThrowsAsync<ValidationAppException>(() => service.MarkFromCaptureAsync(noAmount.Id, new MarkRecurringDto { AmountIsFixed = true }, "u"));
    }

    [Fact]
    public async Task Save_RejectsBadDay_NonExpenseAccount_AndZeroAmount()
    {
        var (ctx, cash, expense, _, _) = await ExpenseAssistantServiceTests.SeedAsync();
        var service = Svc(ctx);

        await Assert.ThrowsAsync<ValidationAppException>(() => service.SaveAsync(null, Rent(expense.Id, day: 32)));
        await Assert.ThrowsAsync<ValidationAppException>(() => service.SaveAsync(null, Rent(cash.Id)));
        await Assert.ThrowsAsync<ValidationAppException>(() => service.SaveAsync(null, Rent(expense.Id, amount: 0)));
        await Assert.ThrowsAsync<ValidationAppException>(() => service.SaveAsync(null, new RecurringExpenseDto { Description = " ", AccountId = expense.Id, Amount = 5 }));
    }

    [Fact]
    public async Task Approver_CanTypeTheMissingAmount_ThenApprovePosts_AndApprovingWithoutOneIsRefused()
    {
        var (ctx, _, expense, _, _) = await ExpenseAssistantServiceTests.SeedAsync();
        var recurring = Svc(ctx);
        var assistant = new ExpenseAssistantService(ctx, new FakeClaudeExpenseParser());
        // The seeded fiscal period covers today ± 15 days, so use today's own day of the month as the due day.
        var dueDay = Math.Min(DateTime.UtcNow.Day, 28);
        var today = DateTime.UtcNow.Date;
        await recurring.SaveAsync(null, new RecurringExpenseDto { Description = "كهرباء", AccountId = expense.Id, Amount = null, DayOfMonth = dueDay, PaymentMethod = PaymentMethod.Cash });
        await recurring.PrepareDueAsync(new DateTime(today.Year, today.Month, dueDay), "u");
        var pending = (await assistant.GetPendingApprovalAsync()).Single();

        await Assert.ThrowsAsync<ValidationAppException>(() => assistant.ApproveAsync(pending.Id));
        await Assert.ThrowsAsync<ValidationAppException>(() => assistant.SetPendingAmountAsync(pending.Id, 0));

        await assistant.SetPendingAmountAsync(pending.Id, 735.5m);
        var posted = await assistant.ApproveAsync(pending.Id);
        Assert.Equal(ExpenseCaptureStatus.Posted, posted.Status);
        Assert.Equal(735.5m, posted.Amount);
        Assert.NotNull(posted.JournalEntryId);
        await Assert.ThrowsAsync<ValidationAppException>(() => assistant.SetPendingAmountAsync(pending.Id, 800));   // already posted
    }

    [Fact]
    public async Task ItemAddedAfterItsDayHasPassed_StartsNextMonth_ButOneForTodayOrLaterIsPreparedAtOnce()
    {
        var (ctx, _, expense, _, _) = await ExpenseAssistantServiceTests.SeedAsync();
        var today = new DateTime(2026, 10, 20);
        var service = Svc(ctx, today.Day);

        if (today.Day > 1)
        {
            await service.SaveAsync(null, Rent(expense.Id, day: 1));                       // day 1 already passed this month
            Assert.Equal(0, await service.PrepareDueAsync(today, "u"));
            Assert.Equal(1, await service.PrepareDueAsync(new DateTime(today.Year, today.Month, 1).AddMonths(1), "u"));
        }
        var dueToday = Math.Min(today.Day, 28);
        await service.SaveAsync(null, new RecurringExpenseDto { Description = "اشتراك", AccountId = expense.Id, Amount = 100, DayOfMonth = dueToday, PaymentMethod = PaymentMethod.Cash });
        Assert.Equal(1, await service.PrepareDueAsync(new DateTime(today.Year, today.Month, dueToday), "u"));
    }
}
