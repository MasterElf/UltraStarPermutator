using System.Collections.ObjectModel;
using UltraStarPermutator;

namespace UltraStarPermutator.Tests;

public class ModelCollectionHelperTests
{
    private static ObservableCollection<PartModel> MakeParts(params string[] names)
    {
        var collection = new ObservableCollection<PartModel>();
        foreach (string name in names)
        {
            collection.Add(new PartModel { Name = name });
        }
        return collection;
    }

    private static string[] Names(ObservableCollection<PartModel> parts) =>
        parts.Select(p => p.Name!).ToArray();

    [Fact]
    public void MoveItem_MovesItemToNewIndex()
    {
        var parts = MakeParts("A", "B", "C");

        bool moved = ModelCollectionHelper.MoveItem(parts, 0, 2);

        Assert.True(moved);
        Assert.Equal(new[] { "B", "C", "A" }, Names(parts));
    }

    [Fact]
    public void MoveItem_MovesItemBackwards()
    {
        var parts = MakeParts("A", "B", "C");

        bool moved = ModelCollectionHelper.MoveItem(parts, 2, 0);

        Assert.True(moved);
        Assert.Equal(new[] { "C", "A", "B" }, Names(parts));
    }

    [Fact]
    public void MoveItem_SameIndexIsNoOp()
    {
        var parts = MakeParts("A", "B", "C");

        bool moved = ModelCollectionHelper.MoveItem(parts, 1, 1);

        Assert.False(moved);
        Assert.Equal(new[] { "A", "B", "C" }, Names(parts));
    }

    [Theory]
    [InlineData(-1, 0)]
    [InlineData(0, -1)]
    [InlineData(3, 0)]
    [InlineData(0, 3)]
    public void MoveItem_OutOfRangeIndicesDoNotThrow(int oldIndex, int newIndex)
    {
        var parts = MakeParts("A", "B", "C");

        bool moved = ModelCollectionHelper.MoveItem(parts, oldIndex, newIndex);

        Assert.False(moved);
        Assert.Equal(new[] { "A", "B", "C" }, Names(parts));
    }

    [Fact]
    public void MoveItem_NullListDoesNotThrow()
    {
        Assert.False(ModelCollectionHelper.MoveItem(null, 0, 1));
    }

    [Fact]
    public void MoveItem_EmptyListDoesNotThrow()
    {
        var parts = MakeParts();

        Assert.False(ModelCollectionHelper.MoveItem(parts, 0, 0));
    }

    [Fact]
    public void RemoveItem_RemovesExactItemAndKeepsOrder()
    {
        var parts = MakeParts("A", "B", "C");
        PartModel middle = parts[1];

        bool removed = ModelCollectionHelper.RemoveItem(parts, middle);

        Assert.True(removed);
        Assert.Equal(new[] { "A", "C" }, Names(parts));
    }

    [Fact]
    public void RemoveItem_AudioTracksKeepRelativeOrder()
    {
        var part = new PartModel();
        var first = new AudioModel { Name = "1" };
        var second = new AudioModel { Name = "2" };
        var third = new AudioModel { Name = "3" };
        part.AudioTracks.Add(first);
        part.AudioTracks.Add(second);
        part.AudioTracks.Add(third);

        bool removed = ModelCollectionHelper.RemoveItem(part.AudioTracks, second);

        Assert.True(removed);
        Assert.Equal(new[] { "1", "3" }, part.AudioTracks.Select(a => a.Name!).ToArray());
    }

    [Fact]
    public void RemoveItem_NullItemDoesNotThrow()
    {
        var parts = MakeParts("A");

        Assert.False(ModelCollectionHelper.RemoveItem(parts, null));
        Assert.Single(parts);
    }

    [Fact]
    public void RemoveItem_UnknownItemDoesNotThrow()
    {
        var parts = MakeParts("A");

        Assert.False(ModelCollectionHelper.RemoveItem(parts, new PartModel { Name = "X" }));
        Assert.Single(parts);
    }

    [Fact]
    public void RemoveItem_NullListDoesNotThrow()
    {
        Assert.False(ModelCollectionHelper.RemoveItem(null, new PartModel()));
    }
}
