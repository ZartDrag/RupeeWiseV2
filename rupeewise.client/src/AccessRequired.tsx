import { Link } from "react-router-dom";

export default function AccessRequired() {
  return (
    <div className="portal-status-card">
      <p className="portal-kicker">Product</p>
      <h1 className="portal-title">Access Required</h1>
      <p>This account does not have access to that product. A platform admin can grant it.</p>
      <Link className="portal-open" to="/">Back to products</Link>
    </div>
  );
}
