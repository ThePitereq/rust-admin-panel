interface PaginationProps {
  page: number
  totalPages: number
  onChange: (page: number) => void
}

export function Pagination({ page, totalPages, onChange }: PaginationProps) {
  if (totalPages <= 1) return null

  const buttonClass =
    'rounded border border-slate-700 px-3 py-1 text-sm hover:bg-slate-800 disabled:opacity-40 disabled:hover:bg-transparent'

  return (
    <div className="mt-4 flex items-center justify-center gap-3">
      <button className={buttonClass} disabled={page <= 1} onClick={() => onChange(page - 1)}>
        Poprzednia
      </button>
      <span className="text-sm text-slate-400">
        Strona {page} z {totalPages}
      </span>
      <button className={buttonClass} disabled={page >= totalPages} onClick={() => onChange(page + 1)}>
        Następna
      </button>
    </div>
  )
}
