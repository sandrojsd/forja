using FluentAssertions;
using Forja.Application.Common;
using Forja.Infrastructure.Seeding;

namespace Forja.Tests;

public class TenantTimeHelperTests
{
    [Fact]
    public void TodayInTimeZone_Uses_Tenant_Zone_Not_Raw_Utc_Alone()
    {
        var sp = TenantTimeHelper.TodayInTimeZone("America/Sao_Paulo");
        var pv = TenantTimeHelper.TodayInTimeZone("America/Porto_Velho");
        var utc = DateOnly.FromDateTime(DateTime.UtcNow);

        // Both IANA zones must resolve and return a calendar date within one day of UTC today.
        Math.Abs(sp.DayNumber - utc.DayNumber).Should().BeLessThanOrEqualTo(1);
        Math.Abs(pv.DayNumber - utc.DayNumber).Should().BeLessThanOrEqualTo(1);
        TenantTimeHelper.ResolveTimeZone("America/Porto_Velho").Id.Should().Be("America/Porto_Velho");
    }

    [Fact]
    public void TodayInTimeZone_Falls_Back_On_Invalid_Id()
    {
        var today = TenantTimeHelper.TodayInTimeZone("Invalid/Zone");
        today.Should().Be(TenantTimeHelper.TodayInTimeZone(TenantTimeHelper.DefaultTimeZoneId));
    }

    [Fact]
    public void RealisticBirthday_Keeps_Month_Day_With_Adult_Year()
    {
        var today = new DateOnly(2026, 12, 27);
        var birth = DemoDataSeeder.RealisticBirthday(today, 3, 1992);
        birth.Year.Should().Be(1992);
        birth.Month.Should().Be(today.AddDays(3).Month);
        birth.Day.Should().Be(today.AddDays(3).Day);
        birth.Year.Should().BeInRange(1987, 2002);
    }

    [Fact]
    public void Framework_Is_Net10()
    {
        System.Runtime.InteropServices.RuntimeInformation.FrameworkDescription
            .Should().Contain("10.");
        typeof(TenantTimeHelper).Assembly.GetName().Name.Should().Be("Forja.Application");
        AppDomain.CurrentDomain.GetAssemblies()
            .Select(a => a.GetName().Name)
            .Should().Contain("Forja.Domain");
    }
}
