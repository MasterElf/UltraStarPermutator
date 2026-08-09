using System.Text;
using UltraStarPermutator;

namespace UltraStarPermutator.Tests;

/// <summary>
/// Covers content-based media deduplication directly against <see cref="MediaOutputRegistry"/>
/// using small temporary files, so the tests are deterministic and fast.
/// </summary>
public class MediaOutputRegistryTests : IDisposable
{
    private readonly string _root;
    private readonly string _sourceDir;
    private readonly string _targetDir;

    public MediaOutputRegistryTests()
    {
        _root = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
        _sourceDir = Path.Combine(_root, "source");
        _targetDir = Path.Combine(_root, "target");
        Directory.CreateDirectory(_sourceDir);
        Directory.CreateDirectory(_targetDir);
    }

    public void Dispose()
    {
        Directory.Delete(_root, recursive: true);
    }

    private string WriteSourceFile(string fileName, byte[] content)
    {
        string path = Path.Combine(_sourceDir, fileName);
        File.WriteAllBytes(path, content);
        return path;
    }

    private static byte[] Content(string seed) => Encoding.UTF8.GetBytes(seed);

    [Fact]
    public void TwoDifferentSourcePathsWithIdenticalContentProduceOnePhysicalFile()
    {
        string pathA = WriteSourceFile("a.mp3", Content("same-bytes"));
        string pathB = WriteSourceFile("b.mp3", Content("same-bytes"));

        var registry = new MediaOutputRegistry(_targetDir);
        string resultA = registry.AddOrReuseFile(pathA, "a.mp3");
        string resultB = registry.AddOrReuseFile(pathB, "b.mp3");

        Assert.Equal("a.mp3", resultA);
        Assert.Equal(resultA, resultB); // canonical name from the first registration is reused
        Assert.Single(Directory.GetFiles(_targetDir));
    }

    [Fact]
    public void ByteIdenticalFilesWithDifferentBasenamesReuseOneCanonicalFile()
    {
        string pathA = WriteSourceFile("lead.mp3", Content("identical"));
        string pathB = WriteSourceFile("SameRecording.mp3", Content("identical"));

        var registry = new MediaOutputRegistry(_targetDir);
        string resultA = registry.AddOrReuseFile(pathA, "lead.mp3");
        string resultB = registry.AddOrReuseFile(pathB, "SameRecording.mp3");

        Assert.Equal(resultA, resultB);
        Assert.Single(Directory.GetFiles(_targetDir));
    }

    [Fact]
    public void DifferentFilesWithSameBasenameAreBothPreservedUnderDifferentNames()
    {
        string pathA = WriteSourceFile("A_mix.mp3", Content("content-A"));
        string pathB = WriteSourceFile("B_mix.mp3", Content("content-B"));

        var registry = new MediaOutputRegistry(_targetDir);
        string resultA = registry.AddOrReuseFile(pathA, "mix.mp3");
        string resultB = registry.AddOrReuseFile(pathB, "mix.mp3");

        Assert.NotEqual(resultA, resultB);
        Assert.Equal(2, Directory.GetFiles(_targetDir).Length);

        Assert.Equal(Content("content-A"), File.ReadAllBytes(Path.Combine(_targetDir, resultA)));
        Assert.Equal(Content("content-B"), File.ReadAllBytes(Path.Combine(_targetDir, resultB)));
    }

    [Fact]
    public void ExistingTargetFileWithIdenticalContentIsReused()
    {
        File.WriteAllBytes(Path.Combine(_targetDir, "cover.png"), Content("cover-bytes"));
        string sourcePath = WriteSourceFile("cover.png", Content("cover-bytes"));

        var registry = new MediaOutputRegistry(_targetDir);
        string result = registry.AddOrReuseFile(sourcePath, "cover.png");

        Assert.Equal("cover.png", result);
        Assert.Single(Directory.GetFiles(_targetDir));
    }

    [Fact]
    public void ExistingTargetFileWithDifferentContentIsNeverOverwritten()
    {
        byte[] existingBytes = Content("existing-cover");
        File.WriteAllBytes(Path.Combine(_targetDir, "cover.png"), existingBytes);
        string sourcePath = WriteSourceFile("cover.png", Content("new-cover"));

        var registry = new MediaOutputRegistry(_targetDir);
        string result = registry.AddOrReuseFile(sourcePath, "cover.png");

        Assert.NotEqual("cover.png", result);
        Assert.Equal(existingBytes, File.ReadAllBytes(Path.Combine(_targetDir, "cover.png")));
        Assert.Equal(Content("new-cover"), File.ReadAllBytes(Path.Combine(_targetDir, result)));
    }

    [Fact]
    public void SourceFileAlreadyAtDestinationIsReusedWithoutSelfCopyFailure()
    {
        string path = Path.Combine(_targetDir, "already-here.mp3");
        File.WriteAllBytes(path, Content("in-place"));

        var registry = new MediaOutputRegistry(_targetDir);
        string result = registry.AddOrReuseFile(path, "already-here.mp3");

        Assert.Equal("already-here.mp3", result);
        Assert.Equal(Content("in-place"), File.ReadAllBytes(path));
    }

    [Fact]
    public void ByteIdenticalGeneratedBackgroundIsWrittenOnceAndReused()
    {
        byte[] renderedPng = Content("rendered-png-bytes");

        var registry = new MediaOutputRegistry(_targetDir);
        string first = registry.AddOrReuseBytes(renderedPng, "Project - Soprano.png");
        string second = registry.AddOrReuseBytes(renderedPng, "Project - Soprano.png");

        Assert.Equal(first, second);
        Assert.Single(Directory.GetFiles(_targetDir));
    }

    [Fact]
    public void DifferentRenderedBackgroundsAreNotDeduplicatedDespiteSameSourceBackground()
    {
        // Two different overlays (e.g. different part names) rendered from the same source
        // background image produce different final PNG bytes and must not be merged.
        byte[] renderedForSoprano = Content("soprano-overlay-pixels");
        byte[] renderedForAlto = Content("alto-overlay-pixels");

        var registry = new MediaOutputRegistry(_targetDir);
        string sopranoFile = registry.AddOrReuseBytes(renderedForSoprano, "Project - Soprano.png");
        string altoFile = registry.AddOrReuseBytes(renderedForAlto, "Project - Alto.png");

        Assert.NotEqual(sopranoFile, altoFile);
        Assert.Equal(2, Directory.GetFiles(_targetDir).Length);
    }

    [Fact]
    public void RealSourceExtensionIsPreservedForCopiedMedia()
    {
        string sourcePath = WriteSourceFile("audio.wav", Content("wav-bytes"));

        var registry = new MediaOutputRegistry(_targetDir);
        string result = registry.AddOrReuseFile(sourcePath, "audio.wav");

        Assert.EndsWith(".wav", result);
        Assert.True(File.Exists(Path.Combine(_targetDir, result)));
    }

    [Fact]
    public void TwoGeneratedSongsReferencingTheSameAudioSourceProduceOnlyOnePhysicalFile()
    {
        string sourceDir = Path.Combine(_root, "songSources");
        Directory.CreateDirectory(sourceDir);
        string txtPath1 = Path.Combine(sourceDir, "soprano.txt");
        string txtPath2 = Path.Combine(sourceDir, "alto.txt");
        File.WriteAllText(txtPath1, "#TITLE:Placeholder\n#MP3:placeholder.mp3\n#BPM:120\n#GAP:0\n: 0 5 1 Hi\nE\n");
        File.WriteAllText(txtPath2, "#TITLE:Placeholder\n#MP3:placeholder.mp3\n#BPM:120\n#GAP:0\n: 0 5 1 Yo\nE\n");
        string sharedAudio = Path.Combine(sourceDir, "shared.mp3");
        File.WriteAllBytes(sharedAudio, Content("shared-audio"));

        var project = new ProjectModel { Name = "Shared", TagetFolder = _targetDir };
        var part1 = new PartModel { Name = "Soprano", FilePath = txtPath1 };
        part1.AudioTracks.Add(new AudioModel { Name = "Mix", FilePath = sharedAudio });
        var part2 = new PartModel { Name = "Alto", FilePath = txtPath2 };
        part2.AudioTracks.Add(new AudioModel { Name = "Mix", FilePath = sharedAudio });
        project.Parts.Add(part1);
        project.Parts.Add(part2);

        PermutationCreator.Create(project);

        string text1 = File.ReadAllText(Path.Combine(_targetDir, "Shared - Soprano - Mix.txt"));
        string text2 = File.ReadAllText(Path.Combine(_targetDir, "Shared - Alto - Mix.txt"));

        Assert.Contains("#MP3:shared.mp3", text1);
        Assert.Contains("#MP3:shared.mp3", text2);
        Assert.Single(Directory.GetFiles(_targetDir, "*.mp3"));
    }
}
