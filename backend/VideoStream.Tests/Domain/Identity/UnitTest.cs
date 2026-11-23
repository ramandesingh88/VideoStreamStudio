using VideoStream.Domain.Identity;

namespace VideoStream.Tests.Domain.Identity;

public class UnitTest
{
   private static readonly DateTimeOffset CreatedAt =
        new(2026, 1, 1, 10, 0, 0, TimeSpan.Zero);

    private static readonly DateTimeOffset UpdatedAt =
        new(2026, 1, 2, 10, 0, 0, TimeSpan.Zero);

    private static User CreateValidUser()
    {
        return User.Create(
            "john@example.com",
            "John Smith",
            CreatedAt);
    }

    [Fact]
    public void Create_WithValidDetails_CreatesActiveUnverifiedUser()
    {
        // Act
        var user = CreateValidUser();

        // Assert
        Assert.NotEqual(Guid.Empty, user.Id);
        Assert.Equal("john@example.com", user.Email);
        Assert.Equal("John Smith", user.DisplayName);
        Assert.Equal(UserStatus.Active, user.Status);
        Assert.False(user.IsEmailVerified);
        Assert.Equal(CreatedAt, user.CreatedAtUtc);
        Assert.Null(user.UpdatedAtUtc);
    }

    [Fact]
    public void Create_NormalizesEmail()
    {
        // Act
        var user = User.Create(
            " JOHN@EXAMPLE.COM ",
            "John Smith",
            CreatedAt);

        // Assert
        Assert.Equal("john@example.com", user.Email);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("invalid-email")]
    public void Create_WithInvalidEmail_ThrowsArgumentException(
        string? email)
    {
        // Act
        var exception = Assert.Throws<ArgumentException>(
            () => User.Create(email!, "John Smith", CreatedAt));

        // Assert
        Assert.Equal("email", exception.ParamName);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("J")]
    public void Create_WithInvalidDisplayName_ThrowsArgumentException(
        string? displayName)
    {
        // Act
        var exception = Assert.Throws<ArgumentException>(
            () => User.Create("john@example.com", displayName!, CreatedAt));

        // Assert
        Assert.Equal("displayName", exception.ParamName);
    }

    [Fact]
    public void Create_WithDisplayNameExceeding100Characters_ThrowsArgumentException()
    {
        // Arrange
        var displayName = new string('A', 101);

        // Act
        var exception = Assert.Throws<ArgumentException>(
            () => User.Create("john@example.com", displayName, CreatedAt));

        // Assert
        Assert.Equal("displayName", exception.ParamName);
    }

     [Fact]
    public void VerifyEmail_SetsEmailVerified()
    {
        // Arrange
        var user = CreateValidUser();

        // Act
        user.VerifyEmail(UpdatedAt);

        // Assert
        Assert.True(user.IsEmailVerified);
        Assert.Equal(UpdatedAt, user.UpdatedAtUtc);
    }

    [Fact]
    public void VerifyEmail_WhenAlreadyVerified_DoesNothing()
    {
        // Arrange
        var user = CreateValidUser();
        user.VerifyEmail(UpdatedAt);

        var laterTimestamp = UpdatedAt.AddDays(1);

        // Act
        user.VerifyEmail(laterTimestamp);

        // Assert
        Assert.Equal(UpdatedAt, user.UpdatedAtUtc);
        Assert.True(user.IsEmailVerified);
    }

    [Fact]
    public void ChangeEmail_UpdatesEmailAndResetsVerification()
    {
        // Arrange
        var user = CreateValidUser();
        user.VerifyEmail(UpdatedAt);

        var changeTimestamp = UpdatedAt.AddDays(1);

        // Act
        user.ChangeEmail(
            "new@example.com",
            changeTimestamp);

        // Assert
        Assert.Equal("new@example.com", user.Email);
        Assert.False(user.IsEmailVerified);
        Assert.Equal(changeTimestamp, user.UpdatedAtUtc);
    }

    [Fact]
    public void ChangeDisplayName_UpdatesDisplayName()
    {
        // Arrange
        var user = CreateValidUser();

        // Act
        user.ChangeDisplayName("John Doe", UpdatedAt);

        // Assert
        Assert.Equal("John Doe", user.DisplayName);
        Assert.Equal(UpdatedAt, user.UpdatedAtUtc);
    }

    [Fact]
    public void Suspend_ChangesStatusToSuspended()
    {
        // Arrange
        var user = CreateValidUser();

        // Act
        user.Suspend(UpdatedAt);

        // Assert
        Assert.Equal(UserStatus.Suspended, user.Status);
        Assert.Equal(UpdatedAt, user.UpdatedAtUtc);
    }

    [Fact]
    public void Reactivate_ChangesStatusToActive()
    {
        // Arrange
        var user = CreateValidUser();
        user.Suspend(UpdatedAt);

        var reactivatedAt = UpdatedAt.AddDays(1);

        // Act
        user.Reactivate(reactivatedAt);

        // Assert
        Assert.Equal(UserStatus.Active, user.Status);
        Assert.Equal(reactivatedAt, user.UpdatedAtUtc);
    }

    [Fact]
    public void ChangeDisplayName_WhenSuspended_ThrowsInvalidOperationException()
    {
        // Arrange
        var user = CreateValidUser();
        user.Suspend(UpdatedAt);

        // Act & Assert
        Assert.Throws<InvalidOperationException>(
            () => user.ChangeDisplayName(
                "John Doe",
                UpdatedAt.AddDays(1)));
    }

    [Fact]
    public void VerifyEmail_WhenSuspended_ThrowsInvalidOperationException()
    {
        // Arrange
        var user = CreateValidUser();
        user.Suspend(UpdatedAt);

        // Act & Assert
        Assert.Throws<InvalidOperationException>(
            () => user.VerifyEmail(UpdatedAt.AddDays(1)));
    }

    [Fact]
    public void ChangeEmail_WhenSuspended_ThrowsInvalidOperationException()
    {
        // Arrange
        var user = CreateValidUser();
        user.Suspend(UpdatedAt);

        // Act & Assert
        Assert.Throws<InvalidOperationException>(
            () => user.ChangeEmail(
                "new@example.com",
                UpdatedAt.AddDays(1)));
    }

    [Fact]
    public void ChangeDisplayName_WithEarlierTimestamp_ThrowsArgumentException()
    {
        // Arrange
        var user = CreateValidUser();

        var earlierTimestamp = CreatedAt.AddMinutes(-1);

        // Act & Assert
        Assert.Throws<ArgumentException>(
            () => user.ChangeDisplayName(
                "John Doe",
                earlierTimestamp));
    }
}