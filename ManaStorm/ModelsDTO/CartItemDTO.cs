namespace ManaStorm.ModelsDTO;

public class CartItemDTO
{
    public long CardId { get; set; }
    public string CardName { get; set; }
    public string OriginalImageUrl { get; set; }
    public string Colors { get; set; }
    public string TypeLine { get; set; }
    public string Rarity { get; set; } // Should match RarityCode in CardDTO
    public int ManaValue { get; set; }
    public int Power { get; set; }
    public int Toughness { get; set; }
}