namespace CardCollector.Models;

public class Card
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string Category { get; set; } = "";
    public string Description { get; set; } = "";
}

public class CardCatalog
{
    public string Title { get; set; } = "";
    public List<Card> Cards { get; set; } = new();
}
