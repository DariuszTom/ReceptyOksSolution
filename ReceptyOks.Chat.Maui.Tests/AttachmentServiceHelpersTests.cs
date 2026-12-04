using System.IO.Compression;
using System.Text;
using ReceptyOks.Chat.Maui.Services;

namespace ReceptyOks.Chat.Maui.Tests;

[TestFixture]
public class AttachmentServiceHelpersTests
{
    [TestCase("photo.jpg", "image/jpeg")]
    [TestCase("photo.JPEG", "image/jpeg")]
    [TestCase("a.png", "image/png")]
    [TestCase("a.gif", "image/gif")]
    [TestCase("a.webp", "image/webp")]
    [TestCase("a.heic", "image/heic")]
    [TestCase("a.bin", "")]
    [TestCase(null, "")]
    public void InferImageMediaTypeFromName_VariousNames_ReturnsExpected(string? fileName, string expected)
    {
        Assert.That(AttachmentService.InferImageMediaTypeFromName(fileName), Is.EqualTo(expected));
    }

    [TestCase("image/png", null, ".png")]
    [TestCase("application/pdf", null, ".pdf")]
    [TestCase("image/jpeg", null, ".jpg")]
    [TestCase("unknown/type", null, ".jpg")]
    [TestCase("image/png", "scan.PDF", ".pdf")]
    public void GetExtensionForMediaType_VariousInputs_ReturnsExpected(string mediaType, string? originalFileName, string expected)
    {
        Assert.That(AttachmentService.GetExtensionForMediaType(mediaType, originalFileName), Is.EqualTo(expected));
    }

    [Test]
    public void ExtractText_Utf8WithBom_StripsBom()
    {
        var data = Encoding.UTF8.GetPreamble().Concat("hello"u8.ToArray()).ToArray();

        Assert.That(AttachmentService.ExtractText(data, "text/plain"), Is.EqualTo("hello"));
    }

    [Test]
    public void ExtractText_Utf16LittleEndian_DecodesText()
    {
        var data = Encoding.Unicode.GetPreamble().Concat(Encoding.Unicode.GetBytes("zażółć")).ToArray();

        Assert.That(AttachmentService.ExtractText(data, "text/plain"), Is.EqualTo("zażółć"));
    }

    [Test]
    public void ExtractText_Docx_ReturnsParagraphText()
    {
        using var ms = new MemoryStream();
        using (var zip = new ZipArchive(ms, ZipArchiveMode.Create, leaveOpen: true))
        {
            using var writer = new StreamWriter(zip.CreateEntry("word/document.xml").Open());
            writer.Write("""
                <w:document xmlns:w="http://schemas.openxmlformats.org/wordprocessingml/2006/main">
                  <w:body><w:p><w:r><w:t>First</w:t></w:r><w:r><w:t> line</w:t></w:r></w:p><w:p><w:r><w:t>Second</w:t></w:r></w:p></w:body>
                </w:document>
                """);
        }

        var text = AttachmentService.ExtractText(ms.ToArray(), "application/vnd.openxmlformats-officedocument.wordprocessingml.document");

        Assert.That(text, Does.StartWith("First line"));
        Assert.That(text, Does.Contain("Second"));
    }
}
