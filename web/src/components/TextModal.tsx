import { useEffect, useState } from 'react'
import { Modal } from './Modal'

export function TextModal({ title, file, onClose }: { title: string; file: string; onClose: () => void }) {
  const [text, setText] = useState<string | null>(null)
  const [failed, setFailed] = useState(false)

  useEffect(() => {
    let cancelled = false
    fetch(file)
      .then(async (response) => {
        if (!response.ok || !response.headers.get('content-type')?.startsWith('text/plain')) throw new Error()
        const body = await response.text()
        if (!cancelled) setText(body)
      })
      .catch(() => !cancelled && setFailed(true))
    return () => {
      cancelled = true
    }
  }, [file])

  return (
    <Modal title={title} onClose={onClose} fullScreen maxHeight="max-h-[80vh]">
      <div className="max-w-2xl min-w-[min(36rem,80vw)] text-sm leading-relaxed break-words whitespace-pre-wrap text-rust-text">
        {failed ? <span className="text-rust-muted">This document is not available.</span> : (text ?? <span className="text-rust-muted">Loading...</span>)}
      </div>
    </Modal>
  )
}
