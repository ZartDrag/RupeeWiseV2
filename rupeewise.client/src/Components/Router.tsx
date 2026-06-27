import { BrowserRouter, Routes, Route } from "react-router-dom";
import Home from "./Home";
import ViewExpenses from "./ViewExpenses";
import AddExpense from "./AddExpense";
import AddGenericRecord from "./AddGenericRecord";
import { CARD_INFO_KEYS, DefaultCardInfo } from "../utils/cardModels";
import { BANK_INFO_KEYS, DefaultBankInfo } from "../utils/bankModels";
import {
  DefaultExpenseGroupInfo,
  EXPENSE_GROUP_KEYS,
} from "../utils/expenseGroupModel";
import ViewGenericRecords from "./ViewGenericRecords";

function Router() {
  return (
    <BrowserRouter>
      <Routes>
        <Route path="/" element={<Home />} />
        <Route path="/home" element={<Home />} />
        <Route path="/viewexpense" element={<ViewExpenses />} />
        <Route path="/addexpense" element={<AddExpense />} />
        <Route
          path="/AddCardInfo"
          element={
            <AddGenericRecord
              heading="Add Card Info"
              fieldMap={CARD_INFO_KEYS}
              url="/api/Card/AddUpdateCardInfo"
              data={DefaultCardInfo}
            />
          }
        />
        <Route
          path="/ViewCardInfo"
          element={
            <ViewGenericRecords
              heading="Card Information"
              url="/api/Card/GetAllCardsInfo"
              editUrl="/api/Card/AddUpdateCardInfo"
              valueKey="name"
              keyKey="cardNumber"
            />
          }
        />
        <Route
          path="/AddBankInfo"
          element={
            <AddGenericRecord
              heading="Add Bank Info"
              fieldMap={BANK_INFO_KEYS}
              url="/api/Bank/AddUpdateBankInfo"
              data={DefaultBankInfo}
            />
          }
        />
        <Route
          path="/ViewBankInfo"
          element={
            <ViewGenericRecords
              heading="Bank Information"
              url="/api/Bank/GetAllBanksInfo"
              editUrl="/api/Bank/AddUpdateBankInfo"
              valueKey="bankName"
              keyKey="accountNumber"
            />
          }
        />
        <Route
          path="/AddExpenseGroupInfo"
          element={
            <AddGenericRecord
              heading="Add Expense Group Info"
              fieldMap={EXPENSE_GROUP_KEYS}
              url="/api/ExpenseGroup/AddUpdateExpenseGroup"
              data={DefaultExpenseGroupInfo}
            />
          }
        />
        <Route
          path="/ViewExpenseGroupInfo"
          element={
            <ViewGenericRecords
              heading="Expense Group Information"
              url="/api/ExpenseGroup/GetAllExpenseGroups"
              editUrl="/api/ExpenseGroup/AddUpdateExpenseGroup"
              valueKey="name"
              keyKey="name"
            />
          }
        />
      </Routes>
    </BrowserRouter>
  );
}

export default Router;
