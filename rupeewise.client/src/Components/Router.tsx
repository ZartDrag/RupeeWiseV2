import { BrowserRouter, Routes, Route } from "react-router-dom";
import Home from "./Home";
import ViewExpenses from "./ViewExpenses";
import AddExpense from "./AddExpense";
import AddUpdateGenericRecord from "./AddGenericRecord";
import { CARD_INFO_KEYS, DefaultCardInfo } from "../utils/cardModels";
import { BANK_INFO_KEYS, DefaultBankInfo } from "../utils/bankModels";
import {
  DefaultExpenseGroupInfo,
  EXPENSE_GROUP_KEYS,
} from "../utils/expenseGroupModel";
import ViewGenericRecords from "./ViewGenericRecords";
import Box from "@mui/material/Box";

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
            <AddUpdateGenericRecord
              heading="Add Card Info"
              fieldMap={CARD_INFO_KEYS}
              mode="add"
              url="/api/Card/AddUpdateCardInfo"
              data={DefaultCardInfo}
            />
          }
        />
        <Route
          path="/ViewCardInfo"
          element={
            <ViewGenericRecords
              entity="Card"
              url="/api/Card/GetAllCardsInfo"
              editUrl="/api/Card/AddUpdateCardInfo"
              deleteUrl="/api/Card/DeleteCardInfo"
              valueKey="name"
              keyKey="cardNumber"
            />
          }
        />
        <Route
          path="/AddBankInfo"
          element={
            <AddUpdateGenericRecord
              heading="Add Bank Info"
              fieldMap={BANK_INFO_KEYS}
              mode="add"
              url="/api/Bank/AddUpdateBankInfo"
              data={DefaultBankInfo}
            />
          }
        />
        <Route
          path="/ViewBankInfo"
          element={
            <ViewGenericRecords
              entity="Bank"
              url="/api/Bank/GetAllBanksInfo"
              editUrl="/api/Bank/AddUpdateBankInfo"
              deleteUrl="/api/Bank/DeleteBankInfo"
              valueKey="bankName"
              keyKey="accountNumber"
            />
          }
        />
        <Route
          path="/AddExpenseGroupInfo"
          element={
            <AddUpdateGenericRecord
              heading="Add Expense Group Info"
              fieldMap={EXPENSE_GROUP_KEYS}
              mode="add"
              url="/api/ExpenseGroup/AddUpdateExpenseGroup"
              data={DefaultExpenseGroupInfo}
            />
          }
        />
        <Route
          path="/ViewExpenseGroupInfo"
          element={
            <ViewGenericRecords
              entity="ExpenseGroup"
              url="/api/ExpenseGroup/GetAllExpenseGroups"
              editUrl="/api/ExpenseGroup/AddUpdateExpenseGroup"
              deleteUrl="/api/ExpenseGroup/DeleteExpenseGroupInfo"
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
