using Xunit;
using TutorBooking.Web.Services;
namespace TutorBooking.Tests;

public class PasswordServiceTests
{
    [Fact]
    public void Hash_IsNotPlainText_AndVerifies()
    {
        var hash = PasswordService.Hash("Secret123");
        Assert.DoesNotContain("Secret123", hash);
        Assert.True(PasswordService.Verify("Secret123", hash));
    }

    [Fact]
    public void Verify_WrongPassword_ReturnsFalse() =>
        Assert.False(PasswordService.Verify("wrong", PasswordService.Hash("Secret123")));

    [Fact]
    public void Hash_UsesRandomSalt() =>
        Assert.NotEqual(PasswordService.Hash("same"), PasswordService.Hash("same"));

    [Fact]
    public void Verify_GarbageHash_ReturnsFalse() =>
        Assert.False(PasswordService.Verify("x", "not-a-hash"));
}
