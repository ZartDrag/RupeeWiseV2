import { useState } from "react";
import { Routes, Route } from "react-router-dom";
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
import BankMoves from "./BankMoves";
import CardTools from "./CardTools";
import CashWallets from "./CashWallets";

function CardsPage() {
  const [refreshKey, setRefreshKey] = useState(0);
  return (
    <>
      <CardTools onChanged={() => setRefreshKey((value) => value + 1)} />
      <ViewGenericRecords
        entity="Card"
        url="/api/rupeewise/Card/GetAllCardsInfo"
        editUrl="/api/rupeewise/Card/AddUpdateCardInfo"
        deleteUrl="/api/rupeewise/Card/DeleteCardInfo"
        valueKey="name"
        keyKey="cardNumber"
        addPath="/rupeewise/AddCardInfo"
        refreshKey={refreshKey}
      />
    </>
  );
}

function BanksPage() {
  const [refreshKey, setRefreshKey] = useState(0);
  return (
    <>
      <BankMoves onChanged={() => setRefreshKey((value) => value + 1)} />
      <ViewGenericRecords
        entity="Bank"
        url="/api/rupeewise/Bank/GetAllBanksInfo"
        editUrl="/api/rupeewise/Bank/AddUpdateBankInfo"
        deleteUrl="/api/rupeewise/Bank/DeleteBankInfo"
        valueKey="bankName"
        keyKey="accountNumber"
        addPath="/rupeewise/AddBankInfo"
        refreshKey={refreshKey}
      />
    </>
  );
}

function Router() {
  return (
    <Routes>
      <Route index element={<Home />} />
      <Route path="home" element={<Home />} />
      <Route path="viewexpense" element={<ViewExpenses />} />
      <Route path="addexpense" element={<AddExpense />} />
      <Route path="cash" element={<CashWallets />} />
      <Route
        path="AddCardInfo"
        element={
          <AddUpdateGenericRecord
            heading="Add Card Info"
            fieldMap={CARD_INFO_KEYS}
            mode="add"
            url="/api/rupeewise/Card/AddUpdateCardInfo"
            data={DefaultCardInfo}
          />
        }
      />
      <Route path="ViewCardInfo" element={<CardsPage />} />
      <Route
        path="AddBankInfo"
        element={
          <AddUpdateGenericRecord
            heading="Add Bank Info"
            fieldMap={BANK_INFO_KEYS}
            mode="add"
            url="/api/rupeewise/Bank/AddUpdateBankInfo"
            data={DefaultBankInfo}
          />
        }
      />
      <Route path="ViewBankInfo" element={<BanksPage />} />
      <Route
        path="AddExpenseGroupInfo"
        element={
          <AddUpdateGenericRecord
            heading="Add Expense Group Info"
            fieldMap={EXPENSE_GROUP_KEYS}
            mode="add"
            url="/api/rupeewise/ExpenseGroup/AddUpdateExpenseGroup"
            data={DefaultExpenseGroupInfo}
          />
        }
      />
      <Route
        path="ViewExpenseGroupInfo"
        element={
          <ViewGenericRecords
            entity="ExpenseGroup"
            url="/api/rupeewise/ExpenseGroup/GetAllExpenseGroups"
            editUrl="/api/rupeewise/ExpenseGroup/AddUpdateExpenseGroup"
            deleteUrl="/api/rupeewise/ExpenseGroup/DeleteExpenseGroupInfo"
            valueKey="name"
            keyKey="name"
            deleteQueryKey="expenseGroupName"
            addPath="/rupeewise/AddExpenseGroupInfo"
          />
        }
      />
    </Routes>
  );
}

export default Router;
