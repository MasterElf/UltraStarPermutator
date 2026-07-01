using UltraStarPermutator;

namespace UltraStarPermutator.Tests;

public class KaraokeTextFileModelTests
{
    private const string SampleFile = """
        #TITLE:Test Song
        #ARTIST:Test Artist
        #MP3:song.mp3
        #COVER:cover.jpg
        #BACKGROUND:bg.png
        #BPM:120
        #GAP:1000
        : 0 5 1 Hello
        : 10 5 1 World
        E
        """;

    [Theory]
    [InlineData(Tag.TITLE, "Test Song")]
    [InlineData(Tag.ARTIST, "Test Artist")]
    [InlineData(Tag.MP3, "song.mp3")]
    [InlineData(Tag.COVER, "cover.jpg")]
    [InlineData(Tag.BACKGROUND, "bg.png")]
    [InlineData(Tag.BPM, "120")]
    [InlineData(Tag.GAP, "1000")]
    public void ParsesKnownTags(Tag tag, string expectedValue)
    {
        var model = new KaraokeTextFileModel(SampleFile, false);

        Assert.True(model.Tags.TryGetValue(tag, out string? value));
        Assert.Equal(expectedValue, value);
    }

    [Fact]
    public void SetTagUpdatesExistingTag()
    {
        var model = new KaraokeTextFileModel(SampleFile, false);

        model.SetTag(Tag.TITLE, "New Title");

        Assert.Equal("New Title", model.Tags[Tag.TITLE]);
    }

    [Fact]
    public void GetTextRoundtripsTagsAndBody()
    {
        var model = new KaraokeTextFileModel(SampleFile, false);
        string output = model.GetText();

        Assert.Contains("#TITLE:Test Song", output);
        Assert.Contains("#GAP:1000", output);
        Assert.Contains(": 0 5 1 Hello", output);
    }
}
