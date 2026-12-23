# Phase 8 — Admin portal in the shell

Status: implemented in the working tree. Do not commit unless asked.

The platform admin console is a route in `platform.client`, on the same sign-in as the products hub. The browser entry stays `https://localhost:7006/`.

## Decisions

1. **One sign-in.** A platform admin uses `/bff/login` and `__Host-rw.session`. `/admin/login` redirects to `/bff/login?returnUrl=/admin` and does not start the `gateway-admin` client. `__Host-rw.admin` stays registered and is no longer issued. Sign-out of the product session also clears a leftover admin cookie.
2. **Platform admin is not an entitlement.** The role is still the Keycloak client role `platform-admin` on client `gateway-admin`. It is not the RupeeWise product role `admin`. `GET /bff/me` adds `platformAdmin`. `entitlements` stays a list of product codes. The flag is read with the existing provisioner. A failed lookup leaves the flag false and still returns the account. The product access token is unchanged.
3. **`/admin` is a shell route.** It is no longer a second HTML entry, and it is not served only after the role check. A signed-in account without the role sees “This account is not a platform admin.” and the console does not call `/api/admin`. Anonymous visitors follow the shell’s redirect to `/bff/login`.
4. **`/api/admin` uses the product cookie.** `RequirePlatformAdmin` authenticates `__Host-rw.session` and checks the Keycloak role. A session without the role still receives 403. A lookup failure fails closed. CSRF and the admin rate limit are unchanged.

The portal shows an Admin portal card when `platformAdmin` is true, including when no products are assigned. The card does not count as an entitlement. The host is still not a catalog product.

No Keycloak client or mapper change, no database migration, no new entitlement, and no Gateway CORS policy.

Phase 3’s separate admin login, and Phase 6’s separate admin HTML entry, stay in those documents.
