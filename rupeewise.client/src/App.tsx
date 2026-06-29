import './App.css';
import 'bootstrap/dist/css/bootstrap.min.css';
import Header from './Components/Header';
import AppRoute from './Components/AppRoute';
import Footer from './Components/Footer';
import Toaster from './Components/Toaster';



function App() {


  return (
    <>
      <Toaster />
      <Header />
      <AppRoute />
      <Footer />
    </>
  );

}

export default App;