import { Role } from '../../core/api/types';

/**
 * Role hierarchy + predicate helpers. Mirrors
 * `src/AssetFlow.Infrastructure/Identity/AuthorizationPolicies.cs`.
 *
 * The order matters: `hasAtLeastRole(user, 'Manager')` returns true for
 * Admin too. The wire format is whatever the backend's `UserRoleNames`
 * constants emit, which matches the C# enum `ToString()` exactly.
 */

const RANK: Record<Role, number> = {
  Auditor: 0,
  Employee: 1,
  Manager: 2,
  Admin: 3,
};

/**
 * `true` when `userRoles` includes `requiredRole` OR any role ranked
 * strictly higher. Useful for "Admin or above" checks.
 */
export function hasAtLeastRole(userRoles: readonly Role[], requiredRole: Role): boolean {
  const requiredRank = RANK[requiredRole];
  return userRoles.some((r) => RANK[r] >= requiredRank);
}

/** `true` when `userRoles` includes the exact role. */
export function hasRole(userRoles: readonly Role[], role: Role): boolean {
  return userRoles.includes(role);
}

/**
 * `true` when `userRoles` includes any of the listed roles. For
 * "Admin or Auditor" style checks — use `hasAtLeastRole` only when you
 * mean "or higher in the hierarchy".
 */
export function hasAnyRole(userRoles: readonly Role[], roles: readonly Role[]): boolean {
  return roles.some((r) => userRoles.includes(r));
}
