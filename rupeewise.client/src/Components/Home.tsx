

import { Link } from "react-router-dom";

export default function Home() {
  return (
    <div className="container py-4 text-start">
      <h1>RupeeWise</h1>
      <p>Track expenses, cards, banks, and cash for this account.</p>
      <div className="d-flex flex-wrap gap-2">
        <Link className="btn btn-primary" to="/rupeewise/addexpense">Add expense</Link>
        <Link className="btn btn-outline-primary" to="/rupeewise/viewexpense">View expenses</Link>
        <Link className="btn btn-outline-primary" to="/rupeewise/cash">Cash wallets</Link>
      </div>
    </div>
  );
}
