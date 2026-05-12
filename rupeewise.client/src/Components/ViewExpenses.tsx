import { useEffect, useState } from "react";
import axios from "axios";
import Expense from "./Expense";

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


export default function ViewExpenses() {
  const [expenses, setExpenses] = useState<ExpenseData[]>([]);

  useEffect(() => {
    const fetchExpenses = async () => {
      try {
        const res = await axios.get("/api/Expense/GetAllExpensesInfo");
        setExpenses(res.data);
      } catch (error) {
        console.error(error);
      }
    };

    fetchExpenses();
  }, []);

  return (
    <div className="p-5 my-5">

      <div className="row">
      {expenses.map((expense) => {
        return (
        <><Expense key={expense.name} {...expense}/></>
        );
      })}
      </div>
 
    </div>
  );
}
