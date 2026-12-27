using FluentAssertions;
using Forja.Application.Common;
using Forja.Domain.Entities;

namespace Forja.Tests;

public class BirthdayHelperTests
{
    [Fact]
    public void Filters_today_next7_and_current_month()
    {
        var today = new DateOnly(2026, 12, 27);
        var students = new List<Student>
        {
            new() { FullName = "Hoje", BirthDate = new DateOnly(1990, 12, 27), WhatsApp = "1" },
            new() { FullName = "Em3Dias", BirthDate = new DateOnly(1991, 12, 30), WhatsApp = "2" },
            new() { FullName = "NoMes", BirthDate = new DateOnly(1992, 12, 10), WhatsApp = "3" },
            new() { FullName = "OutroMes", BirthDate = new DateOnly(1993, 1, 5), WhatsApp = "4" }
        };

        BirthdayHelper.FilterBirthdays(students, today, BirthdayWindow.Today)
            .Select(s => s.FullName).Should().BeEquivalentTo("Hoje");

        BirthdayHelper.FilterBirthdays(students, today, BirthdayWindow.Next7Days)
            .Select(s => s.FullName).Should().BeEquivalentTo("Hoje", "Em3Dias");

        BirthdayHelper.FilterBirthdays(students, today, BirthdayWindow.CurrentMonth)
            .Select(s => s.FullName).Should().BeEquivalentTo("Hoje", "Em3Dias", "NoMes");
    }

    [Fact]
    public void DaysUntilBirthday_handles_next_year_rollover()
    {
        var today = new DateOnly(2026, 12, 30);
        BirthdayHelper.DaysUntilBirthday(new DateOnly(1990, 1, 2), today).Should().Be(3);
        BirthdayHelper.DaysUntilBirthday(new DateOnly(1990, 12, 30), today).Should().Be(0);
    }
}
