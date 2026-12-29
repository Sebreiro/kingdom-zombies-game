using System;
using System.IO;
using System.Text;
using System.Text.Json.Nodes;
using KingdomZombies.Core.Content;
using KingdomZombies.Core.Session;
using Shouldly;
using Xunit;

namespace KingdomZombies.Verification.Tests;

/// <summary>
/// Proves that each refusal of a configuration file says which file, which field, which value and why. A host can then
/// repair the file without reading a log.
/// </summary>
[Trait("Tier", "1")]
public sealed class ConfigurationErrorTests
{
    /// <summary>A night of 0 seconds is refused with its four parts, alone and at the start of a session.</summary>
    [Fact]
    public void TimeFile_NightOfZero_HasFourParts()
    {
        Func<string, int, byte[]?> read = Changed(path: Time, edit: root => root["nightSeconds"] = 0);
        var expected = new DefinitionFault(file: "time.json", field: "nightSeconds", value: "0",
                reason: DefinitionReason.Range)
        {
            Minimum = 0.001m,
            Maximum = 600,
        };
        foreach (Action start in new Action[]
        {
            () => RunDocuments.Read(read: read),
            () => FoundationSession.CreateFromResources(sessionId: "run", playerId: "host", actorId: "host-wire",
                    secret: "run", read: read),
        })
        {
            InvalidDataException error = Should.Throw<InvalidDataException>(actual: start);
            error.Message.ShouldBe(expected: "RUN_DEFINITION_INVALID " + Time + ": nightSeconds");
            DefinitionFault.Of(error: error).ShouldBe(expected: expected);
        }
    }

    /// <summary>
    /// The game can make a fault for a value of its screen. It cannot set the numbers, and a long name is cut.
    /// </summary>
    [Theory]
    [InlineData(DefinitionReason.Empty)]
    [InlineData(DefinitionReason.Number)]
    [InlineData(DefinitionReason.NameEmpty)]
    [InlineData(DefinitionReason.NameLong)]
    public void Fault_FromTheGame_HasItsParts(DefinitionReason reason)
    {
        var fault = new DefinitionFault(file: "", field: "StartNight", value: "3", reason: reason);
        (fault.File, fault.Field, fault.Value, fault.Reason).ShouldBe(expected: ("", "StartNight", "3", reason));
        (fault.Minimum, fault.Maximum, fault.Step, fault.Other).ShouldBe(expected: (null, null, null, null));
        string name = "".PadRight(totalWidth: 300, paddingChar: 'a');
        new DefinitionFault(file: "", field: "Name", value: name, reason: reason).Value
                .ShouldBe(expected: name[..64]);
        (fault with { Value = name }).Value.ShouldBe(expected: name[..64]);
        (fault with { Value = "a\r\nb\tc\u2028d" }).Value.ShouldBe(expected: "a  b c d");
        (fault with { Value = name[..63] + "\U0001F9DF" }).Value.ShouldBe(expected: name[..63]);
        (fault with { Value = null }).Value.ShouldBeNull();
        InvalidDataException error = fault.ToException();
        error.Message.ShouldBe(expected: "RUN_SETTING_INVALID StartNight: " + reason);
        DefinitionFault.Of(error: error).ShouldBeSameAs(expected: fault);
        typeof(DefinitionFault).GetConstructors().ShouldHaveSingleItem().GetParameters().Length
                .ShouldBe(expected: 4);
    }

    /// <summary>A fault is found below any number of other errors, and only there.</summary>
    [Fact]
    public void Of_FindsTheFaultAtAnyDepth()
    {
        DefinitionFault.Of(error: null).ShouldBeNull();
        DefinitionFault.Of(error: new IOException(message: "disk")).ShouldBeNull();
        DefinitionFault.Of(error: new InvalidDataException(message: "field")).ShouldBeNull();
        Exception error = Should.Throw<InvalidDataException>(actual: () => RunDocuments.Read(read: Changed(
                path: Time, edit: root => root["nightSeconds"] = 0)));
        error.GetType().ShouldBe(expected: typeof(InvalidDataException));
        DefinitionFault fault = DefinitionFault.Of(error: error).ShouldNotBeNull();
        DefinitionFault.Of(error: new InvalidOperationException(message: "save", innerException: new IOException(
                message: "read", innerException: error))).ShouldBeSameAs(expected: fault);
    }

    private const string Time = "content/config/time.json";

    /// <summary>Gives the shipped files with an edit of one of them.</summary>
    private static Func<string, int, byte[]?> Changed(string path, Action<JsonNode> edit)
    {
        JsonNode root = JsonNode.Parse(utf8Json: SurvivorsLoadTests.Resource(path: path,
                limit: RunDocuments.MaximumDocumentBytes)).ShouldNotBeNull();
        edit(obj: root);
        byte[] bytes = Encoding.UTF8.GetBytes(s: root.ToJsonString());
        return (name, limit) => StringComparer.Ordinal.Equals(x: name, y: path) ? bytes
                : SurvivorsLoadTests.Resource(path: name, limit: limit);
    }
}
