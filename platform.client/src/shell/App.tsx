import { Component, lazy, Suspense, useEffect, useId, useRef, useState, type ReactNode } from "react";
import { BrowserRouter, Link, Route, Routes, useLocation } from "react-router-dom";
import AdminConsole from "../admin/AdminConsole";
import AccessRequired from "./AccessRequired";
import Portal from "./Portal";
import { products } from "./products";
import { SessionProvider, signOut, useSession } from "./session";
import "./shell.css";

const RupeeWiseApp = lazy(() => import("rupeewise/App"));

class RemoteErrorBoundary extends Component<{ children: ReactNode }, { failed: boolean }> {
  state = { failed: false };

  static getDerivedStateFromError() {
    return { failed: true };
  }

  render() {
    if (this.state.failed) {
      return (
        <div className="portal-status-card">
          <p className="portal-kicker">Product</p>
          <h1 className="portal-title">RupeeWise did not load</h1>
          <p>Refresh the page. The product server must be running.</p>
        </div>
      );
    }
    return this.props.children;
  }
}

function GridIcon() {
  return (
    <svg className="shell-icon" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2" strokeLinecap="round" strokeLinejoin="round" aria-hidden="true">
      <rect width="7" height="7" x="3" y="3" rx="1" />
      <rect width="7" height="7" x="14" y="3" rx="1" />
      <rect width="7" height="7" x="14" y="14" rx="1" />
      <rect width="7" height="7" x="3" y="14" rx="1" />
    </svg>
  );
}

function ShieldIcon() {
  return (
    <svg className="shell-icon is-warn" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2" strokeLinecap="round" strokeLinejoin="round" aria-hidden="true">
      <path d="M20 13c0 5-3.5 7.5-7.66 8.95a1 1 0 0 1-.67-.01C7.5 20.5 4 18 4 13V6a1 1 0 0 1 1-1c2 0 4.5-1.2 6.24-2.72a1.17 1.17 0 0 1 1.52 0C14.51 3.81 17 5 19 5a1 1 0 0 1 1 1z" />
    </svg>
  );
}

function ShellBar() {
  const session = useSession();
  const location = useLocation();
  const label = session.name || session.username || "Account";
  const switcherId = useId();
  const accountId = useId();
  const switcherRef = useRef<HTMLDivElement>(null);
  const accountRef = useRef<HTMLDivElement>(null);
  const [switcherOpen, setSwitcherOpen] = useState(false);
  const [accountOpen, setAccountOpen] = useState(false);
  const entitled = new Set(session.entitlements);
  const known = products.filter((product) => entitled.has(product.code));
  const onPortal = location.pathname === "/";
  const onAdmin = location.pathname === "/admin";

  useEffect(() => {
    setSwitcherOpen(false);
    setAccountOpen(false);
  }, [location.pathname]);

  useEffect(() => {
    function onPointerDown(event: MouseEvent) {
      const target = event.target;
      if (!(target instanceof Node)) {
        return;
      }
      if (switcherRef.current && !switcherRef.current.contains(target)) {
        setSwitcherOpen(false);
      }
      if (accountRef.current && !accountRef.current.contains(target)) {
        setAccountOpen(false);
      }
    }

    function onKeyDown(event: KeyboardEvent) {
      if (event.key === "Escape") {
        setSwitcherOpen(false);
        setAccountOpen(false);
      }
    }

    document.addEventListener("mousedown", onPointerDown);
    document.addEventListener("keydown", onKeyDown);
    return () => {
      document.removeEventListener("mousedown", onPointerDown);
      document.removeEventListener("keydown", onKeyDown);
    };
  }, []);

  return (
    <header className="shell-bar">
      <div className="shell-bar-inner">
        <div className="shell-brand-group">
          <Link className="shell-brand" to="/" title="Back to products">
            <span className="shell-mark" aria-hidden="true" />
            <span className="shell-wordmark">RupeeWise</span>
          </Link>
          <span className="shell-slash" aria-hidden="true">/</span>
          <div className="shell-switcher" ref={switcherRef}>
            <button
              type="button"
              className="shell-switcher-btn"
              aria-expanded={switcherOpen}
              aria-controls={switcherId}
              onClick={() => {
                setSwitcherOpen((open) => !open);
                setAccountOpen(false);
              }}
            >
              {onAdmin ? <ShieldIcon /> : <GridIcon />}
              <span>{onAdmin ? "Platform Admin" : "Products"}</span>
              <svg className="shell-icon" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2" strokeLinecap="round" strokeLinejoin="round" aria-hidden="true">
                <path d="m6 9 6 6 6-6" />
              </svg>
            </button>
            {switcherOpen ? (
              <div className="shell-menu" id={switcherId} role="menu">
                <Link
                  className={onPortal ? "shell-menu-item is-current" : "shell-menu-item"}
                  to="/"
                  role="menuitem"
                  aria-current={onPortal ? "page" : undefined}
                >
                  <GridIcon />
                  <span>{session.platformAdmin ? "Products Hub" : "All products"}</span>
                </Link>
                {session.platformAdmin ? (
                  <Link
                    className={onAdmin ? "shell-menu-item shell-menu-row is-current" : "shell-menu-item shell-menu-row"}
                    to="/admin"
                    role="menuitem"
                    aria-current={onAdmin ? "page" : undefined}
                  >
                    <span className="shell-menu-copy">
                      <span className="shell-dot is-admin" aria-hidden="true" />
                      <span className="shell-menu-title">Platform Admin</span>
                    </span>
                    {onAdmin ? <span className="portal-badge is-warn">Active</span> : null}
                  </Link>
                ) : null}
                {known.length > 0 ? <div className="shell-menu-label">Your products</div> : null}
                {known.map((product) => {
                  const current = location.pathname === product.path || location.pathname.startsWith(`${product.path}/`);
                  return (
                    <Link
                      key={product.code}
                      className={current ? "shell-menu-item shell-menu-row is-current" : "shell-menu-item shell-menu-row"}
                      to={product.path}
                      role="menuitem"
                      aria-current={current ? "page" : undefined}
                    >
                      <span className="shell-menu-copy">
                        <span className="shell-dot" aria-hidden="true" />
                        <span className="shell-menu-title">{product.title}</span>
                      </span>
                      <span className="portal-badge">Entitled</span>
                    </Link>
                  );
                })}
              </div>
            ) : null}
          </div>
        </div>

        <div className="shell-actions">
          <div className="shell-account" ref={accountRef}>
            <button
              type="button"
              className="shell-account-btn"
              aria-expanded={accountOpen}
              aria-controls={accountId}
              onClick={() => {
                setAccountOpen((open) => !open);
                setSwitcherOpen(false);
              }}
            >
              <span className={session.platformAdmin ? "shell-realm is-admin" : "shell-realm"}>
                {session.platformAdmin ? "admin · Realm1" : "BFF · Realm1"}
              </span>
              <svg className="shell-icon" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2" strokeLinecap="round" strokeLinejoin="round" aria-hidden="true">
                <path d="M19 21v-2a4 4 0 0 0-4-4H9a4 4 0 0 0-4 4v2" />
                <circle cx="12" cy="7" r="4" />
              </svg>
              <span className="shell-account-name">{label}</span>
            </button>
            {accountOpen ? (
              <div className="shell-popover" id={accountId}>
                <p className="shell-popover-kicker">Account</p>
                <div className="shell-popover-row">
                  <span>Name</span>
                  <strong>{session.name || "—"}</strong>
                </div>
                <div className="shell-popover-row">
                  <span>Username</span>
                  <strong>{session.username || "—"}</strong>
                </div>
                <div className="shell-popover-row">
                  <span>Email</span>
                  <strong>{session.email || "—"}</strong>
                </div>
              </div>
            ) : null}
          </div>
          <button className="shell-signout" type="button" onClick={() => void signOut()}>
            Sign out
          </button>
        </div>
      </div>
    </header>
  );
}

function RequirePlatformAdmin({ children }: { children: ReactNode }) {
  const session = useSession();
  if (!session.platformAdmin) {
    return (
      <div className="portal-status-card">
        <p className="portal-kicker">Platform admin</p>
        <h1 className="portal-title">Access Required</h1>
        <p>This account is not a platform admin.</p>
        <Link className="portal-open" to="/">Back to products</Link>
      </div>
    );
  }
  return children;
}

function RequireProduct({ code, children }: { code: string; children: ReactNode }) {
  const session = useSession();
  if (!session.entitlements.includes(code)) {
    return <AccessRequired />;
  }
  return children;
}

function ShellRoutes() {
  return (
    <div className="shell">
      <ShellBar />
      <main className="shell-main">
        <Routes>
          <Route path="/" element={<Portal />} />
          <Route
            path="/admin"
            element={
              <RequirePlatformAdmin>
                <AdminConsole />
              </RequirePlatformAdmin>
            }
          />
          <Route
            path="/rupeewise/*"
            element={
              <RequireProduct code={products[0].code}>
                <RemoteErrorBoundary>
                  <Suspense fallback={<p className="portal-status">Loading RupeeWise…</p>}>
                    <RupeeWiseApp />
                  </Suspense>
                </RemoteErrorBoundary>
              </RequireProduct>
            }
          />
        </Routes>
      </main>
    </div>
  );
}

export default function ShellApp() {
  return (
    <BrowserRouter>
      <SessionProvider>
        <ShellRoutes />
      </SessionProvider>
    </BrowserRouter>
  );
}
