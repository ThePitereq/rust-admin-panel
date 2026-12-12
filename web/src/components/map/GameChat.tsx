import { useLayoutEffect, useRef, useState } from 'react'
import type { FormEvent } from 'react'
import { useAccount, useChat, useSendChat } from '../../api/queries'
import { useAuth } from '../../auth/useAuth'
import { formatDateTime } from '../../lib/format'
import {ChatEntry} from "../../api/types.ts";

function ChatLine({ entry }: { entry: ChatEntry }) {
    const separator = entry.author.indexOf(':')
    const tag = separator > 0 ? entry.author.slice(0, separator) : null
    const name = separator > 0 ? entry.author.slice(separator + 1).trim() : entry.author

    return (
        <li title={formatDateTime(entry.sentAt)}>
            {entry.fromWeb && <span className="text-rust-muted">[WEB] </span>}
            {tag && <span className="text-rust-muted">[{tag.toUpperCase()}] </span>}
            <span className="font-semibold text-rust-red">{name}:</span> {entry.text}
        </li>
    )
}
export function GameChat() {
  const { isAuthenticated } = useAuth()
  const { data: entries } = useChat()
  const send = useSendChat()
  const { data: account } = useAccount(isAuthenticated)
  // The API enforces this too: only people the game server has reported have a display name.
  const hasPlayed = Boolean(account?.displayName)
  const canWrite = isAuthenticated && hasPlayed
  const placeholder = !isAuthenticated
    ? 'Login to use web to RUST chat…'
    : !account
      ? 'Loading…'
      : hasPlayed
        ? 'Write to the game chat…'
        : 'Join the server once to write here…'
  const [text, setText] = useState('')
  const list = useRef<HTMLOListElement>(null)
  const atBottom = useRef(true)
  const lastId = entries?.[entries.length - 1]?.id

  useLayoutEffect(() => {
    if (atBottom.current && list.current) list.current.scrollTop = list.current.scrollHeight
  }, [lastId])

  const submit = (e: FormEvent) => {
    e.preventDefault()
    const message = text.trim()
    if (!message || send.isPending) return
    atBottom.current = true
    send.mutate(message, { onSuccess: () => setText('') })
  }

  return (
    <>
      <ol
        ref={list}
        onScroll={(e) => {
          const el = e.currentTarget
          atBottom.current = el.scrollHeight - el.scrollTop - el.clientHeight < 8
        }}
        className="chat-scroll min-h-0 flex-1 space-y-1 overflow-y-auto p-3 text-sm break-words"
      >
        {entries?.map((m) =>
          m.type === 'Message' ? (
              <ChatLine key={m.id} entry={m} />
          ) : (
            <li key={m.id} title={formatDateTime(m.sentAt)} className="text-rust-muted italic">
              {m.author} {m.type === 'Connected' ? 'joined' : 'left'}
            </li>
          ),
        )}
      </ol>
      {send.isError && (
        <p className="mx-3 mb-1 text-xs text-rust-muted">Not sent. You must have played on the server, and not write too fast.</p>
      )}
      <form className="mx-3 mb-3 border-t-2 border-rust-red pt-2" onSubmit={submit}>
        <label className="flex items-center gap-2 text-sm text-rust-muted">
          <span aria-hidden>»</span>
          <input
            value={text}
            onChange={(e) => setText(e.target.value)}
            disabled={!canWrite}
            maxLength={128}
            placeholder={placeholder}
            className="w-full bg-transparent text-rust-text outline-none placeholder:text-rust-muted"
          />
        </label>
      </form>
    </>
  )
}
