import Toast from 'react-bootstrap/Toast';
import { useEffect, useState } from "react";
import errorImg from '../assets/errorImg.jpg';
import successImg from '../assets/successImg.png';

let toastTrigger: ((type: "success" | "error", message?: string) => void) | null = null;

export const callToast = (type: "success" | "error", message?: string) => {
  if (toastTrigger) {
    toastTrigger(type, message);
  } else {
    console.error("Toast trigger function is not initialized yet.");
  }
}

export default function Toaster() {
  const [showToast, setShowToast] = useState(false);
  const [type, setType] = useState<"success" | "error">("success");
  const [toastMessage, setToastMessage] = useState<string>("");

  useEffect(() => {
    toastTrigger = (type: "success" | "error", message?: string) => {
      setType(type);
      setToastMessage(message ?? "");
      setShowToast(true);
    };
  }, []);

  return (<>
    <div
      className="position-fixed top-0 end-0 p-3"
      style={{ zIndex: 9999 }}
    ><Toast
      bg={type === "success" ? "success" : "danger"}
      className="text-white"
      show={showToast}
      onClose={() => setShowToast(false)}
      delay={3000}
      autohide
    >
        <Toast.Header closeButton>
          <strong className="me-auto">{type.toUpperCase()}</strong>
        </Toast.Header>
        <Toast.Body className="d-flex align-items-center gap-2">
          {type === "success" ? (
            <img src={successImg} alt="success" width="20" height="20" />
          ) : (
            <img src={errorImg} alt="error" width="20" height="20" />
          )}
          <span>{toastMessage}</span>
        </Toast.Body>
      </Toast></div>
  </>)
}