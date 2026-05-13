import { useEffect } from 'react';
import './App.css'
import keycloak from '../auth/keycloak';

function App() {
  // const [count, setCount] = useState(0)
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
        <button onClick={() => {
          fetch('https://localhost:7006/WeatherForecast', {
            headers: {
              'Authorization': 'Bearer ' + keycloak.token
            }
          });
        }}>
          Login
        </button>
        <button onClick={logout}>
          Logout
        </button>
      </div>
    </>
  )
}

export default App
