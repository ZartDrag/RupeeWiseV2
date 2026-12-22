import { useEffect, useState } from "react";
import Button from "react-bootstrap/Button";
import Form from "react-bootstrap/Form";
import Modal from "react-bootstrap/Modal";
import { callToast } from "./Toaster";
import { errorMessage, http } from "../api/http";

type CardRow = {
  id: number;
  cardNumber: string;
  name: string;
  limit: number;
  availableLimit: number;
};

export default function CardTools({ onChanged }: { onChanged: () => void }) {
  const [cards, setCards] = useState<CardRow[]>([]);
  const [limits, setLimits] = useState<Record<string, number>>({});
  const [open, setOpen] = useState(false);
  const [cardNumber, setCardNumber] = useState("");
  const [amount, setAmount] = useState("");
  const [saving, setSaving] = useState(false);

  const load = async () => {
    const [cardResponse, limitResponse] = await Promise.all([
      http.get<CardRow[]>("/api/rupeewise/Card/GetAllCardsInfo"),
      http.get<Record<string, number>>("/api/rupeewise/Card/GetAllCardLimits"),
    ]);
    setCards(cardResponse.data);
    setLimits(limitResponse.data);
    return cardResponse.data;
  };

  useEffect(() => {
    load().catch((error: unknown) => callToast("error", errorMessage(error)));
  }, []);

  const repay = async () => {
    const value = Number(amount);
    if (!cardNumber || !Number.isFinite(value) || value <= 0) {
      callToast("error", "Choose a card and an amount greater than zero.");
      return;
    }
    setSaving(true);
    try {
      const response = await http.post<number>("/api/rupeewise/Card/CardRepayment", {
        cardNumber,
        repaymentAmount: value,
      });
      callToast("success", `Repayment saved. Available limit: ${response.data}`);
      setOpen(false);
      setAmount("");
      await load();
      onChanged();
    } catch (error) {
      callToast("error", errorMessage(error));
    } finally {
      setSaving(false);
    }
  };

  return (
    <div className="container pt-4 text-start">
      <div className="d-flex justify-content-between align-items-center mb-3">
        <h2 className="h5 mb-0">Available limits</h2>
        <Button
          type="button"
          onClick={() => {
            setCardNumber(cards[0]?.cardNumber ?? "");
            setAmount("");
            setOpen(true);
          }}
        >
          Repay card
        </Button>
      </div>
      {cards.length === 0 ? (
        <p>No cards yet. Limits appear here after you add one.</p>
      ) : (
        <ul>
          {cards.map((card) => (
            <li key={card.cardNumber}>
              {card.name}: available {card.availableLimit}
              {limits[card.name] !== undefined ? `, limit ${limits[card.name]}` : ""}
            </li>
          ))}
        </ul>
      )}
      <Modal show={open} onHide={() => setOpen(false)}>
        <Modal.Header closeButton>
          <Modal.Title>Card repayment</Modal.Title>
        </Modal.Header>
        <Modal.Body>
          <Form.Group className="mb-3">
            <Form.Label>Card</Form.Label>
            <Form.Select value={cardNumber} onChange={(event) => setCardNumber(event.target.value)}>
              {cards.map((card) => (
                <option key={card.cardNumber} value={card.cardNumber}>
                  {card.name} ({card.cardNumber}) available {card.availableLimit}
                </option>
              ))}
            </Form.Select>
          </Form.Group>
          <Form.Group>
            <Form.Label>Amount</Form.Label>
            <Form.Control
              type="number"
              min="0.01"
              step="0.01"
              value={amount}
              onChange={(event) => setAmount(event.target.value)}
            />
          </Form.Group>
        </Modal.Body>
        <Modal.Footer>
          <Button variant="secondary" type="button" onClick={() => setOpen(false)}>Cancel</Button>
          <Button type="button" disabled={saving} onClick={() => void repay()}>Save</Button>
        </Modal.Footer>
      </Modal>
    </div>
  );
}
