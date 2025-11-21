public class Ticker
{
    public string Symbol { get; set; } = string.Empty;
    [System.Text.Json.Serialization.JsonPropertyName("price_usd")]
    public string PriceUsd { get; set; } = "0";
}