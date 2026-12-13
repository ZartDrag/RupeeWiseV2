import { StrictMode } from 'react'
import { createRoot } from 'react-dom/client'
import './index.css'
import App from './App.tsx'
import React from 'react';
import keycloak from "../auth/keycloak";

keycloak
  .init({
    onLoad: "login-required", // forces login
    pkceMethod: "S256",
    checkLoginIframe: false, // avoid iframe issues in dev
  })
  .then((authenticated) => {
    if (!authenticated) {
      console.error("Authentication failed");
      return;
    }

  createRoot(document.getElementById('root')!).render(
  <StrictMode>
    <App />
  </StrictMode>,
)
  })
  .catch((err) => {
    console.error("Keycloak init error", err);
  });