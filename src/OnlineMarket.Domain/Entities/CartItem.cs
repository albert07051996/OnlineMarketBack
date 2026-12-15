using OnlineMarket.Domain.Common;

namespace OnlineMarket.Domain.Entities;

public class CartItem : BaseEntity
{
    public int Quantity { get; set; }

    public Guid UserId { get; set; }
    public User User { get; set; } = null!;

    public Guid ProductId { get; set; }
    public Product Product { get; set; } = null!;
}
