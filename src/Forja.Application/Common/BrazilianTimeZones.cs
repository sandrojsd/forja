using Forja.Application.DTOs;

namespace Forja.Application.Common;

public static class BrazilianTimeZones
{
    public static readonly IReadOnlyList<TimeZoneOptionDto> Options =
    [
        new("America/Sao_Paulo", "Brasília / São Paulo (UTC−3)"),
        new("America/Fortaleza", "Fortaleza (UTC−3)"),
        new("America/Recife", "Recife (UTC−3)"),
        new("America/Bahia", "Bahia (UTC−3)"),
        new("America/Belem", "Belém (UTC−3)"),
        new("America/Manaus", "Manaus (UTC−4)"),
        new("America/Porto_Velho", "Porto Velho (UTC−4)"),
        new("America/Cuiaba", "Cuiabá (UTC−4)"),
        new("America/Campo_Grande", "Campo Grande (UTC−4)"),
        new("America/Rio_Branco", "Rio Branco (UTC−5)"),
        new("America/Noronha", "Fernando de Noronha (UTC−2)")
    ];
}
