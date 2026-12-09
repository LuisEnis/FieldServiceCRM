// A secure random number from 0 up to (but not including) max, without the bias a plain "% max" would add.
function randomInt(max: number): number {
  const buffer = new Uint32Array(1);
  const limit = Math.floor(0x100000000 / max) * max;
  let value: number;

  do {
    crypto.getRandomValues(buffer);
    value = buffer[0];
  } while (value >= limit);

  return value % max;
}

// A random password that always passes the server's rules: upper and lower case letters, a digit and a symbol.
// Look-alike characters (l, I, O, 0, 1) are left out, because someone may have to read it over the phone.
export function generatePassword(length = 12): string {
  const lower = 'abcdefghijkmnopqrstuvwxyz';
  const upper = 'ABCDEFGHJKLMNPQRSTUVWXYZ';
  const digits = '23456789';
  const symbols = '!@#$%*?-_';
  const all = lower + upper + digits + symbols;

  const pick = (set: string) => set[randomInt(set.length)];

  const chars = [pick(lower), pick(upper), pick(digits), pick(symbols)];
  while (chars.length < length) {
    chars.push(pick(all));
  }

  // Shuffle, so the first four characters aren't always lower, upper, digit, symbol in that order.
  for (let i = chars.length - 1; i > 0; i--) {
    const j = randomInt(i + 1);
    [chars[i], chars[j]] = [chars[j], chars[i]];
  }

  return chars.join('');
}