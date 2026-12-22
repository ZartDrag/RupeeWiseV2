import { Link } from "react-router-dom";
import { products } from "./products";
import { useSession } from "./session";

export default function Portal() {
  const session = useSession();
  const entitled = new Set(session.entitlements);
  const known = products.filter((product) => entitled.has(product.code));
  const unknown = session.entitlements.filter(
    (code) => !products.some((product) => product.code === code),
  );

  if (session.entitlements.length === 0) {
    return (
      <div className="container py-4">
        <h1>Products</h1>
        <p>No products are assigned to this account.</p>
      </div>
    );
  }

  return (
    <div className="container py-4">
      <h1>Products</h1>
      <div className="row g-3">
        {known.map((product) => (
          <div className="col-md-4" key={product.code}>
            <div className="card h-100">
              <div className="card-body">
                <h2 className="h5 card-title">{product.title}</h2>
                <Link className="btn btn-primary" to={product.path}>
                  Open
                </Link>
              </div>
            </div>
          </div>
        ))}
        {unknown.map((code) => (
          <div className="col-md-4" key={code}>
            <div className="card h-100">
              <div className="card-body">
                <h2 className="h5 card-title">{code}</h2>
                <p className="card-text mb-0">This product is not available in the portal yet.</p>
              </div>
            </div>
          </div>
        ))}
      </div>
    </div>
  );
}
