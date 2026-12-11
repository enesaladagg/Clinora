using Clinora.Entities.Enums;

namespace Clinora.Entities.Common;

/// <summary>
/// Shared identity data of every human in the system. This type is not a table:
/// each concrete subclass owns its own table.
/// </summary>
public abstract class Person : BaseEntity
{
    private string _firstName = string.Empty;
    private string _lastName = string.Empty;

    public string FirstName
    {
        get => _firstName;
        set
        {
            _firstName = value.Trim();
            RefreshSearchName();
        }
    }

    public string LastName
    {
        get => _lastName;
        set
        {
            _lastName = value.Trim();
            RefreshSearchName();
        }
    }

    /// <summary>Full name upper-cased with Turkish rules and without Turkish letters, for searching.</summary>
    public string SearchName { get; private set; } = string.Empty;

    public string NationalId { get; set; } = string.Empty;

    public DateOnly BirthDate { get; set; }

    public Gender Gender { get; set; }

    public string? Phone { get; set; }

    public string? Email { get; set; }

    public string FullName => $"{FirstName} {LastName}".Trim();

    /// <summary>Turkish role caption shown in the user interface.</summary>
    public abstract string RoleTitle { get; }

    /// <summary>Name as it should appear in lists and headers.</summary>
    public virtual string DisplayName => FullName;

    /// <summary>Calculates the age in completed years on the given date.</summary>
    public int GetAge(DateOnly onDate)
    {
        var age = onDate.Year - BirthDate.Year;
        return BirthDate > onDate.AddYears(-age) ? age - 1 : age;
    }

    private void RefreshSearchName() => SearchName = TurkishText.FoldForSearch(FullName);
}
