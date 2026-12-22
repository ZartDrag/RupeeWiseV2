import { useEffect, useState } from "react";
import { Link } from "react-router-dom";
import Expense from "./Expense";
import { callToast } from "./Toaster";
import { errorMessage, http } from "../api/http";

type CardPayment = {
    cardNumber: string;
    name: string;
    limit: number;
    billingCycle: number;
    availableLimit: number;
    id: number;
};

type CashPayment = {
    amount: number;
  id: number;
};

type BankPayment = {
    accountNumber: string;
  bankName: string;
  balance: number;
  id: number;
};

export type ExpenseData  ={
  id: number;
  name: string;
  amount: number;
  date: string;
  expenseAction: string;
  paymentMethod: string;
  payment:CardPayment |CashPayment| BankPayment;
  expenseGroup: {
    id: number;
    name: string;
    limit: number;
    category: string;
  };
}


const filters = [
  { id: "all", label: "All", url: "/api/rupeewise/Expense/GetAllExpensesInfo" },
  { id: "bank", label: "Bank", url: "/api/rupeewise/Expense/GetBankExpensesInfo" },
  { id: "card", label: "Card", url: "/api/rupeewise/Expense/GetCardExpensesInfo" },
  { id: "cash", label: "Cash", url: "/api/rupeewise/Expense/GetCashExpensesInfo" },
] as const;

type FilterId = (typeof filters)[number]["id"];

export default function ViewExpenses() {
  const [filter, setFilter] = useState<FilterId>("all");
  const [expenses, setExpenses] = useState<ExpenseData[]>([]);
  const [loading, setLoading] = useState(true);

  const load = async (next: FilterId) => {
    const selected = filters.find((item) => item.id === next) ?? filters[0];
    setLoading(true);
    try {
      const res = await http.get<ExpenseData[]>(selected.url);
      setExpenses(res.data);
    } catch (error) {
      callToast("error", errorMessage(error));
    } finally {
      setLoading(false);
    }
  };

  useEffect(() => {
    void load(filter);
  }, [filter]);

  const remove = async (expenseId: number, updateAmount: boolean) => {
    try {
      await http.delete("/api/rupeewise/Expense/DeleteExpenseInfo", {
        params: { expenseId, updateAmount },
      });
      callToast(
        "success",
        updateAmount ? "Expense deleted and the balance was reversed." : "Expense deleted.",
      );
      await load(filter);
    } catch (error) {
      callToast("error", errorMessage(error));
    }
  };

  return (
    <div className="container py-4 text-start">
      <div className="d-flex justify-content-between align-items-center mb-3">
        <h1 className="h3 mb-0">Expenses</h1>
        <Link to="/rupeewise/addexpense">Add expense</Link>
      </div>
      <div className="btn-group mb-3" role="group" aria-label="Expense source">
        {filters.map((item) => (
          <button
            key={item.id}
            type="button"
            className={filter === item.id ? "btn btn-primary" : "btn btn-outline-primary"}
            aria-pressed={filter === item.id}
            onClick={() => setFilter(item.id)}
          >
            {item.label}
          </button>
        ))}
      </div>
      {loading ? (
        <p>Loading...</p>
      ) : expenses.length === 0 ? (
        <p>No expenses in this view.</p>
      ) : (
        <div className="row">
          {expenses.map((expense) => (
            <Expense key={expense.id} {...expense} onDelete={remove} />
          ))}
        </div>
      )}
    </div>
  );
}
