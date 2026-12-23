export const passwordRules = "Use 12-128 characters with an uppercase letter, a lowercase letter, a number, and a symbol.";

export function passwordError(password: string): string | null {
  if (password.length === 0) return "Enter a password to continue.";
  if (password.length < 12) return "Use a password with at least 12 characters.";
  if (password.length > 128) return "Passwords can be 128 characters or fewer.";

  const characters = Array.from(password);
  const hasLower = characters.some((character) => /\p{Ll}/u.test(character));
  const hasUpper = characters.some((character) => /\p{Lu}/u.test(character));
  const hasDigit = characters.some((character) => /\p{Nd}/u.test(character));
  const hasSymbol = characters.some((character) => !/^[\p{L}\p{N}]$/u.test(character));
  if (!hasLower || !hasUpper || !hasDigit || !hasSymbol) return passwordRules;
  return null;
}
