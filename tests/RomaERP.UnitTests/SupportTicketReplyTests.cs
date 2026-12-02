using Microsoft.EntityFrameworkCore;
using RomaERP.Domain.Support;
using RomaERP.Infrastructure.Persistence.Central;
using Xunit;

namespace RomaERP.UnitTests;

/// <summary>A reply added to a ticket that is already loaded (tracked) must be saved as a new row. Adding a child with a preset key to the
/// tracked parent's collection is treated as an existing row and the save fails ("unexpected error" for the customer).</summary>
public class SupportTicketReplyTests
{
    private static CentralDbContext NewDb(string name) =>
        new(new DbContextOptionsBuilder<CentralDbContext>().UseInMemoryDatabase(name).Options);

    [Fact]
    public async Task Reply_added_through_its_own_set_is_saved_next_to_the_first_message()
    {
        var name = Guid.NewGuid().ToString();
        Guid id;
        await using (var seed = NewDb(name))
        {
            var t = new SupportTicket { CompanyCode = "x", RequesterEmail = "a@b.c", RequesterName = "A", Subject = "s" };
            t.Messages.Add(new SupportTicketMessage { SenderType = SupportMessageSender.Customer, SenderName = "A", Body = "first" });
            seed.SupportTickets.Add(t);
            await seed.SaveChangesAsync();
            id = t.Id;
        }

        await using var db = NewDb(name);
        var ticket = await db.SupportTickets.Include(t => t.Messages).ThenInclude(m => m.Attachments).FirstAsync(t => t.Id == id);
        db.SupportTicketMessages.Add(new SupportTicketMessage { TicketId = ticket.Id, SenderType = SupportMessageSender.Support, SenderName = "S", Body = "reply" });
        ticket.Status = SupportTicketStatus.AwaitingCustomer;
        await db.SaveChangesAsync();

        Assert.Equal(2, ticket.Messages.Count);
        await using var check = NewDb(name);
        Assert.Equal(2, await check.SupportTicketMessages.CountAsync());
    }

    [Fact]
    public async Task Old_pattern_adding_to_the_tracked_collection_fails()
    {
        var name = Guid.NewGuid().ToString();
        Guid id;
        await using (var seed = NewDb(name))
        {
            var t = new SupportTicket { CompanyCode = "x", RequesterEmail = "a@b.c", RequesterName = "A", Subject = "s" };
            t.Messages.Add(new SupportTicketMessage { SenderType = SupportMessageSender.Customer, SenderName = "A", Body = "first" });
            seed.SupportTickets.Add(t);
            await seed.SaveChangesAsync();
            id = t.Id;
        }

        await using var db = NewDb(name);
        var ticket = await db.SupportTickets.Include(t => t.Messages).FirstAsync(t => t.Id == id);
        ticket.Messages.Add(new SupportTicketMessage { TicketId = ticket.Id, SenderType = SupportMessageSender.Support, SenderName = "S", Body = "reply" });
        await Assert.ThrowsAsync<DbUpdateConcurrencyException>(() => db.SaveChangesAsync());
    }
}
