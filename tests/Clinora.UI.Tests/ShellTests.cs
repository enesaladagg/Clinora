using System.Net.Sockets;
using Clinora.Entities.Common;
using Clinora.Entities.Enums;
using Clinora.Entities.Security;
using Clinora.UI.Bootstrap;
using Clinora.UI.Common;
using Clinora.UI.Modules.Organization;
using Clinora.UI.Shell;

namespace Clinora.UI.Tests;

/// <summary>Parts of the window layer that can be checked without opening a window.</summary>
public sealed class ShellTests
{
    [Fact]
    public void The_session_locks_only_after_the_whole_idle_time()
    {
        var clock = new ManualTime();
        using var watch = new IdleWatch(TimeSpan.FromMinutes(10), clock);
        clock.Advance(TimeSpan.FromMinutes(9));
        Assert.False(watch.Expired);
        watch.Touch();
        clock.Advance(TimeSpan.FromMinutes(9));
        Assert.False(watch.Expired);
        clock.Advance(TimeSpan.FromMinutes(1));
        Assert.True(watch.Expired);

        using var off = new IdleWatch(TimeSpan.Zero, clock);
        clock.Advance(TimeSpan.FromDays(1));
        Assert.False(off.Expired);
    }

    [Fact]
    public void A_key_press_counts_as_use()
    {
        var clock = new ManualTime();
        using var watch = new IdleWatch(TimeSpan.FromMinutes(10), clock);
        clock.Advance(TimeSpan.FromMinutes(11));
        var key = Message.Create(IntPtr.Zero, 0x0100, 65, IntPtr.Zero);
        Assert.False(watch.PreFilterMessage(ref key));
        Assert.False(watch.Expired);
    }

    [Fact]
    public void Only_a_lost_connection_is_blamed_on_the_database()
    {
        Assert.Contains("Veritabanına", ExceptionPresenter.Explain(new InvalidOperationException("x", new SocketException())));
        Assert.DoesNotContain("Veritabanı", ExceptionPresenter.Explain(new InvalidOperationException("x")));
    }

    [Fact]
    public void Old_log_files_are_removed_and_recent_ones_kept()
    {
        var folder = Directory.CreateTempSubdirectory("clinora-log-").FullName;
        try
        {
            var now = new DateTime(2026, 12, 22, 9, 0, 0, DateTimeKind.Local);
            string Make(string name, int age)
            {
                var file = Path.Combine(folder, name);
                File.WriteAllText(file, "x");
                File.SetLastWriteTime(file, now.AddDays(-age));
                return file;
            }

            var old = Make("clinora-20261101.log", 51);
            var recent = Make("clinora-20261220.log", 2);
            var foreign = Make("baska.txt", 90);
            FileLoggerProvider.RemoveOld(folder, now);
            Assert.False(File.Exists(old));
            Assert.True(File.Exists(recent));
            Assert.True(File.Exists(foreign));
            FileLoggerProvider.RemoveOld(Path.Combine(folder, "yok"), now);
        }
        finally
        {
            Directory.Delete(folder, true);
        }
    }

    [Fact]
    public void Preferences_are_kept_and_a_damaged_file_is_harmless()
    {
        var file = Path.Combine(Path.GetTempPath(), $"clinora-{Guid.NewGuid():N}", "tercihler.json");
        try
        {
            Assert.True(new UserPreferences(file).AutomaticAi);
            new UserPreferences(file).AutomaticAi = false;
            Assert.False(new UserPreferences(file).AutomaticAi);
            File.WriteAllText(file, "{bozuk");
            Assert.True(new UserPreferences(file).AutomaticAi);
        }
        finally
        {
            Directory.Delete(Path.GetDirectoryName(file)!, true);
        }
    }

    [Fact]
    public void Every_logged_record_type_has_a_turkish_name()
    {
        var unnamed = typeof(BaseEntity).Assembly.GetTypes()
            .Where(t => t.IsSubclassOf(typeof(BaseEntity)) && !t.IsAbstract && t != typeof(AuditEntry))
            .Where(t => AuditTexts.Subject(t.Name) == "Kayıt")
            .Select(t => t.Name);
        Assert.Empty(unnamed);
        Assert.Equal("Değişen: adres, diğer alanlar", AuditTexts.Detail(AuditAction.Updated, "Address, UpdatedAt, Bilinmeyen"));
    }

    [Fact]
    public void Every_choice_shown_on_screen_has_a_turkish_caption()
    {
        object[] values =
        [
            .. Enum.GetValues<AuditAction>(), .. Enum.GetValues<AppointmentStatus>(), .. Enum.GetValues<TreatmentStatus>(),
            .. Enum.GetValues<UserRole>(), .. Enum.GetValues<RiskSeverity>(), .. Enum.GetValues<AiAnalysisType>(),
        ];
        Assert.All(values, v => Assert.NotEqual(v.ToString(), Captions.Of(v)));
    }

    private sealed class ManualTime : TimeProvider
    {
        private DateTimeOffset _now = new(2026, 12, 22, 9, 0, 0, TimeSpan.Zero);

        public void Advance(TimeSpan by) => _now += by;

        public override DateTimeOffset GetUtcNow() => _now;
    }
}
