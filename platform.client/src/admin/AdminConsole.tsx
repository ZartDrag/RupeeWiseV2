import { useEffect, useState, type FormEvent } from "react";
import "./admin.css";

type Chip = { productCode: string; role: string };

type AdminUser = {
  id: string;
  username: string;
  email?: string | null;
  enabled: boolean;
  isPlatformAdmin: boolean;
  entitlements: Chip[];
};

type AdminProduct = { code: string; name?: string; isActive: boolean };

type AuditRow = {
  occurredAt?: string;
  action?: string;
  actorUserId?: string;
  targetUserId?: string;
  productCode?: string;
  previousState?: string;
  newState?: string;
  reason?: string;
};

type Status = { message: string; error: boolean };

async function api(path: string, options?: { method?: string; body?: Record<string, unknown> }) {
  const request = options || {};
  const headers: Record<string, string> = { "X-CSRF": "1" };
  if (request.body) {
    headers["Content-Type"] = "application/json";
  }
  const response = await fetch(path, {
    method: request.method || "GET",
    headers,
    body: request.body ? JSON.stringify(request.body) : undefined,
  });
  const text = await response.text();
  let payload: { title?: string; detail?: string } | null = null;
  if (text) {
    try {
      payload = JSON.parse(text) as { title?: string; detail?: string };
    } catch {
      payload = { title: text };
    }
  }
  if (!response.ok) {
    const message = payload && (payload.title || payload.detail) ? (payload.title || payload.detail) : "Request failed.";
    throw new Error(message);
  }
  return payload;
}

function textValue(form: HTMLFormElement) {
  return Object.fromEntries(new FormData(form).entries()) as Record<string, string>;
}

function formatWhen(value?: string) {
  if (!value) {
    return "—";
  }
  const parsed = new Date(value);
  if (Number.isNaN(parsed.getTime())) {
    return value;
  }
  return parsed.toLocaleString(undefined, { hour12: false });
}

function actionClass(action?: string) {
  const name = (action || "").toLowerCase();
  if (name.includes("grant") || name.includes("create") || name.includes("enable")) {
    return "admin-pill is-credit";
  }
  if (name.includes("revoke") || name.includes("disable")) {
    return "admin-pill is-debit";
  }
  return "admin-pill";
}

export default function AdminConsole() {
  const [users, setUsers] = useState<AdminUser[]>([]);
  const [products, setProducts] = useState<AdminProduct[]>([]);
  const [audit, setAudit] = useState<AuditRow[]>([]);
  const [userQuery, setUserQuery] = useState("");
  const [auditQuery, setAuditQuery] = useState("");
  const [selectedUserId, setSelectedUserId] = useState("");
  const [status, setStatus] = useState<Status | null>(null);

  async function loadUsers(search: string) {
    const rows = await api("/api/admin/users" + (search ? "?search=" + encodeURIComponent(search) : "")) as AdminUser[] | null;
    setUsers(Array.isArray(rows) ? rows : []);
  }

  async function loadProducts() {
    const rows = await api("/api/admin/products") as AdminProduct[] | null;
    setProducts(Array.isArray(rows) ? rows : []);
  }

  async function loadAudit(search: string) {
    const rows = await api("/api/admin/audit?take=100" + (search ? "&search=" + encodeURIComponent(search) : "")) as AuditRow[] | null;
    setAudit(Array.isArray(rows) ? rows : []);
  }

  useEffect(() => {
    let cancelled = false;
    Promise.all([loadUsers(""), loadProducts(), loadAudit("")]).catch((error: unknown) => {
      if (!cancelled) {
        setStatus({ message: error instanceof Error ? error.message : "Request failed.", error: true });
      }
    });
    return () => {
      cancelled = true;
    };
  }, []);

  const selected = users.find((user) => user.id === selectedUserId) ?? null;
  const enabledUsers = users.filter((user) => user.enabled).length;
  const activeProducts = products.filter((product) => product.isActive).length;
  const entitlementCount = users.reduce((sum, user) => sum + (user.entitlements?.length ?? 0), 0);

  async function onUserSearch(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    try {
      await loadUsers(userQuery);
      setStatus(null);
    } catch (error) {
      setStatus({ message: error instanceof Error ? error.message : "Request failed.", error: true });
    }
  }

  async function onCreateUser(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    const form = event.currentTarget;
    try {
      await api("/api/admin/users", { method: "POST", body: textValue(form) });
      form.reset();
      await loadUsers(userQuery);
      await loadAudit(auditQuery);
      setStatus({ message: "User created. No product access was granted.", error: false });
    } catch (error) {
      setStatus({ message: error instanceof Error ? error.message : "Request failed.", error: true });
    }
  }

  async function selectUser(user: AdminUser) {
    setSelectedUserId(user.id);
    const field = document.querySelector<HTMLInputElement>("#grant-user");
    if (field) {
      field.value = user.id;
    }
  }

  async function setEnabled(user: AdminUser) {
    try {
      await api("/api/admin/users/" + user.id + "/enabled", {
        method: "POST",
        body: { enabled: !user.enabled },
      });
      await loadUsers(userQuery);
      await loadAudit(auditQuery);
      setStatus(null);
    } catch (error) {
      setStatus({ message: error instanceof Error ? error.message : "Request failed.", error: true });
    }
  }

  async function setPlatformAdmin(user: AdminUser) {
    try {
      await api("/api/admin/users/" + user.id + "/platform-admin", {
        method: "POST",
        body: { enabled: !user.isPlatformAdmin },
      });
      await loadUsers(userQuery);
      await loadAudit(auditQuery);
      setStatus({
        message: user.isPlatformAdmin ? "Platform admin revoked." : "Platform admin granted.",
        error: false,
      });
    } catch (error) {
      setStatus({ message: error instanceof Error ? error.message : "Request failed.", error: true });
    }
  }

  async function onRegisterProduct(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    const form = event.currentTarget;
    try {
      await api("/api/admin/products", { method: "POST", body: textValue(form) });
      form.reset();
      await loadProducts();
      await loadAudit(auditQuery);
      setStatus({ message: "Product registered.", error: false });
    } catch (error) {
      setStatus({ message: error instanceof Error ? error.message : "Request failed.", error: true });
    }
  }

  async function setProductEnabled(product: AdminProduct) {
    try {
      await api("/api/admin/products/" + encodeURIComponent(product.code) + "/enabled", {
        method: "POST",
        body: { enabled: !product.isActive },
      });
      await loadProducts();
      await loadAudit(auditQuery);
      setStatus(null);
    } catch (error) {
      setStatus({ message: error instanceof Error ? error.message : "Request failed.", error: true });
    }
  }

  async function onGrant(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    const data = textValue(event.currentTarget);
    try {
      await api("/api/admin/entitlements/grant", { method: "POST", body: data });
      setSelectedUserId(data.userId ?? "");
      await loadUsers(userQuery);
      await loadAudit(auditQuery);
      setStatus({ message: "Entitlement granted.", error: false });
    } catch (error) {
      setStatus({ message: error instanceof Error ? error.message : "Request failed.", error: true });
    }
  }

  async function onRevoke(form: HTMLFormElement) {
    const data = textValue(form);
    try {
      await api("/api/admin/entitlements/revoke", {
        method: "POST",
        body: { userId: data.userId, productCode: data.productCode, reason: data.reason },
      });
      setSelectedUserId(data.userId ?? "");
      await loadUsers(userQuery);
      await loadAudit(auditQuery);
      setStatus({ message: "Entitlement revoked.", error: false });
    } catch (error) {
      setStatus({ message: error instanceof Error ? error.message : "Request failed.", error: true });
    }
  }

  async function onAuditSearch(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    try {
      await loadAudit(auditQuery);
      setStatus(null);
    } catch (error) {
      setStatus({ message: error instanceof Error ? error.message : "Request failed.", error: true });
    }
  }

  async function copyId(value: string) {
    try {
      await navigator.clipboard.writeText(value);
      setStatus({ message: "Copied user id.", error: false });
    } catch {
      setStatus({ message: "Could not copy the user id.", error: true });
    }
  }

  return (
    <div className="admin">
      <header className="admin-head">
        <div>
          <p className="portal-kicker">Platform Admin · Gateway BFF Control Plane</p>
          <h1 className="portal-title">RupeeWise gateway</h1>
          <p className="admin-lead">
            Manage Keycloak realm users, registered platform products, per-product entitlements, and immutable authorization audit trails.
          </p>
        </div>
        <nav className="admin-jumps" aria-label="Admin sections">
          <a href="#section-users">Users</a>
          <a href="#section-products">Products</a>
          <a href="#section-entitlements">Entitlements</a>
          <a href="#section-audit">Audit</a>
        </nav>
      </header>

      {status ? (
        <p id="status" className={status.error ? "admin-status is-error" : "admin-status"} role="status">
          {status.message}
        </p>
      ) : (
        <p id="status" className="admin-status" role="status" />
      )}

      <section className="admin-metrics" aria-label="Loaded counts">
        <article className="admin-metric">
          <p>Users in this list</p>
          <div>
            <strong>{users.length}</strong>
            <span>{enabledUsers} enabled</span>
          </div>
        </article>
        <article className="admin-metric">
          <p>Registered products</p>
          <div>
            <strong>{products.length}</strong>
            <span>{activeProducts} active</span>
          </div>
        </article>
        <article className="admin-metric">
          <p>Entitlements in this list</p>
          <div>
            <strong>{entitlementCount}</strong>
            <span>on the users shown</span>
          </div>
        </article>
        <article className="admin-metric">
          <p>Audit records</p>
          <div>
            <strong>{audit.length}</strong>
            <span>in this list</span>
          </div>
        </article>
      </section>

      <section id="section-users" className="admin-card">
        <div className="admin-card-head">
          <div>
            <h2>Users</h2>
            <p>Provision users in Keycloak Realm1 and manage Gateway account status.</p>
          </div>
          <form id="user-search" className="admin-search" onSubmit={(event) => void onUserSearch(event)}>
            <input
              id="user-query"
              value={userQuery}
              onChange={(event) => setUserQuery(event.target.value)}
              placeholder="Search username or email"
              autoComplete="off"
            />
            <button type="submit">Search</button>
          </form>
        </div>

        <form id="user-create" className="admin-panel" onSubmit={(event) => void onCreateUser(event)}>
          <div className="admin-panel-head">
            <span>Create New User</span>
            <span>Password is sent to Keycloak. It is not stored in the audit log.</span>
          </div>
          <div className="admin-create-grid">
            <input name="username" placeholder="Username" required autoComplete="off" />
            <input name="email" type="email" placeholder="Email" autoComplete="off" />
            <input name="firstName" placeholder="First name" autoComplete="off" />
            <input name="lastName" placeholder="Last name" autoComplete="off" />
            <input name="password" type="password" placeholder="Password" required autoComplete="new-password" />
          </div>
          <div className="admin-panel-actions">
            <button className="admin-primary" type="submit">Create user</button>
          </div>
        </form>

        <div className="admin-table-wrap">
          <table>
            <thead>
              <tr>
                <th>Username</th>
                <th>Email</th>
                <th>Enabled</th>
                <th className="is-right">Actions</th>
              </tr>
            </thead>
            <tbody>
              {users.length === 0 ? (
                <tr>
                  <td colSpan={4} className="admin-empty">No matching users.</td>
                </tr>
              ) : users.map((user) => (
                <tr key={user.id} className={user.id === selectedUserId ? "is-selected" : undefined}>
                  <td>
                    <div className="admin-user-name">
                      <strong>{user.username}</strong>
                      {user.isPlatformAdmin ? <span className="portal-badge is-warn">Platform Admin</span> : null}
                    </div>
                    {user.entitlements?.length ? (
                      <div className="admin-chips">
                        {user.entitlements.map((chip) => (
                          <span className="admin-chip" key={chip.productCode + chip.role}>
                            {chip.productCode}:{chip.role}
                          </span>
                        ))}
                      </div>
                    ) : null}
                  </td>
                  <td>{user.email || "—"}</td>
                  <td>
                    <span className={user.enabled ? "admin-pill is-credit" : "admin-pill is-debit"}>
                      {user.enabled ? "yes" : "no"}
                    </span>
                  </td>
                  <td className="is-right">
                    <div className="admin-actions">
                      <button type="button" className={user.id === selectedUserId ? "admin-primary" : "admin-ink"} onClick={() => void selectUser(user)}>
                        {user.id === selectedUserId ? "Selected" : "Select"}
                      </button>
                      <button type="button" className="admin-quiet" onClick={() => void setEnabled(user)}>
                        {user.enabled ? "Disable" : "Enable"}
                      </button>
                      <button type="button" className={user.isPlatformAdmin ? "admin-warn" : "admin-quiet"} onClick={() => void setPlatformAdmin(user)}>
                        {user.isPlatformAdmin ? "Revoke admin" : "Make platform admin"}
                      </button>
                    </div>
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      </section>

      <section id="section-products" className="admin-card">
        <div className="admin-card-head">
          <div>
            <h2>Products</h2>
            <p>Register product codes and turn a registered product on or off.</p>
          </div>
        </div>
        <form id="product-create" className="admin-panel admin-product-form" onSubmit={(event) => void onRegisterProduct(event)}>
          <input name="code" placeholder="Code (e.g. rupeewise)" required autoComplete="off" className="admin-code" />
          <input name="name" placeholder="Name" required autoComplete="off" />
          <button className="admin-primary" type="submit">Register product</button>
        </form>
        <div className="admin-table-wrap">
          <table>
            <thead>
              <tr>
                <th>Code</th>
                <th>Name</th>
                <th>Active</th>
                <th className="is-right">Actions</th>
              </tr>
            </thead>
            <tbody>
              {products.length === 0 ? (
                <tr>
                  <td colSpan={4} className="admin-empty">None yet.</td>
                </tr>
              ) : products.map((product) => (
                <tr key={product.code}>
                  <td className="admin-code">{product.code}</td>
                  <td><strong>{product.name}</strong></td>
                  <td>
                    <span className={product.isActive ? "admin-pill is-credit" : "admin-pill is-debit"}>
                      {product.isActive ? "yes" : "no"}
                    </span>
                  </td>
                  <td className="is-right">
                    <button type="button" className="admin-quiet" onClick={() => void setProductEnabled(product)}>
                      {product.isActive ? "Disable" : "Enable"}
                    </button>
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      </section>

      <section id="section-entitlements" className="admin-card">
        <div className="admin-card-head">
          <div>
            <h2>Entitlements</h2>
            <p>Assign or revoke a product role. The next product session picks up the change.</p>
          </div>
          {selected ? (
            <button type="button" className="admin-text" onClick={() => setSelectedUserId("")}>Clear selection</button>
          ) : null}
        </div>
        <div className="admin-banner">
          {selected ? (
            <div className="admin-banner-row">
              <div>
                <p className="admin-banner-kicker">Selected user</p>
                <p>
                  <strong>{selected.username}</strong>
                  <span>{selected.email || "—"}</span>
                </p>
                <p className="admin-code">
                  {selected.id}
                  <button type="button" className="admin-text" onClick={() => void copyId(selected.id)}>Copy</button>
                </p>
              </div>
              <div className="admin-chips">
                {selected.entitlements?.length ? selected.entitlements.map((chip) => (
                  <span className="admin-chip" key={chip.productCode + chip.role}>{chip.productCode}:{chip.role}</span>
                )) : <span className="admin-none">No active product entitlements</span>}
              </div>
            </div>
          ) : (
            <p>Select a user from the Users table, or paste a Keycloak user id below.</p>
          )}
        </div>
        <form id="grant-form" className="admin-grant" onSubmit={(event) => void onGrant(event)}>
          <label>
            User id
            <input id="grant-user" name="userId" className="admin-code" required defaultValue={selectedUserId} key={selectedUserId} />
          </label>
          <label>
            Product
            <select id="grant-product" name="productCode" className="admin-code" required defaultValue="rupeewise">
              {products.map((product) => (
                <option value={product.code} key={product.code}>
                  {product.code}{product.isActive ? "" : " (disabled)"}
                </option>
              ))}
            </select>
          </label>
          <label>
            Role
            <select name="role" defaultValue="user">
              <option value="user">user</option>
              <option value="admin">admin</option>
            </select>
          </label>
          <label>
            Reason (optional)
            <input name="reason" placeholder="Reason (optional)" />
          </label>
          <div className="admin-grant-actions">
            <button className="admin-primary" type="submit">Grant</button>
            <button
              className="admin-revoke"
              type="button"
              id="revoke"
              onClick={(event) => {
                const form = event.currentTarget.form;
                if (form) {
                  void onRevoke(form);
                }
              }}
            >
              Revoke
            </button>
          </div>
        </form>
      </section>

      <section id="section-audit" className="admin-card">
        <div className="admin-card-head">
          <div>
            <h2>Audit</h2>
            <p>Grants, revocations, and other administrative changes. Rows are not deleted.</p>
          </div>
          <form id="audit-search" className="admin-search" onSubmit={(event) => void onAuditSearch(event)}>
            <input
              id="audit-query"
              value={auditQuery}
              onChange={(event) => setAuditQuery(event.target.value)}
              placeholder="Search action, product, or reason"
              autoComplete="off"
            />
            <button type="submit">Search</button>
          </form>
        </div>
        <div className="admin-table-wrap">
          <table>
            <thead>
              <tr>
                <th>When</th>
                <th>Action</th>
                <th>Actor</th>
                <th>Target</th>
                <th>Product</th>
                <th>Previous</th>
                <th>New</th>
                <th>Reason</th>
              </tr>
            </thead>
            <tbody>
              {audit.length === 0 ? (
                <tr>
                  <td colSpan={8} className="admin-empty">No matching audit records.</td>
                </tr>
              ) : audit.map((row, index) => (
                <tr key={(row.occurredAt || "") + (row.action || "") + String(index)}>
                  <td>{formatWhen(row.occurredAt)}</td>
                  <td><span className={actionClass(row.action)}>{row.action || "—"}</span></td>
                  <td className="admin-code">{row.actorUserId || "—"}</td>
                  <td className="admin-code">{row.targetUserId || "—"}</td>
                  <td className="admin-code">{row.productCode || "—"}</td>
                  <td className="admin-code">{row.previousState || "—"}</td>
                  <td className="admin-code">{row.newState || "—"}</td>
                  <td>{row.reason || "—"}</td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      </section>
    </div>
  );
}
