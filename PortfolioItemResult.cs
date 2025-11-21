public class PortfolioItemResult
{
    public string Symbol { get; set; } = string.Empty;
    public double Amount { get; set; }
    public double BuyPrice { get; set; }
    public double CurrentPrice { get; set; }
    public double CurrentValue { get; set; }
    public double ChangePercent { get; set; }
}