export const PASSWORD_HELP = 'Usa 12 o más caracteres con mayúscula, minúscula, número y símbolo.'

export function strongPasswordError(password: string): string {
  if (password.length < 12) return 'La contraseña debe tener al menos 12 caracteres.'
  if (!/[A-Z]/.test(password)) return 'Incluye al menos una letra mayúscula.'
  if (!/[a-z]/.test(password)) return 'Incluye al menos una letra minúscula.'
  if (!/\d/.test(password)) return 'Incluye al menos un número.'
  if (!/[^A-Za-z0-9]/.test(password)) return 'Incluye al menos un símbolo.'
  return ''
}
