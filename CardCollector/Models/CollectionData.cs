namespace CardCollector.Models;

public class CollectionData
{
    public string Nickname { get; set; } = "";
    public Dictionary<int, int> Counts { get; set; } = new();
}
