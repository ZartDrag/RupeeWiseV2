import { Link } from "react-router-dom";

export default function AccessRequired() {
  return (
    <div className="container py-4">
      <h1>Access Required</h1>
      <p>This account does not have access to that product. A platform admin can grant it.</p>
      <Link to="/">Back to products</Link>
    </div>
  );
}
