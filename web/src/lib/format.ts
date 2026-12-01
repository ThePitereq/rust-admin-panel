export function formatDateTime(iso: string): string {
  return new Date(iso).toLocaleString('pl-PL')
}

export function formatHowLongAgo(iso: string): string {
  const now = Date.now();
  const isoDateTime = new Date(iso).getTime();
  const diffSeconds = Math.floor((now - isoDateTime) / 1000);
  if (diffSeconds < 1)
    return '<1s ago';
  if (diffSeconds < 60)
    return diffSeconds + 's ago';
  const diffMinutes = Math.floor(diffSeconds / 60);
  if (diffMinutes < 60)
    return diffMinutes + 'm ago';
  const diffHours = Math.floor(diffMinutes / 60);
  if (diffHours < 24)
    return diffHours + 'h ago';
  const diffDays = Math.floor(diffHours / 24);
  return diffDays + 'd ago';
}
