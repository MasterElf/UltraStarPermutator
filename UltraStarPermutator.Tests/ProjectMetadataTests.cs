using System.Text;
using UltraStarPermutator;

namespace UltraStarPermutator.Tests;

/// <summary>
/// Covers the six project-level UltraStar metadata fields: persistence and their
/// application to a generated <see cref="KaraokeTextFileModel"/>.
/// </summary>
public class ProjectMetadataTests
{
    private static ProjectModel MakeProjectWithMetadata()
    {
        return new ProjectModel
        {
            Name = "MetaProject",
            Artist = "Kohl Kitzmiller",
            Language = "English",
            Year = "2023",
            Genre = "Barbershop",
            Creator = "Mats Elfving",
            Edition = "1",
        };
    }

    [Fact]
    public void AllSixMetadataFieldsSurviveSaveAndReload()
    {
        ProjectModel project = MakeProjectWithMetadata();
        string tempFile = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName() + ".usp");
        try
        {
            StorageHelper.SaveToFile(project, tempFile);
            ProjectModel? loaded = StorageHelper.LoadFromFile(tempFile);

            Assert.NotNull(loaded);
            Assert.Equal("Kohl Kitzmiller", loaded!.Artist);
            Assert.Equal("English", loaded.Language);
            Assert.Equal("2023", loaded.Year);
            Assert.Equal("Barbershop", loaded.Genre);
            Assert.Equal("Mats Elfving", loaded.Creator);
            Assert.Equal("1", loaded.Edition);
        }
        finally
        {
            File.Delete(tempFile);
        }
    }

    [Fact]
    public void LoadingOlderProjectWithoutNewMetadataElementsStillWorks()
    {
        // Mimics a .usp file saved before the metadata fields existed: none of the new
        // elements are present.
        string legacyXml = """
            <?xml version="1.0" encoding="utf-8"?>
            <ProjectModel xmlns:xsi="http://www.w3.org/2001/XMLSchema-instance" xmlns:xsd="http://www.w3.org/2001/XMLSchema">
              <Name>LegacyProject</Name>
              <TagetFolder>C:\Legacy</TagetFolder>
              <CreateDuets>false</CreateDuets>
              <SerializedParts />
            </ProjectModel>
            """;

        ProjectModel? loaded = Serializer.Deserialize(Encoding.UTF8.GetBytes(legacyXml));

        Assert.NotNull(loaded);
        Assert.Equal("LegacyProject", loaded!.Name);
        Assert.Null(loaded.Artist);
        Assert.Null(loaded.Language);
        Assert.Null(loaded.Year);
        Assert.Null(loaded.Genre);
        Assert.Null(loaded.Creator);
        Assert.Null(loaded.Edition);
    }

    [Fact]
    public void ConfiguredMetadataIsAddedToGeneratedFile()
    {
        ProjectModel project = MakeProjectWithMetadata();
        var model = new KaraokeTextFileModel("#TITLE:Existing\n: 0 5 1 Hi\nE\n", false);

        ProjectMetadataApplier.Apply(project, model);

        Assert.Equal("Kohl Kitzmiller", model.Tags[Tag.ARTIST]);
        Assert.Equal("English", model.Tags[Tag.LANGUAGE]);
        Assert.Equal("2023", model.Tags[Tag.YEAR]);
        Assert.Equal("Barbershop", model.Tags[Tag.GENRE]);
        Assert.Equal("Mats Elfving", model.Tags[Tag.CREATOR]);
        Assert.Equal("1", model.Tags[Tag.EDITION]);

        // #TITLE is untouched by metadata application.
        Assert.Equal("Existing", model.Tags[Tag.TITLE]);
    }

    [Fact]
    public void ConfiguredMetadataOverwritesTagInheritedFromSourceSong()
    {
        ProjectModel project = MakeProjectWithMetadata();
        var model = new KaraokeTextFileModel(
            "#ARTIST:Original Artist\n#LANGUAGE:Swedish\n: 0 5 1 Hi\nE\n", false);

        ProjectMetadataApplier.Apply(project, model);

        Assert.Equal("Kohl Kitzmiller", model.Tags[Tag.ARTIST]);
        Assert.Equal("English", model.Tags[Tag.LANGUAGE]);
    }

    [Fact]
    public void EmptyProjectMetadataDoesNotOverwriteExistingSourceTag()
    {
        var project = new ProjectModel { Name = "EmptyMeta" }; // all metadata fields left null
        var model = new KaraokeTextFileModel(
            "#ARTIST:Original Artist\n#LANGUAGE:Swedish\n: 0 5 1 Hi\nE\n", false);

        ProjectMetadataApplier.Apply(project, model);

        Assert.Equal("Original Artist", model.Tags[Tag.ARTIST]);
        Assert.Equal("Swedish", model.Tags[Tag.LANGUAGE]);
        Assert.False(model.Tags.ContainsKey(Tag.YEAR));
    }

    [Fact]
    public void WhitespaceOnlyMetadataDoesNotOverwriteExistingSourceTag()
    {
        var project = new ProjectModel { Name = "WhitespaceMeta", Artist = "   " };
        var model = new KaraokeTextFileModel("#ARTIST:Original Artist\n: 0 5 1 Hi\nE\n", false);

        ProjectMetadataApplier.Apply(project, model);

        Assert.Equal("Original Artist", model.Tags[Tag.ARTIST]);
    }

    [Fact]
    public void ExistingTitleBehaviorIsUnchangedByMetadataApplication()
    {
        // #TITLE generation is not covered by ProjectMetadataApplier at all; simulate the
        // title already having been set by the generation code and confirm it survives.
        var project = MakeProjectWithMetadata();
        var model = new KaraokeTextFileModel("", false);
        model.SetTag(Tag.TITLE, "MetaProject - Soprano - Track1");

        ProjectMetadataApplier.Apply(project, model);

        Assert.Equal("MetaProject - Soprano - Track1", model.Tags[Tag.TITLE]);
    }
}
