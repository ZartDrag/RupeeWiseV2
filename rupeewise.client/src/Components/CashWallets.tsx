import { useEffect, useState } from "react";
import Button from "react-bootstrap/Button";
import Form from "react-bootstrap/Form";
import Modal from "react-bootstrap/Modal";
import { callToast } from "./Toaster";
import { errorMessage, http } from "../api/http";

type Wallet = { id: number; amount: number };
type Move = "add" | "deduct";

export default function CashWallets() {
  const [wallets, setWallets] = useState<Wallet[]>([]);
  const [loading, setLoading] = useState(true);
  const [createAmount, setCreateAmount] = useState("");
  const [creating, setCreating] = useState(false);
  const [move, setMove] = useState<Move | null>(null);
  const [active, setActive] = useState<Wallet | null>(null);
  const [amount, setAmount] = useState("");
  const [saving, setSaving] = useState(false);

  const load = async () => {
    setLoading(true);
    try {
      const response = await http.get<Wallet[]>("/api/rupeewise/Cash/GetCashInfo");
      setWallets(response.data);
    } catch (error) {
      callToast("error", errorMessage(error));
    } finally {
      setLoading(false);
    }
  };

  useEffect(() => {
    void load();
  }, []);

  const createWallet = async () => {
    const value = Number(createAmount);
    if (!Number.isFinite(value) || value < 0) {
      callToast("error", "Enter a starting amount of zero or more.");
      return;
    }
    setCreating(true);
    try {
      await http.post("/api/rupeewise/Cash/AddCashInfo", { amount: value });
      callToast("success", "Cash wallet created.");
      setCreateAmount("");
      await load();
    } catch (error) {
      callToast("error", errorMessage(error));
    } finally {
      setCreating(false);
    }
  };

  const applyMove = async () => {
    if (!active || !move) {
      return;
    }
    const value = Number(amount);
    if (!Number.isFinite(value) || value <= 0) {
      callToast("error", "Enter an amount greater than zero.");
      return;
    }
    setSaving(true);
    try {
      const url = move === "add" ? "/api/rupeewise/Cash/AddCash" : "/api/rupeewise/Cash/DeductCash";
      const response = await http.post<number>(url, { id: active.id, amount: value });
      callToast("success", `Cash updated. Balance: ${response.data}`);
      setMove(null);
      setActive(null);
      await load();
    } catch (error) {
      callToast("error", errorMessage(error));
    } finally {
      setSaving(false);
    }
  };

  const remove = async (wallet: Wallet) => {
    try {
      await http.delete("/api/rupeewise/Cash/DeleteCashInfo", { params: { cashId: wallet.id } });
      callToast("success", "Cash wallet deleted.");
      await load();
    } catch (error) {
      callToast("error", errorMessage(error));
    }
  };

  return (
    <div className="container py-4 text-start">
      <h1 className="h3">Cash wallets</h1>
      <div className="row g-2 align-items-end mb-4">
        <div className="col-sm-4">
          <Form.Label htmlFor="cash-create-amount">Starting amount</Form.Label>
          <Form.Control
            id="cash-create-amount"
            type="number"
            min="0"
            step="0.01"
            value={createAmount}
            onChange={(event) => setCreateAmount(event.target.value)}
          />
        </div>
        <div className="col-sm-auto">
          <Button type="button" disabled={creating} onClick={() => void createWallet()}>Create wallet</Button>
        </div>
      </div>
      {loading ? (
        <p>Loading...</p>
      ) : wallets.length === 0 ? (
        <p>No cash wallets yet.</p>
      ) : (
        <ul className="list-unstyled">
          {wallets.map((wallet) => (
            <li key={wallet.id} className="border rounded p-3 mb-2 d-flex flex-wrap justify-content-between gap-2">
              <span>Wallet {wallet.id}: {wallet.amount}</span>
              <span className="d-flex gap-2">
                <Button type="button" size="sm" onClick={() => { setActive(wallet); setMove("add"); setAmount(""); }}>Add</Button>
                <Button type="button" size="sm" variant="outline-primary" onClick={() => { setActive(wallet); setMove("deduct"); setAmount(""); }}>Deduct</Button>
                <Button type="button" size="sm" variant="outline-danger" onClick={() => void remove(wallet)}>Delete</Button>
              </span>
            </li>
          ))}
        </ul>
      )}
      <Modal show={move !== null} onHide={() => setMove(null)}>
        <Modal.Header closeButton>
          <Modal.Title>{move === "deduct" ? "Deduct cash" : "Add cash"}</Modal.Title>
        </Modal.Header>
        <Modal.Body>
          <Form.Label htmlFor="cash-move-amount">Amount</Form.Label>
          <Form.Control
            id="cash-move-amount"
            type="number"
            min="0.01"
            step="0.01"
            value={amount}
            onChange={(event) => setAmount(event.target.value)}
          />
        </Modal.Body>
        <Modal.Footer>
          <Button variant="secondary" type="button" onClick={() => setMove(null)}>Cancel</Button>
          <Button type="button" disabled={saving} onClick={() => void applyMove()}>Save</Button>
        </Modal.Footer>
      </Modal>
    </div>
  );
}
