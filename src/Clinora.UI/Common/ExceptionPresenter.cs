using Clinora.Entities.Exceptions;
using DevExpress.XtraEditors;
using FluentValidation;
using Microsoft.Extensions.Logging;

namespace Clinora.UI.Common;

/// <summary>The single place that turns exceptions into messages. Stack traces are only logged.</summary>
public sealed partial class ExceptionPresenter
{
    private readonly ILogger<ExceptionPresenter> _logger;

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
                var code = Guid.NewGuid().ToString("N")[..8].ToUpperInvariant();
                LogUnexpected(exception, code);
                Show(
                    owner,
                    $"Beklenmeyen bir hata oluştu. Veritabanının çalıştığını kontrol edin.{Environment.NewLine}Hata kodu: {code}",
                    "Hata",
                    MessageBoxIcon.Error);
                return;
        }
    }

    private static void Show(IWin32Window? owner, string message, string caption, MessageBoxIcon icon)
        => XtraMessageBox.Show(owner, message, caption, MessageBoxButtons.OK, icon);

    [LoggerMessage(Level = LogLevel.Error, Message = "Unhandled error {Code}")]
    private partial void LogUnexpected(Exception exception, string code);
}
