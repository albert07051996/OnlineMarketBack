using OnlineMarket.Domain.Common;

namespace OnlineMarket.Domain.Entities;

public class ProductImage : BaseEntity
{
    public string Url { get; set; } = string.Empty;
    public string PublicId { get; set; } = string.Empty;
    public int SortOrder { get; set; }
    public bool IsPrimary { get; set; }

    public Guid ProductId { get; set; }
    public Product Product { get; set; } = null!;
}
