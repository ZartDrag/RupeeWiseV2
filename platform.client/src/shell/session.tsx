import { createContext, useContext, useEffect, useState, type ReactNode } from "react";

function loginRedirect() {
  const returnUrl = window.location.pathname + window.location.search;
  window.location.assign("/bff/login?returnUrl=" + encodeURIComponent(returnUrl));
}

export type Session = {
  userId: string | null;
  username: string | null;
  name: string | null;
  email: string | null;
  entitlements: string[];
  platformAdmin: boolean;
};

const SessionContext = createContext<Session | null>(null);

export function useSession() {
  const session = useContext(SessionContext);
  if (!session) {
    throw new Error("useSession must be used inside SessionProvider");
  }
  return session;
}

export function SessionProvider({ children }: { children: ReactNode }) {
  const [session, setSession] = useState<Session | null>(null);
  const [failed, setFailed] = useState(false);

  useEffect(() => {
    let cancelled = false;
    fetch("/bff/me", { credentials: "same-origin" })
      .then(async (response) => {
        if (response.status === 401) {
          loginRedirect();
          return;
        }
        if (!response.ok) {
          throw new Error(String(response.status));
        }
        const body = (await response.json()) as Session;
        if (!cancelled) {
          setSession({
            userId: body.userId ?? null,
            username: body.username ?? null,
            name: body.name ?? null,
            email: body.email ?? null,
            entitlements: Array.isArray(body.entitlements) ? body.entitlements : [],
            platformAdmin: body.platformAdmin === true,
          });
        }
      })
      .catch(() => {
        if (!cancelled) {
          setFailed(true);
        }
      });
    return () => {
      cancelled = true;
    };
  }, []);

  if (failed) {
    return (
      <div className="shell">
        <main className="shell-main">
          <div className="portal-status-card">
            <h1 className="portal-title">Account unavailable</h1>
            <p>The sign-in service did not return an account.</p>
            <a className="portal-open" href="/bff/login?returnUrl=%2F">Sign in</a>
          </div>
        </main>
      </div>
    );
  }

  if (!session) {
    return (
      <div className="shell">
        <main className="shell-main">
          <p className="portal-status">Loading your account…</p>
        </main>
      </div>
    );
  }

  return <SessionContext.Provider value={session}>{children}</SessionContext.Provider>;
}

export async function signOut() {
  const response = await fetch("/bff/logout", {
    method: "POST",
    credentials: "same-origin",
    headers: {
      "X-CSRF": "1",
      Accept: "application/json",
    },
  });
  if (response.ok) {
    const body = (await response.json()) as { redirectUrl?: string };
    if (body.redirectUrl) {
      window.location.assign(body.redirectUrl);
      return;
    }
  }
  window.location.assign("/");
}
