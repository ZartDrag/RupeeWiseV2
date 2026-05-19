import Toast from 'react-bootstrap/Toast';
import { useState } from "react";
import errorImg from '../assets/errorImg.jpg';

export default function ToastError({errormessage} : { errormessage: string }) {
  const [show, setShow] = useState(true);

  return (
    <div
      className="position-fixed top-0 end-0 p-3"
      style={{ zIndex: 9999 }}
    >
      <Toast
        bg="danger"
        className="text-white"
        show={show}
        onClose={() => setShow(false)}
      delay={3000}
      autohide

      >
        <Toast.Header closeButton>
          <strong className="me-auto text-danger">Error</strong>
        </Toast.Header>

        <Toast.Body className="d-flex align-items-center gap-2">
          <img
            src={errorImg}
            alt="error"
            width="20"
            height="20"
            style={{ borderRadius: "50%" }}
          />
          <span>{errormessage}</span>
        </Toast.Body>
      </Toast>
    </div>
  );
}
