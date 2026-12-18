using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace ReceptyOks.Api.DbUtility;

/// <summary>
/// SQL Server <c>datetime2</c> stores no offset, so EF reads values back as <see cref="DateTimeKind.Unspecified"/>
/// and they serialize without "Z". Values are stored as UTC and marked as UTC on read.
/// </summary>
public sealed class UtcDateTimeConverter() : ValueConverter<DateTime, DateTime>(
    v => v.Kind == DateTimeKind.Local ? v.ToUniversalTime() : v,
    v => DateTime.SpecifyKind(v, DateTimeKind.Utc))
{
    public static readonly UtcDateTimeConverter Instance = new();
}
