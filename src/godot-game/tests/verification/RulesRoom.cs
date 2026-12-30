using System;
using System.Collections.Immutable;
using System.Linq;
using KingdomZombies.Core.Content;
using KingdomZombies.Foundation.Network;
using KingdomZombies.Foundation.Session;

namespace KingdomZombies.Verification.Tests;

/// <summary>A host with its own rule files and one guest whose messages the test hands on.</summary>
internal sealed class RulesRoom : IDisposable
{
    public void Dispose()
    {
        Guest.Close();
        Host.Close();
    }

    internal RulesRoom(RunDocuments rules)
    {
        Host = new FoundationCoordinator(playerId: "host", label: "Host", connection: HostPort,
                nowMilliseconds: () => Clock.Now);
        Guest = new FoundationCoordinator(playerId: "guest", label: "Guest", connection: GuestPort,
                nowMilliseconds: () => Clock.Now);
        Host.Start(host: true, read: rules.Bytes);
        Guest.Join(address: "test", port: 24680);
        Guest.Update(elapsedMilliseconds: 0);
        HostPort.Enqueue(sender: 2, envelope: GuestPort.Sent.Single().Envelope);
        Host.Update(elapsedMilliseconds: 0);
        Baseline = HostPort.Sent[index: 0].Envelope;
    }

    internal FoundationScenarioClock Clock { get; } = new();
    internal FoundationHarnessConnection HostPort { get; } = new();
    internal FoundationHarnessConnection GuestPort { get; } = new();
    internal FoundationCoordinator Host { get; }
    internal FoundationCoordinator Guest { get; }

    /// <summary>Gets the first message of the host.</summary>
    internal FoundationEnvelope Baseline { get; }

    /// <summary>Gets the rule files as the host sent them.</summary>
    internal ImmutableArray<FoundationEnvelope> Parts()
    {
        return [.. HostPort.Sent.Select(selector: row => row.Envelope).Where(predicate: envelope =>
                envelope.Kind is "document-part")];
    }

    /// <summary>Gives messages to the guest, which reads all of them.</summary>
    internal void Give(params ReadOnlySpan<FoundationEnvelope> messages)
    {
        foreach (FoundationEnvelope message in messages)
        {
            GuestPort.Enqueue(sender: 1, envelope: message);
        }

        Guest.Update(elapsedMilliseconds: 0);
    }

    /// <summary>Gets how often the guest said that it is ready.</summary>
    internal int Acks()
    {
        return GuestPort.Sent.Count(predicate: row => row.Envelope.Kind is "ack");
    }

    /// <summary>Hands the answer of the guest to the host, which lets it play.</summary>
    internal void Admit()
    {
        HostPort.Enqueue(sender: 2, envelope: GuestPort.Sent.Last(predicate: row => row.Envelope.Kind is "ack")
                .Envelope);
        Host.Update(elapsedMilliseconds: 0);
    }
}
