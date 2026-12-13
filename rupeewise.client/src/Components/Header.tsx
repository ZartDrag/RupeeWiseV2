import Container from 'react-bootstrap/Container';
import Nav from 'react-bootstrap/Nav';
import Navbar from 'react-bootstrap/Navbar';
import NavDropdown from 'react-bootstrap/NavDropdown';

function Header() {
  return (
    <Navbar fixed="top" expand="lg" className="bg-body-tertiary">
      <Container>
        <Navbar.Brand href="/">RupeeWise</Navbar.Brand>
        <Navbar.Toggle aria-controls="basic-navbar-nav" />
        <Navbar.Collapse id="basic-navbar-nav">
          <Nav className="me-auto">
            <Nav.Link href="/home">Home</Nav.Link>
            <NavDropdown title="Expense" id="basic-nav-dropdown">
              <NavDropdown.Item href="/viewexpense">View</NavDropdown.Item>
              <NavDropdown.Item href="/addexpense">Add</NavDropdown.Item>
            </NavDropdown>
            <NavDropdown title="Card Info" id="basic-nav-dropdown">
              <NavDropdown.Item href="/ViewCardInfo">View</NavDropdown.Item>
              <NavDropdown.Item href="/AddCardInfo">Add</NavDropdown.Item>
            </NavDropdown>
            <NavDropdown title="Bank Info" id="basic-nav-dropdown">
              <NavDropdown.Item href="/ViewBankInfo">View</NavDropdown.Item>
              <NavDropdown.Item href="/AddBankInfo">Add</NavDropdown.Item>
            </NavDropdown>
            <NavDropdown title="Expense Group Info" id="basic-nav-dropdown">
              <NavDropdown.Item href="/ViewExpenseGroupInfo">View</NavDropdown.Item>
              <NavDropdown.Item href="/AddExpenseGroupInfo">Add</NavDropdown.Item>
            </NavDropdown>
          </Nav>
        </Navbar.Collapse>
      </Container>
    </Navbar>
  );
}

export default Header;