using System;
using System.Diagnostics;
using System.IO;
using System.Threading.Tasks;
using KingdomZombies.Foundation.Automation;
using KingdomZombies.Foundation.Saves;
using Shouldly;
using Xunit;

namespace KingdomZombies.Verification.Tests;

/// <summary>Proves that a driver can stop a save in its middle, and that nothing stops without a request.</summary>
[Trait("Tier", "1")]
public sealed class SaveHoldTests : IDisposable
{
    /// <summary>Makes the folder of the talk. The saves lie below it.</summary>
    public SaveHoldTests()
    {
        _saves = Path.Combine(path1: _folder, path2: "saves");
        _ = Directory.CreateDirectory(path: _folder);
    }

    /// <summary>
    /// A request stops the save at its point. The request is gone, the answer names the point, and the save has no name
    /// yet. After the release the save ends and opens, and no file of the talk is left.
    /// </summary>
    [Theory]
    [InlineData("half")]
    [InlineData("whole")]
    public async Task Hold_Request_StopsAtItsPoint(string point)
    {
        SaveStore store = Store(longest: TimeSpan.FromSeconds(seconds: 30));
        File.WriteAllText(path: Talk(name: "save.hold"), contents: point + "\n");
        Task<SaveEntry> save = Task.Run(function: () => store.Write(header: SaveStoreTests.Facts(),
                run: SaveStoreTests.Run), cancellationToken: TestContext.Current.CancellationToken);
        await Answer();
        File.ReadAllText(path: Talk(name: "save.held")).ShouldBe(expected: point);
        File.Exists(path: Talk(name: "save.hold")).ShouldBeFalse();
        save.IsCompleted.ShouldBeFalse();
        string temporary = Directory.GetFiles(path: Path.Combine(path1: _saves, path2: SaveStoreTests.RunId))
                .ShouldHaveSingleItem();
        temporary.ShouldEndWith(expected: ".tmp");
        long held = new FileInfo(fileName: temporary).Length;

        File.WriteAllText(path: Talk(name: "save.new"), contents: "");
        File.Move(sourceFileName: Talk(name: "save.new"), destFileName: Talk(name: "save.go"));
        SaveEntry entry = await save;
        store.Read(entry: entry).ToBody().ShouldBe(expected: SaveStoreTests.Run.ToBody());
        long whole = new FileInfo(fileName: Directory.GetFiles(path: Path.Combine(path1: _saves,
                path2: SaveStoreTests.RunId)).ShouldHaveSingleItem()).Length;
        held.ShouldBe(expected: point is "half" ? whole / 2 : whole);
        Directory.GetFiles(path: _folder).ShouldBeEmpty();
    }

    /// <summary>Without a request a save does not wait and leaves no answer.</summary>
    [Fact]
    public void Hold_NoRequest_DoesNotWait()
    {
        File.WriteAllText(path: Talk(name: "save.go"), contents: "");
        long start = Stopwatch.GetTimestamp();
        _ = Store(longest: TimeSpan.FromSeconds(seconds: 30)).Write(header: SaveStoreTests.Facts(),
                run: SaveStoreTests.Run);
        Stopwatch.GetElapsedTime(startingTimestamp: start).ShouldBeLessThan(
                expected: TimeSpan.FromSeconds(seconds: 15));
        Directory.GetFiles(path: _folder).ShouldBe(expected: [Talk(name: "save.go")]);
    }

    /// <summary>A request with another text stays as it is and stops nothing.</summary>
    [Theory]
    [InlineData("")]
    [InlineData("Half")]
    [InlineData("half whole")]
    public void Hold_OtherText_IsLeftAlone(string text)
    {
        File.WriteAllText(path: Talk(name: "save.hold"), contents: text);
        long start = Stopwatch.GetTimestamp();
        _ = Store(longest: TimeSpan.FromSeconds(seconds: 30)).Write(header: SaveStoreTests.Facts(),
                run: SaveStoreTests.Run);
        Stopwatch.GetElapsedTime(startingTimestamp: start).ShouldBeLessThan(
                expected: TimeSpan.FromSeconds(seconds: 15));
        File.ReadAllText(path: Talk(name: "save.hold")).ShouldBe(expected: text);
        Directory.GetFiles(path: _folder).Length.ShouldBe(expected: 1);
    }

    /// <summary>Nobody answers a stopped save. After the longest wait it goes on and cleans up.</summary>
    [Fact]
    public void Hold_NoAnswer_GoesOnAfterItsLimit()
    {
        File.WriteAllText(path: Talk(name: "save.hold"), contents: "whole");
        var longest = TimeSpan.FromMilliseconds(milliseconds: 100);
        long start = Stopwatch.GetTimestamp();
        Store(longest: longest).Write(header: SaveStoreTests.Facts(), run: SaveStoreTests.Run).Loadable
                .ShouldBeTrue();
        Stopwatch.GetElapsedTime(startingTimestamp: start).ShouldBeGreaterThanOrEqualTo(expected: longest);
        Directory.GetFiles(path: _folder).ShouldBeEmpty();
    }

    /// <summary>Deletes the folder of the test.</summary>
    public void Dispose()
    {
        SaveListTests.Clear(folder: _folder);
    }

    private readonly string _folder = SaveStoreTests.Folder();
    private readonly string _saves;

    private string Talk(string name)
    {
        return Path.Combine(path1: _folder, path2: name);
    }

    private SaveStore Store(TimeSpan longest)
    {
        return new SaveStore(directory: _saves, hold: new SaveHold(directory: _folder, longest: longest).At);
    }

    private async Task Answer()
    {
        long start = Stopwatch.GetTimestamp();
        while (!File.Exists(path: Talk(name: "save.held")))
        {
            Stopwatch.GetElapsedTime(startingTimestamp: start).ShouldBeLessThan(
                    expected: TimeSpan.FromSeconds(seconds: 10));
            await Task.Delay(millisecondsDelay: 10, cancellationToken: TestContext.Current.CancellationToken);
        }
    }
}
