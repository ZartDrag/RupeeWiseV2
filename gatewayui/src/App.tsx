import { useEffect, useState } from 'react';
import './App.css'
import keycloak from '../auth/keycloak';

function App() {
  const [result, setResult] = useState('');
  const [error, setError] = useState('');

  const logout = () => {
    keycloak.logout({
      redirectUri: "http://localhost:3500",
    });
  }

  useEffect(() => {
    const interval = setInterval(() => {
      keycloak.updateToken(30).catch(() => {
        keycloak.logout();
      });
    }, 10000);

    return () => clearInterval(interval);
  }, []);

  const callApi = async () => {
    setError('');
    setResult('');
    try {
      await keycloak.updateToken(30);
      const response = await fetch('https://localhost:7006/api/rupeewise/Expense/GetPaymentMethods', {
        headers: {
          Authorization: 'Bearer ' + keycloak.token,
        },
      });
      const body = await response.text();
      if (!response.ok) {
        setError(`${response.status} ${body}`);
        return;
      }
      try {
        setResult(JSON.stringify(JSON.parse(body), null, 2));
      } catch {
        setResult(body);
      }
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Request failed');
    }
  };

  return (
    <>
      <h1>RupeeWise</h1>
      <div className="card">
        <p>Signed in as {keycloak.tokenParsed?.preferred_username}</p>
        <button onClick={callApi}>
          Get payment methods
        </button>
        <button onClick={logout}>
          Logout
        </button>
        {result && <pre>{result}</pre>}
        {error && <pre>{error}</pre>}
      </div>
    </>
  )
}

export default App
