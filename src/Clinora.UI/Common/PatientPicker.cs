using System.ComponentModel;
using Clinora.Business.Dtos;
using Clinora.Business.Services;
using DevExpress.XtraEditors;
using DevExpress.XtraGrid.Views.Grid;

namespace Clinora.UI.Common;

/// <summary>
/// Patient selection for edit dialogs. The first page is loaded at once; when the clinic has more
/// patients than that, what the user types in the search box is also looked up on the server, so
/// no patient is out of reach.
/// </summary>
internal sealed class PatientPicker : IDisposable
{
    private const int FirstPage = 500;
    private const int SearchPage = 50;

    private readonly SearchLookUpEdit _edit;
    private readonly GridView _view;
    private readonly IPatientService _patients;
    private readonly BindingList<PatientListItem> _rows = [];
    private readonly HashSet<Guid> _ids = [];
    private readonly System.Windows.Forms.Timer _delay = new() { Interval = 400 };
    private CancellationTokenSource? _search;
    private string _term = string.Empty;
    private bool _complete;

    public PatientPicker(SearchLookUpEdit edit, GridView view, IPatientService patients, bool showNationalId = false)
    {
        _edit = edit;
        _view = view;
        _patients = patients;

        edit.Properties.DataSource = _rows;
        edit.Properties.ValueMember = nameof(PatientListItem.Id);
        edit.Properties.DisplayMember = nameof(PatientListItem.FullName);
        // Two patients may share a name; the protocol number tells them apart after the choice as well.
        edit.CustomDisplayText += (_, e) =>
        {
            if (e.Value is Guid id && _rows.FirstOrDefault(p => p.Id == id) is { } patient)
            {
                e.DisplayText = $"{patient.FullName}  ·  {patient.ProtocolNumber}";
            }
        };
        view.Columns.Clear();
        view.Columns.AddVisible(nameof(PatientListItem.FullName), "Ad Soyad");
        view.Columns.AddVisible(nameof(PatientListItem.ProtocolNumber), "Protokol");
        if (showNationalId)
        {
            view.Columns.AddVisible(nameof(PatientListItem.NationalId), "T.C. No");
        }

        view.ParseFindPanelText += (_, _) => Queue(view.FindFilterText);
        _delay.Tick += (_, _) =>
        {
            _delay.Stop();
            _ = SearchServerAsync(_term);
        };
    }

    public async Task LoadAsync(CancellationToken cancellationToken)
    {
        var first = await _patients.SearchAsync(null, take: FirstPage, cancellationToken: cancellationToken);
        Add(first);
        _complete = first.Count < FirstPage;
        _edit.Properties.NullText = _complete ? "Seçiniz" : "Seçiniz (aramak için adını yazın)";
    }

    /// <summary>Makes sure a patient chosen elsewhere, for example from the patient list, can be shown.</summary>
    public async Task EnsureAsync(Guid? patientId, CancellationToken cancellationToken)
    {
        if (patientId is not { } id || _ids.Contains(id))
        {
            return;
        }

        var model = await _patients.GetAsync(id, cancellationToken);
        Add(await _patients.SearchAsync(model.ProtocolNumber, take: 1, cancellationToken: cancellationToken));
    }

    private void Queue(string? text)
    {
        var term = text?.Trim() ?? string.Empty;
        if (_complete || term.Length < 2)
        {
            return;
        }

        _term = term;
        _delay.Stop();
        _delay.Start();
    }

    private async Task SearchServerAsync(string term)
    {
        _search?.Cancel();
        using var search = new CancellationTokenSource();
        _search = search;
        try
        {
            Add(await _patients.SearchAsync(term, take: SearchPage, cancellationToken: search.Token));
        }
        catch (OperationCanceledException)
        {
            // A newer query took over.
        }
        catch (Exception)
        {
            // The rows already loaded can still be searched; the next keystroke tries again.
        }
        finally
        {
            if (ReferenceEquals(_search, search))
            {
                _search = null;
            }
        }
    }

    private void Add(IEnumerable<PatientListItem> patients)
    {
        if (_view.GridControl?.IsDisposed == true)
        {
            return;
        }

        foreach (var patient in patients.Where(p => _ids.Add(p.Id)))
        {
            _rows.Add(patient);
        }
    }

    public void Dispose()
    {
        _search?.Cancel();
        _delay.Dispose();
    }
}
