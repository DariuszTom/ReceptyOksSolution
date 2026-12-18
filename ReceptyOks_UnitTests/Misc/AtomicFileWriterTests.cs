using ReceptyOks.Shared.Misc;
using System.Text;

namespace ReceptyOks_UnitTests.Misc;

[TestFixture]
public class AtomicFileWriterTests
{
    private string _directory = null!;
    private AtomicFileWriter _writer = null!;

    [SetUp]
    public void SetUp()
    {
        _directory = Path.Combine(Path.GetTempPath(), "AtomicFileWriterTests_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_directory);
        _writer = new AtomicFileWriter();
    }

    [TearDown]
    public void TearDown() => Directory.Delete(_directory, recursive: true);

    private string[] TempFiles() => Directory.GetFiles(_directory, "*.tmp");

    [Test]
    public async Task WriteAllBytesAsync_TargetExists_ReplacesContentAndLeavesNoTempFile()
    {
        var path = Path.Combine(_directory, "data.json");
        await File.WriteAllTextAsync(path, "old");

        await _writer.WriteAllBytesAsync(path, Encoding.UTF8.GetBytes("new"), CancellationToken.None);

        Assert.That(await File.ReadAllTextAsync(path), Is.EqualTo("new"));
        Assert.That(TempFiles(), Is.Empty);
    }

    [Test]
    public void WriteAllBytes_UnrelatedTmpFileNextToTarget_IsLeftUntouched()
    {
        var path = Path.Combine(_directory, "data.json");
        var unrelated = path + ".tmp";
        File.WriteAllText(unrelated, "keep me");

        _writer.WriteAllBytes(path, [1, 2, 3]);

        Assert.That(File.ReadAllBytes(path), Is.EqualTo(new byte[] { 1, 2, 3 }));
        Assert.That(File.ReadAllText(unrelated), Is.EqualTo("keep me"));
    }

    [Test]
    public void WriteAllBytes_MoveIntoPlaceFails_DeletesTempFile()
    {
        // A directory at the target path makes the final move/replace fail after the temp file is written.
        var path = Path.Combine(_directory, "target");
        Directory.CreateDirectory(path);

        Assert.That(() => _writer.WriteAllBytes(path, [1]),
            Throws.InstanceOf<IOException>().Or.InstanceOf<UnauthorizedAccessException>());
        Assert.That(TempFiles(), Is.Empty);
    }

    [Test]
    public void WriteAllText_NullEncoding_ThrowsArgumentNullException()
    {
        var path = Path.Combine(_directory, "data.txt");

        Assert.That(() => _writer.WriteAllText(path, "x", null!),
            Throws.ArgumentNullException.With.Property(nameof(ArgumentNullException.ParamName)).EqualTo("encoding"));
        Assert.That(File.Exists(path), Is.False);
    }
}
