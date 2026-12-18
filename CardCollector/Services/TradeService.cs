using System.Text;
using CardCollector.Models;

namespace CardCollector.Services;

// Підбір і виконання обміну. ViewModel звертаються до нього через інтерфейс ITradeService.
public class TradeService : ITradeService
{
    public TradeOffer CreateOffer(string nickname, string catalogTitle, IEnumerable<CardItem> items)
    {
        var list = items.ToList();

        return new TradeOffer
        {
            Nickname = nickname,
            Catalog = catalogTitle,
            Created = DateTime.Now,
            Need = list.Where(i => !i.IsOwned).Select(i => i.Id).OrderBy(id => id).ToList(),
            Spare = list.Where(i => i.HasSpare).Select(i => i.Id).OrderBy(id => id).ToList()
        };
    }

    // Give - мої дублікати, потрібні другу. Get - дублікати друга, яких бракує мені.
    public (List<CardItem> Give, List<CardItem> Get) FindMatches(TradeOffer friend, IEnumerable<CardItem> mine)
    {
        var friendNeed = new HashSet<int>(friend.Need);
        var friendSpare = new HashSet<int>(friend.Spare);
        var all = mine.ToList();

        var give = all.Where(c => c.HasSpare && friendNeed.Contains(c.Id)).ToList();
        var get = all.Where(c => !c.IsOwned && friendSpare.Contains(c.Id)).ToList();

        return (give, get);
    }

    public void ApplyTrade(IEnumerable<CardItem> give, IEnumerable<CardItem> get)
    {
        foreach (CardItem item in give)
        {
            if (item.HasSpare) item.Count--;
        }

        foreach (CardItem item in get)
        {
            item.Count++;
        }
    }

    public string BuildChatText(string nickname, string catalogTitle, IEnumerable<CardItem> items)
    {
        var list = items.ToList();
        var need = list.Where(i => !i.IsOwned).Select(i => i.Id).ToList();
        var spare = list.Where(i => i.HasSpare).Select(i => i.Id).ToList();

        var text = new StringBuilder();
        text.AppendLine($"{nickname} · «{catalogTitle}»");
        text.AppendLine($"Потрібні ({need.Count}): {JoinIds(need)}");
        text.Append($"Дублікати ({spare.Count}): {JoinIds(spare)}");
        return text.ToString();
    }

    private static string JoinIds(List<int> ids)
        => ids.Count == 0 ? "—" : string.Join(", ", ids);
}
