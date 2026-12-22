using System.IO;
using System.Text.Json;

namespace Clinora.UI.Bootstrap;

/// <summary>Choices of this Windows user that are not clinic data. Kept in a small local file.</summary>
public sealed class UserPreferences
{
    private static readonly string DefaultFile = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Clinora", "tercihler.json");

    private readonly string _file;
    private Values _values;

    public UserPreferences()
        : this(DefaultFile)
    {
    }

    public UserPreferences(string file)
    {
        _file = file;
        _values = Read(file);
    }

    /// <summary>Whether a note may be analysed while it is typed, without a click by the doctor.</summary>
    public bool AutomaticAi
    {
        get => _values.AutomaticAi;
        set
        {
            _values = _values with { AutomaticAi = value };
            Write();
        }
    }

    private static Values Read(string file)
    {
        try
        {
            return File.Exists(file)
                ? JsonSerializer.Deserialize<Values>(File.ReadAllText(file)) ?? new Values()
                : new Values();
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or JsonException)
        {
            // A damaged file only costs the preferences, not the start of the application.
            return new Values();
        }
    }

    private void Write()
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(_file)!);
            File.WriteAllText(_file, JsonSerializer.Serialize(_values));
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            // The choice still holds until the application closes.
        }
    }

    private sealed record Values(bool AutomaticAi = true);
}
