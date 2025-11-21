public class PortfolioResult
{
    public List<PortfolioItemResult> Items { get; set; } = new();
    public double InitialTotal { get; set; }
    public double CurrentTotal { get; set; }
    public double TotalChangePercent { get; set; }
    public List<RowItem> ImportedItems => Items.Select(x => new RowItem { Symbol = x.Symbol, Amount = x.Amount, InitialPrice = x.BuyPrice }).ToList();
}