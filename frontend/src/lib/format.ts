const currency = new Intl.NumberFormat('pt-BR', { style: 'currency', currency: 'BRL' })
const dateFmt = new Intl.DateTimeFormat('pt-BR')

export function formatBRL(value: number) {
  return currency.format(value)
}

export function formatDate(iso: string) {
  const [y, m, d] = iso.split('T')[0].split('-').map(Number)
  return dateFmt.format(new Date(y, m - 1, d))
}

export function formatKg(value: number) {
  return `${value.toLocaleString('pt-BR', { maximumFractionDigits: 1 })} kg`
}

export function formatSets(count: number) {
  return count === 1 ? '1 série' : `${count} séries`
}

export function whatsAppUrl(phone: string, message: string) {
  const digits = phone.replace(/\D/g, '')
  const normalized = digits.startsWith('55') && digits.length >= 12 ? digits : `55${digits.replace(/^0+/, '')}`
  return `https://wa.me/${normalized}?text=${encodeURIComponent(message)}`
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
