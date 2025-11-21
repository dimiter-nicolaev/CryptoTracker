public class PortfolioResult
{
    public List<ItemResult> Items { get; set; } = new();
    public double InitialTotal { get; set; }
    public double CurrentTotal { get; set; }
    public double TotalChangePercent { get; set; }
    public List<PortfolioItem> OriginalData => Items.Select(x => new PortfolioItem { Symbol = x.Symbol, Amount = x.Amount, InitialPrice = x.BuyPrice }).ToList();
}