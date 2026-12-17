using System.Text.Json;

namespace KingdomZombies.Foundation.Camp;

/// <summary>Holds the exact visible terms of one camp purchase or sale (D-11, D-14: never revised).</summary>
internal sealed record CampWindowTerms
{
    internal CampWindowTerms(string kind, JsonElement request, string subject, long quantity, long price)
    {
        Kind = kind;
        Request = request;
        Subject = subject;
        Quantity = quantity;
        Price = price;
    }

    internal string Kind { get; init; }
    internal JsonElement Request { get; init; }
    internal string Subject { get; init; }
    internal long Quantity { get; init; }
    internal long Price { get; init; }
}
