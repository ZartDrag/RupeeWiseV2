import Card from "react-bootstrap/Card";
import Accordion from "react-bootstrap/Accordion";
import type { ExpenseData } from "./ViewExpenses";


function Expense(prop: ExpenseData) {

  const paymentRendring = (paymentMethod:any, payment: any)=>{
     switch(paymentMethod){
      case "Card":
        return(<div className="text-start d-flex flex-column">
          <p className="text-center">Card</p>
          <span>Card Number: {payment.cardNumber}</span>
          <span>Card Name: {payment.name}</span>
          <span>Card Limit: {payment.limit}</span>
          <span>Billing Cycle: {payment.billingCycle}</span>
          <span>Avaialble Limit: {payment.availableLimit}</span>
        </div>);
        case "Bank":
        return(<div className="d-flex flex-column">
          <p>Bank</p>
          <span>Bank Account Number: {payment.accountNumber}</span>
          <span>Bank Name: {payment.bankName}</span>
          <span>Balance: {payment.balance}</span>
        </div>);
        case "Cash":
        return(<div className="d-flex flex-column">
          <p>Cash</p>
          <span>Available Balance: {payment.amount}</span>
        </div>);
        default:
        return null;
     }
  }
  return (
    <div className="col-lg d-flex justify-content-center my-4">
      <Card style={{ width: "22rem"}}>
        <Card.Body>
          <Card.Title className="d-flex justify-content-between">
            <span>{prop.name}</span>
            <span>&#8377;{prop.amount}</span>
          </Card.Title>
          <Card.Text>
            <span className="text-muted">{prop.date}</span>
            <p>
              Expense Action: <span className="text-success">{prop.expenseAction}</span>
            </p>
            <Accordion>
              <Accordion.Item eventKey="0">
                <Accordion.Header>Payment Mode</Accordion.Header>
                <Accordion.Body >
                 {paymentRendring(prop.paymentMethod, prop.payment)}
                </Accordion.Body>
              </Accordion.Item>
              <Accordion.Item eventKey="1">
                <Accordion.Header>Expense Category</Accordion.Header>
                <Accordion.Body>
                  <p>{prop.expenseGroup.name}</p>
                  <p className="d-flex flex-column">
                    <span className="text-muted">{prop.expenseGroup.category}</span>
                  <span>Limit: &#8377;{prop.expenseGroup.limit}</span>
                  </p>
                </Accordion.Body>
              </Accordion.Item>
            </Accordion>
          </Card.Text>
        </Card.Body>
      </Card>
    </div>
  );
}

export default Expense;
