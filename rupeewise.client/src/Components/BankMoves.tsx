import { useEffect, useState } from "react";
import Button from "react-bootstrap/Button";
import Form from "react-bootstrap/Form";
import Modal from "react-bootstrap/Modal";
import { callToast } from "./Toaster";
import { errorMessage, http } from "../api/http";

type BankRow = { id: number; accountNumber: string; bankName: string; balance: number };
type Mode = "deposit" | "withdraw" | "transfer";

export default function BankMoves({ onChanged }: { onChanged: () => void }) {
  const [banks, setBanks] = useState<BankRow[]>([]);
  const [mode, setMode] = useState<Mode | null>(null);
  const [accountNumber, setAccountNumber] = useState("");
  const [toAccount, setToAccount] = useState("");
  const [amount, setAmount] = useState("");
  const [liveBalance, setLiveBalance] = useState<string>("");
  const [saving, setSaving] = useState(false);

  const loadBanks = async () => {
    const response = await http.get<BankRow[]>("/api/rupeewise/Bank/GetAllBanksInfo");
    setBanks(response.data);
    return response.data;
  };

  useEffect(() => {
    loadBanks().catch((error: unknown) => callToast("error", errorMessage(error)));
  }, []);

  useEffect(() => {
    if (!mode || !accountNumber) {
      setLiveBalance("");
      return;
    }
    let cancelled = false;
    http.get<BankRow>("/api/rupeewise/Bank/GetBankInfo", { params: { accountNumber } })
      .then((response) => {
        if (!cancelled) {
          setLiveBalance(`${response.data.bankName} balance: ${response.data.balance}`);
        }
      })
      .catch((error: unknown) => {
        if (!cancelled) {
          setLiveBalance(errorMessage(error));
        }
      });
    return () => {
      cancelled = true;
    };
  }, [mode, accountNumber]);

  const open = async (next: Mode) => {
    try {
      const rows = await loadBanks();
      setAccountNumber(rows[0]?.accountNumber ?? "");
      setToAccount(rows[1]?.accountNumber ?? rows[0]?.accountNumber ?? "");
      setAmount("");
      setMode(next);
    } catch (error) {
      callToast("error", errorMessage(error));
    }
  };

  const submit = async () => {
    const value = Number(amount);
    if (!accountNumber || !Number.isFinite(value) || value <= 0) {
      callToast("error", "Enter an account and an amount greater than zero.");
      return;
    }
    setSaving(true);
    try {
      if (mode === "deposit") {
        const response = await http.post<number>("/api/rupeewise/Bank/DepositBankAmount", {
          accountNumber,
          amount: value,
        });
        callToast("success", `Deposited. New balance: ${response.data}`);
      } else if (mode === "withdraw") {
        const response = await http.post<number>("/api/rupeewise/Bank/WithdrawBankAmount", {
          accountNumber,
          amount: value,
        });
        callToast("success", `Withdrawn. New balance: ${response.data}`);
      } else if (mode === "transfer") {
        if (!toAccount || toAccount === accountNumber) {
          callToast("error", "Choose two different accounts.");
          setSaving(false);
          return;
        }
        await http.post("/api/rupeewise/Bank/TransferBankAmount", {
          fromBankAccount: accountNumber,
          toBankAccount: toAccount,
          amount: value,
        });
        callToast("success", "Transfer completed.");
      }
      setMode(null);
      onChanged();
      await loadBanks();
    } catch (error) {
      callToast("error", errorMessage(error));
    } finally {
      setSaving(false);
    }
  };

  const title = mode === "deposit" ? "Deposit" : mode === "withdraw" ? "Withdraw" : "Transfer";

  return (
    <div className="container pt-4 text-start">
      <div className="d-flex flex-wrap gap-2">
        <Button type="button" onClick={() => void open("deposit")}>Deposit</Button>
        <Button type="button" variant="outline-primary" onClick={() => void open("withdraw")}>Withdraw</Button>
        <Button type="button" variant="outline-primary" onClick={() => void open("transfer")}>Transfer</Button>
      </div>
      <Modal show={mode !== null} onHide={() => setMode(null)}>
        <Modal.Header closeButton>
          <Modal.Title>{title}</Modal.Title>
        </Modal.Header>
        <Modal.Body>
          <Form.Group className="mb-3">
            <Form.Label>{mode === "transfer" ? "From account" : "Account"}</Form.Label>
            <Form.Select value={accountNumber} onChange={(event) => setAccountNumber(event.target.value)}>
              {banks.map((bank) => (
                <option key={bank.accountNumber} value={bank.accountNumber}>
                  {bank.bankName} ({bank.accountNumber})
                </option>
              ))}
            </Form.Select>
          </Form.Group>
          {mode === "transfer" && (
            <Form.Group className="mb-3">
              <Form.Label>To account</Form.Label>
              <Form.Select value={toAccount} onChange={(event) => setToAccount(event.target.value)}>
                {banks.map((bank) => (
                  <option key={bank.accountNumber} value={bank.accountNumber}>
                    {bank.bankName} ({bank.accountNumber})
                  </option>
                ))}
              </Form.Select>
            </Form.Group>
          )}
          {liveBalance && <p>{liveBalance}</p>}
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
          <Button variant="secondary" type="button" onClick={() => setMode(null)}>Cancel</Button>
          <Button type="button" disabled={saving} onClick={() => void submit()}>Save</Button>
        </Modal.Footer>
      </Modal>
    </div>
  );
}
