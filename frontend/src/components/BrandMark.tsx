export function BrandMark({ size = 'md' }: { size?: 'sm' | 'md' | 'lg' }) {
  const box = size === 'lg' ? 'h-12 w-12 text-xl' : size === 'sm' ? 'h-8 w-8 text-sm' : 'h-10 w-10 text-base'
  return (
    <div className={`inline-flex ${box} items-center justify-center rounded-xl bg-forge-500 font-display font-800 text-white shadow-sm`}>
      F
    </div>
  )
}
