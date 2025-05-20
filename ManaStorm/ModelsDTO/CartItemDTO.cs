namespace ManaStorm.ModelsDTO;

public class CartItemDTO
{
    public long Id { get; set; }
    public long CardId { get; set; }
    public string CardName { get; set; }
    public string OriginalImageUrl { get; set; }
    public int Quantity { get; set; }
}