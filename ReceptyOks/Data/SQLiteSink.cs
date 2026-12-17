using Serilog.Core;
using Serilog.Events;
using SQLite;
using System.Text.Json;

namespace ReceptyOks.Data;

public sealed class SQLiteSink : ILogEventSink, IDisposable
{
    private readonly string _databasePath;
    private readonly object _syncRoot = new();

    // Reused for the lifetime of the sink: opening a SQLite connection per log event is costly
    // and log events are emitted synchronously, often from the UI thread.
    private SQLiteConnection? _connection;

    public SQLiteSink(string databasePath)
    {
        _databasePath = databasePath;
    }

    public void Emit(LogEvent logEvent)
    {
        lock (_syncRoot)
        {
            try
            {
                var db = _connection ??= OpenConnection();

                var logEntry = new LogEntry
                {
                    Timestamp = logEvent.Timestamp.UtcDateTime,
                    Level = logEvent.Level.ToString(),
                    Message = logEvent.RenderMessage(),
                    Exception = logEvent.Exception?.ToString(),
                    Properties = logEvent.Properties.Count > 0
                        ? JsonSerializer.Serialize(logEvent.Properties.ToDictionary(
                            p => p.Key,
                            p => p.Value.ToString()))
                        : null
                };

                db.Insert(logEntry);
            }
            catch
            {
                // Prevent logging errors from crashing the app; reopen on the next event.
                _connection?.Dispose();
                _connection = null;
            }
        }
    }

    public void Dispose()
    {
        lock (_syncRoot)
        {
            _connection?.Dispose();
            _connection = null;
        }
    }

    private SQLiteConnection OpenConnection()
    {
        var connection = new SQLiteConnection(_databasePath);
        try
        {
            connection.EnableWriteAheadLogging();
            connection.CreateTable<LogEntry>();
            return connection;
        }
        catch
        {
            connection.Dispose();
            throw;
        }
    }
}
