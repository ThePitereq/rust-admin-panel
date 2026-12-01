export function Loading({ text = 'Loading...' }: { text?: string }) {
  return <p className="py-8 text-center text-slate-400">{text}</p>
}

export function ErrorBox({ message = 'Couldn\'t download data.' }: { message?: string }) {
  return (
    <p className="rounded border border-red-900 bg-red-950 px-4 py-3 text-sm text-red-300">
      {message}
    </p>
  )
}
