using System.Net.Mime;
using System.Text;
using ReceptyOks.Chat.Maui.Abstractions;

namespace ReceptyOks.Chat.Maui.Services;

/// <summary>
/// Handles picking (from gallery / camera / file system) and persisting chat attachments.
/// Supported types: images (JPEG, PNG, GIF, WebP, HEIC), PDF documents and text-based documents.
/// Files are copied to <see cref="FileSystem.AppDataDirectory"/> so they survive across sessions
/// and can be referenced by saved conversations.
/// </summary>
public sealed class AttachmentService : IChatAttachmentProvider
{
    /// <summary>Image size hard limit (~5 MB, matches common LLM provider limits).</summary>
    private const long MaxImageBytes = 5 * 1024 * 1024;

    /// <summary>PDF size limit (~10 MB).</summary>
    private const long MaxPdfBytes = 10 * 1024 * 1024;

    /// <summary>Text document size limit (~2 MB of source bytes).</summary>
    private const long MaxTextDocumentBytes = 2 * 1024 * 1024;

    /// <summary>Character cap for extracted text inlined in the prompt.</summary>
    private const int MaxTextCharacters = 200_000;

    private const int PhotoMaxDimension = 1280;
    private const int PhotoCompressionQuality = 75;

    private const string AttachmentsFolderName = "chat-attachments";

    private const string DocxMediaType = "application/vnd.openxmlformats-officedocument.wordprocessingml.document";

    private static readonly HashSet<string> AllowedImageMediaTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        MediaTypeNames.Image.Jpeg,
        MediaTypeNames.Image.Png,
        MediaTypeNames.Image.Gif,
        MediaTypeNames.Image.Webp,
        "image/heic",
    };

    /// <summary>
    /// Extension → MIME map for text-based documents whose content is inlined in the prompt.
    /// </summary>
    private static readonly Dictionary<string, string> TextDocumentMediaTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        [".txt"] = MediaTypeNames.Text.Plain,
        [".md"] = MediaTypeNames.Text.Markdown,
        [".markdown"] = MediaTypeNames.Text.Markdown,
        [".csv"] = MediaTypeNames.Text.Csv,
        [".tsv"] = "text/tab-separated-values",
        [".json"] = MediaTypeNames.Application.Json,
        [".xml"] = MediaTypeNames.Application.Xml,
        [".html"] = MediaTypeNames.Text.Html,
        [".htm"] = MediaTypeNames.Text.Html,
        [".log"] = MediaTypeNames.Text.Plain,
        [".ini"] = MediaTypeNames.Text.Plain,
        [".yaml"] = "text/yaml",
        [".yml"] = "text/yaml",
        [".docx"] = DocxMediaType,
    };

    private readonly ILogger<AttachmentService> _logger;
    private readonly ChatViewOptions _options;

    private ChatStrings _strings => _options.Strings;

    public AttachmentService(ILogger<AttachmentService> logger, ChatViewOptions? options = null)
    {
        ArgumentNullException.ThrowIfNull(logger);
        _logger = logger;
        _options = options ?? new ChatViewOptions();
    }

    /// <summary>
    /// Prompts the user to pick an image from the gallery.
    /// </summary>
    public Task<ChatAttachment?> PickImageAsync(CancellationToken cancellationToken = default)
        => PickImageInternalAsync(useCamera: false, cancellationToken);

    /// <summary>
    /// Prompts the user to capture a photo with the device camera.
    /// </summary>
    public Task<ChatAttachment?> CapturePhotoAsync(CancellationToken cancellationToken = default)
        => PickImageInternalAsync(useCamera: true, cancellationToken);

    /// <summary>
    /// Prompts the user to pick a PDF document.
    /// </summary>
    public async Task<ChatAttachment?> PickPdfAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            var options = new PickOptions
            {
                PickerTitle = _strings.PickPdfTitle,
                FileTypes = new FilePickerFileType(new Dictionary<DevicePlatform, IEnumerable<string>>
                {
                    { DevicePlatform.Android, new[] { MediaTypeNames.Application.Pdf } },
                    { DevicePlatform.iOS,     new[] { "com.adobe.pdf" } },
                    { DevicePlatform.WinUI,   new[] { ".pdf" } },
                    { DevicePlatform.MacCatalyst, new[] { "pdf" } },
                }),
            };

            var result = await FilePicker.Default.PickAsync(options).ConfigureAwait(false);
            if (result is null)
            {
                _logger.LogInformation("PDF picker returned null (user cancelled)");
                return null;
            }

            // Validate by file extension because FileResult.ContentType is inconsistent
            // across platforms (empty on Windows, extension on some, MIME on others).
            var extension = Path.GetExtension(result.FileName);
            if (!string.Equals(extension, ".pdf", StringComparison.OrdinalIgnoreCase))
            {
                _logger.LogWarning("User selected non-PDF file: {FileName} (ContentType={ContentType})",
                    result.FileName, result.ContentType);
                return null;
            }

            using var stream = await result.OpenReadAsync().ConfigureAwait(false);
            return await PersistAsync(stream, MediaTypeNames.Application.Pdf, result.FileName, cancellationToken).ConfigureAwait(false);
        }
        catch (PermissionException ex)
        {
            _logger.LogWarning(ex, "Permission denied when picking PDF");
            return null;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to pick PDF attachment");
            return null;
        }
    }

    /// <summary>
    /// Prompts the user to pick a text-based document (TXT, MD, CSV, JSON, XML, HTML, DOCX, ...).
    /// The document content is extracted as UTF-8 text and inlined in the prompt.
    /// </summary>
    public async Task<ChatAttachment?> PickDocumentAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            var options = new PickOptions
            {
                PickerTitle = _strings.PickDocumentTitle,
                FileTypes = new FilePickerFileType(new Dictionary<DevicePlatform, IEnumerable<string>>
                {
                    { DevicePlatform.Android, new[]
                        {
                            MediaTypeNames.Text.Plain, MediaTypeNames.Text.Markdown, MediaTypeNames.Text.Csv, MediaTypeNames.Text.Html,
                            MediaTypeNames.Application.Json, MediaTypeNames.Application.Xml,
                            DocxMediaType,
                        }
                    },
                    { DevicePlatform.iOS, new[]
                        {
                            "public.plain-text", "public.text", "public.comma-separated-values-text",
                            "public.html", "public.json", "public.xml",
                            "org.openxmlformats.wordprocessingml.document",
                        }
                    },
                    { DevicePlatform.WinUI, new[]
                        {
                            ".txt", ".md", ".markdown", ".csv", ".tsv", ".json", ".xml",
                            ".html", ".htm", ".log", ".ini", ".yaml", ".yml", ".docx",
                        }
                    },
                    { DevicePlatform.MacCatalyst, new[]
                        {
                            "txt", "md", "csv", "json", "xml", "html", "docx",
                        }
                    },
                }),
            };

            var result = await FilePicker.Default.PickAsync(options).ConfigureAwait(false);
            if (result is null)
            {
                _logger.LogInformation("Document picker returned null (user cancelled)");
                return null;
            }

            var extension = Path.GetExtension(result.FileName);
            if (!TextDocumentMediaTypes.TryGetValue(extension, out var mediaType))
            {
                _logger.LogWarning("Unsupported document extension: {Extension} ({FileName})",
                    extension, result.FileName);
                return null;
            }

            using var stream = await result.OpenReadAsync().ConfigureAwait(false);
            return await PersistTextDocumentAsync(stream, mediaType, result.FileName, cancellationToken)
                .ConfigureAwait(false);
        }
        catch (PermissionException ex)
        {
            _logger.LogWarning(ex, "Permission denied when picking document");
            return null;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to pick document attachment");
            return null;
        }
    }

    /// <summary>
    /// Rematerializes raw attachment bytes (e.g. reconstructed from a saved conversation) back
    /// onto disk under <see cref="FileSystem.AppDataDirectory"/> so it can be shown as a thumbnail.
    /// The file name is derived from a SHA-256 content hash so that repeated calls with the same
    /// bytes reuse the existing file instead of duplicating it.
    /// </summary>
    public async Task<ChatAttachment?> MaterializeAsync(
        byte[] data,
        string mediaType,
        string? originalFileName = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(data);
        if (data.Length == 0 || string.IsNullOrWhiteSpace(mediaType))
        {
            return null;
        }

        var folder = Path.Combine(FileSystem.AppDataDirectory, AttachmentsFolderName);
        Directory.CreateDirectory(folder);

        var extension = GetExtensionForMediaType(mediaType, originalFileName);
        var hash = Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(data)).ToLowerInvariant();
        var storedFileName = $"{hash}{extension}";
        var storedPath = Path.Combine(folder, storedFileName);

        if (File.Exists(storedPath) && new FileInfo(storedPath).Length == data.Length)
        {
            _logger.LogDebug("Reusing existing materialized attachment: {Path}", storedPath);
        }
        else
        {
            await File.WriteAllBytesAsync(storedPath, data, cancellationToken).ConfigureAwait(false);
            _logger.LogInformation("Materialized attachment from history: {Path} ({Size} bytes, {MediaType})",
                storedPath, data.Length, mediaType);
        }

        return new ChatAttachment(storedPath, mediaType, originalFileName ?? storedFileName, data);
    }

    /// <summary>
    /// Removes files from the attachments folder whose path is not present in <paramref name="keepFilePaths"/>.
    /// Best-effort — failures for individual files are logged and swallowed.
    /// </summary>
    public void CleanupOrphanAttachments(IEnumerable<string> keepFilePaths)
    {
        ArgumentNullException.ThrowIfNull(keepFilePaths);

        var folder = Path.Combine(FileSystem.AppDataDirectory, AttachmentsFolderName);
        if (!Directory.Exists(folder)) return;

        var keep = new HashSet<string>(
            keepFilePaths.Where(p => !string.IsNullOrWhiteSpace(p))!,
            StringComparer.OrdinalIgnoreCase);

        foreach (var file in Directory.EnumerateFiles(folder))
        {
            if (keep.Contains(file)) continue;

            try
            {
                File.Delete(file);
                _logger.LogDebug("Deleted orphan attachment {Path}", file);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Failed to delete orphan attachment {Path}", file);
            }
        }
    }

    /// <summary>
    /// Deletes a persisted attachment file from disk. Missing files are ignored.
    /// </summary>
    public void DeleteAttachment(string? filePath)
    {  
        if (string.IsNullOrWhiteSpace(filePath)) return;

        try
        {
            if (File.Exists(filePath))
            {
                File.Delete(filePath);
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to delete attachment {Path}", filePath);
        }
    }

    private static MediaPickerOptions CreatePhotoOptions(string title) => new()
    {
        Title = title,
        MaximumWidth = PhotoMaxDimension,
        MaximumHeight = PhotoMaxDimension,
        CompressionQuality = PhotoCompressionQuality,
        RotateImage = true,
        SelectionLimit = 1,
    };

    private async Task<ChatAttachment?> PickImageInternalAsync(bool useCamera, CancellationToken cancellationToken)
    {
        try
        {
            if (useCamera && !MediaPicker.Default.IsCaptureSupported)
            {
                _logger.LogWarning("Photo capture is not supported on this device");
                return null;
            }

            FileResult? result;
            if (useCamera)
            {
                result = await MediaPicker.Default.CapturePhotoAsync(
                    CreatePhotoOptions(_strings.TakePhotoTitle)).ConfigureAwait(false);
            }
            else
            {
                var photos = await MediaPicker.Default.PickPhotosAsync(
                    CreatePhotoOptions(_strings.PickPhotoTitle)).ConfigureAwait(false);
                result = photos?.FirstOrDefault();
            }

            if (result is null) return null;

            // FileResult.ContentType is inconsistent across platforms (empty on Windows,
            // extension on some, MIME on others). Trust the file extension first.
            var mediaType = InferImageMediaTypeFromName(result.FileName);
            if (!AllowedImageMediaTypes.Contains(mediaType) &&
                !string.IsNullOrWhiteSpace(result.ContentType) &&
                AllowedImageMediaTypes.Contains(result.ContentType))
            {
                mediaType = result.ContentType;
            }

            if (!AllowedImageMediaTypes.Contains(mediaType))
            {
                _logger.LogWarning("Unsupported image media type: {MediaType} ({FileName})",
                    mediaType, result.FileName);
                return null;
            }

            using var stream = await result.OpenReadAsync().ConfigureAwait(false);
            return await PersistAsync(stream, mediaType, result.FileName, cancellationToken).ConfigureAwait(false);
        }
        catch (PermissionException ex)
        {
            _logger.LogWarning(ex, "Permission denied when picking image");
            return null;
        }
        catch (FeatureNotSupportedException ex)
        {
            _logger.LogWarning(ex, "Media picker feature not supported");
            return null;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to pick image attachment");
            return null;
        }
    }

    private async Task<ChatAttachment?> PersistAsync(
        Stream source,
        string mediaType,
        string originalFileName,
        CancellationToken cancellationToken)
    {
        var isPdf = mediaType.Equals(MediaTypeNames.Application.Pdf, StringComparison.OrdinalIgnoreCase);
        var maxBytes = isPdf ? MaxPdfBytes : MaxImageBytes;

        // Read into memory so we can validate size and reuse for both disk and byte[] output.
        using var buffer = new MemoryStream();
        await source.CopyToAsync(buffer, cancellationToken).ConfigureAwait(false);

        if (buffer.Length == 0)
        {
            _logger.LogWarning("Selected attachment is empty");
            return null;
        }

        if (buffer.Length > maxBytes)
        {
            _logger.LogWarning("Attachment exceeds size limit: {Size} bytes (max {Max})", buffer.Length, maxBytes);
            return null;
        }

        var folder = Path.Combine(FileSystem.AppDataDirectory, AttachmentsFolderName);
        Directory.CreateDirectory(folder);

        var extension = GetExtensionForMediaType(mediaType, originalFileName);
        var storedFileName = $"{Guid.NewGuid():N}{extension}";
        var storedPath = Path.Combine(folder, storedFileName);

        buffer.Position = 0;
        await using (var fileStream = File.Create(storedPath))
        {
            await buffer.CopyToAsync(fileStream, cancellationToken).ConfigureAwait(false);
        }

        var data = buffer.ToArray();

        _logger.LogInformation("Persisted chat attachment {Path} ({Size} bytes, {MediaType})",
            storedPath, data.Length, mediaType);

        return new ChatAttachment(storedPath, mediaType, originalFileName ?? storedFileName, data);
    }

    private async Task<ChatAttachment?> PersistTextDocumentAsync(
        Stream source,
        string mediaType,
        string originalFileName,
        CancellationToken cancellationToken)
    {
        using var buffer = new MemoryStream();
        await source.CopyToAsync(buffer, cancellationToken).ConfigureAwait(false);

        if (buffer.Length == 0)
        {
            _logger.LogWarning("Selected document is empty");
            return null;
        }

        if (buffer.Length > MaxTextDocumentBytes)
        {
            _logger.LogWarning("Document exceeds size limit: {Size} bytes (max {Max})",
                buffer.Length, MaxTextDocumentBytes);
            return null;
        }

        var data = buffer.ToArray();

        string? extractedText;
        try
        {
            extractedText = ExtractText(data, mediaType);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to extract text from document {FileName}", originalFileName);
            return null;
        }

        if (string.IsNullOrWhiteSpace(extractedText))
        {
            _logger.LogWarning("No readable text extracted from document {FileName}", originalFileName);
            return null;
        }

        if (extractedText.Length > MaxTextCharacters)
        {
            _logger.LogInformation("Truncating document text from {Length} to {Max} characters",
                extractedText.Length, MaxTextCharacters);
            extractedText = extractedText[..MaxTextCharacters] + "\n\n" + _strings.TextTruncatedMarker;
        }

        var folder = Path.Combine(FileSystem.AppDataDirectory, AttachmentsFolderName);
        Directory.CreateDirectory(folder);

        var extension = Path.GetExtension(originalFileName);
        if (string.IsNullOrEmpty(extension))
        {
            extension = ".txt";
        }

        var storedFileName = $"{Guid.NewGuid():N}{extension}";
        var storedPath = Path.Combine(folder, storedFileName);

        await File.WriteAllBytesAsync(storedPath, data, cancellationToken).ConfigureAwait(false);

        _logger.LogInformation("Persisted text document {Path} ({Size} bytes, {MediaType}, {Chars} chars extracted)",
            storedPath, data.Length, mediaType, extractedText.Length);

        return new ChatAttachment(storedPath, mediaType, originalFileName ?? storedFileName, data, extractedText);
    }

    internal static string ExtractText(byte[] data, string mediaType)
    {
        // DOCX = zipped OpenXML; word/document.xml holds the body text.
        if (string.Equals(mediaType, DocxMediaType, StringComparison.OrdinalIgnoreCase))
        {
            return ExtractDocxText(data);
        }

        // Plain-text formats: decode as UTF-8 with BOM detection.
        return DecodeText(data);
    }

    private static string DecodeText(byte[] data)
    {
        // BOM detection (UTF-8 / UTF-16 LE / UTF-16 BE).
        if (data.Length >= 3 && data[0] == 0xEF && data[1] == 0xBB && data[2] == 0xBF)
        {
            return Encoding.UTF8.GetString(data, 3, data.Length - 3);
        }
        if (data.Length >= 2 && data[0] == 0xFF && data[1] == 0xFE)
        {
            return Encoding.Unicode.GetString(data, 2, data.Length - 2);
        }
        if (data.Length >= 2 && data[0] == 0xFE && data[1] == 0xFF)
        {
            return Encoding.BigEndianUnicode.GetString(data, 2, data.Length - 2);
        }

        return Encoding.UTF8.GetString(data);
    }

    private static string ExtractDocxText(byte[] data)
    {
        using var ms = new MemoryStream(data, writable: false);
        using var archive = new System.IO.Compression.ZipArchive(ms, System.IO.Compression.ZipArchiveMode.Read);

        var documentEntry = archive.GetEntry("word/document.xml");
        if (documentEntry is null)
        {
            return string.Empty;
        }

        using var entryStream = documentEntry.Open();
        var xdoc = System.Xml.Linq.XDocument.Load(entryStream);
        System.Xml.Linq.XNamespace w =
            "http://schemas.openxmlformats.org/wordprocessingml/2006/main";

        var builder = new StringBuilder();
        foreach (var paragraph in xdoc.Descendants(w + "p"))
        {
            foreach (var text in paragraph.Descendants(w + "t"))
            {
                builder.Append(text.Value);
            }
            builder.AppendLine();
        }

        return builder.ToString();
    }

    internal static string InferImageMediaTypeFromName(string? fileName)
    {
        if (string.IsNullOrWhiteSpace(fileName))
        {
            return string.Empty;
        }

        var ext = Path.GetExtension(fileName).ToLowerInvariant();
        return ext switch
        {
            ".jpg" or ".jpeg" => MediaTypeNames.Image.Jpeg,
            ".png" => MediaTypeNames.Image.Png,
            ".gif" => MediaTypeNames.Image.Gif,
            ".webp" => MediaTypeNames.Image.Webp,
            ".heic" or ".heif" => "image/heic",
            _ => string.Empty,
        };
    }

    internal static string GetExtensionForMediaType(string mediaType, string? originalFileName)
    {
        if (!string.IsNullOrWhiteSpace(originalFileName))
        {
            var ext = Path.GetExtension(originalFileName);
            if (!string.IsNullOrEmpty(ext))
            {
                return ext.ToLowerInvariant();
            }
        }

        return mediaType.ToLowerInvariant() switch
        {
            MediaTypeNames.Image.Png => ".png",
            MediaTypeNames.Image.Gif => ".gif",
            MediaTypeNames.Image.Webp => ".webp",
            "image/heic" => ".heic",
            MediaTypeNames.Application.Pdf => ".pdf",
            _ => ".jpg",
        };
    }
}
