const statusLine = document.querySelector("#status");

function setStatus(message, isError) {
  statusLine.textContent = message || "";
  statusLine.className = isError ? "error" : "";
}

async function api(path, options) {
  const request = options || {};
  const headers = { "X-CSRF": "1" };
  if (request.body) {
    headers["Content-Type"] = "application/json";
  }
  const response = await fetch(path, {
    method: request.method || "GET",
    headers,
    body: request.body ? JSON.stringify(request.body) : undefined
  });
  const text = await response.text();
  let payload = null;
  if (text) {
    try {
      payload = JSON.parse(text);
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

function table(columns, rows) {
  if (!rows.length) {
    return "<p>None yet.</p>";
  }
  const head = columns.map((column) => `<th>${column.label}</th>`).join("");
  const body = rows.map((row) => `<tr>${columns.map((column) => `<td>${column.value(row)}</td>`).join("")}</tr>`).join("");
  return `<table><thead><tr>${head}</tr></thead><tbody>${body}</tbody></table>`;
}

function text(value) {
  return String(value ?? "").replace(/[&<>"]/g, (character) => ({
    "&": "&amp;",
    "<": "&lt;",
    ">": "&gt;",
    "\"": "&quot;"
  }[character]));
}

let selectedUserId = "";

async function loadMe() {
  const me = await api("/api/admin/me");
  document.querySelector("#admin-name").textContent = me.name || me.username || me.userId;
}

async function loadUsers(search) {
  const users = await api("/api/admin/users" + (search ? "?search=" + encodeURIComponent(search) : ""));
  document.querySelector("#users").innerHTML = table([
    { label: "Username", value: (user) => text(user.username) },
    { label: "Email", value: (user) => text(user.email) },
    { label: "Enabled", value: (user) => user.enabled ? "yes" : "no" },
    { label: "Actions", value: (user) => `<button type="button" data-select="${user.id}">Select</button> <button type="button" class="secondary" data-enabled="${user.id}" data-on="${user.enabled ? "false" : "true"}">${user.enabled ? "Disable" : "Enable"}</button> <button type="button" class="secondary" data-admin="${user.id}" data-on="true">Make platform admin</button>` }
  ], users);
}

async function loadProducts() {
  const products = await api("/api/admin/products");
  document.querySelector("#products").innerHTML = table([
    { label: "Code", value: (product) => text(product.code) },
    { label: "Name", value: (product) => text(product.name) },
    { label: "Active", value: (product) => product.isActive ? "yes" : "no" },
    { label: "Actions", value: (product) => `<button type="button" class="secondary" data-product="${product.code}" data-on="${product.isActive ? "false" : "true"}">${product.isActive ? "Disable" : "Enable"}</button>` }
  ], products);
}

async function loadEntitlements() {
  const host = document.querySelector("#entitlements");
  if (!selectedUserId) {
    host.innerHTML = "";
    return;
  }
  const rows = await api("/api/admin/users/" + selectedUserId + "/entitlements");
  host.innerHTML = table([
    { label: "Product", value: (row) => text(row.productCode) },
    { label: "Role", value: (row) => text(row.role) },
    { label: "Granted", value: (row) => text(row.grantedAt) }
  ], rows);
}

async function loadAudit(search) {
  const rows = await api("/api/admin/audit?take=100" + (search ? "&search=" + encodeURIComponent(search) : ""));
  document.querySelector("#audit").innerHTML = table([
    { label: "When", value: (row) => text(row.occurredAt) },
    { label: "Action", value: (row) => text(row.action) },
    { label: "Actor", value: (row) => text(row.actorUserId) },
    { label: "Target", value: (row) => text(row.targetUserId) },
    { label: "Product", value: (row) => text(row.productCode) },
    { label: "Previous", value: (row) => text(row.previousState) },
    { label: "New", value: (row) => text(row.newState) },
    { label: "Reason", value: (row) => text(row.reason) }
  ], rows);
}

document.querySelector("#user-search").addEventListener("submit", async (event) => {
  event.preventDefault();
  try {
    await loadUsers(document.querySelector("#user-query").value);
    setStatus("");
  } catch (error) {
    setStatus(error.message, true);
  }
});

document.querySelector("#user-create").addEventListener("submit", async (event) => {
  event.preventDefault();
  const form = event.currentTarget;
  const data = Object.fromEntries(new FormData(form).entries());
  try {
    await api("/api/admin/users", { method: "POST", body: data });
    form.reset();
    await loadUsers(document.querySelector("#user-query").value);
    await loadAudit(document.querySelector("#audit-query").value);
    setStatus("User created. No product access was granted.");
  } catch (error) {
    setStatus(error.message, true);
  }
});

document.querySelector("#users").addEventListener("click", async (event) => {
  const button = event.target.closest("button");
  if (!button) {
    return;
  }
  try {
    if (button.dataset.select) {
      selectedUserId = button.dataset.select;
      document.querySelector("#grant-user").value = selectedUserId;
      document.querySelector("#selected-user").textContent = "Selected user " + selectedUserId;
      await loadEntitlements();
      return;
    }
    if (button.dataset.enabled) {
      await api("/api/admin/users/" + button.dataset.enabled + "/enabled", {
        method: "POST",
        body: { enabled: button.dataset.on === "true" }
      });
      await loadUsers(document.querySelector("#user-query").value);
      await loadAudit(document.querySelector("#audit-query").value);
    }
    if (button.dataset.admin) {
      await api("/api/admin/users/" + button.dataset.admin + "/platform-admin", {
        method: "POST",
        body: { enabled: true }
      });
      await loadAudit(document.querySelector("#audit-query").value);
      setStatus("Platform admin granted.");
    }
  } catch (error) {
    setStatus(error.message, true);
  }
});

document.querySelector("#product-create").addEventListener("submit", async (event) => {
  event.preventDefault();
  const form = event.currentTarget;
  const data = Object.fromEntries(new FormData(form).entries());
  try {
    await api("/api/admin/products", { method: "POST", body: data });
    form.reset();
    await loadProducts();
    await loadAudit(document.querySelector("#audit-query").value);
    setStatus("Product registered.");
  } catch (error) {
    setStatus(error.message, true);
  }
});

document.querySelector("#products").addEventListener("click", async (event) => {
  const button = event.target.closest("button");
  if (!button || !button.dataset.product) {
    return;
  }
  try {
    await api("/api/admin/products/" + encodeURIComponent(button.dataset.product) + "/enabled", {
      method: "POST",
      body: { enabled: button.dataset.on === "true" }
    });
    await loadProducts();
    await loadAudit(document.querySelector("#audit-query").value);
  } catch (error) {
    setStatus(error.message, true);
  }
});

document.querySelector("#grant-form").addEventListener("submit", async (event) => {
  event.preventDefault();
  const data = Object.fromEntries(new FormData(event.currentTarget).entries());
  try {
    await api("/api/admin/entitlements/grant", { method: "POST", body: data });
    selectedUserId = data.userId;
    await loadEntitlements();
    await loadAudit(document.querySelector("#audit-query").value);
    setStatus("Entitlement granted.");
  } catch (error) {
    setStatus(error.message, true);
  }
});

document.querySelector("#revoke").addEventListener("click", async () => {
  const data = Object.fromEntries(new FormData(document.querySelector("#grant-form")).entries());
  try {
    await api("/api/admin/entitlements/revoke", {
      method: "POST",
      body: { userId: data.userId, productCode: data.productCode, reason: data.reason }
    });
    selectedUserId = data.userId;
    await loadEntitlements();
    await loadAudit(document.querySelector("#audit-query").value);
    setStatus("Entitlement revoked.");
  } catch (error) {
    setStatus(error.message, true);
  }
});

document.querySelector("#audit-search").addEventListener("submit", async (event) => {
  event.preventDefault();
  try {
    await loadAudit(document.querySelector("#audit-query").value);
    setStatus("");
  } catch (error) {
    setStatus(error.message, true);
  }
});

document.querySelector("#logout").addEventListener("click", async () => {
  try {
    const result = await api("/api/admin/logout", { method: "POST", body: {} });
    window.location.assign(result.redirectUrl);
  } catch (error) {
    setStatus(error.message, true);
  }
});

Promise.all([loadMe(), loadUsers(""), loadProducts(), loadAudit("")]).catch((error) => setStatus(error.message, true));
