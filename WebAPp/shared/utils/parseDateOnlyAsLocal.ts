export const parseDateOnlyAsLocal = (date: string | Date) => {
  if (!isDate(date)) throw new Error(`Invalid date: ${date}`); // TODO manage custom errors
  const match = /^(\d{4})-(\d{2})-(\d{2})/.exec(date.toString());
  if (!match) {
    console.warn('Expected date format YYYY-MM-DD to parse but got full date instead', date);
    return new Date(date);
  }

  const [, y, m, d] = match.map(Number);
  return new Date(y!, m! - 1, d); // local midnight, not UTC
};
