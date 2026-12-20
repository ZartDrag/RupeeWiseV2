import { lazy, Suspense, type ReactNode } from "react";
import { BrowserRouter, Link, Route, Routes } from "react-router-dom";
import AccessRequired from "./AccessRequired";
import Portal from "./Portal";
import { products } from "./products";
import { SessionProvider, signOut, useSession } from "./session";
import "./shell.css";

const RupeeWiseApp = lazy(() => import("../App"));

function ShellBar() {
  const session = useSession();
  const label = session.name || session.username || "Account";
  return (
    <header className="shell-bar">
      <Link to="/">RupeeWise</Link>
      <div className="d-flex align-items-center gap-3">
        <span>{label}</span>
        <button className="btn btn-sm btn-outline-light" type="button" onClick={() => void signOut()}>
          Sign out
        </button>
      </div>
    </header>
  );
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
            path="/rupeewise/*"
            element={
              <RequireProduct code={products[0].code}>
                <Suspense fallback={<p className="container py-4">Loading RupeeWise…</p>}>
                  <RupeeWiseApp />
                </Suspense>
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
