using UltraStarPermutator;

namespace UltraStarPermutator.Tests;

public class KaraokeBodyRowModelTests
{
    [Theory]
    [InlineData(": 10 5 3 Hello", NoteType.Regular, "Hello")]
    [InlineData("* 20 4 2 Gold", NoteType.Golden, "Gold")]
    [InlineData("F 30 3 1 Free", NoteType.Freestyle, "Free")]
    public void ParsesNoteTypeAndLyric(string row, NoteType expectedType, string expectedLyric)
    {
        var model = new KaraokeBodyRowModel(row, assertTrailingSpace: false);

        Assert.Equal(expectedType, model.NoteType);
        Assert.Equal(expectedLyric, model.Components[4]);
    }

    [Fact]
    public void ParsesLineBreak()
    {
        var model = new KaraokeBodyRowModel("- 50 0", assertTrailingSpace: false);

        Assert.Equal(NoteType.LineBreak, model.NoteType);
    }

    [Fact]
    public void AssertTrailingSpace_AddsSpaceWhenMissing()
    {
        var model = new KaraokeBodyRowModel(": 10 5 3 Hello", assertTrailingSpace: true);

        Assert.EndsWith(" ", model.Components[4]);
    }

    [Fact]
    public void AssertTrailingSpace_DoesNotDoubleSpace()
    {
        var model = new KaraokeBodyRowModel(": 10 5 3 Hello ", assertTrailingSpace: true);

        Assert.Equal("Hello ", model.Components[4]);
    }

    [Fact]
    public void ToStringRejoinsComponents()
    {
        var model = new KaraokeBodyRowModel(": 10 5 3 Hello", assertTrailingSpace: false);

        Assert.Equal(": 10 5 3 Hello", model.ToString());
    }
}
