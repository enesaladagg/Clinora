using Clinora.Business.Services;
using Clinora.Entities.Enums;
using Clinora.UI.Common;

namespace Clinora.UI.Modules.Organization;

/// <summary>Who signed in, looked at or changed what. Read only: the log cannot be edited from the program.</summary>
public partial class AuditLogControl : BaseModuleControl
{
    private readonly IAuditService _audit;

    public AuditLogControl(IAuditService audit, ExceptionPresenter presenter)
    {
        _audit = audit;
        InitializeComponent();
        GridHelpers.TranslateCells(gridView);
        Attach(presenter);
        ListToolbar.Attach(layoutControl, gridView, "İşlem Geçmişi");
        dateFrom.DateTime = DateTime.Today.AddDays(-6);
        dateTo.DateTime = DateTime.Today;
        dateFrom.EditValueChanged += (_, _) => Reload();
        dateTo.EditValueChanged += (_, _) => Reload();
        btnRefresh.Click += (_, _) => Reload();
    }

    protected override async Task LoadDataAsync(CancellationToken cancellationToken)
    {
        if (dateFrom.DateTime.Date > dateTo.DateTime.Date)
        {
            gridView.Tag = "Başlangıç tarihi bitişten sonra. Tarihleri düzeltin.";
            gridControl.DataSource = null;
            return;
        }

        gridView.Tag = "Bu tarihlerde kayıtlı işlem yok.";
        var rows = await _audit.ListAsync(
            DateOnly.FromDateTime(dateFrom.DateTime), DateOnly.FromDateTime(dateTo.DateTime), cancellationToken);
        gridControl.DataSource = rows.Select(r => new Line(
            r.At, r.UserName, r.Action, AuditTexts.Subject(r.Subject), r.SubjectName ?? string.Empty,
            AuditTexts.Detail(r.Action, r.Detail))).ToList();
    }

    private sealed record Line(DateTime At, string UserName, AuditAction Action, string Subject, string SubjectName, string Detail);
}
