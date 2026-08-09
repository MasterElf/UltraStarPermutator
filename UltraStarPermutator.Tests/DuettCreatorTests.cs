using UltraStarPermutator;

namespace UltraStarPermutator.Tests;

public class DuettCreatorTests
{
    private static KaraokeTextFileModel MakeModel(string gap, string notes, string bpm = "400")
    {
        string content = $"#TITLE:T\n#BPM:{bpm}\n#GAP:{gap}\n{notes}\nE\n";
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
    public void ConvertsTimeValuesUsingGapAndBpmInsteadOfRawMillisecondDifference()
    {
        // P1 gap=2000, P2 gap=1000, both BPM 400 -> target gap = 1000 (lowest).
        // One beat at BPM 400 is 15000/400 = 37.5 ms.
        // P1 beat 0: absolute time = 2000 ms -> target beat = round((2000-1000)/37.5) = round(26.667) = 27.
        // P2 beat 0 is already on the target grid and stays at 0.
        //
        // The old (buggy) implementation directly subtracted the millisecond GAP difference
        // (1000) from the beat position, which is what this test used to assert. That formula
        // is exactly the regression being fixed; see claude_fix_ultrastar_duet_gap_sync.md.
        var m1 = MakeModel("2000", ": 0 5 1 A");
        var m2 = MakeModel("1000", ": 0 5 1 B");
        var result = DuettCreator.CreateDuett(
            new List<KaraokeTextFileModel> { m1, m2 },
            new List<string> { "P1", "P2" });

        string body = result.GetText();
        Assert.Contains(": 27 5 1 A", body);
        Assert.Contains(": 0 5 1 B", body);

        // The old buggy formula would have produced "1000 5 1 A" here (2000-1000 raw ms
        // subtracted straight from the beat position).
        Assert.DoesNotContain(": 1000 5 1 A", body);
    }
}
