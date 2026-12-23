using Clinora.Business.Security;
using Clinora.Business.Services;
using Clinora.UI.Common;

namespace Clinora.UI.Modules.Treatments;

/// <summary>Everything that was asked for outside the consulting room: laboratory and imaging, one tab each.</summary>
public partial class ExaminationsModule : BaseModuleControl
{
    private bool _opened;

    public ExaminationsModule(
        ILabService laboratory,
        IImagingService imaging,
        IUserSessionContext session,
        IDialogFactory dialogs,
        ExceptionPresenter presenter)
    {
        InitializeComponent();
        Attach(presenter);
        pageLaboratory.Controls.Add(new LabListControl(laboratory, session, dialogs, presenter) { Dock = DockStyle.Fill });
        pageImaging.Controls.Add(new ImagingListControl(imaging, session, dialogs, presenter) { Dock = DockStyle.Fill });
        // A list loads itself when its tab is opened for the first time.
        tabs.SelectedPageChanged += (_, _) => Shown?.RefreshIfStale();
    }

    private BaseModuleControl? Shown => tabs.SelectedTabPage?.Controls.OfType<BaseModuleControl>().FirstOrDefault();

    protected override Task LoadDataAsync(CancellationToken cancellationToken)
    {
        if (_opened)
        {
            Shown?.RefreshNow();
        }

        _opened = true;
        return Task.CompletedTask;
    }
}
