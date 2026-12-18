using CardCollector.Models;

namespace CardCollector.Services;

// Логіка обміну картками між колекціонерами
public interface ITradeService
{
    TradeOffer CreateOffer(string nickname, string catalogTitle, IEnumerable<CardItem> items);
    (List<CardItem> Give, List<CardItem> Get) FindMatches(TradeOffer friend, IEnumerable<CardItem> mine);
    void ApplyTrade(IEnumerable<CardItem> give, IEnumerable<CardItem> get);
    string BuildChatText(string nickname, string catalogTitle, IEnumerable<CardItem> items);
}
