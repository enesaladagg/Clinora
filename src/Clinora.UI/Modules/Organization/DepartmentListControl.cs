using Clinora.Business.Dtos;
using Clinora.Business.Services;
using Clinora.UI.Common;
using DevExpress.XtraGrid.Views.Base;

namespace Clinora.UI.Modules.Organization;

public partial class DepartmentListControl : BaseModuleControl
{
    private readonly IDepartmentService _departments;
    private readonly IDialogFactory _dialogs;

    public DepartmentListControl(IDepartmentService departments, IDialogFactory dialogs, ExceptionPresenter presenter)
    {
        _departments = departments;
        _dialogs = dialogs;
        InitializeComponent();
        GridHelpers.ShowEmptyText(gridView);
        Attach(presenter);
        ListToolbar.Attach(layoutControl, gridView, "Bölümler");
        GridHelpers.ShowAsPill(colgridViewSupportsMultiSession, "Seanslı", "Tek muayene");

        btnNew.Click += (_, _) => Edit(null);
        btnEdit.Click += (_, _) => EditFocused();
        btnDelete.Click += OnDelete;
        btnRefresh.Click += (_, _) => Reload();
        gridView.DoubleClick += (_, _) => EditFocused();
        gridView.CustomDrawCell += OnDrawCell;
    }

    private void EditFocused()
    {
        if (gridView.Focused<DepartmentDto>() is { } department)
        {
            Edit(department);
        }
    }

    protected override async Task LoadDataAsync(CancellationToken cancellationToken)
        => gridControl.DataSource = (await _departments.ListAsync(cancellationToken)).ToList();

    private void Edit(DepartmentDto? department)
    {
        using var form = _dialogs.Create<DepartmentEditForm>(ToModel(department));
        if (form.ShowDialog(FindForm()) == DialogResult.OK)
        {
            Reload();
        }
    }

    private static DepartmentEditModel ToModel(DepartmentDto? department) => department is null
        ? new DepartmentEditModel { ColorArgb = Color.SteelBlue.ToArgb() }
        : new DepartmentEditModel
        {
            Id = department.Id,
            Code = department.Code,
            Name = department.Name,
            SupportsMultiSession = department.SupportsMultiSession,
            DefaultAppointmentMinutes = department.DefaultAppointmentMinutes,
            ColorArgb = department.ColorArgb,
            Version = department.Version,
        };

    private void OnDelete(object? sender, EventArgs e)
    {
        if (gridView.Focused<DepartmentDto>() is { } department
            && GridHelpers.Confirm(this, $"{department.Name} bölümü silinsin mi?"))
        {
            Execute(async cancellationToken =>
            {
                await _departments.DeleteAsync(department.Id, cancellationToken);
                await LoadDataAsync(cancellationToken);
            });
        }
    }

    private void OnDrawCell(object sender, RowCellCustomDrawEventArgs e)
    {
        if (e.Column.FieldName == nameof(DepartmentDto.ColorArgb) && e.CellValue is int argb)
        {
            var size = LogicalToDeviceUnits(20);
            e.Cache.FillRectangle(e.Appearance.GetBackBrush(e.Cache), e.Bounds);
            BadgePainter.Fill(
                e.Cache,
                new Rectangle(e.Bounds.X + LogicalToDeviceUnits(8), e.Bounds.Y + (e.Bounds.Height - size) / 2, size, size),
                LogicalToDeviceUnits(5), Color.FromArgb(argb));
            e.Handled = true;
        }
    }
}
