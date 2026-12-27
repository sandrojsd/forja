using Forja.Domain.Enums;

namespace Forja.Application.Common;

public static class PaymentStatusCalculator
{
    public static PaymentStatus Resolve(PaymentStatus current, DateOnly dueDate, DateOnly today, DateTime? paidAt)
    {
        if (paidAt.HasValue || current == PaymentStatus.Pago)
        {
            return PaymentStatus.Pago;
        }

        return dueDate < today ? PaymentStatus.Atrasado : PaymentStatus.Pendente;
    }
}
