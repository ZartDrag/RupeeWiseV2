import Container from "react-bootstrap/Container";
import Nav from "react-bootstrap/Nav";
import Navbar from "react-bootstrap/Navbar";
import NavDropdown from "react-bootstrap/NavDropdown";
import { Link } from "react-router-dom";

function Header() {
  return (
    <Navbar fixed="top" expand="lg" className="bg-body-tertiary">
      <Container>
        <Navbar.Brand as={Link} to="/rupeewise">RupeeWise</Navbar.Brand>
        <Navbar.Toggle aria-controls="product-navbar" />
        <Navbar.Collapse id="product-navbar">
          <Nav className="me-auto">
            <Nav.Link as={Link} to="/rupeewise/home">Home</Nav.Link>
            <NavDropdown title="Expense" id="expense-menu">
              <NavDropdown.Item as={Link} to="/rupeewise/viewexpense">View</NavDropdown.Item>
              <NavDropdown.Item as={Link} to="/rupeewise/addexpense">Add</NavDropdown.Item>
            </NavDropdown>
            <NavDropdown title="Card Info" id="card-menu">
              <NavDropdown.Item as={Link} to="/rupeewise/ViewCardInfo">View</NavDropdown.Item>
              <NavDropdown.Item as={Link} to="/rupeewise/AddCardInfo">Add</NavDropdown.Item>
            </NavDropdown>
            <NavDropdown title="Bank Info" id="bank-menu">
              <NavDropdown.Item as={Link} to="/rupeewise/ViewBankInfo">View</NavDropdown.Item>
              <NavDropdown.Item as={Link} to="/rupeewise/AddBankInfo">Add</NavDropdown.Item>
            </NavDropdown>
            <NavDropdown title="Cash" id="cash-menu">
              <NavDropdown.Item as={Link} to="/rupeewise/cash">Wallets</NavDropdown.Item>
            </NavDropdown>
            <NavDropdown title="Expense Group Info" id="group-menu">
              <NavDropdown.Item as={Link} to="/rupeewise/ViewExpenseGroupInfo">View</NavDropdown.Item>
              <NavDropdown.Item as={Link} to="/rupeewise/AddExpenseGroupInfo">Add</NavDropdown.Item>
            </NavDropdown>
          </Nav>
        </Navbar.Collapse>
      </Container>
    </Navbar>
  );
}

export default Header;