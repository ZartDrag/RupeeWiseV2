import './App.css';
import 'bootstrap/dist/css/bootstrap.min.css';
import Header from './Components/Header';
import Router from './Components/Router';
import Footer from './Components/Footer';
import Toaster from './Components/Toaster';



function App() {


  return (
    <>
      <Toaster />
      <Header />
      <Router />
      <Footer />
    </>
  );

}

export default App;