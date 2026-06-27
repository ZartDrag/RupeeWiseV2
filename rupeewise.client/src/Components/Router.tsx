import { BrowserRouter, Routes, Route } from "react-router-dom";
import Home from "./Home";
import ViewExpenses from "./ViewExpenses";
import AddExpense from "./AddExpense";
import AddGenericRecord from "./AddGenericRecord";
import { CARD_INFO_KEYS } from "../utils/cardModels";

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
            />
          }
        />
      </Routes>
    </BrowserRouter>
  );
}

export default Router;
