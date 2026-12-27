using Forja.Domain.Entities;

namespace Forja.Application.Common;

public static class BirthdayHelper
{
    public static int DaysUntilBirthday(DateOnly birthDate, DateOnly today)
    {
        var next = new DateOnly(today.Year, birthDate.Month, Math.Min(birthDate.Day, DateTime.DaysInMonth(today.Year, birthDate.Month)));
        if (next < today)
        {
            var nextYear = today.Year + 1;
            next = new DateOnly(nextYear, birthDate.Month, Math.Min(birthDate.Day, DateTime.DaysInMonth(nextYear, birthDate.Month)));
        }

        return next.DayNumber - today.DayNumber;
    }

    public static bool IsBirthdayToday(DateOnly birthDate, DateOnly today) =>
        birthDate.Month == today.Month && birthDate.Day == today.Day;

    public static bool IsBirthdayInNextDays(DateOnly birthDate, DateOnly today, int days) =>
        DaysUntilBirthday(birthDate, today) is > 0 and var d && d <= days;

    public static bool IsBirthdayInCurrentMonth(DateOnly birthDate, DateOnly today) =>
        birthDate.Month == today.Month;

    public static IEnumerable<Student> FilterBirthdays(
        IEnumerable<Student> students,
        DateOnly today,
        BirthdayWindow window)
    {
        return window switch
        {
            BirthdayWindow.Today => students.Where(s => IsBirthdayToday(s.BirthDate, today)),
            BirthdayWindow.Next7Days => students.Where(s =>
                IsBirthdayToday(s.BirthDate, today) || IsBirthdayInNextDays(s.BirthDate, today, 7)),
            BirthdayWindow.CurrentMonth => students.Where(s => IsBirthdayInCurrentMonth(s.BirthDate, today)),
            _ => students
        };
    }
}

public enum BirthdayWindow
{
    Today,
    Next7Days,
    CurrentMonth
}
