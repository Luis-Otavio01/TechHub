using System.ComponentModel.DataAnnotations;

namespace AgroVisionHub.Data;

public class EmailTwoFactorChallenge
{
    public Guid Id { get; set; }

    [Required]
    [MaxLength(450)]
    public string UserId { get; set; } = string.Empty;

    [Required]
    [MaxLength(2048)]
    public string ProtectedCode { get; set; } = string.Empty;

    public DateTimeOffset CreatedAt { get; set; }

    public DateTimeOffset ExpiresAt { get; set; }

    public int Attempts { get; set; }

    public bool IsConsumed { get; set; }

    [Timestamp]
    public byte[] RowVersion { get; set; } = [];
}
