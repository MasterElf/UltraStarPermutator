using UltraStarPermutator;

namespace UltraStarPermutator.Tests;

/// <summary>
/// Verifies that the order produced by the GUI reorder helper (drag and drop)
/// is what actually gets serialized to and deserialized from the .usp file.
/// </summary>
public class OrderPersistenceTests
{
    private static ProjectModel MakeProject()
    {
        var project = new ProjectModel { Name = "Order" };

        foreach (string partName in new[] { "A", "B", "C" })
        {
            var part = new PartModel { Name = partName };
            foreach (string audioName in new[] { partName + "1", partName + "2", partName + "3" })
            {
                part.AudioTracks.Add(new AudioModel { Name = audioName });
            }
            project.Parts.Add(part);
        }

        return project;
    }

    private static ProjectModel SaveAndReload(ProjectModel project)
    {
        string tempFile = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName() + ".usp");
        try
        {
            StorageHelper.SaveToFile(project, tempFile);
            ProjectModel? loaded = StorageHelper.LoadFromFile(tempFile);
            Assert.NotNull(loaded);
            return loaded;
        }
        finally
        {
            File.Delete(tempFile);
        }
    }

    [Fact]
    public void PartOrderSurvivesSaveAndReload()
    {
        ProjectModel project = MakeProject();

        // Same mutation the drag-and-drop behavior performs
        Assert.True(ModelCollectionHelper.MoveItem(project.Parts, 0, 2)); // A,B,C -> B,C,A
        Assert.Equal(new[] { "B", "C", "A" }, project.Parts.Select(p => p.Name).ToArray());

        ProjectModel loaded = SaveAndReload(project);

        Assert.Equal(new[] { "B", "C", "A" }, loaded.Parts.Select(p => p.Name).ToArray());
    }

    [Fact]
    public void AudioTrackOrderSurvivesSaveAndReload()
    {
        ProjectModel project = MakeProject();
        PartModel part = project.Parts[0];

        Assert.True(ModelCollectionHelper.MoveItem(part.AudioTracks, 2, 0)); // A1,A2,A3 -> A3,A1,A2
        Assert.Equal(new[] { "A3", "A1", "A2" }, part.AudioTracks.Select(a => a.Name).ToArray());

        ProjectModel loaded = SaveAndReload(project);

        Assert.Equal(new[] { "A3", "A1", "A2" }, loaded.Parts[0].AudioTracks.Select(a => a.Name).ToArray());

        // Untouched parts keep their original audio order
        Assert.Equal(new[] { "B1", "B2", "B3" }, loaded.Parts[1].AudioTracks.Select(a => a.Name).ToArray());
    }

    [Fact]
    public void CombinedReorderAndDeleteSurvivesSaveAndReload()
    {
        ProjectModel project = MakeProject();

        Assert.True(ModelCollectionHelper.MoveItem(project.Parts, 2, 0));            // C,A,B
        Assert.True(ModelCollectionHelper.RemoveItem(project.Parts, project.Parts[1])); // C,B
        Assert.True(ModelCollectionHelper.MoveItem(project.Parts[0].AudioTracks, 0, 1)); // C2,C1,C3

        ProjectModel loaded = SaveAndReload(project);

        Assert.Equal(new[] { "C", "B" }, loaded.Parts.Select(p => p.Name).ToArray());
        Assert.Equal(new[] { "C2", "C1", "C3" }, loaded.Parts[0].AudioTracks.Select(a => a.Name).ToArray());
    }
}
