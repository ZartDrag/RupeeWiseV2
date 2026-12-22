import "/@refresh-preamble";
import { StrictMode } from "react";
import { createRoot } from "react-dom/client";
import "bootstrap/dist/css/bootstrap.min.css";
import "../../../rupeewise.client/src/index.css";
import "../../../rupeewise.client/src/App.css";
import ShellApp from "./App";

createRoot(document.getElementById("root")!).render(
  <StrictMode>
    <ShellApp />
  </StrictMode>,
);
