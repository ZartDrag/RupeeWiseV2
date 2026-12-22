import "./admin.css";

const statusLine = document.querySelector<HTMLElement>("#status");

function setStatus(message: string, isError?: boolean) {
  if (!statusLine) {
    return;
  }
  statusLine.textContent = message || "";
  statusLine.className = isError ? "error" : "";
}

type JsonRecord = Record<string, unknown>;

async function api(path: string, options?: { method?: string; body?: JsonRecord }) {
  const request = options || {};
  const headers: Record<string, string> = { "X-CSRF": "1" };
  if (request.body) {
    headers["Content-Type"] = "application/json";
  }
  const response = await fetch(path, {
    method: request.method || "GET",
    headers,
    body: request.body ? JSON.stringify(request.body) : undefined
  });
  const text = await response.text();
  let payload: { title?: string; detail?: string; redirectUrl?: string } | null = null;
  if (text) {
    try {
      payload = JSON.parse(text) as { title?: string; detail?: string; redirectUrl?: string };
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

function table<T>(columns: { label: string; value: (row: T) => string }[], rows: T[]) {
  if (!rows.length) {
    return "<p>None yet.</p>";
  }
  const head = columns.map((column) => `<th>${column.label}</th>`).join("");
  const body = rows.map((row) => `<tr>${columns.map((column) => `<td>${column.value(row)}</td>`).join("")}</tr>`).join("");
  return `<table><thead><tr>${head}</tr></thead><tbody>${body}</tbody></table>`;
}

function text(value: unknown) {
  return String(value ?? "").replace(/[&<>"]/g, (character) => ({
    "&": "&amp;",
    "<": "&lt;",
    ">": "&gt;",
    "\"": "&quot;"
  }[character] ?? character));
}

function formData(form: HTMLFormElement) {
  return Object.fromEntries(new FormData(form).entries()) as JsonRecord;
}

function required<T extends Element>(selector: string) {
  const element = document.querySelector<T>(selector);
  if (!element) {
    throw new Error("Missing " + selector);
  }
  return element;
}

type AdminUser = { id: string; username?: string; email?: string; enabled: boolean };
type AdminProduct = { code: string; name?: string; isActive: boolean };
type EntitlementRow = { productCode?: string; role?: string; grantedAt?: string };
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

let selectedUserId = "";

async function loadMe() {
  const me = await api("/api/admin/me") as { name?: string; username?: string; userId?: string } | null;
  required<HTMLElement>("#admin-name").textContent = me?.name || me?.username || me?.userId || "";
}

async function loadUsers(search: string) {
  const users = await api("/api/admin/users" + (search ? "?search=" + encodeURIComponent(search) : "")) as AdminUser[] | null;
  required<HTMLElement>("#users").innerHTML = table([
    { label: "Username", value: (user) => text(user.username) },
    { label: "Email", value: (user) => text(user.email) },
    { label: "Enabled", value: (user) => user.enabled ? "yes" : "no" },
    { label: "Actions", value: (user) => `<button type="button" data-select="${user.id}">Select</button> <button type="button" class="secondary" data-enabled="${user.id}" data-on="${user.enabled ? "false" : "true"}">${user.enabled ? "Disable" : "Enable"}</button> <button type="button" class="secondary" data-admin="${user.id}" data-on="true">Make platform admin</button>` }
  ], users ?? []);
}

async function loadProducts() {
  const products = await api("/api/admin/products") as AdminProduct[] | null;
  required<HTMLElement>("#products").innerHTML = table([
    { label: "Code", value: (product) => text(product.code) },
    { label: "Name", value: (product) => text(product.name) },
    { label: "Active", value: (product) => product.isActive ? "yes" : "no" },
    { label: "Actions", value: (product) => `<button type="button" class="secondary" data-product="${product.code}" data-on="${product.isActive ? "false" : "true"}">${product.isActive ? "Disable" : "Enable"}</button>` }
  ], products ?? []);
}

async function loadEntitlements() {
  const host = required<HTMLElement>("#entitlements");
  if (!selectedUserId) {
    host.innerHTML = "";
    return;
  }
  const rows = await api("/api/admin/users/" + selectedUserId + "/entitlements") as EntitlementRow[] | null;
  host.innerHTML = table([
    { label: "Product", value: (row) => text(row.productCode) },
    { label: "Role", value: (row) => text(row.role) },
    { label: "Granted", value: (row) => text(row.grantedAt) }
  ], rows ?? []);
}

async function loadAudit(search: string) {
  const rows = await api("/api/admin/audit?take=100" + (search ? "&search=" + encodeURIComponent(search) : "")) as AuditRow[] | null;
  required<HTMLElement>("#audit").innerHTML = table([
    { label: "When", value: (row) => text(row.occurredAt) },
    { label: "Action", value: (row) => text(row.action) },
    { label: "Actor", value: (row) => text(row.actorUserId) },
    { label: "Target", value: (row) => text(row.targetUserId) },
    { label: "Product", value: (row) => text(row.productCode) },
    { label: "Previous", value: (row) => text(row.previousState) },
    { label: "New", value: (row) => text(row.newState) },
    { label: "Reason", value: (row) => text(row.reason) }
  ], rows ?? []);
}

required<HTMLFormElement>("#user-search").addEventListener("submit", async (event) => {
  event.preventDefault();
  try {
    await loadUsers(required<HTMLInputElement>("#user-query").value);
    setStatus("");
  } catch (error) {
    setStatus(error instanceof Error ? error.message : "Request failed.", true);
  }
});

required<HTMLFormElement>("#user-create").addEventListener("submit", async (event) => {
  event.preventDefault();
  const form = event.currentTarget as HTMLFormElement;
  const data = formData(form);
  try {
    await api("/api/admin/users", { method: "POST", body: data });
    form.reset();
    await loadUsers(required<HTMLInputElement>("#user-query").value);
    await loadAudit(required<HTMLInputElement>("#audit-query").value);
    setStatus("User created. No product access was granted.");
  } catch (error) {
    setStatus(error instanceof Error ? error.message : "Request failed.", true);
  }
});

required<HTMLElement>("#users").addEventListener("click", async (event) => {
  const target = event.target;
  if (!(target instanceof Element)) {
    return;
  }
  const button = target.closest("button");
  if (!button) {
    return;
  }
  try {
    if (button.dataset.select) {
      selectedUserId = button.dataset.select;
      required<HTMLInputElement>("#grant-user").value = selectedUserId;
      required<HTMLElement>("#selected-user").textContent = "Selected user " + selectedUserId;
      await loadEntitlements();
      return;
    }
    if (button.dataset.enabled) {
      await api("/api/admin/users/" + button.dataset.enabled + "/enabled", {
        method: "POST",
        body: { enabled: button.dataset.on === "true" }
      });
      await loadUsers(required<HTMLInputElement>("#user-query").value);
      await loadAudit(required<HTMLInputElement>("#audit-query").value);
    }
    if (button.dataset.admin) {
      await api("/api/admin/users/" + button.dataset.admin + "/platform-admin", {
        method: "POST",
        body: { enabled: true }
      });
      await loadAudit(required<HTMLInputElement>("#audit-query").value);
      setStatus("Platform admin granted.");
    }
  } catch (error) {
    setStatus(error instanceof Error ? error.message : "Request failed.", true);
  }
});

required<HTMLFormElement>("#product-create").addEventListener("submit", async (event) => {
  event.preventDefault();
  const form = event.currentTarget as HTMLFormElement;
  const data = formData(form);
  try {
    await api("/api/admin/products", { method: "POST", body: data });
    form.reset();
    await loadProducts();
    await loadAudit(required<HTMLInputElement>("#audit-query").value);
    setStatus("Product registered.");
  } catch (error) {
    setStatus(error instanceof Error ? error.message : "Request failed.", true);
  }
});

required<HTMLElement>("#products").addEventListener("click", async (event) => {
  const target = event.target;
  if (!(target instanceof Element)) {
    return;
  }
  const button = target.closest("button");
  if (!button || !button.dataset.product) {
    return;
  }
  try {
    await api("/api/admin/products/" + encodeURIComponent(button.dataset.product) + "/enabled", {
      method: "POST",
      body: { enabled: button.dataset.on === "true" }
    });
    await loadProducts();
    await loadAudit(required<HTMLInputElement>("#audit-query").value);
  } catch (error) {
    setStatus(error instanceof Error ? error.message : "Request failed.", true);
  }
});

required<HTMLFormElement>("#grant-form").addEventListener("submit", async (event) => {
  event.preventDefault();
  const data = formData(event.currentTarget as HTMLFormElement);
  try {
    await api("/api/admin/entitlements/grant", { method: "POST", body: data });
    selectedUserId = String(data.userId ?? "");
    await loadEntitlements();
    await loadAudit(required<HTMLInputElement>("#audit-query").value);
    setStatus("Entitlement granted.");
  } catch (error) {
    setStatus(error instanceof Error ? error.message : "Request failed.", true);
  }
});

required<HTMLButtonElement>("#revoke").addEventListener("click", async () => {
  const data = formData(required<HTMLFormElement>("#grant-form"));
  try {
    await api("/api/admin/entitlements/revoke", {
      method: "POST",
      body: { userId: data.userId, productCode: data.productCode, reason: data.reason }
    });
    selectedUserId = String(data.userId ?? "");
    await loadEntitlements();
    await loadAudit(required<HTMLInputElement>("#audit-query").value);
    setStatus("Entitlement revoked.");
  } catch (error) {
    setStatus(error instanceof Error ? error.message : "Request failed.", true);
  }
});

required<HTMLFormElement>("#audit-search").addEventListener("submit", async (event) => {
  event.preventDefault();
  try {
    await loadAudit(required<HTMLInputElement>("#audit-query").value);
    setStatus("");
  } catch (error) {
    setStatus(error instanceof Error ? error.message : "Request failed.", true);
  }
});

required<HTMLButtonElement>("#logout").addEventListener("click", async () => {
  try {
    const result = await api("/api/admin/logout", { method: "POST", body: {} });
    if (!result?.redirectUrl) {
      throw new Error("Request failed.");
    }
    window.location.assign(result.redirectUrl);
  } catch (error) {
    setStatus(error instanceof Error ? error.message : "Request failed.", true);
  }
});

Promise.all([loadMe(), loadUsers(""), loadProducts(), loadAudit("")]).catch((error: unknown) => {
  setStatus(error instanceof Error ? error.message : "Request failed.", true);
});
