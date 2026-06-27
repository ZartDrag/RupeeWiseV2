import { BrowserRouter, Routes, Route } from "react-router-dom";
import Home from "./Home";
import ViewExpenses from "./ViewExpenses";
import AddExpense from "./AddExpense";
import AddGenericRecord from "./AddGenericRecord";
import { CARD_INFO_KEYS, DefaultCardInfo } from "../utils/cardModels";
import { BANK_INFO_KEYS, DefaultBankInfo } from "../utils/bankModels";
import { DefaultExpenseGroupInfo, EXPENSE_GROUP_KEYS } from "../utils/expenseGroupModel";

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
      </Routes>
    </BrowserRouter>
  );
}

export default Router;
