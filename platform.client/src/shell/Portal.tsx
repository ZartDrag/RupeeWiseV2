import { Link } from "react-router-dom";
import { products } from "./products";
import { useSession } from "./session";

function entitlementCount(count: number) {
  if (count === 1) {
    return "1 active entitlement";
  }
  return `${count} active entitlements`;
}

export default function Portal() {
  const session = useSession();
  const label = session.name || session.username || "this account";
  const entitled = new Set(session.entitlements);
  const known = products.filter((product) => entitled.has(product.code));
  const unknown = session.entitlements.filter(
    (code) => !products.some((product) => product.code === code),
  );

  return (
    <div className="portal">
      <header className="portal-head">
        <div>
          <p className="portal-kicker">Unified Shell · Active Session</p>
          <h1 className="portal-title">Products</h1>
        </div>
        <p className="portal-signed-in">
          Signed in as <strong>{label}</strong>
          {" · "}
          <span>{entitlementCount(session.entitlements.length)}</span>
        </p>
      </header>

      {session.entitlements.length === 0 ? (
        <p className="portal-empty">No products are assigned to this account.</p>
      ) : null}

      <div className="portal-grid">
        {known.map((product) => (
          <article className="portal-card" key={product.code}>
            <div>
              <div className="portal-card-top">
                <div className="portal-card-name">
                  <span className="portal-card-dot" aria-hidden="true" />
                  <h2>{product.title}</h2>
                </div>
                <span className="portal-badge">Entitled</span>
              </div>
              <p className="portal-summary">{product.summary}</p>
            </div>
            <div className="portal-card-foot">
              <Link className="portal-open" to={product.path}>
                Open
              </Link>
              <code className="portal-path">{product.path}</code>
            </div>
          </article>
        ))}

        {session.platformAdmin ? (
          <article className="portal-card">
            <div>
              <div className="portal-card-top">
                <div className="portal-card-name">
                  <span className="portal-card-dot is-admin" aria-hidden="true" />
                  <h2>Admin portal</h2>
                </div>
                <span className="portal-badge is-warn">Platform admin</span>
              </div>
              <p className="portal-summary">
                Users, products, entitlements, and the authorization audit.
              </p>
            </div>
            <div className="portal-card-foot">
              <Link className="portal-open" to="/admin">
                Open
              </Link>
              <code className="portal-path">/admin</code>
            </div>
          </article>
        ) : null}

        {unknown.map((code) => (
          <article className="portal-card" key={code}>
            <div>
              <div className="portal-card-top">
                <div className="portal-card-name">
                  <h2>{code}</h2>
                </div>
                <span className="portal-badge is-muted">Not available</span>
              </div>
              <p className="portal-summary">This product is not available in the portal yet.</p>
            </div>
          </article>
        ))}

        <article className="portal-soon">
          <svg viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2" strokeLinecap="round" strokeLinejoin="round" aria-hidden="true">
            <path d="M9.937 15.5A2 2 0 0 0 8.5 14.063l-6.135-1.582a.5.5 0 0 1 0-.962L8.5 9.936A2 2 0 0 0 9.937 8.5l1.582-6.135a.5.5 0 0 1 .963 0L14.063 8.5A2 2 0 0 0 15.5 9.937l6.135 1.581a.5.5 0 0 1 0 .964L15.5 14.063a2 2 0 0 0-1.437 1.437l-1.582 6.135a.5.5 0 0 1-.963 0z" />
            <path d="M20 3v4" />
            <path d="M22 5h-4" />
            <path d="M4 17v2" />
            <path d="M5 18H3" />
          </svg>
          <h2>More products coming soon</h2>
          <p>Future products open from this same portal.</p>
        </article>
      </div>
    </div>
  );
}
