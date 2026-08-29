/** Format a price in Myanmar Kyat with thousand separators. */
export function formatMmk(amount: number): string {
  const formatted = new Intl.NumberFormat('en-US', {
    maximumFractionDigits: 0,
  }).format(Math.round(amount));
  return `${formatted} MMK`;
}
