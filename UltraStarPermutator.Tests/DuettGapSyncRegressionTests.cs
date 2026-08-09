using UltraStarPermutator;

namespace UltraStarPermutator.Tests;

/// <summary>
/// Regression tests for the duet #GAP/#BPM synchronization bug described in
/// claude_fix_ultrastar_duet_gap_sync.md: the old code applied a millisecond #GAP
/// difference directly to integer UltraStar beat positions, producing shifts of hundreds
/// of beats (seconds of audio) instead of the intended few-beat correction.
/// </summary>
public class DuettGapSyncRegressionTests
{
    private static KaraokeTextFileModel MakeModel(string bpm, string gap, string notes)
    {
        string content = $"#TITLE:T\n#BPM:{bpm}\n#GAP:{gap}\n{notes}\nE\n";
        return new KaraokeTextFileModel(content, false);
    }

    [Fact]
    public void VoiceAlreadyAtTargetGapKeepsIdenticalTiming()
    {
        // Lead-like voice: this GAP (4639) ends up being the lowest/target GAP, so every one
        // of its positions must come out byte-for-byte identical to the source.
        var lead = MakeModel("400", "4639", "- -20\n: 0 6 -5 To\n: 6 10 -5 ni");
        var bari = MakeModel("400", "4874", "- -26\n: 0 71 -12 O");

        var result = DuettCreator.CreateDuett(
            new List<KaraokeTextFileModel> { lead, bari },
            new List<string> { "P1", "P2" });

        string body = result.GetText();
        Assert.Contains("- -20", body);
        Assert.Contains(": 0 6 -5 To", body);
        Assert.Contains(": 6 10 -5 ni", body);
    }

    [Fact]
    public void RealBariRegression_235MsGapDifferenceConvertsCorrectlyNotAsRawBeatShift()
    {
        var lead = MakeModel("400", "4639", "- -20\n: 0 6 -5 To");
        var bari = MakeModel("400", "4874", "- -26\n: 0 71 -12 O\n: 71 68 -5 o\n: 140 66 -3 oh");

        var result = DuettCreator.CreateDuett(
            new List<KaraokeTextFileModel> { lead, bari },
            new List<string> { "P1", "P2" });

        Assert.True(result.Tags.TryGetValue(Tag.GAP, out string? gap));
        Assert.Equal("4639", gap);

        string body = result.GetText();

        // Correct converted values from claude_fix_ultrastar_duet_gap_sync.md.
        Assert.Contains("- -20", body);
        Assert.Contains(": 6 71 -12 O", body);
        Assert.Contains(": 77 68 -5 o", body);
        Assert.Contains(": 146 66 -3 oh", body);

        // The old bug shifted the beat position by the raw millisecond GAP difference (235).
        Assert.DoesNotContain("- 209", body);
        Assert.DoesNotContain(": 235 71", body);
        Assert.DoesNotContain(": 306 68", body);
        Assert.DoesNotContain(": 375 66", body);
    }

    [Fact]
    public void CreateDuett_ExercisesRealProductionPathWithDifferentGapVoices()
    {
        var voice1 = MakeModel("400", "4639", ": 0 6 -5 To");
        var voice2 = MakeModel("400", "4874", ": 0 71 -12 O");

        var result = DuettCreator.CreateDuett(
            new List<KaraokeTextFileModel> { voice1, voice2 },
            new List<string> { "P1", "P2" });

        Assert.True(result.Tags.TryGetValue(Tag.GAP, out string? gap));
        Assert.Equal("4639", gap);
        Assert.True(result.Tags.TryGetValue(Tag.BPM, out string? bpm));
        Assert.Equal("400", bpm);

        string body = result.GetText();
        Assert.Contains(": 0 6 -5 To", body); // P1 already at target GAP: unchanged
        Assert.Contains(": 6 71 -12 O", body); // P2 shifted by ~6 units, not 235
        Assert.DoesNotContain(": 235 71", body);

        string[] lines = body.Split('\n', StringSplitOptions.RemoveEmptyEntries);
        Assert.Equal("E", lines[^1].Trim());
        Assert.Equal(1, lines.Count(l => l.Trim() == "E"));
    }

    [Fact]
    public void CreateDuett_DoesNotMutateSourceModelBodyRows()
    {
        var voice1 = MakeModel("400", "4639", ": 0 6 -5 To");
        var voice2 = MakeModel("400", "4874", ": 0 71 -12 O");

        string voice1Before = voice1.GetText();
        string voice2Before = voice2.GetText();

        DuettCreator.CreateDuett(
            new List<KaraokeTextFileModel> { voice1, voice2 },
            new List<string> { "P1", "P2" });

        Assert.Equal(voice1Before, voice1.GetText());
        Assert.Equal(voice2Before, voice2.GetText());
    }

    [Fact]
    public void CreateDuett_ThrowsOnMissingOrInvalidBpmInsteadOfCorruptingTiming()
    {
        var validVoice = MakeModel("400", "4639", ": 0 6 -5 To");
        var missingBpm = new KaraokeTextFileModel("#GAP:4639\n: 0 6 -5 To\nE\n", false);
        var zeroBpm = MakeModel("0", "4639", ": 0 6 -5 To");
        var negativeBpm = MakeModel("-400", "4639", ": 0 6 -5 To");
        var garbageBpm = MakeModel("not-a-number", "4639", ": 0 6 -5 To");

        foreach (KaraokeTextFileModel badVoice in new[] { missingBpm, zeroBpm, negativeBpm, garbageBpm })
        {
            Assert.ThrowsAny<Exception>(() => DuettCreator.CreateDuett(
                new List<KaraokeTextFileModel> { validVoice, badVoice },
                new List<string> { "P1", "P2" }));

            // Also invalid as the first (target-defining) voice.
            Assert.ThrowsAny<Exception>(() => DuettCreator.CreateDuett(
                new List<KaraokeTextFileModel> { badVoice, validVoice },
                new List<string> { "P1", "P2" }));
        }
    }

    // --- End-to-end regression against the real reported song ---------------------------

    private static string FindTestDataDirectory()
    {
        DirectoryInfo? directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory != null)
        {
            string candidate = Path.Combine(directory.FullName, "TestData");
            if (Directory.Exists(candidate))
            {
                return candidate;
            }

            directory = directory.Parent;
        }

        throw new DirectoryNotFoundException(
            "Could not locate the TestData directory by walking up from the test binary location.");
    }

    private static KaraokeTextFileModel LoadVoice(string fileName)
    {
        string path = Path.Combine(FindTestDataDirectory(), fileName);
        return new KaraokeTextFileModel(File.ReadAllText(path), false);
    }

    [Fact]
    public void LeadAndBari_RealSongFiles_ProduceCorrectedTiming()
    {
        var lead = LoadVoice("Dont stop me now - Ultrastar - Lead.txt");
        var bari = LoadVoice("Dont stop me now - Ultrastar - Bari.txt");

        var result = DuettCreator.CreateDuett(
            new List<KaraokeTextFileModel> { lead, bari },
            new List<string> { "P1", "P2" });

        Assert.True(result.Tags.TryGetValue(Tag.GAP, out string? gap));
        Assert.Equal("4639", gap); // lowest of 4639 (Lead) / 4874 (Bari)

        string body = result.GetText();

        // Bari's opening lines, converted onto Lead's GAP grid.
        Assert.Contains("- -20", body);
        Assert.Contains(": 6 71 -12 O", body);
        Assert.Contains(": 77 68 -5 o", body);
        Assert.Contains(": 146 66 -3 oh", body);

        // The old bug produced a raw +235 beat shift; none of that must survive.
        Assert.DoesNotContain("- 209", body);
        Assert.DoesNotContain(": 235 71", body);
        Assert.DoesNotContain(": 306 68", body);
        Assert.DoesNotContain(": 375 66", body);
    }

    [Fact]
    public void TenorAndLead_SameGap_NoRelativeShiftNeeded()
    {
        var tenor = LoadVoice("Dont stop me now - Ultrastar - Tenor.txt");
        var lead = LoadVoice("Dont stop me now - Ultrastar - Lead.txt");

        var result = DuettCreator.CreateDuett(
            new List<KaraokeTextFileModel> { tenor, lead },
            new List<string> { "P1", "P2" });

        Assert.True(result.Tags.TryGetValue(Tag.GAP, out string? gap));
        Assert.Equal("4639", gap);

        string body = result.GetText();

        // Both voices already share GAP 4639, so their timings pass through unchanged.
        Assert.Contains(": 6 71 -3 Oo", body); // Tenor's first note, verbatim
        Assert.Contains(": 0 6 -5 To", body); // Lead's first note, verbatim
    }

    [Fact]
    public void BariAndBas_SameGap_NoRelativeShiftNeeded()
    {
        var bari = LoadVoice("Dont stop me now - Ultrastar - Bari.txt");
        var bas = LoadVoice("Dont stop me now - Ultrastar - Bas.txt");

        var result = DuettCreator.CreateDuett(
            new List<KaraokeTextFileModel> { bari, bas },
            new List<string> { "P1", "P2" });

        Assert.True(result.Tags.TryGetValue(Tag.GAP, out string? gap));
        Assert.Equal("4874", gap);

        string body = result.GetText();

        // Both voices already share GAP 4874, so their timings pass through unchanged.
        Assert.Contains(": 0 71 -12 O", body); // Bari's first note, verbatim
        Assert.Contains(": 0 71 -19 O", body); // Bas's first note, verbatim
    }
}
