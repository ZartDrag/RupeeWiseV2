import { BrowserRouter, Routes, Route } from 'react-router-dom';
import Home from './Home';
import ViewExpenses from './ViewExpenses';
import AddExpense from './AddExpense';

function AppRoute() {
  return (
    <BrowserRouter>
    <Routes>
        <Route path="/" element={<Home />} />
        <Route path="/home" element={<Home />} />
        <Route path="/viewexpense" element={<ViewExpenses />} />
        <Route path="/addexpense" element={<AddExpense />} />
      </Routes>
    </BrowserRouter>
     
  )
}

export default AppRoute
