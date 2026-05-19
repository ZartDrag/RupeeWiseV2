import Toast from 'react-bootstrap/Toast';
import successImg from '../assets/successImg.png';
import { useState } from "react";

export default function ToastSuccess() {
      const [show, setShow] = useState(true);
  return (
        <div
      className="position-fixed top-0 end-0 p-3"
      style={{ zIndex: 9999 }}
    ><Toast
      bg="success"
      className="text-white"
      show={show}
      onClose={() => setShow(false)}
      delay={3000}
      autohide
    >
      <Toast.Header closeButton>
        <strong className="me-auto">Success</strong>
      </Toast.Header>
      <Toast.Body className="d-flex align-items-center gap-2">
        <img src={successImg} alt="success" width="20" height="20" />
        <span>Success! Expense added successfully</span>
      </Toast.Body>
    </Toast></div>
  );
}

// import Toast from 'react-bootstrap/Toast';
// import { useState } from "react";

// export default function ToastError() {
//   const [show, setShow] = useState(true);

//   return (
//     <div
//       className="position-fixed top-0 end-0 p-3"
//       style={{ zIndex: 9999 }}
//     >
//       <Toast
//         bg="danger"
//         className="text-white"
//         show={show}
//         onClose={() => setShow(false)}

//       >
//         <Toast.Header closeButton>
//           <strong className="me-auto text-danger">Error</strong>
//         </Toast.Header>

//         <Toast.Body className="d-flex align-items-center gap-2">
//           <img
//             src="https://as2.ftcdn.net/jpg/05/52/59/47/1000_F_552594762_JC9fZz2A8d576ctAFuqoBK5g68Z1jgwK.jpg"
//             alt="error"
//             width="20"
//             height="20"
//             style={{ borderRadius: "50%" }}
//           />
//           <span>Something went wrong. Please try again.</span>
//         </Toast.Body>
//       </Toast>
//     </div>
//   );
// }
