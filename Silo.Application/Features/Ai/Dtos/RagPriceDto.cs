using System.Text.Json.Serialization;

namespace Silo.Application;

/// <summary>Price of one AI request announced by the RAG API (the <c>price</c> object), in Toman and US dollars.</summary>
public class RagPriceDto
{
    [JsonPropertyName("toman")]
    public decimal Toman { get; set; }

    [JsonPropertyName("usd")]
    public decimal Usd { get; set; }

    [JsonPropertyName("exchangeRate")]
    public decimal ExchangeRate { get; set; }
}
