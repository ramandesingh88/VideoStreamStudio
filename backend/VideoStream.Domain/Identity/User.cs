using VideoStream.Domain.Common;
using System.Net.Mail;

namespace VideoStream.Domain.Identity;
public sealed class User : AuditableEntity
{
   public string Email { get; private set; }

    public string DisplayName { get; private set; }

    public UserStatus Status { get; private set; }

    public bool IsEmailVerified { get; private set; }

    private User(
        string email,
        string displayName,
        DateTimeOffset createdAtUtc)
        : base(createdAtUtc)
    {
        Email = email;
        DisplayName = displayName;
        Status = UserStatus.Active;
        IsEmailVerified = false;
    }

    public static User Create(
        string email,
        string displayName,
        DateTimeOffset createdAtUtc)
    {

        var normalizedEmail = NormalizeAndValidateEmail(email);
        var normalizedDisplayName = ValidateDisplayName(displayName);

        // Additional validation can be added here.
        return new User(normalizedEmail, normalizedDisplayName, createdAtUtc);
    }

    public void VerifyEmail(DateTimeOffset verifiedAtUtc)
    {
        EnsureActive();

        if (IsEmailVerified)
        {
            return;
        }

        MarkAsUpdated(verifiedAtUtc);
        IsEmailVerified = true;
    }

    public void ChangeEmail(
        string newEmail,
        DateTimeOffset updatedAtUtc)
    {
        EnsureActive();

        var normalizedEmail = NormalizeAndValidateEmail(newEmail);

        if (string.Equals(
            Email,
            normalizedEmail,
            StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        MarkAsUpdated(updatedAtUtc);

        Email = normalizedEmail;
        IsEmailVerified = false;
    }

    public void ChangeDisplayName(
        string newDisplayName,
        DateTimeOffset updatedAtUtc)
    {
        EnsureActive();

        var normalizedDisplayName = ValidateDisplayName(newDisplayName);

        if (DisplayName == normalizedDisplayName)
        {
            return;
        }

        MarkAsUpdated(updatedAtUtc);
        DisplayName = normalizedDisplayName;
    }

    public void Suspend(DateTimeOffset suspendedAtUtc)
    {
        if (Status == UserStatus.Suspended)
        {
            return;
        }

        MarkAsUpdated(suspendedAtUtc);
        Status = UserStatus.Suspended;
    }

    public void Reactivate(DateTimeOffset reactivatedAtUtc)
    {
        if (Status == UserStatus.Active)
        {
            return;
        }

        MarkAsUpdated(reactivatedAtUtc);
        Status = UserStatus.Active;
    }

    private void EnsureActive()
    {
        if (Status != UserStatus.Active)
        {
            throw new InvalidOperationException(
                "This operation is not allowed for a suspended user.");
        }
    }

    private static string NormalizeAndValidateEmail(string email)
    {
        if (string.IsNullOrWhiteSpace(email))
        {
            throw new ArgumentException(
                "Email address is required.",
                nameof(email));
        }

        var normalizedEmail = email.Trim().ToLowerInvariant();

        try
        {
            var mailAddress = new MailAddress(normalizedEmail);

            if (!string.Equals(
                mailAddress.Address,
                normalizedEmail,
                StringComparison.OrdinalIgnoreCase))
            {
                throw new ArgumentException(
                    "Invalid email address.",
                    nameof(email));
            }
        }
        catch (FormatException exception)
        {
            throw new ArgumentException(
                "Invalid email address.",
                nameof(email),
                exception);
        }

        return normalizedEmail;
    }

    private static string ValidateDisplayName(string displayName)
    {
        if (string.IsNullOrWhiteSpace(displayName))
        {
            throw new ArgumentException(
                "Display name is required.",
                nameof(displayName));
        }

        var normalizedDisplayName = displayName.Trim();

        if (normalizedDisplayName.Length < 2 ||
            normalizedDisplayName.Length > 100)
        {
            throw new ArgumentException(
                "Display name must be between 2 and 100 characters.",
                nameof(displayName));
        }

        return normalizedDisplayName;
    }

}