namespace ManaStorm.ModelsDTO;

public class CartItemDTO
{
    public long CardId { get; set; }
    public string CardName { get; set; } = string.Empty;
    public string OriginalImageUrl { get; set; } = string.Empty;
    public string[] Colors { get; set; } = Array.Empty<string>();
    public string? TypeLine { get; set; }
    public string? Rarity { get; set; }
    public int ManaValue { get; set; }
    public int Power { get; set; }
    public int Toughness { get; set; }
}