import Button from 'react-bootstrap/Button';
import Col from 'react-bootstrap/Col';
import Form from 'react-bootstrap/Form';
import Row from 'react-bootstrap/Row';
import { useEffect, useState } from "react";
import { useForm } from "react-hook-form"
import { callToast } from './Toaster';
import { errorMessage, http } from "../api/http";
import type { ExpenseData } from "./ViewExpenses";

type BankRow = { id: number; bankName: string; accountNumber: string; balance: number };
type CardRow = { id: number; name: string; cardNumber: string; availableLimit: number; limit: number };
type CashRow = { id: number; amount: number };

function SourcePreview({ paymentMethod, paymentId }: { paymentMethod?: number; paymentId?: number }) {
  const [balance, setBalance] = useState("Select a payment source to see its balance.");
  const [recent, setRecent] = useState<ExpenseData[]>([]);

  useEffect(() => {
    const method = Number(paymentMethod);
    const id = Number(paymentId);
    if (!method || !id) {
      setBalance("Select a payment source to see its balance.");
      setRecent([]);
      return;
    }

    let cancelled = false;
    const listUrl = method === 1
      ? "/api/rupeewise/Expense/GetCardExpensesInfo"
      : method === 2
        ? "/api/rupeewise/Expense/GetBankExpensesInfo"
        : "/api/rupeewise/Expense/GetCashExpensesInfo";

    const load = async () => {
      try {
        if (method === 1) {
          const cards = await http.get<CardRow[]>("/api/rupeewise/Card/GetAllCardsInfo");
          const card = cards.data.find((item) => item.id === id);
          if (!cancelled) {
            setBalance(card
              ? `${card.name} available limit: ${card.availableLimit}`
              : "That card is no longer available.");
          }
        } else if (method === 2) {
          const banks = await http.get<BankRow[]>("/api/rupeewise/Bank/GetAllBanksInfo");
          const bank = banks.data.find((item) => item.id === id);
          if (!cancelled) {
            setBalance(bank
              ? `${bank.bankName} balance: ${bank.balance}`
              : "That bank account is no longer available.");
          }
        } else {
          const wallets = await http.get<CashRow[]>("/api/rupeewise/Cash/GetCashInfo");
          const wallet = wallets.data.find((item) => item.id === id);
          if (!cancelled) {
            setBalance(wallet
              ? `Cash balance: ${wallet.amount}`
              : "That cash wallet is no longer available.");
          }
        }

        const expenses = await http.get<ExpenseData[]>(listUrl);
        if (!cancelled) {
          setRecent(expenses.data.filter((expense) => {
            const payment = expense.payment as { id?: number } | undefined;
            return payment?.id === id;
          }).slice(0, 5));
        }
      } catch (error) {
        if (!cancelled) {
          setBalance(errorMessage(error));
          setRecent([]);
        }
      }
    };

    void load();
    return () => {
      cancelled = true;
    };
  }, [paymentMethod, paymentId]);

  return (
    <div className="card">
      <div className="card-body text-start">
        <h2 className="h5">Source</h2>
        <p>{balance}</p>
        <h3 className="h6">Recent expenses</h3>
        {recent.length === 0 ? (
          <p className="mb-0">No recent expenses for this source.</p>
        ) : (
          <ul className="mb-0">
            {recent.map((expense) => (
              <li key={expense.id}>{expense.name}: {expense.amount} on {expense.date}</li>
            ))}
          </ul>
        )}
      </div>
    </div>
  );
}

export default function AddExpense() {

  type ExpenseFormData = {
    name: string;
    amount: number;
    date: string;
    expenseAction: number;
    paymentMethod: number;
    paymentId: number;
    expenseGroupId: number;
  };

  const {
    register,
    handleSubmit,
    watch,
    reset,
    formState: { isSubmitting },
  } = useForm<ExpenseFormData>()

  const [PaymentTypes, SetPaymentTypes] = useState<Record<string, number>>({});

  const [ExpenseCategories, SetExpenseCategories] = useState<Record<number, string>>({});

  const [PaymentOptions, SetPaymentOptions] = useState<Record<number, string>>({});

  const paymentMethod = watch("paymentMethod");
  const paymentId = watch("paymentId");

  const fetchPaymentTypes = async () => {
    try {
      const res = await http.get<Record<string, number>>("/api/rupeewise/Expense/GetPaymentMethods");
      SetPaymentTypes(res.data);
    } catch (error) {
      callToast("error", errorMessage(error));
    }
  };

  const fetchExpenseCategories = async () => {
    try {
      const res = await http.get<Record<number, string>>("/api/rupeewise/ExpenseGroup/GetExpenseCategories");
      SetExpenseCategories(res.data);
    } catch (error) {
      callToast("error", errorMessage(error));
    }
  };

  const fetchPaymentOptions = async () => {
    if (!paymentMethod) {
      SetPaymentOptions({});
      return;
    }

    try {
      const res = await http.get<Record<number, string>>("/api/rupeewise/Expense/GetPaymentSources", {
        params: {
          paymentMethod,
        },
      });
      SetPaymentOptions(res.data);
    } catch (error) {
      callToast("error", errorMessage(error));
    }
  };

  useEffect(() => {
    fetchExpenseCategories();
    fetchPaymentTypes();
  }, []);

  useEffect(() => {
    fetchPaymentOptions();
  }, [paymentMethod]);

  const onSubmit = async (data: ExpenseFormData) => {
    try {
      await http.post("/api/rupeewise/Expense/AddExpenseInfo", data);
      reset();
      callToast("success", "Expense added successfully");
    } catch (error) {
      callToast("error", errorMessage(error));
    }
  };

  return (
    <div className="container py-4">
      <div className="row g-4">
        <div className="col-md-5">
          <SourcePreview paymentMethod={paymentMethod} paymentId={paymentId} />
        </div>
        <div className="col-md-7">
          <Form
            className="text-start"
            onSubmit={handleSubmit(onSubmit)}
          >
            <Row className="mb-3">
              <Form.Group as={Col} controlId="expenseName">
                <Form.Label>Name</Form.Label>
                <Form.Control type="text" required maxLength={20} placeholder="Expense Name" {...register("name")} />
              </Form.Group>

              <Form.Group as={Col} controlId="expenseAmount">
                <Form.Label>Amount</Form.Label>
                <Form.Control type="number" min="1" required placeholder="Amount" {...register("amount")} />
              </Form.Group>
            </Row>

            <Form.Group className="mb-3" controlId="expenseDate">
              <Form.Label>Date</Form.Label>
              <Form.Control required type="date" {...register("date")} />
            </Form.Group>

            <Row className="mb-3">
              <Form.Group as={Col} controlId="expenseAction">
                <Form.Label>Action</Form.Label>
                <Form.Select defaultValue="" required {...register("expenseAction", { valueAsNumber: true })}>
                  <option value="" disabled>Choose...</option>
                  <option value="1">Credit</option>
                  <option value="2">Debit</option>
                </Form.Select>
              </Form.Group>

              <Form.Group as={Col} controlId="expenseType">
                <Form.Label>Payment Type</Form.Label>
                <Form.Select defaultValue="" required {...register("paymentMethod", { valueAsNumber: true })}>
                  <option value="" disabled>Choose...</option>
                  {Object.entries(PaymentTypes).map(([value, key]) => (
                    <option key={key} value={key}>{value}</option>
                  ))}
                </Form.Select>
              </Form.Group>
            </Row>

            {Number(paymentMethod) > 0 && (<Form.Group className="mb-3" controlId="PaymentOption">
              <Form.Label>Payment Option</Form.Label>
              <Form.Select defaultValue="" required {...register("paymentId", { valueAsNumber: true })}>
                <option value="" disabled>Choose...</option>
                {Object.entries(PaymentOptions).map(([key, value]) => (
                  <option key={key} value={key}>{value}</option>
                ))}
              </Form.Select>
            </Form.Group>)}

            <Form.Group className="mb-3" controlId="expenseCategory">
              <Form.Label>Category</Form.Label>
              <Form.Select defaultValue="" required {...register("expenseGroupId")}>
                <option value="" disabled>Choose...</option>
                {Object.entries(ExpenseCategories).map(([key, value]) => (
                  <option key={key} value={key}>{value}</option>
                ))}
              </Form.Select>
            </Form.Group>

            <Button className="mt-3" variant="primary" type="submit" disabled={isSubmitting}>
              Submit
            </Button>
          </Form>
        </div>
      </div>
    </div>
  );
}
