using Xunit;
using Microsoft.EntityFrameworkCore;
using TutorBooking.Web.Models;
namespace TutorBooking.Tests;

public class BookingFacadeTests
{
    [Fact]
    public async Task Book_FreeSlot_ConfirmsAndMarksBooked_AndNotifiesBoth()
    {
        using var t = new TestDb();
        var slot = t.AddSlot(TimeSpan.FromDays(2));

        var r = await t.Facade().BookAsync(t.StudentId, slot.Id);

        Assert.True(r.Success);
        Assert.True((await t.Db.Slots.FindAsync(slot.Id))!.IsBooked);
        Assert.Equal(BookingStatus.Confirmed, (await t.Db.Bookings.SingleAsync()).Status);
        Assert.Equal(2, await t.Db.Notifications.CountAsync());
    }

    [Fact]
    public async Task Book_AlreadyBooked_Fails()
    {
        using var t = new TestDb();
        var slot = t.AddSlot(TimeSpan.FromDays(2));
        await t.Facade().BookAsync(t.StudentId, slot.Id);

        var r = await t.Facade().BookAsync(t.StudentId, slot.Id);

        Assert.False(r.Success);
        Assert.Equal(1, await t.Db.Bookings.CountAsync());
    }

    [Fact]
    public async Task Book_PastSlot_Fails()
    {
        using var t = new TestDb();
        var slot = t.AddSlot(TimeSpan.FromHours(-3));
        Assert.False((await t.Facade().BookAsync(t.StudentId, slot.Id)).Success);
    }

    [Fact]
    public async Task Book_UnapprovedProfile_Fails()
    {
        using var t = new TestDb();
        var slot = t.AddSlot(TimeSpan.FromDays(2));
        (await t.Db.TutorProfiles.FindAsync(t.ProfileId))!.Status = ProfileStatus.Pending;
        await t.Db.SaveChangesAsync();
        Assert.False((await t.Facade().BookAsync(t.StudentId, slot.Id)).Success);
    }

    [Fact]
    public async Task Book_OwnSlot_Fails()
    {
        using var t = new TestDb();
        var slot = t.AddSlot(TimeSpan.FromDays(2));
        Assert.False((await t.Facade().BookAsync(t.TutorUserId, slot.Id)).Success);
    }

    [Fact]
    public async Task Cancel_MoreThan24h_FreesSlot()
    {
        using var t = new TestDb();
        var slot = t.AddSlot(TimeSpan.FromDays(3));
        var id = (await t.Facade().BookAsync(t.StudentId, slot.Id)).Id!.Value;

        var r = await t.Facade().CancelAsync(id, t.StudentId);

        Assert.True(r.Success);
        Assert.False((await t.Db.Slots.FindAsync(slot.Id))!.IsBooked);
        Assert.Equal(BookingStatus.Cancelled, (await t.Db.Bookings.FindAsync(id))!.Status);
    }

    [Fact]
    public async Task Cancel_LessThan24h_Denied()
    {
        using var t = new TestDb();
        var slot = t.AddSlot(TimeSpan.FromHours(5));
        var id = (await t.Facade().BookAsync(t.StudentId, slot.Id)).Id!.Value;

        Assert.False((await t.Facade().CancelAsync(id, t.StudentId)).Success);
        Assert.True((await t.Db.Slots.FindAsync(slot.Id))!.IsBooked);
    }

    [Fact]
    public async Task Cancel_ByAnotherStudent_Denied()
    {
        using var t = new TestDb();
        var slot = t.AddSlot(TimeSpan.FromDays(3));
        var id = (await t.Facade().BookAsync(t.StudentId, slot.Id)).Id!.Value;
        Assert.False((await t.Facade().CancelAsync(id, 9999)).Success);
    }

    [Fact]
    public async Task Reject_ByTutor_FreesSlot()
    {
        using var t = new TestDb();
        var slot = t.AddSlot(TimeSpan.FromDays(1));
        var id = (await t.Facade().BookAsync(t.StudentId, slot.Id)).Id!.Value;

        Assert.True((await t.Facade().RejectAsync(id, t.TutorUserId)).Success);
        Assert.False((await t.Db.Slots.FindAsync(slot.Id))!.IsBooked);
    }

    [Fact]
    public async Task Complete_BeforeEnd_Fails_AfterEnd_Succeeds()
    {
        using var t = new TestDb();
        var slot = t.AddSlot(TimeSpan.FromHours(2));
        var id = (await t.Facade().BookAsync(t.StudentId, slot.Id)).Id!.Value;

        Assert.False((await t.Facade().CompleteAsync(id, t.TutorUserId)).Success);

        t.Clock.Now = t.Clock.Now.AddHours(4);
        Assert.True((await t.Facade().CompleteAsync(id, t.TutorUserId)).Success);
        Assert.Equal(BookingStatus.Completed, (await t.Db.Bookings.FindAsync(id))!.Status);
    }
}
