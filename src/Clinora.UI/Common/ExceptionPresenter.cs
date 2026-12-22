using System.Data.Common;
using System.Net.Sockets;
using Clinora.Entities.Exceptions;
using DevExpress.XtraEditors;
using FluentValidation;
using Microsoft.Extensions.Logging;

namespace Clinora.UI.Common;

/// <summary>The single place that turns exceptions into messages. Stack traces are only logged.</summary>
public sealed partial class ExceptionPresenter
{
    private readonly ILogger<ExceptionPresenter> _logger;
    private int _open;

    public ExceptionPresenter(ILogger<ExceptionPresenter> logger) => _logger = logger;

    public void Present(Exception exception, IWin32Window? owner = null)
    {
        ArgumentNullException.ThrowIfNull(exception);

        switch (exception)
        {
            case OperationCanceledException:
                return;

            case ValidationException validation:
                var errors = validation.Errors.Select(e => "• " + e.ErrorMessage).Distinct();
                Show(owner, string.Join(Environment.NewLine, errors), "Eksik veya hatalı bilgi", MessageBoxIcon.Warning);
                return;

            case DomainException:
                Show(owner, exception.Message, "İşlem yapılamadı", MessageBoxIcon.Warning);
                return;

            default:
                var code = Log(exception);
                Show(owner, $"{Explain(exception)}{Environment.NewLine}{Environment.NewLine}Hata kodu: {code}", "Beklenmeyen hata", MessageBoxIcon.Error);
                return;
        }
    }

    /// <summary>Writes the technical detail to the log file and returns the code that finds it there.</summary>
    public string Log(Exception exception)
    {
        var code = Guid.NewGuid().ToString("N")[..8].ToUpperInvariant();
        LogUnexpected(exception, code);
        return code;
    }

    /// <summary>Blames the database only when it really could not be reached.</summary>
    internal static string Explain(Exception exception)
    {
        for (var current = exception; current is not null; current = current.InnerException)
        {
            if (current is DbException { IsTransient: true } or SocketException)
            {
                return "Veritabanına ulaşılamadı. Docker Desktop uygulamasının açık olduğunu kontrol edip yeniden deneyin.";
            }
        }

        return "İşlem tamamlanamadı ve ayrıntılar günlük dosyasına kaydedildi. Yeniden deneyin; sorun sürerse hata kodunu yöneticinize iletin.";
    }

    private void Show(IWin32Window? owner, string message, string caption, MessageBoxIcon icon)
    {
        // A screen that fails while painting reports again and again; one box at a time is enough.
        if (Interlocked.Exchange(ref _open, 1) == 1)
        {
            return;
        }

        try
        {
            XtraMessageBox.Show(owner, message, caption, MessageBoxButtons.OK, icon);
        }
        finally
        {
            Volatile.Write(ref _open, 0);
        }
    }

    [LoggerMessage(Level = LogLevel.Error, Message = "Unhandled error {Code}")]
    private partial void LogUnexpected(Exception exception, string code);
}
