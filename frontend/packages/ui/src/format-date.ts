/**
 * Dates in the admin are dd/mm/yyyy, written out rather than left to a locale default. An Egyptian shop
 * reading 03/04 cannot tell March from April, and the browser's own formatting for a date input follows
 * the machine's locale rather than the page's language.
 */
const pad = (value: number) => String(value).padStart(2, '0');

export function formatDate(value: Date | string | null | undefined): string {
  if (value === null || value === undefined || value === '') {
    return '';
  }

  const date = value instanceof Date ? value : new Date(value);

  if (Number.isNaN(date.getTime())) {
    return '';
  }

  return `${pad(date.getDate())}/${pad(date.getMonth() + 1)}/${date.getFullYear()}`;
}

export function formatDateTime(value: Date | string | null | undefined): string {
  if (value === null || value === undefined || value === '') {
    return '';
  }

  const date = value instanceof Date ? value : new Date(value);

  if (Number.isNaN(date.getTime())) {
    return '';
  }

  return `${formatDate(date)} ${pad(date.getHours())}:${pad(date.getMinutes())}`;
}

/** Parses the dd/mm/yyyy the fields show, with an optional hh:mm, back into a Date. */
export function parseDateInput(text: string): Date | null {
  const match = text.trim().match(/^(\d{1,2})\/(\d{1,2})\/(\d{4})(?:[ T](\d{1,2}):(\d{2}))?$/);

  if (!match) {
    return null;
  }

  const [, day, month, year, hours, minutes] = match;
  const date = new Date(Number(year), Number(month) - 1, Number(day), Number(hours ?? 0), Number(minutes ?? 0));

  return Number.isNaN(date.getTime()) ? null : date;
}
