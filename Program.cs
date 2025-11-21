using System.Globalization;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddHttpClient(); 
builder.Services.AddCors();      

var app = builder.Build();


const string LOG_FILE = "operations.log";
const string COINLORE_API = "https://api.coinlore.net/api/tickers/";


app.UseCors(x => x.AllowAnyOrigin().AllowAnyMethod().AllowAnyHeader());
app.UseDefaultFiles();
app.UseStaticFiles();  


void LogOperation(string message)
{
    var logEntry = $"{DateTime.UtcNow:yyyy-MM-dd HH:mm:ss} | {message}{Environment.NewLine}";
    File.AppendAllText(LOG_FILE, logEntry);
    Console.WriteLine(message); 
}

async Task<Dictionary<string, double>> GetMarketPrices(HttpClient http)
{
    try 
    {
        var response = await http.GetFromJsonAsync<CoinloreResponse>(COINLORE_API);
        if (response?.Data == null) return new Dictionary<string, double>();

        return response.Data.ToDictionary(
            k => k.Symbol.ToUpper(), 
            v => double.TryParse(v.PriceUsd, NumberStyles.Any, CultureInfo.InvariantCulture, out var p) ? p : 0.0
        );
    }
    catch (Exception ex)
    {
        LogOperation($"API Error: {ex.Message}");
        return new Dictionary<string, double>();
    }
}


PortfolioResult CalculatePortfolio(List<RowItem> rowItems, Dictionary<string, double> currentPrices)
{
    PortfolioResult result = new ();

    if(currentPrices == null || currentPrices.Count == 0)
    {
        LogOperation("No current prices available for calculation.");
        return result;
    }
    
    foreach (var item in rowItems)
    {
        double currentPrice = currentPrices.GetValueOrDefault(item.Symbol.ToUpper(), 0.0);
        
        double initialVal = item.Amount * item.InitialPrice;
        double currentVal = item.Amount * currentPrice;
        
        double changePercent = 0;
        if (item.InitialPrice > 0)
            changePercent = ((currentPrice - item.InitialPrice) / item.InitialPrice) * 100;

        result.InitialTotal += initialVal;
        result.CurrentTotal += currentVal;

        result.Items.Add(new ()
        {
            Symbol = item.Symbol,
            Amount = item.Amount,
            BuyPrice = item.InitialPrice,
            CurrentPrice = currentPrice,
            CurrentValue = currentVal,
            ChangePercent = changePercent
        });
    }

    if (result.InitialTotal > 0)
    {
        result.TotalChangePercent = ((result.CurrentTotal - result.InitialTotal) / result.InitialTotal) * 100;
    }

    return result;
}

// --- Endpoints ---

app.MapPost("/api/upload", async (IFormFile file, IHttpClientFactory httpClientFactory) =>
{
    if (file == null || file.Length == 0) 
    {
        return Results.BadRequest("No file uploaded.");
    }

    LogOperation($"File upload received: {file.FileName}");
    
    var rowItems = new List<RowItem>();

    using (var reader = new StreamReader(file.OpenReadStream()))
    {
        while (reader.Peek() >= 0)
        {
            var line = await reader.ReadLineAsync();
            if (string.IsNullOrWhiteSpace(line)) continue;

            try
            {
                var rowParts = line.Split('|');
                Console.WriteLine($"DEBUG: {rowParts[0]}, {rowParts[1]}, {rowParts[2]}");

                if (rowParts.Length == 3)
                {
                    rowItems.Add(new ()
                    {
                        Amount = double.Parse(rowParts[0], CultureInfo.InvariantCulture),
                        Symbol = rowParts[1].Trim().ToUpper(),
                        InitialPrice = double.Parse(rowParts[2], CultureInfo.InvariantCulture)
                    });
                }
            }
            catch (Exception ex)
            {
                LogOperation($"Error parsing line '{line}': {ex.Message}");
            }
        }
    }

    var prices = await GetMarketPrices(httpClientFactory.CreateClient());
    var calcResult = CalculatePortfolio(rowItems, prices);
    
    LogOperation("Portfolio calculated from file.");
    return Results.Ok(calcResult);
}).DisableAntiforgery();


app.MapPost("/api/refresh", async ([FromBody] List<RowItem> items, IHttpClientFactory httpClientFactory) =>
{
    if(items == null)
    {
        return Results.BadRequest("No portfolio data provided.");
    }

    LogOperation("Refreshing portfolio data...");
    var prices = await GetMarketPrices(httpClientFactory.CreateClient());
    var calcResult = CalculatePortfolio(items, prices);
    return Results.Ok(calcResult);
}).DisableAntiforgery();

LogOperation("Application Started.");
app.Run();
