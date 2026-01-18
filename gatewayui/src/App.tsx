import { useEffect } from 'react';
import './App.css'
import keycloak from '../auth/keycloak';

function App() {
  // const [count, setCount] = useState(0)
  useEffect(() => {
    const interval = setInterval(() => {
      keycloak.updateToken(30).catch(() => {
        keycloak.logout();
      });
    }, 10000);

    return () => clearInterval(interval);
  }, []);
  return (
    <>
      {/* <div>
        <a href="https://vite.dev" target="_blank">
          <img src={viteLogo} className="logo" alt="Vite logo" />
        </a>
        <a href="https://react.dev" target="_blank">
          <img src={reactLogo} className="logo react" alt="React logo" />
        </a>
      </div> */}
      <h1>RupeeWise</h1>
      <div className="card">
        <button onClick={() => { }}>
          Login
        </button>
      </div>
    </>
  )
}

export default App
