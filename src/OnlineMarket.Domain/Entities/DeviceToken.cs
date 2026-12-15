using OnlineMarket.Domain.Common;

namespace OnlineMarket.Domain.Entities;

public class DeviceToken : BaseEntity
{
    public Guid UserId { get; set; }
    public User User { get; set; } = null!;

    public string Token { get; set; } = string.Empty;
    public string Platform { get; set; } = string.Empty; // ios | android | web
    public DateTime LastSeenAt { get; set; }
}
