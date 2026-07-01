using UltraStarPermutator;

namespace UltraStarPermutator.Tests;

public class DuettCreatorTests
{
    private static KaraokeTextFileModel MakeModel(string gap, string notes)
    {
        string content = $"#TITLE:T\n#GAP:{gap}\n{notes}\nE\n";
        return new KaraokeTextFileModel(content, false);
    }

    [Fact]
    public void ThrowsWhenModelCountDoesNotMatchVoiceNames()
    {
        var models = new List<KaraokeTextFileModel> { MakeModel("1000", ": 0 5 1 A") };
        var names = new List<string> { "P1", "P2" };

        Assert.Throws<ArgumentException>(() => DuettCreator.CreateDuett(models, names));
    }

    [Fact]
    public void UsesLowestGap()
    {
        var m1 = MakeModel("2000", ": 0 5 1 A");
        var m2 = MakeModel("1000", ": 0 5 1 B");
        var result = DuettCreator.CreateDuett(
            new List<KaraokeTextFileModel> { m1, m2 },
            new List<string> { "P1", "P2" });

        Assert.True(result.Tags.TryGetValue(Tag.GAP, out string? gapValue));
        Assert.Contains("1000", gapValue);
    }

    [Fact]
    public void WritesVoiceLabels()
    {
        var m1 = MakeModel("1000", ": 0 5 1 A");
        var m2 = MakeModel("1000", ": 0 5 1 B");
        var result = DuettCreator.CreateDuett(
            new List<KaraokeTextFileModel> { m1, m2 },
            new List<string> { "P1", "P2" });

        string text = result.GetText();
        Assert.Contains("P1:", text);
        Assert.Contains("P2:", text);
    }

    [Fact]
    public void StripsOriginalERowsAndAddsOneFinalE()
    {
        var m1 = MakeModel("1000", ": 0 5 1 A");
        var m2 = MakeModel("1000", ": 0 5 1 B");
        var result = DuettCreator.CreateDuett(
            new List<KaraokeTextFileModel> { m1, m2 },
            new List<string> { "P1", "P2" });

        string body = result.GetText();
        int eCount = body.Split('\n').Count(line => line.Trim() == "E");
        Assert.Equal(1, eCount);
    }

    [Fact]
    public void AdjustsTimeValuesRelativeToLowestGap()
    {
        // P1 gap=2000, P2 gap=1000, lowestGAP=1000
        // Formula: adjustedTime = originalTime - (lowestGAP - thisGAP)
        // P1: 0 - (1000 - 2000) = 0 - (-1000) = 1000
        // P2: 0 - (1000 - 1000) = 0
        var m1 = MakeModel("2000", ": 0 5 1 A");
        var m2 = MakeModel("1000", ": 0 5 1 B");
        var result = DuettCreator.CreateDuett(
            new List<KaraokeTextFileModel> { m1, m2 },
            new List<string> { "P1", "P2" });

        string body = result.GetText();
        Assert.Contains(": 1000 5 1 A", body);
        Assert.Contains(": 0 5 1 B", body);
    }
}
