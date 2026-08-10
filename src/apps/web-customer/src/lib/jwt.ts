export type JwtClaims = {
  sub?: string
  email?: string
  name?: string
  role?: string | string[]
  [key: string]: unknown
}

export function decodeJwt(token: string): JwtClaims | null {
  try {
    const part = token.split('.')[1]
    if (!part) return null
    const base64 = part.replace(/-/g, '+').replace(/_/g, '/')
    const json = decodeURIComponent(
      atob(base64)
        .split('')
        .map((c) => `%${c.charCodeAt(0).toString(16).padStart(2, '0')}`)
        .join(''),
    )
    return JSON.parse(json) as JwtClaims
  } catch {
    return null
  }
}

export function displayNameFromClaims(claims: JwtClaims | null): string {
  if (!claims) return 'Client'
  const email = String(claims.email || claims.name || '')
  if (!email) return 'Client'
  const local = email.split('@')[0] || email
  return local
    .replace(/[._-]+/g, ' ')
    .replace(/\b\w/g, (c) => c.toUpperCase())
}

export function initialsFromName(name: string): string {
  const parts = name.trim().split(/\s+/).filter(Boolean)
  if (!parts.length) return 'CL'
  if (parts.length === 1) return parts[0].slice(0, 2).toUpperCase()
  return `${parts[0][0]}${parts[parts.length - 1][0]}`.toUpperCase()
}

export function rolesFromClaims(claims: JwtClaims | null): string[] {
  if (!claims) return []
  const role =
    claims.role ??
    claims['http://schemas.microsoft.com/ws/2008/06/identity/claims/role']
  if (Array.isArray(role)) return role.map(String)
  if (typeof role === 'string') return [role]
  return []
}

export function subjectFromClaims(claims: JwtClaims | null): string {
  if (!claims) return ''
  return String(
    claims.sub ||
      claims['http://schemas.xmlsoap.org/ws/2005/05/identity/claims/nameidentifier'] ||
      '',
  )
}
