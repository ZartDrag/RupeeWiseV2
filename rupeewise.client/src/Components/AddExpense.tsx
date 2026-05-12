import Button from 'react-bootstrap/Button';
import Col from 'react-bootstrap/Col';
import Form from 'react-bootstrap/Form';
import Row from 'react-bootstrap/Row';

export default function AddExpense() {
  return (
    <div className="container">
  <div className="row">
    <div className="col-md-6 position-absolute start-0"  style={{top:"150px"}}>
      nhg
    </div>
    <div className="col-md-6 position-absolute start-50" style={{top:"150px"}}>
      <Form style={{width:"70%", marginLeft:"150px"}} className="text-start">
      <Row className="mb-3">
        <Form.Group as={Col} controlId="expenseName">
          <Form.Label>Name</Form.Label>
          <Form.Control type="text" placeholder="Enter email" />
        </Form.Group>

        <Form.Group as={Col} controlId="expenseAmount">
          <Form.Label>Amount</Form.Label>
          <Form.Control type="number" placeholder="Password" />
        </Form.Group>
      </Row>

      <Form.Group className="mb-3" controlId="expenseDate">
        <Form.Label>Date</Form.Label>
        <Form.Control type="Date" />
      </Form.Group>

      <Row className="mb-3">
        <Form.Group as={Col} controlId="expenseAction">
          <Form.Label>Action</Form.Label>
          <Form.Select defaultValue="Choose...">
            <option>Choose...</option>
            <option>...</option>
          </Form.Select>
        </Form.Group>

        <Form.Group as={Col} controlId="expensePaymentMode">
          <Form.Label>Payment Mode</Form.Label>
          <Form.Select defaultValue="Choose...">
            <option>Choose...</option>
            <option>...</option>
          </Form.Select>
        </Form.Group>
      </Row>

      <Form.Group className="mb-3" controlId="expenseCategory">
        <Form.Label>Category</Form.Label>
         <Form.Select defaultValue="Choose...">
            <option>Choose...</option>
            <option>...</option>
          </Form.Select>
      </Form.Group>

      <Button className="mt-3" variant="primary" type="submit">
        Submit
      </Button>
    </Form>
    </div>
  </div>
</div>
  );
}
