using System.Globalization;
using System.Text;

namespace Forja.Application.Common;

public static class WhatsAppHelper
{
    public static string NormalizeBrazilPhone(string phone)
    {
        var digits = new string(phone.Where(char.IsDigit).ToArray());
        if (digits.StartsWith("55") && digits.Length >= 12)
        {
            return digits;
        }

        return "55" + digits.TrimStart('0');
    }

    public static string BuildBirthdayUrl(string phone, string studentName, string trainerName)
    {
        var message =
            $"Olá {studentName}! 🎂 Feliz aniversário! Desejo um dia incrível e muitos treinos de sucesso. Com carinho, {trainerName}.";
        return BuildUrl(phone, message);
    }

    public static string BuildBillingReminderUrl(
        string phone,
        string studentName,
        string trainerName,
        decimal amount,
        int month,
        int year)
    {
        var monthName = CultureInfo.GetCultureInfo("pt-BR").DateTimeFormat.GetMonthName(month);
        var amountText = amount.ToString("C", CultureInfo.GetCultureInfo("pt-BR"));
        var message =
            $"Olá {studentName}! Passando para lembrar da mensalidade de {monthName}/{year} no valor de {amountText}. Qualquer dúvida, estou à disposição. Abraço, {trainerName}.";
        return BuildUrl(phone, message);
    }

    public static string BuildUrl(string phone, string message)
    {
        var normalized = NormalizeBrazilPhone(phone);
        var encoded = Uri.EscapeDataString(message);
        return $"https://wa.me/{normalized}?text={encoded}";
    }
}
