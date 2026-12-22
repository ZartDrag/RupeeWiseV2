import { useEffect, useState } from "react";
import "./App.css";
import "bootstrap/dist/css/bootstrap.min.css";
import { clearAccessDenied, errorMessage, http, isAccessDenied, subscribeAccessDenied } from "./api/http";
import Header from "./Components/Header";
import Router from "./Components/Router";
import Footer from "./Components/Footer";
import Toaster from "./Components/Toaster";
import { callToast } from "./Components/Toaster";
import AccessRequired from "../../platform.client/src/shell/AccessRequired";

let bootstrapStarted = false;

function App() {
  const [denied, setDenied] = useState(isAccessDenied());

  useEffect(() => {
    clearAccessDenied();
    setDenied(false);
    return subscribeAccessDenied(() => setDenied(true));
  }, []);

  useEffect(() => {
    if (bootstrapStarted) {
      return;
    }
    bootstrapStarted = true;
    http.post("/api/rupeewise/bootstrap").catch((error: unknown) => {
      if (isAccessDenied()) {
        return;
      }
      callToast("error", errorMessage(error));
    });
  }, []);

  if (denied) {
    return <AccessRequired />;
  }

  return (
    <div className="product-frame">
      <Toaster />
      <Header />
      <Router />
      <Footer />
    </div>
  );
}

export default App;
