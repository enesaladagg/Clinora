using Clinora.Entities.Common;
using Clinora.Entities.Enums;
using Clinora.Entities.Exceptions;
using Clinora.Entities.People;
using Clinora.Entities.Scheduling;
using Clinora.Entities.Security;

namespace Clinora.Tests.Domain;

public sealed class DomainRulesTests
{
    private static readonly DateTime Now = new(2026, 12, 7, 9, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void National_id_checksum_is_verified()
    {
        var valid = NationalIdNumber.Complete("100000001");

        Assert.True(NationalIdNumber.IsValid(valid));
        var broken = valid[..10] + (char)('0' + ((valid[10] - '0' + 1) % 10));
        Assert.False(NationalIdNumber.IsValid(broken));
        Assert.False(NationalIdNumber.IsValid("01234567890"));
        Assert.False(NationalIdNumber.IsValid(null));
    }

    [Fact]
    public void Password_hash_is_salted_and_verifiable()
    {
        var first = PasswordHasher.Hash("örnek-parola");
        var second = PasswordHasher.Hash("örnek-parola");

        Assert.NotEqual(first, second);
        Assert.True(PasswordHasher.Verify("örnek-parola", first));
        Assert.False(PasswordHasher.Verify("yanlış", first));
        Assert.False(PasswordHasher.Verify("örnek-parola", "bozuk"));
    }

    [Fact]
    public void Search_names_use_turkish_casing_without_turkish_letters()
    {
        var patient = new Patient { FirstName = " ibrahim ", LastName = "ışık" };

        // Turkish casing first (i -> İ, ı -> I), then the letters are folded so "isik" also matches.
        Assert.Equal("IBRAHIM ISIK", patient.SearchName);
        Assert.Equal(patient.SearchName, TurkishText.FoldForSearch("İbrahim IŞIK"));
        Assert.Equal("Hasta", patient.RoleTitle);
    }

    [Fact]
    public void People_describe_themselves_polymorphically()
    {
        Person[] people =
        [
            new Doctor { Title = "Dr.", FirstName = "Ada", LastName = "Er" },
            new ClinicStaff { Position = StaffPosition.Nurse, FirstName = "Su", LastName = "Ak" },
        ];

        Assert.Equal(["Dr. Ada Er", "Su Ak (Hemşire)"], people.Select(p => p.DisplayName));
    }

    [Fact]
    public void Age_counts_completed_years()
    {
        var patient = new Patient { BirthDate = new DateOnly(2000, 12, 8) };

        Assert.Equal(25, patient.GetAge(new DateOnly(2026, 12, 7)));
        Assert.Equal(26, patient.GetAge(new DateOnly(2026, 12, 8)));
    }

    [Fact]
    public void Appointment_enforces_its_transition_table()
    {
        var appointment = new Appointment(
            Guid.NewGuid(), Guid.NewGuid(), Now, Now.AddMinutes(20), AppointmentType.Consultation);

        Assert.Throws<InvalidStateTransitionException>(appointment.Complete);
        appointment.CheckIn();
        Assert.Throws<InvalidStateTransitionException>(() => appointment.Reschedule(Now, Now.AddHours(1)));
        appointment.Complete();
        Assert.Throws<InvalidStateTransitionException>(() => appointment.Cancel("geç"));
        Assert.Null(appointment.CancellationReason);
    }

    [Fact]
    public void Appointment_rejects_invalid_intervals()
    {
        Assert.Throws<DomainException>(() => new Appointment(
            Guid.NewGuid(), Guid.NewGuid(), Now, Now, AppointmentType.Consultation));
        Assert.Throws<ArgumentException>(() => new Appointment(
            Guid.NewGuid(), Guid.NewGuid(), DateTime.Now, DateTime.Now.AddHours(1), AppointmentType.Consultation));
    }

    [Fact]
    public void Account_locks_after_repeated_failures()
    {
        var account = new UserAccount();
        for (var i = 0; i < UserAccount.MaxFailedLogins; i++)
        {
            account.RegisterFailedLogin(Now);
        }

        Assert.True(account.IsLocked(Now));
        Assert.False(account.IsLocked(Now.Add(UserAccount.LockoutDuration).AddSeconds(1)));
    }
}
