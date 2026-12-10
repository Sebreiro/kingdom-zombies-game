namespace KingdomZombies.Core.Camp.Definitions;

/// <summary>The price and worker time of the clearing at one ordinal from the main building.</summary>
internal sealed record ClearingPrice
{
    internal ClearingPrice(int ordinal, int price, decimal workerMilliseconds)
    {
        Ordinal = ordinal;
        Price = price;
        WorkerMilliseconds = workerMilliseconds;
    }

    internal int Ordinal { get; }
    internal int Price { get; }
    internal decimal WorkerMilliseconds { get; }
}
