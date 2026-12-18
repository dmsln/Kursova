namespace CardCollector.Models;

// Вміст файлу обміну: що потрібно власнику і що в нього зайве
public class TradeOffer
{
    public string Nickname { get; set; } = "";
    public string Catalog { get; set; } = "";
    public DateTime Created { get; set; } = DateTime.Now;
    public List<int> Need { get; set; } = new();
    public List<int> Spare { get; set; } = new();
}
