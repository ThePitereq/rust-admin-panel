import { useQueryClient } from '@tanstack/react-query'
import { useDeleteAccount } from '../api/queries'
import { useAuth } from '../auth/useAuth'
import { Modal } from './Modal'

export function DeleteAccountModal({ onClose }: { onClose: () => void }) {
  const deleteAccount = useDeleteAccount()
  const { logout } = useAuth()
  const queryClient = useQueryClient()

  function confirm() {
    deleteAccount.mutate(undefined, {
      onSuccess: () => {
        logout()
        queryClient.clear()
        onClose()
      },
    })
  }

  return (
    <Modal title="Delete account" onClose={onClose} fullScreen>
      <div className="w-[min(24rem,80vw)] space-y-4">
        <p>Delete your account and all stored data about you?</p>
        <p className="text-sm text-rust-muted">
          This cannot be undone. If you keep playing on the server, new data will be collected again.
        </p>
        {deleteAccount.isError && <p className="text-sm text-red-400">Couldn't delete the account. Try again.</p>}
        <div className="flex gap-3">
          <button type="button" onClick={onClose} className="heading flex-1 cursor-pointer bg-white/10 py-1.5 text-xl text-white hover:bg-white/20">
            Cancel
          </button>
          <button
            type="button"
            onClick={confirm}
            disabled={deleteAccount.isPending}
            className="heading flex-1 cursor-pointer bg-rust-red py-1.5 text-xl text-white hover:brightness-110 disabled:opacity-60"
          >
            {deleteAccount.isPending ? 'Deleting...' : 'Delete'}
          </button>
        </div>
      </div>
    </Modal>
  )
}
