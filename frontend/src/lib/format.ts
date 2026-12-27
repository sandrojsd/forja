const currency = new Intl.NumberFormat('pt-BR', { style: 'currency', currency: 'BRL' })
const dateFmt = new Intl.DateTimeFormat('pt-BR')

export function formatBRL(value: number) {
  return currency.format(value)
}

export function formatDate(iso: string) {
  const [y, m, d] = iso.split('T')[0].split('-').map(Number)
  return dateFmt.format(new Date(y, m - 1, d))
}

export function monthName(month: number) {
  return new Intl.DateTimeFormat('pt-BR', { month: 'long' }).format(new Date(2026, month - 1, 1))
}

export function paymentMethodLabel(method: string) {
  switch (method) {
    case 'Cartao':
      return 'Cartão'
    case 'Transferencia':
      return 'Transferência'
    default:
      return method
  }
}
